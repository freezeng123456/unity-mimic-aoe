using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class Complexion179Tests
    {
        static void RequireInstallation()
        {
            if (Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies") == null)
                Assert.Ignore("Installed character bodies are required");
        }

        static void VerifyHead(GameObject prefab)
        {
            var face = prefab.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Single(renderer => renderer.name.StartsWith("Head_", StringComparison.Ordinal));
            CollectionAssert.Contains(new[] { "caucasian", "asian", "african" }, face.sharedMaterial.GetTexture("_BaseMap").name, prefab.name);
            Assert.AreEqual(2, face.sharedMesh.subMeshCount, prefab.name);
            Assert.AreEqual(2, face.sharedMaterials.Length, prefab.name);
            Assert.NotNull(face.sharedMaterials[0].GetTexture("_BaseMap"), prefab.name);
            Assert.NotNull(face.sharedMaterials[1].GetTexture("_BaseMap"), prefab.name);
            Assert.IsFalse(prefab.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Any(renderer => renderer.name.StartsWith("Eyeball", StringComparison.Ordinal)), prefab.name);
            Assert.That(face.sharedMesh.boneWeights.Length, Is.EqualTo(face.sharedMesh.vertexCount));
            foreach (var weight in face.sharedMesh.boneWeights)
                Assert.AreEqual(1, weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3, .00001f, prefab.name);
        }

        [Test]
        public void AllInstalledBodiesAndAnimatedVariantsHaveWeightedHeadsAndSeparateEyeMaterials()
        {
            RequireInstallation();
            var bodies = Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            var covered = new List<string>();
            foreach (var entry in bodies.entries)
            {
                VerifyHead(entry.prefab);
                covered.Add(entry.unit + ":" + entry.civilization + ":" + entry.variant);
            }
            var animated = new List<string>();
            foreach (string name in new[] { "SkinnedFaces179", "SkinnedWorkers", "SkinnedRegiments" })
            {
                var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/" + name);
                Assert.NotNull(catalog, name);
                foreach (var entry in catalog.entries)
                {
                    Assert.IsTrue(entry.asset.IsUsable(out string reason), reason);
                    VerifyHead(entry.asset.prefab);
                    animated.Add(entry.unitId + ":" + entry.civilization + ":" + entry.minAge + ":" + entry.maxAge);
                    if (entry.replaces != null)
                    {
                        CollectionAssert.AreEqual(entry.replaces.motions.Where(motion => motion != null).Select(motion => motion.clip),
                            entry.asset.motions.Where(motion => motion != null).Select(motion => motion.clip), entry.unitId);
                        Assert.AreEqual(entry.replaces.muzzlePath, entry.asset.muzzlePath);
                        Assert.AreEqual(entry.replaces.scale, entry.asset.scale);
                    }
                }
            }
            string output = Environment.GetEnvironmentVariable("FRONTIER_FACE179_COVERAGE");
            if (!string.IsNullOrEmpty(output)) File.WriteAllText(output, JsonUtility.ToJson(
                new Coverage { bodies = covered.ToArray(), animated = animated.ToArray() }, true));
        }

        [Serializable] sealed class Coverage { public string[] bodies, animated; }

        [Test]
        public void AuthoredWorkAndCombatClipsKeepTheNewHeadFiniteAndAttachedToItsBones()
        {
            RequireInstallation();
            var parent = new GameObject("Authored head animation checks");
            var baked = new Mesh();
            try
            {
                foreach (string name in new[] { "SkinnedFaces179", "SkinnedWorkers", "SkinnedRegiments" })
                {
                    var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/" + name);
                    foreach (var entry in catalog.entries)
                    {
                        var playback = entry.asset.Create(parent.transform, 0);
                        try
                        {
                            var face = playback.GetComponentsInChildren<SkinnedMeshRenderer>()
                                .Single(renderer => renderer.name.StartsWith("Head_", StringComparison.Ordinal));
                            var bone = face.bones.Single(transform => transform.name == "head");
                            float time = 0;
                            foreach (var state in new[] { UnitPoseState.Idle, UnitPoseState.Move, UnitPoseState.Gather,
                                UnitPoseState.PreparingAttack, UnitPoseState.Fire, UnitPoseState.Reloading })
                            {
                                time += .3f;
                                playback.Apply(new AnimationPose { state = state, actionPhase = .5f, tool = WorkerTool.Axe }, time);
                                face.BakeMesh(baked);
                                var points = baked.vertices.Select(point => face.transform.TransformPoint(point)).ToArray();
                                Assert.IsTrue(points.All(point => !float.IsNaN(point.sqrMagnitude) && !float.IsInfinity(point.sqrMagnitude)), entry.asset.name);
                                var center = points.Aggregate(Vector3.zero, (sum, point) => sum + point) / points.Length;
                                Assert.Less(Vector3.Distance(center, bone.position), .65f, entry.asset.name + ":" + state);
                            }
                        }
                        finally { Object.DestroyImmediate(playback.gameObject); }
                    }
                }
            }
            finally { Object.DestroyImmediate(baked); Object.DestroyImmediate(parent); }
        }

        [Test]
        public void AppearanceReplacementPreservesAgeSelectionAndLeavesCustomPrimaryAssetsInControl()
        {
            RequireInstallation();
            var primary = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            var faces = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedFaces179");
            var resolve = typeof(SkinnedUnitCatalog).GetMethod("ResolveForPresentation", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (var entry in faces.entries)
            {
                int age = Math.Max(1, entry.minAge);
                var original = primary.Resolve(entry.unitId, entry.civilization, age);
                var result = resolve.Invoke(null, new object[] { primary, entry.unitId, entry.civilization, age });
                if (original == entry.replaces) Assert.AreSame(entry.asset, result);
            }
            var sample = faces.entries[0];
            var custom = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
            var catalog = ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
            try
            {
                custom.prefab = sample.replaces.prefab;
                custom.motions = sample.replaces.motions;
                catalog.entries = new[] { new SkinnedUnitCatalog.Entry { unitId = sample.unitId,
                    civilization = sample.civilization, asset = custom } };
                catalog.Rebuild();
                Assert.AreSame(custom, resolve.Invoke(null, new object[] { catalog, sample.unitId,
                    sample.civilization, Math.Max(1, sample.minAge) }));
            }
            finally { Object.DestroyImmediate(custom); Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void CaptureFaceAndShoulderReview() => CaptureReview(false);

        [Test]
        public void CaptureAuthoredFacesWithTheirExistingAnimationAndClothing() => CaptureReview(true);

        void CaptureReview(bool authored)
        {
            if (Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies") == null)
                Assert.Ignore("Installed character bodies are required");
            var stage = new GameObject("Character complexion review");
            Color ambient = RenderSettings.ambientLight;
            try
            {
                RenderSettings.ambientLight = new Color(.45f, .48f, .5f);
                var rules = Catalog.Load();
                var ids = authored ? new[] { "musketeer", "musketeer", "janissary", "coureur" }
                    : new[] { "halberdier", "hussar", "sepoy", "maigadi" };
                var cultures = new[] { "coast", "france", "ottoman", "france" };
                var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedFaces179");
                for (int index = 0; index < ids.Length; index++)
                {
                    var def = rules.Entity(ids[index]);
                    Transform model;
                    Transform[] head;
                    if (authored)
                    {
                        var asset = catalog.Resolve(ids[index], cultures[index], 2);
                        Assert.NotNull(asset, ids[index] + ":" + cultures[index]);
                        var playback = asset.Create(stage.transform, 0);
                        playback.Apply(new AnimationPose { state = UnitPoseState.Idle }, 0);
                        model = playback.transform;
                        head = model.GetComponentsInChildren<Transform>();
                    }
                    else
                    {
                        model = ProceduralArt.BuildEntity(new EntityState { id = index + 179, def = def,
                            owner = 0, construction = 1, hp = def.hp }, stage.transform, def.civilization);
                        UnitAnimation.Apply(model.GetComponent<UnitRig>(), new AnimationPose { state = UnitPoseState.Idle }, 0);
                        head = model.GetComponent<SkinnedTroopPose>().Body.GetComponentsInChildren<Transform>();
                    }
                    model.localPosition = new Vector3((index - 1.5f) * .8f, 0, 0);
                    // Present mounted and standing faces at the same height without altering their geometry.
                    foreach (var bone in head) if (bone.name == "head") model.position += Vector3.up * (1.65f - bone.position.y);
                }
                var light = new GameObject("Face review daylight").AddComponent<Light>();
                light.transform.SetParent(stage.transform, false);
                light.type = LightType.Directional;
                light.intensity = 1.3f;
                light.transform.rotation = Quaternion.Euler(40, 145, 0);
                light.shadows = LightShadows.Soft;
                var camera = new GameObject("Face review camera").AddComponent<Camera>();
                camera.transform.SetParent(stage.transform, false);
                camera.transform.position = new Vector3(0, 1.65f, 5);
                camera.transform.LookAt(new Vector3(0, 1.65f, 0));
                camera.orthographic = true;
                camera.orthographicSize = 1.02f;
                camera.aspect = 16f / 9f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.27f, .30f, .32f);
                camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderShadows = true;
                string output = Environment.GetEnvironmentVariable("FRONTIER_FACE179_IMAGES");
                if (!string.IsNullOrEmpty(output))
                {
                    Directory.CreateDirectory(output);
                    CombatPresentationTests.CaptureCamera(camera, Path.Combine(output, authored ? "authored-faces.png" : "faces.png"));
                }
            }
            finally { RenderSettings.ambientLight = ambient; Object.DestroyImmediate(stage); }
        }
    }
}
