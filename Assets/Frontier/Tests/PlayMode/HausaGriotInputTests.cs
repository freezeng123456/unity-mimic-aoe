using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class HausaGriotInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator RecruitGriotThroughUniversityAndRightClickBuildingToInspire()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;var player=world.Players[0];
            player.age=2;player.resources=new Cost(2500,2500,2500);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(11,4));
            game.Controls.Select(campus);yield return Ready();
            var train=FindButton("Griot");
            float coin=player.resources.coin;
            yield return Click(ButtonCenter(train));
            Assert.AreEqual(coin-150,player.resources.coin);
            world.Tick(40.1f);
            var griot=world.Entities.Single(e=>e.owner==0&&e.def.id==World.Griot);

            game.Controls.Select(griot);game.Controls.RestoreCamera(campus.position,16);
            yield return new WaitForSecondsRealtime(.25f);yield return Ready();
            var click=ScreenPoint(campus.position,world.SurfaceHeight(campus.position)+1);
            AssertWorldPoint(click);yield return Click(click,MouseButton.Right);
            Assert.AreEqual(OrderKind.Inspire,griot.orders.Single().kind,game.Notice);
            Assert.AreEqual(campus.id,griot.orders.Single().target);
            for(int i=0;i<100&&world.GriotInspiring(campus)==null;i++)world.Tick(.1f);
            Assert.AreEqual(griot,world.GriotInspiring(campus));
            Assert.AreEqual(2.25f,world.HausaUniversityRate(campus),.001f);

            var target=world.Spawn("musketeer",1,campus.position+new Vector2(0,12));
            world.Fog.Tick(world.Entities);
            var targetClick=ScreenPoint(target.position,world.SurfaceHeight(target.position)+.65f);
            AssertWorldPoint(targetClick);yield return Click(targetClick,MouseButton.Right);
            Assert.AreEqual(OrderKind.Attack,griot.orders.Single().kind,game.Notice);
            for(int i=0;i<70&&!world.GriotIntimidated(target);i++)world.Tick(.1f);
            Assert.IsTrue(world.GriotIntimidated(target));
            var fire=world.Events.Last(ev=>ev.kind=="Fire"&&ev.entity==griot.id);
            game.Audio.OnEvent(fire);
            Assert.AreEqual(EventAudio.SoundCategory.GriotDrum,game.Audio.LastCategory);

            player.deck.Clear();player.deck.Add(World.TimbuktuUniversityCard);
            world.AwardXp(0,900,0,"Timbuktu input test");
            game.Hud.ShowHomeCity();yield return Ready();
            var card=FindButton("UNIVERSITY OF TIMBUKTU");
            StringAssert.Contains("University Builder",card.name);
            yield return Click(ButtonCenter(card));
            Assert.AreEqual(World.TimbuktuUniversityCard,player.shipments.Single().card);
            world.Tick(world.Rules.Card(World.TimbuktuUniversityCard).travel+.1f);
            Assert.AreEqual(5,world.UniversityLimit(0));
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.def.id==World.Griot));
            Assert.IsTrue(world.Entities.Any(e=>e.owner==0&&e.def.id==World.HausaBuilder));
        }
    }
}
