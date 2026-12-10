using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class FishTrapInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator FishingBoatRetirementCanBeCanceledAndConfirmed()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            var world=game.World;
            var dock=SpawnHere("dock",0,world.Layout.DockSites[0][0]);
            Assert.IsTrue(world.FindSpawnPositions(dock,1,world.Rules.Entity("fishing_boat"),out var berths));
            var boat=SpawnHere("fishing_boat",0,berths[0]);
            var p=world.Players[0];
            int population=p.usedPopulation;
            var balance=p.resources;
            game.Controls.Select(boat);
            game.Controls.Focus(boat.position);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("RETIRE")));
            yield return Click(ButtonCenter(FindButton("KEEP BOATS")));
            Assert.IsTrue(boat.Alive);
            yield return Click(ButtonCenter(FindButton("RETIRE")));
            yield return Click(ButtonCenter(FindButton("RETIRE BOAT")));
            Assert.IsFalse(boat.Alive);
            Assert.AreEqual(population-world.PopulationCost(0,boat.def),p.usedPopulation);
            Assert.AreEqual(balance,p.resources);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="UnitDisbanded"&&e.entity==boat.id));
        }

        [UnityTest]
        public IEnumerator FishingBoatBuildButtonPlacesAVisibleWovenTrap()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.River;
            game.StartMatch();
            var world=game.World;
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(0,300,0);
            var shore=world.Layout.DockSites[0][0];
            var dock=SpawnHere("dock",0,shore);
            Assert.IsTrue(world.FindSpawnPositions(dock,1,world.Rules.Entity("fishing_boat"),out var berths));
            var boat=SpawnHere("fishing_boat",0,berths[0]);
            world.Fog.Reveal(0,shore,20);
            var forward=world.DockWaterDirection(shore);
            var bank=new Vector2(-forward.y,forward.x);
            var point=Enumerable.Range(0,100).Select(index=>world.BuildPoint(0,World.FishTrap,
                shore+bank*((index<50?1:-1)*(5+index%50/5))+forward*(4+index%5)))
                .First(candidate=>world.CanBuild(0,World.FishTrap,candidate)=="");
            game.Controls.Select(boat);
            game.Controls.Focus(point);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("FISH TRAP")));
            Assert.AreEqual(World.FishTrap,game.Controls.BuildingToPlace);
            var screen=ScreenPoint(point,world.Layout.WaterHeight);
            AssertWorldPoint(screen);
            yield return Click(screen);
            var trap=world.Entities.Single(e=>e.def.id==World.FishTrap);
            Assert.AreEqual(point,trap.position);
            Assert.AreEqual(220,world.Players[0].resources.wood);
            for(int step=0;step<450&&!trap.Complete;step++)world.Tick();
            yield return Ready();
            Assert.IsTrue(trap.Complete);
            var model=session.GetComponentsInChildren<ArchitectureModel>().Single(v=>v.Civilization==World.FishTrap);
            Assert.AreEqual(world.Layout.WaterHeight,model.transform.position.y,.01f);
            Assert.IsTrue(model.Walls.gameObject.activeInHierarchy);
            Assert.IsTrue(model.Details.gameObject.activeInHierarchy);
        }
    }
}
