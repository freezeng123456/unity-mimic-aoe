using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class PalisadeMasonryTests
    {
        [Test] public void PaidTownResearchKeepsHealthFractionAndGatePassageAcrossRestore()
        {
            var world=new World(Catalog.Load(),civ0:"france",civ1:"ottoman",maxAge:5);
            var owner=world.Players[0];
            owner.resources=new Cost(1200,900,800);
            var town=world.Entities.First(e=>e.owner==0&&e.def.id=="town");
            var wall=world.Spawn(World.PalisadeWall,0,new Vector2(42.5f,46));
            var gate=world.Spawn(World.PalisadeGate,0,new Vector2(46.5f,46));
            wall.hp=world.MaxHp(wall)*.43f;
            var basis=world.CaptureState();
            var earlier=SnapshotCodec.Clone(world.Rules);
            earlier.techs=Array.FindAll(earlier.techs,t=>t.id!=World.PalisadeMasonry);
            basis.rulesHash=SnapshotCodec.RulesHash(earlier);
            Assert.IsTrue(World.Restore(world.Rules,basis).Get(wall.id).Alive);

            var command=new GameCommand{player=0,kind=CommandKind.Research,actors=new[]{town.id},item=World.PalisadeMasonry};
            Assert.IsFalse(world.Issue(command).accepted);
            owner.age=3;
            var opened=world.Issue(new GameCommand{player=0,kind=CommandKind.TogglePalisadeGate,actors=new[]{gate.id}});
            Assert.IsTrue(opened.accepted,opened.reason);
            var oldNavigation=world.Navigation.CaptureState().blocked;
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(620,owner.resources.wood);
            Assert.AreEqual(580,owner.resources.coin);
            Assert.IsFalse(world.Issue(command).accepted);
            for(int i=0;i<60&&!world.HasPalisadeMasonry(0);i++)world.Tick(1);
            Assert.IsTrue(world.HasPalisadeMasonry(0));
            Assert.AreEqual(.43f,wall.hp/world.MaxHp(wall),.001f);
            Assert.AreEqual(1520,world.MaxHp(wall));
            Assert.AreEqual(1800,gate.hp);
            Assert.IsTrue(gate.palisadeGateOpen);
            CollectionAssert.AreEqual(oldNavigation,world.Navigation.CaptureState().blocked);
            var later=world.Spawn(World.PalisadeWall,0,new Vector2(50.5f,46));
            Assert.AreEqual(1520,later.hp);

            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.IsTrue(cold.HasPalisadeMasonry(0));
            Assert.IsTrue(cold.Get(gate.id).palisadeGateOpen);
            Assert.AreEqual(1520,cold.MaxHp(cold.Get(wall.id)));
        }
    }
}
