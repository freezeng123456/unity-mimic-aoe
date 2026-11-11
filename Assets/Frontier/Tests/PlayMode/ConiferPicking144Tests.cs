using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class ConiferPicking144Tests : NativeInputFixture
    {
        EntityState SpawnConifer()
        {
            for (int i = 0; i < 3; i++)
            {
                var tree = SpawnHere("tree");
                if ((uint)tree.id % 3 == 2) return tree;
                // Remove unused variants before WorldView can acquire a model.
                game.World.Remove(tree);
            }
            Assert.Fail("Three consecutive resource IDs must include a conifer");
            return null;
        }

        void AssertImportedConifer(EntityState tree)
        {
            var view = game.View.transform.Find("Simulation Entity Views/Entity " + tree.id);
            Assert.IsNotNull(view);
            Assert.IsTrue(view.GetComponentsInChildren<Transform>().Any(t => t.name == "Authored conifer 144"),
                "This input check must exercise the actual imported conifer");
        }

        [UnityTest] public IEnumerator ImportedConiferCrownPicksAtBothZoomsAndRespectsExploredFog()
        {
            var tree = SpawnConifer(); yield return Ready(); AssertImportedConifer(tree);
            foreach (float zoom in new[] { 12f, 47f })
            {
                game.Controls.ResetSelection(); game.GameCamera.orthographicSize = zoom;
                var crown = ScreenPoint(tree.position, 4.1f); AssertWorldPoint(crown);
                yield return Click(crown); Assert.AreEqual(tree.id, game.Controls.FirstSelected?.id);
            }
            game.World.Fog.Tick(game.World.Entities);
            Assert.AreEqual(VisibilityState.Explored, game.World.Fog.At(0, tree.position));
            game.Controls.ResetSelection(); yield return Click(ScreenPoint(tree.position, 4.1f));
            Assert.IsNull(game.Controls.FirstSelected);
        }

        [UnityTest] public IEnumerator ImportedConiferCrownIssuesGatherToTheRealResource()
        {
            var tree = SpawnConifer(); var worker = SpawnHere("villager", 0, site + Vector2.right * 5);
            game.Controls.Select(worker); yield return Ready(); AssertImportedConifer(tree);
            var workPoint = game.World.WorkPoint(tree, worker);
            var crown = ScreenPoint(tree.position, 4.1f); AssertWorldPoint(crown);
            yield return Click(crown, MouseButton.Right);
            Assert.AreEqual(OrderKind.Gather, worker.orders.Peek().kind);
            Assert.AreEqual(tree.id, worker.orders.Peek().target);
            Assert.AreEqual(workPoint, game.World.WorkPoint(tree, worker));
        }
    }
}
