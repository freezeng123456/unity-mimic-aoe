using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    // Run the same scene fixture in cold Editors against the baseline and candidate.
    public sealed class CaptureOttomanWorker156
    {
        GameObject session;
        Camera camera;
        AmbientMode oldAmbientMode;
        Color oldAmbientLight;

        [Serializable]
        sealed class SceneEvidence
        {
            public string map, civilization, opponent;
            public int seed, worker, steps, house, enemy;
            public float travel, wood, coin, food, housePaid, hpRestored, damage;
            public Vector3 lightEuler;
            public float lightIntensity;
        }

        [UnityTest]
        public IEnumerator CaptureActualWorkerActions()
        {
            string output = Environment.GetEnvironmentVariable("FRONTIER_OTTOMAN156_OUTPUT");
            Assert.That(output, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(output);
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            oldAmbientMode = RenderSettings.ambientMode;
            oldAmbientLight = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.57f, .63f, .65f);
            session = new GameObject("156 Ottoman worker action review");
            var cameraObject = new GameObject("Fixed settlement camera");
            cameraObject.transform.SetParent(session.transform, false);
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            camera.GetUniversalAdditionalCameraData().renderShadows = true;
            var sunObject = new GameObject("Ordinary late afternoon sun");
            sunObject.transform.SetParent(session.transform, false);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.55f;
            sun.color = new Color(1f, .96f, .87f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .7f;
            sun.shadowBias = .03f;
            sun.shadowNormalBias = .2f;
            sun.transform.rotation = Quaternion.Euler(50, -35, 0);

            var game = session.AddComponent<GameController>();
            game.enabled = false;
            game.Controls.enabled = false;
            game.PlayerCivilization = "ottoman";
            game.OpponentCivilization = "france";
            game.SelectedMap = MapTopology.Frontier;
            game.MatchSeed = 42;
            game.AgeLimit = 5;
            game.StartMatch();
            var world = game.World;
            Assert.IsNotNull(world, game.Notice);
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            var actor = world.Entities.First(e => e.owner == 0 && e.Worker);
            var player = world.Players[0];
            player.resources = new Cost(600, 600, 600);
            bool inspectAsset = Environment.GetEnvironmentVariable("FRONTIER_OTTOMAN156_VERIFY_ASSET") == "1";
            int steps = 0;
            var origin = actor.position;
            var tree = Resource("tree");
            var mine = Resource("mine");
            var berries = Resource("berry");
            float wood = 0, coin = 0, food = 0;

            yield return Frame("idle", UnitPoseState.Idle, SkinnedUnitAsset.Variant.Common);
            Cost before = player.resources;
            Order(OrderKind.Gather, tree);
            TickUntil(() => UnitAnimation.Evaluate(actor, world.Time).state == UnitPoseState.Move &&
                Vector2.Distance(origin, actor.position) > 1.3f);
            float travel = Vector2.Distance(origin, actor.position);
            yield return Frame("walk", UnitPoseState.Move, SkinnedUnitAsset.Variant.Common);
            TickUntil(() => actor.IsWorkingAt(world.Time) && actor.work.target == tree.id && player.resources.wood > before.wood);
            TickUntil(() => AtPhase(tree, .20f, .36f));
            wood = player.resources.wood - before.wood;
            yield return Frame("axe", UnitPoseState.Gather, SkinnedUnitAsset.Variant.Axe, "ToolAxe149");

            before = player.resources;
            Order(OrderKind.Gather, mine);
            TickUntil(() => actor.IsWorkingAt(world.Time) && actor.work.target == mine.id && player.resources.coin > before.coin);
            TickUntil(() => AtPhase(mine, .22f, .38f));
            coin = player.resources.coin - before.coin;
            yield return Frame("pick", UnitPoseState.Gather, SkinnedUnitAsset.Variant.Pick, "ToolPick149");

            before = player.resources;
            Order(OrderKind.Gather, berries);
            TickUntil(() => actor.IsWorkingAt(world.Time) && actor.work.target == berries.id && player.resources.food > before.food);
            TickUntil(() => AtPhase(berries, .38f, .55f));
            food = player.resources.food - before.food;
            yield return Frame("basket", UnitPoseState.Gather, SkinnedUnitAsset.Variant.Basket, "ToolBasket149");

            world.Fog.Tick(world.Entities);
            var site = new[] { new Vector2(29, 34), new Vector2(18, 32), new Vector2(22, 23) }
                .First(p => world.CanBuild(0, "house", p) == "");
            Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Build, item = "house", point = site, actors = new[] { actor.id }
            }));
            var house = world.Entities.Single(e => e.owner == 0 && e.def.id == "house");
            TickUntil(() => house.construction > .30f && actor.work.target == house.id && AtPhase(house, .27f, .43f));
            yield return Frame("hammer", UnitPoseState.Build, SkinnedUnitAsset.Variant.Hammer, "ToolHammer149");
            TickUntil(() => house.Complete);
            house.hp = world.MaxHp(house) - 55;
            float damaged = house.hp;
            Order(OrderKind.Repair, house);
            TickUntil(() => house.hp > damaged + 3 && actor.work.kind == WorkKind.Repair && AtPhase(house, .27f, .43f));
            float hpRestored = house.hp - damaged;
            yield return Frame("repair", UnitPoseState.Repair, SkinnedUnitAsset.Variant.Hammer, "ToolHammer149");

            Vector2 enemyPoint = new[] { actor.position + new Vector2(2.6f, 0), actor.position + new Vector2(-2.6f, 0),
                    actor.position + new Vector2(0, -2.6f) }
                .First(p => world.Navigation.IsWalkable(p, .4f));
            var enemy = world.Spawn("villager", 1, enemyPoint);
            world.Fog.Tick(world.Entities);
            float beforeHit = enemy.hp;
            Order(OrderKind.Attack, enemy);
            TickUntil(() => UnitAnimation.Evaluate(actor, world.Time).state == UnitPoseState.PreparingAttack &&
                UnitAnimation.Evaluate(actor, world.Time).actionPhase > .28f);
            yield return Frame("melee", UnitPoseState.PreparingAttack, SkinnedUnitAsset.Variant.Melee, "ToolAxe149");
            TickUntil(() => world.Events.Any(e => e.kind == "Damage" && e.entity == actor.id &&
                e.target == enemy.id && e.message == DamageKind.Melee.ToString() && e.amount > 0));
            Assert.Less(enemy.hp, beforeHit);

            var evidence = new SceneEvidence
            {
                map = world.MapId, civilization = player.civilization, opponent = world.Players[1].civilization,
                seed = world.Seed, worker = actor.id, steps = steps, house = house.id, enemy = enemy.id,
                travel = travel, wood = wood, coin = coin, food = food, housePaid = house.paidConstruction.wood,
                hpRestored = hpRestored, damage = beforeHit - enemy.hp,
                lightEuler = sun.transform.eulerAngles, lightIntensity = sun.intensity
            };

            EntityState Resource(string id) => world.Entities.Where(e => e.def.id == id && e.Alive)
                .OrderBy(e => (e.position - town.position).sqrMagnitude).First();

            void Order(OrderKind kind, EntityState target) => Accept(world.Issue(new GameCommand
            {
                player = 0, kind = CommandKind.Order, order = kind, actors = new[] { actor.id },
                target = target.id, point = target.position
            }));

            void Accept(CommandResult result) => Assert.IsTrue(result.accepted, result.reason);

            void TickUntil(Func<bool> done)
            {
                for (int limit = steps + 850; !done() && steps < limit; steps++) world.Tick(.1f);
                Assert.IsTrue(done(), "Worker action timed out at step " + steps + " (" + actor.status + ")");
            }

            bool AtPhase(EntityState target, float min, float max)
            {
                float phase = UnitAnimation.Evaluate(actor, world.Time, workTarget: target).actionPhase;
                return phase >= min && phase <= max;
            }

            IEnumerator Frame(string name, UnitPoseState state, SkinnedUnitAsset.Variant variant, string tool = null)
            {
                game.Controls.Selected.Clear();
                game.Controls.Selected.Add(actor.id);
                Aim(world, actor);
                yield return null;
                var root = game.View.transform.Find("Simulation Entity Views/Entity " + actor.id);
                Assert.IsNotNull(root, name);
                var model = root.GetComponentInChildren<SkinnedUnitAnimation>(true);
                if (inspectAsset)
                {
                    Assert.IsNotNull(model, name);
                    Assert.IsTrue(model.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s => s.name == "Ottoman156_Clothing" && s.sharedMesh.GetIndexCount(0) > 45000));
                    Assert.AreEqual(state, model.CurrentState, name);
                    Assert.AreEqual(variant, model.CurrentVariant, name);
                    Assert.IsFalse(model.UsingFallbackIdle, name);
                    var tools = model.GetComponentsInChildren<Transform>(true)
                        .Where(t => t.name is "ToolAxe149" or "ToolPick149" or "ToolHammer149" or "ToolBasket149")
                        .Where(t => t.gameObject.activeInHierarchy).Select(t => t.name).ToArray();
                    CollectionAssert.AreEqual(tool == null ? Array.Empty<string>() : new[] { tool }, tools, name);
                }
                else Assert.IsNull(model, "Baseline should use the old Ottoman worker");
                yield return Capture(Path.Combine(output, name + ".png"));
            }

            File.WriteAllText(Path.Combine(output, "scene.json"), JsonUtility.ToJson(evidence, true) + "\n");
        }

        void Aim(World world, EntityState actor)
        {
            var focus = new Vector3(actor.position.x, world.SurfaceHeight(actor.position) + .85f, actor.position.y);
            var forward = new Vector3(actor.facing.x, 0, actor.facing.y).normalized;
            camera.transform.position = focus + Quaternion.Euler(0, 58, 0) * forward * 6f + Vector3.up * 3.6f;
            camera.transform.LookAt(focus);
            camera.orthographic = true;
            camera.orthographicSize = 1.42f;
            camera.aspect = 1280f / 720f;
        }

        IEnumerator Capture(string path)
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
                yield return null;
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
            RenderSettings.ambientMode = oldAmbientMode;
            RenderSettings.ambientLight = oldAmbientLight;
            if (session != null) UnityEngine.Object.Destroy(session);
            yield return null;
        }
    }
}
