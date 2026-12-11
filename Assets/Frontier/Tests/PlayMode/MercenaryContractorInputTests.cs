using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class MercenaryContractorInputTests : NativeInputFixture
    {
        void Open(string civilization,int age)
        {
            game.PlayerCivilization=civilization;
            game.OpponentCivilization="ottoman";
            game.AgeLimit=5;
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.StartMatch();
            game.enabled=false;
            var world=game.World;
            world.Players[0].age=age;
            world.Players[0].resources=new Cost(12000,12000,12000);
            for(int i=0;i<4;i++)world.Spawn("house",0,Town().position+new Vector2(-12,5*i-9));
        }

        EntityState Town()=>game.World.Entities.Single(e=>e.owner==0&&e.def.id=="town");

        [UnityTest]
        public IEnumerator SwedishFortressChoiceOpensRiflesAtBarracksAndDragoonsAtStable()
        {
            Open(World.Swedish,2);
            var world=game.World;
            var town=Town();
            var barracks=world.Spawn("barracks",0,town.position+new Vector2(12,8));
            var stable=world.Spawn("stable",0,town.position+new Vector2(12,-8));
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            var option=FindButton("MERCENARY CONTRACTOR");
            StringAssert.Contains("Forest Rifleman at Barracks",option.name);
            StringAssert.Contains("Carpathian Dragoon at Stable",option.name);
            yield return Click(ButtonCenter(option));
            StringAssert.StartsWith(World.FortressMercenaryContract(World.Swedish),town.queue.Single().choice);
            world.Tick(town.queue.Single().duration+.2f);
            Assert.AreEqual(3,world.Players[0].age);

            game.Controls.Select(barracks);yield return Ready();
            yield return Click(ButtonCenter(FindButton("Forest Rifleman")));
            Assert.AreEqual(World.ForestRifleman,barracks.queue.Single().item);
            Assert.AreEqual(world.Rules.Entity(World.ForestRifleman).cost,barracks.queue.Single().paid);
            game.Controls.Select(stable);yield return Ready();
            var dragoon=FindButton("Carpathian Dragoon");
            Assert.IsTrue(dragoon.interactable,world.ProductionReason(0,stable,World.CarpathianDragoon));
            var pointer=ButtonCenter(dragoon)+new Vector2(6,0);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});
            yield return Ready();
            Assert.IsFalse(game.Hud.TryMinimapPoint(pointer,out _));
            yield return Click(pointer);
            Assert.That(stable.queue,Has.Count.EqualTo(1),"The stable's training button must queue a dragoon");
            Assert.AreEqual(World.CarpathianDragoon,stable.queue.Single().item);
            world.Tick(world.Rules.Entity(World.CarpathianDragoon).time+.2f);
            Assert.AreEqual(1,world.Entities.Count(e=>e.owner==0&&e.def.id==World.ForestRifleman));
            Assert.AreEqual(1,world.Entities.Count(e=>e.owner==0&&e.def.id==World.CarpathianDragoon));
        }

        [UnityTest]
        public IEnumerator ImperialChoiceShowsAndDeliversItsRoyalHorsemen()
        {
            Open("france",4);
            var world=game.World;var town=Town();
            var rifle=world.Spawn(World.ForestRifleman,0,town.position+new Vector2(9,5));
            float hp=world.MaxHp(rifle);
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            var option=FindButton("MERCENARY CONTRACTOR");
            StringAssert.Contains("2 × Royal Horseman",option.name);
            StringAssert.Contains("+35%",option.name);
            yield return Click(ButtonCenter(option));
            Assert.AreEqual(5,int.Parse(town.queue.Single().item));
            world.Tick(town.queue.Single().duration+.2f);
            world.Tick(.1f);
            Assert.AreEqual(hp*1.5f,world.MaxHp(rifle),.002f);
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.def.id==World.RoyalHorseman));
        }
    }
}
