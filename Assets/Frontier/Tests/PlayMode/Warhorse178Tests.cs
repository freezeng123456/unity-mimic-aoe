using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class Warhorse178Tests
    {
        GameObject stage;
        RuleCatalog rules;
        Material groundMaterial;

        [SetUp]
        public void Setup()
        {
            if (Resources.Load<SkinnedUnitAsset>("UnitVisuals/Warhorse178") == null)
                Assert.Ignore("The optional local Warhorse Lite installation is required");
            stage = new GameObject("Imported horse checks");
            rules = Catalog.Load();
        }

        [TearDown]
        public void Cleanup()
        {
            if (stage != null) Object.DestroyImmediate(stage);
            if (groundMaterial != null) Object.DestroyImmediate(groundMaterial);
        }

        UnitRig Build(string id)
        {
            var def = rules.Entity(id);
            return ProceduralArt.BuildEntity(new EntityState { id = 178, owner = 0, def = def, hp = def.hp,
                construction = 1 }, stage.transform,def.civilization).GetComponent<UnitRig>();
        }

        static SkinnedMount178 Mount(UnitRig rig) => rig.GetComponent<SkinnedMount178>();
        static SkinnedTroopPose Rider(UnitRig rig) => rig.GetComponent<SkinnedTroopPose>();
        static Vector3 Pelvis(UnitRig rig) => Rider(rig).Body.GetComponentsInChildren<Transform>()
            .Single(bone => bone.name == "pelvis").position;

        [Test]
        public void OrdinaryMountedTroopsUseTheImportedHorseAndKeepTheirRiderAndWeapons()
        {
            var covered = new List<string>();
            foreach (var def in rules.entities.Where(def => def.kind == EntityKind.Unit &&
                ((def.tags & Tags.Cavalry) != 0 || def.id == "missionary")))
            {
                var rig = Build(def.id);
                try
                {
                    var oldBody = rig.transform.Find("Horse torso");
                    var asianBody = rig.transform.Find("Horse barrel axis");
                    if (oldBody == null && asianBody == null || Rider(rig) == null) continue;
                    Assert.NotNull(Mount(rig), def.id);
                    if (oldBody != null) Assert.IsFalse(oldBody.GetComponent<MeshRenderer>().enabled, def.id);
                    if (asianBody != null) Assert.IsFalse(asianBody.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.enabled), def.id);
                    var skins = Mount(rig).Horse.GetComponentsInChildren<SkinnedMeshRenderer>();
                    Assert.AreEqual(1, skins.Length, def.id);
                    Assert.Greater(skins[0].sharedMesh.vertexCount, 4000, def.id);
                    Assert.IsTrue(skins[0].enabled, def.id);
                    UnitAnimation.Apply(rig, new AnimationPose { state = UnitPoseState.Move, moving = true,
                        locomotionPhase = 1.2f }, .4f);
                    Assert.Less(Vector3.Distance(Pelvis(rig),
                        Mount(rig).SaddlePosition + Vector3.up * .08f), .006f, def.id);
                    if (rig.WeaponPivot != null && rig.WeaponPivot.parent == rig.RightHand)
                        Assert.Less(Vector3.Distance(rig.WeaponPivot.position, Rider(rig).RightGrip), .003f, def.id);
                    covered.Add(def.id);
                }
                finally { Object.DestroyImmediate(rig.gameObject); }
            }
            string output = Environment.GetEnvironmentVariable("FRONTIER_HORSE178_COVERAGE");
            if (!string.IsNullOrEmpty(output))
                File.WriteAllText(output, JsonUtility.ToJson(new Coverage { units = covered.ToArray() }, true));
            CollectionAssert.IsSubsetOf(new[] { "hussar", "cuirassier", "dragoon", "spahi", "deli",
                "cossack", "yabusame", World.CavalryArcher }, covered);
        }

        [Serializable] sealed class Coverage { public string[] units; }

        [Test]
        public void CanterDeformsTheHoovesAndTheSeatedRiderFollowsTheAnimatedSocket()
        {
            var rig = Build(World.CavalryArcher);
            var skin = Mount(rig).Horse.GetComponentInChildren<SkinnedMeshRenderer>();
            var sample = new Mesh();
            try
            {
                Vector3[] first = null;
                bool deformed = false;
                for (int frame = 0; frame < 12; frame++)
                {
                    float time = frame / 30f;
                    UnitAnimation.Apply(rig, new AnimationPose { state = UnitPoseState.Move, moving = true,
                        locomotionPhase = time * 15.4f }, time);
                    skin.BakeMesh(sample);
                    var vertices = sample.vertices;
                    float floor = vertices.Min(vertex => rig.transform.InverseTransformPoint(skin.transform.TransformPoint(vertex)).y);
                    Assert.Greater(floor, -.08f, "Imported canter should not put hooves below the terrain");
                    Assert.Less(Vector3.Distance(Pelvis(rig),
                        Mount(rig).SaddlePosition + Vector3.up * .08f), .006f);
                    if (first == null) first = vertices;
                    else deformed |= vertices.Where((vertex, index) => Vector3.Distance(vertex, first[index]) > .04f).Any();
                }
                Assert.IsTrue(deformed, "The actual skinned horse must deform, rather than rotating a rigid leg shell");
                var walking = new AnimationPose { state = UnitPoseState.Move, moving = true, stealth = true };
                UnitAnimation.Apply(rig, walking, 1);
                skin.BakeMesh(sample);
                var walkStart = sample.vertices;
                UnitAnimation.Apply(rig, walking, 1.2f);
                skin.BakeMesh(sample);
                Assert.IsTrue(sample.vertices.Where((vertex, index) => Vector3.Distance(vertex, walkStart[index]) > .02f).Any(),
                    "The slower walking clip must also deform the horse");
                Assert.AreEqual(UnitPoseState.Gather, Mount(rig).Playback.CurrentState);
            }
            finally { Object.DestroyImmediate(sample); }
        }

        [Test]
        public void PausedEquipmentChangesAndTimeRewindKeepTheRiderSeatedAndTheGripConnected()
        {
            var rig = Build(World.CavalryArcher);
            var idle = new AnimationPose { state = UnitPoseState.Idle };
            UnitAnimation.Apply(rig, idle, .7f);
            var head = Mount(rig).Horse.GetComponentsInChildren<Transform>().Single(bone => bone.name == "head");
            var first = head.localRotation;
            int count = Mount(rig).Playback.PoseApplicationCount;
            UnitAnimation.Apply(rig, idle, .7f);
            Assert.AreEqual(count, Mount(rig).Playback.PoseApplicationCount, "Paused frames should not resample the clip");
            var melee = new AnimationPose { state = UnitPoseState.PreparingAttack, melee = true, actionPhase = .6f };
            UnitAnimation.Apply(rig, melee, .7f);
            Assert.Less(Vector3.Distance(Pelvis(rig),
                Mount(rig).SaddlePosition + Vector3.up * .08f), .006f);
            Assert.Less(Vector3.Distance(rig.MeleeWeapon.position, Rider(rig).RightGrip), .003f);
            UnitAnimation.Apply(rig, idle, 4);
            UnitAnimation.Apply(rig, idle, .7f);
            Assert.Less(Quaternion.Angle(first, head.localRotation), .01f, "Rewind must restore the same sampled pose");
        }

        [TestCase("mahout_lancer")]
        [TestCase("sowar")]
        [TestCase("caravan")]
        public void ElephantsCamelsAndVehiclesKeepTheirOwnMounts(string id)
        {
            var rig = Build(id);
            Assert.IsNull(Mount(rig));
        }

        [Test]
        public void MountedLineupKeepsHorseBardingAttachedToTheImportedSkeleton()
        {
            var ids = new[] { "cuirassier", "yabusame", "lifidi_knight" };
            for (int index = 0; index < ids.Length; index++)
            {
                var rig = Build(ids[index]);
                rig.transform.localPosition = new Vector3((index - 1) * 3, 0, 0);
                rig.transform.localRotation = Quaternion.Euler(0, 130, 0);
                UnitAnimation.Apply(rig, new AnimationPose { state = UnitPoseState.Idle }, 1);
                if (ids[index] == "lifidi_knight")
                {
                    var quilt = rig.GetComponentsInChildren<Transform>().Single(node => node.name == "Mounted horse clothing");
                    Assert.IsTrue(quilt.IsChildOf(Mount(rig).Horse));
                    Assert.AreEqual("spine_01", quilt.parent.name);
                    Assert.IsTrue(quilt.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.enabled));
                    var brow = rig.GetComponentsInChildren<Transform>().Single(node => node.name == "Padded horse brow guard");
                    Assert.AreEqual("head", brow.parent.name);
                    Assert.IsTrue(brow.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.enabled));
                }
            }
            string output = Environment.GetEnvironmentVariable("FRONTIER_HORSE178_IMAGES");
            if (string.IsNullOrEmpty(output)) return;
            Directory.CreateDirectory(output);
            var light = new GameObject("Horse review daylight").AddComponent<Light>();
            light.transform.SetParent(stage.transform, false);
            light.type = LightType.Directional;
            light.intensity = 1.65f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .75f;
            light.shadowBias = .03f;
            light.shadowNormalBias = .2f;
            light.transform.rotation = Quaternion.Euler(44, -32, 0);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.SetParent(stage.transform, false);
            ground.transform.localPosition = Vector3.down * .025f;
            ground.transform.localScale = Vector3.one * 3;
            groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            groundMaterial.SetColor("_BaseColor", new Color(.27f, .32f, .23f));
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            var camera = new GameObject("Horse review camera").AddComponent<Camera>();
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderShadows = true;
            camera.transform.SetParent(stage.transform, false);
            camera.transform.position = new Vector3(0, 5, -8);
            camera.transform.LookAt(new Vector3(0, 1.4f, 0));
            camera.orthographic = true;
            camera.orthographicSize = 2.55f;
            camera.aspect = 16f / 9f;
            CombatPresentationTests.CaptureCamera(camera, Path.Combine(output, "mounted-lineup.png"));
        }
    }
}
