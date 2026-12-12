using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frontier
{
    /// <summary>On-demand portraits of the same models used in the battlefield.</summary>
    public sealed class EntityPortraits : MonoBehaviour
    {
        const int Size = 128, Capacity = 128, PortraitLayer = 31;
        // The stage is active only during its synchronous camera request. Keep it
        // at the origin so close portraits retain skinning precision.
        static readonly Vector3 StagePosition = Vector3.zero;
        readonly Dictionary<(string, string, int, int, string, string), Entry> entries = new();
        readonly LinkedList<Entry> recent = new();
        readonly LinkedList<Entry> pending = new();
        GameObject stage;
        Camera portraitCamera;
        RenderTexture renderTarget;
        Shader portraitShader;
        SkinnedUnitCatalog activeCatalog;
        int lastRenderFrame = -1;
        bool unavailable;

        sealed class Entry
        {
            public (string, string, int, int, string, string) key;
            public EntityDef definition;
            public SkinnedUnitAsset skinnedAsset;
            public string artVariant;
            public RenderTexture texture;
            public LinkedListNode<Entry> recentNode, pendingNode;
            public bool failed;
        }

        /// <summary>
        /// Poll from the HUD. A new request returns null until a later frame.
        /// Pass the current battlefield catalog; replacing it invalidates cached images.
        /// Returned textures belong to this service and may be evicted; keep polling
        /// while displayed, and do not destroy or modify them.
        /// </summary>
        public Texture Request(EntityDef definition, string civilization, int age, int owner, string mapId,
            SkinnedUnitCatalog catalog = null, string artVariant = null)
        {
            if (activeCatalog != catalog)
            {
                Clear();
                activeCatalog = catalog;
            }
            if (definition == null || unavailable) return null;
            var skinnedAsset = definition.kind == EntityKind.Unit
                ? SkinnedUnitCatalog.ResolveForPresentation(catalog, definition.id, civilization, age) : null;
            var body = definition.kind == EntityKind.Unit
                ? SkinnedTroopBodies.Resolve(definition.id, civilization, artVariant) : null;
            var key = (definition.id ?? string.Empty, civilization ?? string.Empty,
                Mathf.Clamp(age, 1, 5), owner, mapId ?? string.Empty,
                skinnedAsset != null ? skinnedAsset.CacheKey : body != null ? "body:" + body.prefab.GetEntityId() : "legacy");
            if (entries.TryGetValue(key, out var entry))
            {
                recent.Remove(entry.recentNode);
                recent.AddLast(entry.recentNode);
                if (entry.texture != null && !entry.texture.IsCreated())
                {
                    Release(entry.texture);
                    entry.texture = null;
                    if (entry.pendingNode == null && !entry.failed)
                        entry.pendingNode = pending.AddLast(entry);
                }
                return entry.texture;
            }
            if (entries.Count >= Capacity) Evict(recent.First.Value);
            entry = new Entry { key = key, definition = definition, skinnedAsset = skinnedAsset, artVariant = artVariant };
            entry.recentNode = recent.AddLast(entry);
            entry.pendingNode = pending.AddLast(entry);
            entries.Add(key, entry);
            return null;
        }

        void LateUpdate()
        {
            if (pending.Count == 0 || unavailable || lastRenderFrame == Time.frameCount) return;
            lastRenderFrame = Time.frameCount;
            var entry = pending.First.Value;
            pending.RemoveFirst();
            entry.pendingNode = null;
            try
            {
                EnsureStage();
                Render(entry);
            }
            catch (Exception exception)
            {
                entry.failed = true;
                // A failed model stays cached until Clear, avoiding a retry every HUD frame.
                Debug.LogWarning($"Portrait unavailable for {entry.definition.id}: {exception.Message}", this);
            }
        }

        void EnsureStage()
        {
            if (stage != null)
            {
                if (renderTarget != null && (renderTarget.IsCreated() || renderTarget.Create())) return;
                unavailable = true;
                throw new InvalidOperationException("Cannot restore the portrait render target");
            }
            portraitShader = Resources.Load<Shader>("EntityPortrait");
            if (portraitShader == null || !portraitShader.isSupported)
            {
                unavailable = true;
                throw new InvalidOperationException("The portrait shader is unavailable");
            }
            stage = new GameObject("Entity portrait stage") { hideFlags = HideFlags.HideAndDontSave };
            stage.SetActive(false);
            stage.transform.position = StagePosition;
            stage.layer = PortraitLayer;
            var cameraObject = new GameObject("Entity portrait camera") { hideFlags = HideFlags.HideAndDontSave };
            cameraObject.transform.SetParent(stage.transform, false);
            portraitCamera = cameraObject.AddComponent<Camera>();
            portraitCamera.enabled = false;
            portraitCamera.orthographic = true;
            portraitCamera.aspect = 1;
            portraitCamera.cullingMask = 1 << PortraitLayer;
            portraitCamera.clearFlags = CameraClearFlags.SolidColor;
            portraitCamera.backgroundColor = new Color(.105f, .117f, .12f, 1);
            portraitCamera.allowHDR = false;
            portraitCamera.allowMSAA = true;
            portraitCamera.useOcclusionCulling = false;
            var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.volumeLayerMask = 0;
            data.allowXRRendering = false;
            renderTarget = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32)
            {
                name = "Entity portrait render target",
                hideFlags = HideFlags.HideAndDontSave,
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear
            };
            renderTarget.antiAliasing = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(renderTarget.descriptor));
            if (!renderTarget.Create())
            {
                unavailable = true;
                throw new InvalidOperationException("Cannot allocate the portrait render target");
            }
        }

        void Render(Entry entry)
        {
            var holder = new GameObject("Portrait model") { hideFlags = HideFlags.HideAndDontSave };
            holder.transform.SetParent(stage.transform, false);
            var materials = new Dictionary<Material, Material>();
            var posedMeshes = new List<Mesh>();
            RenderTexture result = null;
            var previousTarget = RenderTexture.active;
            // Model authoring must not advance Unity's shared random stream.
            var randomState = UnityEngine.Random.state;
            try
            {
                // AuthoredInfantry assembles active imported descendants. Activate
                // only inside this synchronous work, before ordinary camera rendering.
                stage.SetActive(true);
                var entity = new EntityState
                {
                    id = 1, def = entry.definition, owner = entry.key.Item4,
                    hp = entry.definition.hp, construction = 1,
                    remaining = entry.definition.amount, facing = Vector2.up
                };
                if (entry.skinnedAsset != null)
                {
                    var playback = entry.skinnedAsset.Create(holder.transform, entity.owner);
                    // Every portrait samples the same authored Idle instant, independent
                    // of match time, entity identity, owner and HUD request order.
                    playback.ResetPlayback(0, 0);
                    playback.Apply(new AnimationPose { state = UnitPoseState.Idle }, 0);
                }
                else
                {
                    var model = ProceduralArt.BuildEntity(entity, holder.transform,
                        entry.key.Item2, entry.key.Item3, entry.key.Item5, entry.artVariant);
                    var rig = model.GetComponent<UnitRig>();
                    if (rig != null) UnitAnimation.Apply(rig, UnitAnimation.Evaluate(entity, 0));
                }
                // Procedural units also contain imported skinned bodies. Snapshot
                // both paths before the synchronous render, without waiting for a
                // normal scene frame to update their GPU skinning buffers.
                BakePortraitPose(holder.transform, posedMeshes);
                foreach (var child in holder.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = PortraitLayer;
                foreach (var collider in holder.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                foreach (var light in holder.GetComponentsInChildren<Light>(true)) light.enabled = false;
                foreach (var behaviour in holder.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                var renderers = holder.GetComponentsInChildren<Renderer>(true);
                int drawOrder = 0;
                foreach (var renderer in renderers)
                {
                    if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    // Resolve equal-depth seams on fitted clothing in hierarchy order.
                    // Reconstructing the stage can otherwise reverse material instance IDs.
                    renderer.sortingOrder = drawOrder++;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    var replacements = renderer.sharedMaterials;
                    for (int i = 0; i < replacements.Length; i++)
                    {
                        var source = replacements[i];
                        if (source == null) continue;
                        if (!materials.TryGetValue(source, out var replacement))
                        {
                            replacement = PortraitMaterial(source);
                            materials.Add(source, replacement);
                        }
                        replacements[i] = replacement;
                    }
                    renderer.sharedMaterials = replacements;
                }
                // The main camera and scene lights are untouched.
                Frame(renderers, holder.transform, entry.definition);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = renderTarget };
                if (!RenderPipeline.SupportsRenderRequest(portraitCamera, request))
                {
                    unavailable = true;
                    throw new InvalidOperationException("The active pipeline does not support portrait rendering");
                }
                RenderPipeline.SubmitRenderRequest(portraitCamera, request);
                result = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32)
                {
                    name = $"Portrait / {entry.definition.id}",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (!result.Create()) throw new InvalidOperationException("Cannot allocate the portrait cache texture");
                Graphics.Blit(renderTarget, result);
                entry.texture = result;
                result = null;
            }
            finally
            {
                stage.SetActive(false);
                UnityEngine.Random.state = randomState;
                RenderTexture.active = previousTarget;
                // Inactive equipment also owns authored meshes. Release explicit
                // ownership rather than destroying shared/imported mesh references.
                foreach (var lifetime in holder.GetComponentsInChildren<ProceduralMeshLifetime>(true))
                    lifetime.ReleaseOwnedMesh();
                DestroyOwned(holder);
                foreach (var mesh in posedMeshes) DestroyOwned(mesh);
                foreach (var material in materials.Values) DestroyOwned(material);
                Release(result);
            }
        }

        static void BakePortraitPose(Transform model, List<Mesh> ownedMeshes)
        {
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh == null || skin.sharedMesh.vertexCount == 0) continue;
                var mesh = new Mesh
                {
                    name = "Portrait pose / " + skin.name,
                    hideFlags = HideFlags.HideAndDontSave,
                    indexFormat = skin.sharedMesh.indexFormat
                };
                ownedMeshes.Add(mesh);
                // Imported clothing can use a 100x renderer transform while its
                // head and rigid equipment use 1x. Compensate that transform in
                // the snapshot; its parent will apply it once when rendered.
                skin.BakeMesh(mesh, true);
                mesh.RecalculateBounds();
                var snapshot = new GameObject("Portrait posed surface") { hideFlags = HideFlags.HideAndDontSave };
                snapshot.transform.SetParent(skin.transform, false);
                snapshot.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = snapshot.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = skin.sharedMaterials;
                var overrides = new MaterialPropertyBlock();
                skin.GetPropertyBlock(overrides);
                renderer.SetPropertyBlock(overrides);
                for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                {
                    overrides.Clear();
                    skin.GetPropertyBlock(overrides, i);
                    if (!overrides.isEmpty) renderer.SetPropertyBlock(overrides, i);
                }
                skin.enabled = false;
            }
        }

        Material PortraitMaterial(Material source)
        {
            var material = new Material(portraitShader)
            {
                name = "Portrait / " + source.name,
                hideFlags = HideFlags.HideAndDontSave
            };
            material.SetColor("_BaseColor", source.HasProperty("_BaseColor")
                ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.color : Color.white);
            string textureProperty = source.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            if (source.HasProperty(textureProperty))
            {
                material.SetTexture("_BaseMap", source.GetTexture(textureProperty));
                material.SetTextureScale("_BaseMap", source.GetTextureScale(textureProperty));
                material.SetTextureOffset("_BaseMap", source.GetTextureOffset(textureProperty));
            }
            // Material opt-in and instance overrides use the same contract as the
            // battlefield shader. Nonparticipating imported surfaces retain their albedo.
            if (source.HasProperty("_TeamTint")) material.SetColor("_TeamTint", source.GetColor("_TeamTint"));
            if (source.HasProperty("_TeamTintEnabled")) material.SetFloat("_TeamTintEnabled", source.GetFloat("_TeamTintEnabled"));
            if (source.HasProperty("_TeamMaskEnabled")) material.SetFloat("_TeamMaskEnabled", source.GetFloat("_TeamMaskEnabled"));
            if (source.HasProperty("_TeamMaskMap")) material.SetTexture("_TeamMaskMap", source.GetTexture("_TeamMaskMap"));
            return material;
        }

        void Frame(Renderer[] renderers, Transform model, EntityDef definition)
        {
            bool found = false;
            Bounds bounds = default;
            foreach (var renderer in renderers)
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!found) throw new InvalidOperationException("The model has no visible geometry");
            bool bust = TryInfantryFrame(model, definition, out var focus);
            bool building = definition.kind == EntityKind.Building;
            var direction = bust ? new Vector3(.38f, .12f, 1).normalized
                : new Vector3(1, building ? 1.05f : .58f, 1.55f).normalized;
            var rotation = Quaternion.LookRotation(-direction, Vector3.up);
            var inverse = Quaternion.Inverse(rotation);
            var minimum = Vector3.one * float.PositiveInfinity;
            var maximum = Vector3.one * float.NegativeInfinity;
            foreach (var renderer in renderers)
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                var box = renderer.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var offset = Vector3.Scale(box.extents, new Vector3(
                        (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    var point = inverse * (box.center + offset - bounds.center);
                    minimum = Vector3.Min(minimum, point);
                    maximum = Vector3.Max(maximum, point);
                }
            }
            var middle = (minimum + maximum) * .5f;
            float width = maximum.x - minimum.x, height = maximum.y - minimum.y;
            if (bust)
            {
                // Long pikes and bows must not shrink a soldier's face into a few
                // pixels. Fit the upper body and headwear, retaining full depth
                // bounds so the cropped equipment does not change clipping planes.
                middle = inverse * (focus.center - bounds.center);
                var right = rotation * Vector3.right;
                var up = rotation * Vector3.up;
                width = 2 * Vector3.Dot(focus.extents, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z)));
                height = 2 * Vector3.Dot(focus.extents, new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)));
            }
            float distance = bounds.size.magnitude + 3;
            portraitCamera.transform.SetPositionAndRotation(bounds.center + rotation *
                new Vector3(middle.x, middle.y, -distance), rotation);
            portraitCamera.orthographicSize = Mathf.Max(.25f,
                Mathf.Max(width, height) * .55f);
            portraitCamera.nearClipPlane = Mathf.Max(.1f, distance + minimum.z - 1);
            portraitCamera.farClipPlane = distance + maximum.z + 1;
        }

        static bool TryInfantryFrame(Transform model, EntityDef definition, out Bounds focus)
        {
            focus = default;
            if (definition.kind != EntityKind.Unit || definition.waterborne ||
                (definition.tags & (Tags.Cavalry | Tags.Artillery | Tags.Naval)) != 0) return false;
            var rig = model.GetComponentInChildren<UnitRig>();
            if (rig != null && (rig.CartWheels.Length > 0 || rig.HorseHead != null || rig.ElephantMount)) return false;
            Transform head = null, pelvis = null;
            foreach (var node in model.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == "head") head = node;
                if (node.name == "pelvis") pelvis = node;
            }
            // Imported models without anatomical anchors keep their original fit.
            if (head == null || pelvis == null) return false;
            float torso = head.position.y - pelvis.position.y;
            if (torso <= .1f) return false;
            float top = head.position.y + torso * .3f;
            foreach (var renderer in head.GetComponentsInChildren<Renderer>(true))
                if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                    top = Mathf.Max(top, renderer.bounds.max.y);
            float bottom = head.position.y - torso * .6f;
            float height = top - bottom;
            var center = new Vector3(head.position.x, (top + bottom) * .5f, head.position.z);
            focus = new Bounds(center, new Vector3(height * 1.1f, height, height * .75f));
            return true;
        }

        void Evict(Entry entry)
        {
            entries.Remove(entry.key);
            recent.Remove(entry.recentNode);
            if (entry.pendingNode != null) pending.Remove(entry.pendingNode);
            Release(entry.texture);
        }

        /// <summary>Release cached portraits and staging resources when changing worlds.</summary>
        public void Clear()
        {
            foreach (var entry in entries.Values) Release(entry.texture);
            entries.Clear();
            recent.Clear();
            pending.Clear();
            if (stage != null) stage.SetActive(false);
            DestroyOwned(stage);
            stage = null;
            portraitCamera = null;
            Release(renderTarget);
            renderTarget = null;
            unavailable = false;
            activeCatalog = null;
        }

        void OnDestroy() => Clear();

        static void Release(RenderTexture texture)
        {
            if (texture == null) return;
            texture.Release();
            DestroyOwned(texture);
        }

        static void DestroyOwned(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
