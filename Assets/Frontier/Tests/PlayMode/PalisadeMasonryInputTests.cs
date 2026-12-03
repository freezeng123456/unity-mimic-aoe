using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class PalisadeMasonryInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator TownResearchReplacesTimberWithStoneAndKeepsTheGateOpen()
        {
            var world=game.World;
            world.Players[0].age=3;
            world.Players[0].resources=new Cost(800,900,800);
            var town=world.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            var gate=SpawnHere(World.PalisadeGate,0,new Vector2(57.5f,52));
            var wall=SpawnHere(World.PalisadeWall,0,new Vector2(53.5f,52));
            var opened=world.Issue(new GameCommand{player=0,kind=CommandKind.TogglePalisadeGate,actors=new[]{gate.id}});
            Assert.IsTrue(opened.accepted,opened.reason);
            game.Controls.Focus(gate.position);
            game.Controls.Select(town);
            yield return Ready();
            Assert.IsTrue(session.GetComponentsInChildren<Transform>().Any(t=>t.name=="Timber palisade stakes"));

            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            yield return Click(ButtonCenter(FindButton("Stone Curtain")));
            Assert.IsTrue(town.queue.Any(job=>job.kind=="Research"&&job.item==World.PalisadeMasonry),game.Notice);
            for(int i=0;i<55&&!world.HasPalisadeMasonry(0);i++)world.Tick(1);
            Assert.IsTrue(world.HasPalisadeMasonry(0));
            yield return Ready();
            yield return Ready();
            var pieces=session.GetComponentsInChildren<Transform>();
            Assert.AreEqual(2,pieces.Count(t=>t.name=="Cut stone courses"));
            Assert.IsFalse(pieces.Any(t=>t.name=="Timber palisade stakes"));
            Assert.IsTrue(gate.palisadeGateOpen);
            Assert.Greater(Quaternion.Angle(pieces.Single(t=>t.name=="Left gate leaf").localRotation,Quaternion.identity),80);
            Assert.IsTrue(world.Navigation.IsWalkable(gate.position,.4f));
            Assert.AreEqual(1520,wall.hp);
        }
    }
}
