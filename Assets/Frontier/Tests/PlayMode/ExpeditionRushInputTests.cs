using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class ExpeditionRushInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator SkirmishMenuStartsRushAndFieldWagonDeploysThroughThePlacementPreview()
        {
            game.ReturnToMenu();
            game.SelectedMap=MapTopology.Frontier;
            yield return Ready();
            yield return OpenSkirmishSetup();
            yield return Click(ButtonCenter(FindButton("MAP, SEED & OBJECTIVES")));
            yield return Click(ButtonCenter(FindButton(World.ExpeditionRushName)));
            Assert.AreEqual(World.ExpeditionRushMode,game.SelectedObjective);
            yield return Click(ButtonCenter(FindButton("DONE")));
            yield return BeginSkirmishFromMenu();
            yield return Ready();

            var world=game.World;
            Assert.IsTrue(world.ExpeditionRushActive);
            Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(text=>text.text.Contains("EXPEDITION RUSH")));
            var wagon=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id==World.FieldWorksWagon);
            var town=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id=="town");
            game.Controls.Select(wagon);
            var site=Enumerable.Range(0,16).Select(i=>i*Mathf.PI/8).Select(angle=>
                world.BuildPoint(0,"market",town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(point=>world.FieldWorksDeploymentReason(0,point,wagon.id,"market")=="");
            game.Controls.RestoreCamera(site,26);
            yield return Ready();
            Assert.IsTrue(FindButton("DEPLOY MARKET").interactable);
            yield return Press(Key.B);
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen);
            var watchtower=FindButton("DEPLOY "+world.Rules.Entity(world.FieldWorksDefense(0)).name.ToUpperInvariant());
            Assert.IsTrue(watchtower.interactable,"A wagon can deploy the opening defense in Age I");
            yield return Click(ButtonCenter(FindButton("DEPLOY MARKET")));
            Assert.AreEqual("market",game.Controls.BuildingToPlace);
            var pixel=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(pixel);
            yield return Click(pixel);
            Assert.AreEqual(OrderKind.DeployFieldMarket,wagon.orders.Peek().kind,game.Notice);
            for(int i=0;i<500&&wagon.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.Alive&&e.def.id=="market"&&e.position==site));
        }

        [UnityTest]
        public IEnumerator WagonPaletteDeploysBarracksWhileFoundryIsAgeLocked()
        {
            game.SelectedMap=MapTopology.Frontier;
            game.SelectedObjective=World.ExpeditionRushMode;
            game.StartMatch();
            var world=game.World;
            var wagon=world.Entities.Single(e=>e.owner==0&&e.def.id==World.FieldWorksWagon);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            game.Controls.Select(wagon);
            var site=Enumerable.Range(0,16).Select(i=>i*Mathf.PI/8).Select(angle=>
                world.BuildPoint(0,"barracks",town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(point=>world.FieldWorksDeploymentReason(0,point,wagon.id,"barracks")=="");
            game.Controls.RestoreCamera(site,26);
            yield return Ready();
            yield return Click(ButtonCenter(FindButton("BUILD [B]")));
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen);
            Assert.IsFalse(FindButton("DEPLOY FOUNDRY").interactable);
            var barracks=FindButton("DEPLOY BARRACKS");
            Assert.IsTrue(barracks.interactable);
            yield return Click(ButtonCenter(barracks));
            Assert.AreEqual("barracks",game.Controls.BuildingToPlace);
            var point=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(point);
            yield return Click(point);
            Assert.AreEqual(OrderKind.DeployFieldWorks,wagon.orders.Peek().kind,game.Notice);
            for(int i=0;i<500&&wagon.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(wagon.Alive);
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.Alive&&e.def.id=="barracks"&&e.wagonFoundation));
        }
    }
}
