using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class CaptureLongbow162
    {
        GameObject session;
        Camera camera;

        [Serializable]
        sealed class Evidence
        {
            public string map;
            public int seed, archer, target, shots;
            public float move, foodPaid, woodPaid, firstDamage, rangeAtRelease;
        }

        [UnityTest]
        public IEnumerator CaptureTrainedArcher()
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_LONGBOW162_OUTPUT");
            Assert.That(output, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(output);
            bool reviewed = Environment.GetEnvironmentVariable("FRONTIER_LONGBOW162_VERIFY") == "1";
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            session = new GameObject("Longbow company review");
            var view = new GameObject("Combat camera");
            view.transform.SetParent(session.transform);
            view.tag = "MainCamera";
            camera = view.AddComponent<Camera>();
            camera.GetUniversalAdditionalCameraData().renderShadows = true;
            var key = new GameObject("Late afternoon light");
            key.transform.SetParent(session.transform);
            key.transform.rotation = Quaternion.Euler(49, -31, 0);
            var sun = key.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;

            var game = session.AddComponent<GameController>();
            game.enabled = false;
            game.Controls.enabled = false;
            game.PlayerCivilization = "coast";
            game.OpponentCivilization = "ottoman";
            game.SelectedMap = MapTopology.Frontier;
            game.MatchSeed = 42;
            game.AgeLimit = 5;
            game.StartMatch();
            var world = game.World;
            Assert.IsNotNull(world, game.Notice);
            var player = world.Players[0];
            player.resources = new Cost(1800, 1000, 1000);
            var town = world.Entities.Single(e => e.def.id == "town" && e.owner == 0);
            var choice = world.Rules.ageChoices.First(a => a.age == 2 && a.civilization == "coast");
            Accept(new GameCommand { kind = CommandKind.AdvanceAge, actors = new[] { town.id }, choice = choice.id });
            TickUntil(() => player.age == 2, 3000);
            var worker = world.Entities.First(e => e.owner == 0 && e.Worker);
            var site = new[] { new Vector2(29, 34), new Vector2(18, 32), new Vector2(22, 23), town.position + new Vector2(7, 0) }
                .First(p => world.CanBuild(0, "barracks", p) == "");
            Accept(new GameCommand { kind = CommandKind.Build, actors = new[] { worker.id }, item = "barracks", point = site });
            var barracks = world.Entities.Single(e => e.def.id == "barracks" && e.owner == 0);
            TickUntil(() => barracks.Complete, 2600);
            var funding = player.resources;
            Accept(new GameCommand { kind = CommandKind.Train, actors = new[] { barracks.id }, item = "longbow", count = 1 });
            float foodPaid = funding.food - player.resources.food, woodPaid = funding.wood - player.resources.wood;
            Assert.AreEqual(60, foodPaid);
            Assert.AreEqual(45, woodPaid);
            Assert.AreEqual(funding.coin, player.resources.coin);
            TickUntil(() => world.Events.Any(e => e.kind == "UnitTrained" && e.entity == barracks.id), 1400);
            var archer = world.Get(world.Events.Single(e => e.kind == "UnitTrained" && e.entity == barracks.id).target);
            Assert.AreEqual("longbow", archer.def.id);
            EntityState target = null;
            game.Controls.RestoreSelection(new[] { archer.id });
            yield return Frame("ready", UnitPoseState.Idle, SkinnedUnitAsset.Variant.Common);

            Vector2 origin = archer.position;
            Vector2 heading = (archer.position - barracks.position).normalized;
            Vector2 destination = new[] { heading, Vector2.up, Vector2.right, Vector2.left }
                .Select(v => origin + v * 8f).First(p => world.Navigation.IsWalkable(p, .4f));
            Accept(new GameCommand { kind = CommandKind.Order, order = OrderKind.Move, actors = new[] { archer.id }, point = destination });
            TickUntil(() => Vector2.Distance(archer.position, origin) > 4f && archer.status == "Moving", 500);
            float move = Vector2.Distance(archer.position, origin);
            yield return Frame("advance", UnitPoseState.Move, SkinnedUnitAsset.Variant.Common);
            TickUntil(() => archer.orders.Count == 0, 500);

            var targets = new[] { Vector2.up, Vector2.right, Vector2.left, Vector2.down };
            Vector2 targetPoint = targets.Select(v => archer.position + v * 18f)
                .First(p => world.Navigation.IsWalkable(p, .4f) && Vector2.Distance(p, town.position) > 19f);
            target = world.Spawn("janissary", 1, targetPoint);
            world.Fog.Reveal(0, targetPoint, 4);
            float hp = target.hp;
            Accept(new GameCommand { kind = CommandKind.Order, order = OrderKind.Attack,
                actors = new[] { archer.id }, point = targetPoint, target = target.id });
            yield return RenderUntil(() => archer.fireAt >= world.Time &&
                UnitAnimation.Evaluate(archer, world.Time).actionPhase > .84f, 250);
            yield return Frame("draw", UnitPoseState.PreparingAttack, SkinnedUnitAsset.Variant.Ranged);
            yield return RenderUntil(() => world.Projectiles.Any(p => p.source == archer.id && p.target == target.id), 100);
            float rangeAtRelease = Vector2.Distance(archer.position, target.position);
            yield return Frame("release", UnitPoseState.Fire, SkinnedUnitAsset.Variant.Ranged);
            yield return RenderUntil(() => UnitAnimation.Evaluate(archer, world.Time).actionPhase > .57f &&
                UnitAnimation.Evaluate(archer, world.Time).state == UnitPoseState.Reloading, 100);
            yield return Frame("nock", UnitPoseState.Reloading, SkinnedUnitAsset.Variant.Ranged);
            TickUntil(() => target.hp < hp, 150);
            float firstDamage = hp - target.hp;
            Assert.Greater(firstDamage, 0);
            TickUntil(() => world.Events.Count(e => e.kind == "Fire" && e.entity == archer.id && e.target == target.id) >= 2, 150);

            var evidence = new Evidence
            {
                map = world.MapId, seed = world.Seed, archer = archer.id, target = target.id, shots = 2,
                move = move, foodPaid = foodPaid, woodPaid = woodPaid, firstDamage = firstDamage,
                rangeAtRelease = rangeAtRelease
            };
            File.WriteAllText(Path.Combine(output, "scene.json"), JsonUtility.ToJson(evidence, true) + "\n");

            void Accept(GameCommand cmd)
            {
                cmd.player = 0;
                var result = world.Issue(cmd);
                Assert.IsTrue(result.accepted, result.reason);
            }

            void TickUntil(Func<bool> done, int limit)
            {
                for (int i = 0; i < limit && !done(); i++) world.Tick(.05f);
                Assert.IsTrue(done(), "Timed out at simulation time " + world.Time);
            }

            IEnumerator RenderUntil(Func<bool> done, int limit)
            {
                for (int i = 0; i < limit && !done(); i++)
                {
                    world.Tick(.05f);
                    yield return null;
                }
                Assert.IsTrue(done(), "Timed out at rendered simulation time " + world.Time);
            }

            IEnumerator Frame(string name, UnitPoseState state, SkinnedUnitAsset.Variant variant)
            {
                yield return null;
                var entity = game.View.transform.Find("Simulation Entity Views/Entity " + archer.id);
                Assert.IsNotNull(entity, name);
                Vector3 focus = entity.position + Vector3.up * 1.03f;
                var facing = new Vector3(archer.facing.x, 0, archer.facing.y);
                float angle = name is "ready" or "advance" ? 35 : 72;
                camera.transform.position = focus + Quaternion.Euler(0, angle, 0) * facing.normalized * 5.8f + Vector3.up * 2.5f;
                camera.transform.LookAt(focus);
                camera.orthographic = true;
                camera.orthographicSize = 1.51f;
                camera.aspect = 1280f / 720f;
                var skin = entity.GetComponentInChildren<SkinnedUnitAnimation>(true);
                if (reviewed)
                {
                    Assert.IsNotNull(skin, name);
                    Assert.AreEqual(state, skin.CurrentState, name);
                    Assert.AreEqual(variant, skin.CurrentVariant, name);
                    Assert.IsFalse(skin.UsingFallbackIdle, name);
                    var bow = skin.GetComponentInChildren<LongbowVisual>(true);
                    Assert.IsNotNull(bow, name);
                    Assert.AreSame(skin.Muzzle, bow.launch);
                    Assert.AreEqual(bow.grip.position, bow.stave.position);
                    if (name == "draw")
                    {
                        Assert.IsTrue(bow.shaft.gameObject.activeInHierarchy);
                        Assert.Greater(bow.limbs.GetBlendShapeWeight(0), 80);
                        Assert.Greater(bow.grip.position.y - entity.position.y, 1.2f, "The grip must reach shoulder height");
                        Vector3 aim = (bow.grip.position - bow.drawHand.position).normalized;
                        Assert.Greater(Vector3.Dot(aim, skin.transform.forward), .77f, "The draw must aim toward the target");
                    }
                    if (name == "release")
                    {
                        Assert.IsFalse(bow.shaft.gameObject.activeInHierarchy);
                        float firedAt = world.Projectiles.Single(p => p.source == archer.id && p.target == target.id).firedAt;
                        var resolver = typeof(WorldView).GetMethod("ResolveMuzzleOrigin", BindingFlags.NonPublic | BindingFlags.Instance);
                        var observed = (Vector3?)resolver.Invoke(game.View, new object[] { archer.id, firedAt });
                        Assert.IsTrue(observed.HasValue, "The rendered arrow must use the bow launch anchor");
                        Assert.Less(Vector3.Distance(observed.Value, bow.launch.position), .30f);
                    }
                }
                else Assert.IsNull(skin, "Baseline procedural Longbowman");
                SaveFrame(Path.Combine(output, name + ".png"));
            }
        }

        void SaveFrame(string path)
        {
            const int width = 1280, height = 720;
            var target = new RenderTexture(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                Assert.IsTrue(RenderPipeline.SupportsRenderRequest(camera, request));
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply(false);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                target.Release();
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (session != null) UnityEngine.Object.Destroy(session);
            yield return null;
        }
    }
}
