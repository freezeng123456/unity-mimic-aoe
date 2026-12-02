using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class Legwear181Tests
    {
        static Color32[] RenderPixels(Camera camera)
        {
            var target = RenderTexture.GetTemporary(320, 180, 24);
            var texture = new Texture2D(320, 180, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
                texture.Apply();
                return texture.GetPixels32();
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(texture);
            }
        }

        [Serializable] sealed class Coverage
        {
            public string[] fittedBodies, originalBodies, fittedAnimated, originalAnimated;
        }

        static bool VerifyLegwear(GameObject prefab)
        {
            var legwear = prefab.GetComponentsInChildren<SkinnedMeshRenderer>()
                .SingleOrDefault(renderer => renderer.name == "Legwear181");
            bool generated = prefab.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Any(renderer => renderer.name.EndsWith("_Clothing", StringComparison.Ordinal));
            if (!generated)
            {
                Assert.IsNull(legwear, prefab.name + " retains its authored lower body");
                Assert.IsTrue(prefab.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Any(renderer => renderer.name.StartsWith("Trousers", StringComparison.Ordinal)), prefab.name);
                return false;
            }
            Assert.NotNull(legwear, prefab.name);
            Assert.Greater(legwear.sharedMesh.vertexCount, 1000, prefab.name);
            Assert.AreEqual(legwear.sharedMesh.subMeshCount, legwear.sharedMaterials.Length);
            foreach (var material in legwear.sharedMaterials)
                Assert.NotNull(material.GetTexture("_BaseMap"), prefab.name);
            Assert.AreEqual(legwear.sharedMesh.vertexCount, legwear.sharedMesh.boneWeights.Length);
            foreach (var weight in legwear.sharedMesh.boneWeights)
            {
                Assert.AreEqual(1, weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3, .00001f, prefab.name);
                Assert.Less(weight.boneIndex0, legwear.bones.Length);
                Assert.Less(weight.boneIndex1, legwear.bones.Length);
                Assert.Less(weight.boneIndex2, legwear.bones.Length);
                Assert.Less(weight.boneIndex3, legwear.bones.Length);
            }
            return true;
        }

        [Test]
        public void InstalledBodiesAndAnimatedVariantsHaveFittedLegwearOrPreservedAuthoredClothes()
        {
            var bodies = Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            if (bodies == null) Assert.Ignore("Installed character assets are required");
            var fittedBodies = new List<string>();
            var originalBodies = new List<string>();
            foreach (var entry in bodies.entries)
                (VerifyLegwear(entry.prefab) ? fittedBodies : originalBodies)
                    .Add(entry.unit + ":" + entry.civilization + ":" + entry.variant);
            var fittedAnimated = new List<string>();
            var originalAnimated = new List<string>();
            foreach (string name in new[] { "SkinnedFaces179", "SkinnedWorkers", "SkinnedRegiments" })
            {
                var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/" + name);
                Assert.NotNull(catalog, name);
                foreach (var entry in catalog.entries)
                    (VerifyLegwear(entry.asset.prefab) ? fittedAnimated : originalAnimated)
                        .Add(entry.unitId + ":" + entry.civilization + ":" + entry.minAge);
            }
            string output = Environment.GetEnvironmentVariable("FRONTIER_LEG181_COVERAGE");
            if (!string.IsNullOrEmpty(output)) File.WriteAllText(output, JsonUtility.ToJson(new Coverage {
                fittedBodies = fittedBodies.ToArray(), originalBodies = originalBodies.ToArray(),
                fittedAnimated = fittedAnimated.ToArray(), originalAnimated = originalAnimated.ToArray() }, true));
        }

        static void CheckDeformedLegwear(Transform model, Mesh baked, string context)
        {
            foreach (var legwear in model.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(renderer => renderer.name == "Legwear181"))
            {
                legwear.BakeMesh(baked, true);
                var vertices = baked.vertices;
                Assert.IsTrue(vertices.All(vertex => !float.IsNaN(vertex.sqrMagnitude) && !float.IsInfinity(vertex.sqrMagnitude)), context);
                Assert.IsTrue(vertices.All(vertex => legwear.bounds.Contains(legwear.transform.TransformPoint(vertex))),
                    context + " deformed legwear must remain inside its rendering bounds");
                var pelvis = legwear.bones.Single(bone => bone.name == "pelvis");
                Assert.IsTrue(vertices.All(vertex => Vector3.Distance(legwear.transform.TransformPoint(vertex), pelvis.position) < 2.5f),
                    context + " fitted legwear must remain attached to the character's anatomy");
            }
        }

        [Test]
        public void GeneratedLegwearFollowsWalkingCombatAndMountedPosesWithoutEscapingItsRenderingBounds()
        {
            var bodies = Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            if (bodies == null) Assert.Ignore("Installed character assets are required");
            var stage = new GameObject("Generated legwear motion checks");
            var baked = new Mesh();
            var rules = Catalog.Load();
            try
            {
                foreach (var entry in bodies.entries)
                {
                    var def = rules.Entity(entry.unit);
                    if (def == null) continue;
                    var entity = new EntityState { id = 181, def = def, owner = 0, hp = def.hp, construction = 1, fireAt = -1 };
                    var model = ProceduralArt.BuildEntity(entity, stage.transform, entry.civilization ?? def.civilization,
                        4, artVariant: entry.variant);
                    try
                    {
                        foreach (var state in new[] { UnitPoseState.Idle, UnitPoseState.Move,
                            UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading })
                        {
                            var pose = UnitAnimation.Evaluate(entity, 0);
                            pose.state = state;
                            pose.moving = state == UnitPoseState.Move;
                            pose.actionPhase = .6f;
                            pose.locomotionPhase = 1.4f;
                            UnitAnimation.Apply(model.GetComponent<UnitRig>(), pose, 1.4f);
                            CheckDeformedLegwear(model, baked, entry.unit + ":" + state);
                        }
                    }
                    finally { Object.DestroyImmediate(model.gameObject); }
                }
            }
            finally { Object.DestroyImmediate(baked); Object.DestroyImmediate(stage); }
        }

        [Test]
        public void AuthoredMovementLaborAndCombatClipsKeepFittedLegwearInsideItsRenderingBounds()
        {
            if (Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies") == null)
                Assert.Ignore("Installed character assets are required");
            var stage = new GameObject("Authored legwear motion checks");
            var baked = new Mesh();
            try
            {
                foreach (string name in new[] { "SkinnedFaces179", "SkinnedWorkers", "SkinnedRegiments" })
                {
                    var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/" + name);
                    foreach (var entry in catalog.entries)
                    {
                        var playback = entry.asset.Create(stage.transform, 0);
                        try
                        {
                            float time = 0;
                            foreach (var state in new[] { UnitPoseState.Idle, UnitPoseState.Move, UnitPoseState.Gather,
                                UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading })
                            {
                                playback.Apply(new AnimationPose { state = state, actionPhase = .6f,
                                    tool = WorkerTool.Axe }, time += .3f);
                                CheckDeformedLegwear(playback.transform, baked, entry.unitId + ":" + entry.civilization + ":" + state);
                            }
                        }
                        finally { Object.DestroyImmediate(playback.gameObject); }
                    }
                }
            }
            finally { Object.DestroyImmediate(baked); Object.DestroyImmediate(stage); }
        }

        [Test]
        public void CaptureExistingAndAuthoredLowerBodyDetails()
        {
            var bodies = Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            var units = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            if (bodies == null || units == null) Assert.Ignore("Installed character assets are required");
            var stage = new GameObject("Lower body detail review");
            var oldAmbient = RenderSettings.ambientLight;
            try
            {
                RenderSettings.ambientLight = new Color(.48f, .51f, .55f);
                var rules = Catalog.Load();
                var pike = rules.Entity("pike");
                var generated = ProceduralArt.BuildEntity(new EntityState { id = 181, def = pike,
                    owner = 0, hp = pike.hp, construction = 1 }, stage.transform, "coast");
                UnitAnimation.Apply(generated.GetComponent<UnitRig>(), new AnimationPose { state = UnitPoseState.Idle }, 0);
                generated.localPosition = new Vector3(-.82f, 0, 0);
                var british = units.Resolve("musketeer", "coast", 2).Create(stage.transform, 0);
                british.Apply(new AnimationPose { state = UnitPoseState.Idle }, 0);
                var french = units.Resolve("musketeer", "france", 4).Create(stage.transform, 0);
                french.Apply(new AnimationPose { state = UnitPoseState.Idle }, 0);
                french.transform.localPosition = new Vector3(.82f, 0, 0);
                foreach (var model in new[] { generated, british.transform, french.transform })
                    model.localRotation = Quaternion.Euler(0, 15, 0);
                var light = new GameObject("Review daylight").AddComponent<Light>();
                light.transform.SetParent(stage.transform, false);
                light.type = LightType.Directional;
                light.intensity = 1.4f;
                light.transform.rotation = Quaternion.Euler(35, 145, 0);
                var camera = new GameObject("Review camera").AddComponent<Camera>();
                camera.transform.SetParent(stage.transform, false);
                camera.transform.position = new Vector3(0, .67f, 5);
                camera.transform.LookAt(new Vector3(0, .67f, 0));
                camera.orthographic = true;
                camera.orthographicSize = .75f;
                camera.aspect = 16f / 9f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.27f, .30f, .32f);
                camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                var generatedLegwear = generated.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Single(renderer => renderer.name == "Legwear181");
                var visible = RenderPixels(camera);
                generatedLegwear.enabled = false;
                var hidden = RenderPixels(camera);
                generatedLegwear.enabled = true;
                int changedPixels = visible.Zip(hidden, (a, b) =>
                    Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b)).Count(change => change > 12);
                Assert.Greater(changedPixels, 250, "New legwear must visibly change the rendered frame, not only have finite vertices");
                string output = Environment.GetEnvironmentVariable("FRONTIER_LEG181_IMAGES");
                if (!string.IsNullOrEmpty(output))
                {
                    Directory.CreateDirectory(output);
                    CombatPresentationTests.CaptureCamera(camera, Path.Combine(output, "lower-body.png"));
                    foreach (var skin in stage.GetComponentsInChildren<SkinnedMeshRenderer>()
                        .Where(renderer => renderer.name == "Legwear181"))
                    {
                        var baked = new Mesh();
                        try
                        {
                            skin.BakeMesh(baked);
                            TestContext.WriteLine("LEG181_RENDER bounds=" + skin.bounds + " local=" + skin.localBounds +
                                " mesh=" + skin.sharedMesh.bounds + " baked=" + baked.bounds +
                                " root=" + skin.rootBone.name + " rootScale=" + skin.rootBone.lossyScale +
                                " visible=" + skin.isVisible + " enabled=" + skin.enabled +
                                " shader=" + skin.sharedMaterial.shader.name + " alpha=" + skin.sharedMaterial.GetColor("_BaseColor").a);
                        }
                        finally { Object.DestroyImmediate(baked); }
                    }
                }
            }
            finally
            {
                RenderSettings.ambientLight = oldAmbient;
                Object.DestroyImmediate(stage);
            }
        }
    }
}
