using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class SpanishReconquistaInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator HomeCityQuotesTheRidersAndTheRecruitmentMissionCanBeBuiltAndUsed()
        {
            game.PlayerCivilization=World.Spanish;
            game.OpponentCivilization="france";
            game.SelectedMap=MapTopology.Frontier;
            game.MatchSeed=314159;
            game.DeckPreset="military";
            game.ResetDeckPreset();
            game.StartMatch();
            var world=game.World;
            var home=world.OpeningTownPosition(0);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(1000,1000,1000);
            for(int i=0;i<6;i++)world.ApplyDamage(world.Spawn("rodelero",0,home+Vector2.up*7),10000,DamageKind.Ranged,1);
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Reconquista input fixture");
            yield return Ready();
            yield return Press(Key.H);
            var shipment=FindButton("RECONQUISTA");
            Assert.IsTrue(shipment.GetComponentsInChildren<Text>().Any(t=>t.text=="×2"));
            yield return Click(ButtonCenter(shipment));
            Assert.AreEqual(2,world.Players[0].shipments.Single().quotedUnits);
            yield return Press(Key.Escape);
            world.Tick(39);
            var first=world.Entities.First(e=>e.def.id==World.SpanishConquistador&&e.owner==0);
            yield return Ready();
            var riderView=GameObject.Find("Entity "+first.id).GetComponentInChildren<UnitRig>();
            Assert.IsNotNull(riderView);
            Assert.IsNotNull(riderView.GetComponentInChildren<SkinnedTroopPose>());
            Assert.IsNotNull(riderView.GetComponentInChildren<SkinnedMount178>());

            var builders=world.Entities.Where(e=>e.owner==0&&e.Worker&&e.Alive).ToArray();
            game.Controls.Select(builders[0]);
            foreach(var worker in builders.Skip(1))game.Controls.Select(worker,true);
            var site=Enumerable.Range(12,26).SelectMany(x=>Enumerable.Range(17,23).Select(y=>new Vector2(x,y)))
                .OrderBy(p=>(p-builders[0].position).sqrMagnitude).First(p=>world.CanBuild(0,World.SpanishRecruitmentMission,p)=="");
            yield return new WaitForSecondsRealtime(.24f);
            yield return Press(Key.B);
            Assert.IsTrue(game.Hud.IsConstructionPaletteOpen,game.Notice);
            yield return Click(ButtonCenter(FindButton("Recruitment Mission")));
            game.Controls.Focus(site);
            yield return new WaitForSecondsRealtime(.24f);
            yield return Ready();
            var point=ScreenPoint(site,world.SurfaceHeight(site));
            AssertWorldPoint(point);
            yield return Click(point);
            var mission=world.Entities.Single(e=>e.def.id==World.SpanishRecruitmentMission);
            for(int i=0;i<540&&!mission.Complete;i++)world.Tick(.1f);
            Assert.IsTrue(mission.Complete);
            game.Controls.Select(mission);
            yield return Ready();
            var recruit=FindButton("Conquistador");
            Assert.IsTrue(recruit.interactable);
            yield return Click(ButtonCenter(recruit));
            Assert.AreEqual(World.SpanishConquistador,mission.queue.Single().item);
            Assert.AreEqual(new Cost(80,0,80),mission.queue.Single().paid);
        }
    }
}
