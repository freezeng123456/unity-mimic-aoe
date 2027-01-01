using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MalteseRulesTests
    {
        [Test]
        public void AllFourAgeAdvancesDeliverTheirSelectedRewards()
        {
            var rules=Catalog.Load();
            var world=new World(rules,42,"malta","france",5,MapTopology.Winding);
            var player=world.Players[0];
            var town=world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="town");
            player.resources=new Cost(10000,10000,10000);
            world.Spawn("house",0,town.position+Vector2.left*8);
            foreach(string preset in new[]{"economy","military","technology"})
            {
                var deck=DeckLibrary.Preset(rules,"malta",preset);
                Assert.AreEqual("",DeckLibrary.Validate(rules,"malta",deck));
                CollectionAssert.Contains(deck,"malta_warden_detachment_2");
                CollectionAssert.Contains(deck,"malta_dockwrights_2");
            }
            Assert.IsFalse(DeckLibrary.CardAllowed(rules,"france",rules.Card("malta_warden_detachment_2")));
            foreach(var card in rules.cards.Where(card=>card.civilization=="malta"))
                Assert.IsTrue(DeckLibrary.CardAllowed(rules,"malta",card),card.id);
            string[] names={"malta_quay_captain_2","malta_chief_surgeon_3","malta_battery_master_4","malta_senior_captain_5"};
            for(int age=2;age<=5;age++)
            {
                var choice=world.AgeChoices(0,age).Single(option=>option.id==names[age-2]);
                var options=world.AgeChoices(0,age);
                Assert.AreEqual(age==2?2:3,options.Count);
                if(age==4)Assert.IsTrue(options.Any(c=>c.id=="malta_field_hospices_4"));
                if(age is 3 or 5)Assert.IsTrue(options.Any(c=>c.id=="mercenary_contractor_malta_"+age));
                Assert.IsTrue(world.EntityAvailable(0,rules.Entity(choice.unit)),choice.id);
                int initial=world.Entities.Count(entity=>entity.owner==0&&entity.def.id==choice.unit);
                Accept(world,new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice.id});
                StepUntil(world,()=>player.age==age,Mathf.CeilToInt(world.AgeAdvanceSeconds(choice))+2);
                StepUntil(world,()=>world.Entities.Count(entity=>entity.owner==0&&entity.def.id==choice.unit)>=initial+choice.count,15);
            }
            var restored=World.Restore(rules,world.CaptureState());
            Assert.AreEqual("malta",restored.Players[0].civilization);
            Assert.AreEqual(5,restored.Players[0].age);
            Assert.AreEqual(11,restored.Entities.Count(entity=>entity.owner==0&&entity.def.id=="malta_warden"));
        }

        [Test]
        public void VallettaDockyardShipmentChangesPaidRepairsAfterDelivery()
        {
            var world=new World(Catalog.Load(),42,"malta","france",5,MapTopology.Winding);
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(1000,1000,1000);
            var dock=world.Spawn("dock",0,world.Layout.DockSites[0][0]);
            var water=world.DockWaterDirection(dock.position);
            var point=world.WaterNavigation.NearestWalkable(dock.position+water*7,1);
            var ship=world.Spawn("gunboat",0,point);
            float startRate=world.NavalRepairRate(ship);

            world.AwardXp(0,1000,0,"Shipment review");
            Accept(world,new GameCommand{kind=CommandKind.Ship,item="malta_dockwrights_2"});
            Assert.AreEqual(startRate,world.NavalRepairRate(ship));
            StepUntil(world,()=>player.technologies.Contains("malta_harbor_dockwrights"),50);
            Assert.AreEqual(startRate*1.3f,world.NavalRepairRate(ship),.001f);
            ship.hp-=100;
            float damaged=ship.hp,wood=player.resources.wood,coin=player.resources.coin;
            Accept(world,new GameCommand{kind=CommandKind.DockRepair,actors=new[]{ship.id},target=dock.id});
            StepUntil(world,()=>ship.hp>damaged,20);
            Assert.Less(player.resources.wood,wood);
            Assert.Less(player.resources.coin,coin);
        }

        static void Accept(World world,GameCommand command)
        {
            command.player=0;
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }

        static void StepUntil(World world,Func<bool> ready,int seconds)
        {
            for(int i=0;i<seconds*10&&!ready();i++)world.Tick();
            Assert.IsTrue(ready(),"Expected result by "+seconds+" simulation seconds.");
        }
    }
}
