using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AmericanStatehoodTests
    {
        static World Opening()=>new World(Catalog.Load(),314159,World.UnitedStates,"france",5,MapTopology.Frontier);
        static GameCommand Advance(int town,string choice)=>new GameCommand
            {kind=CommandKind.AdvanceAge,actors=new[]{town},choice=choice};
        static GameCommand Ship(string card)=>new GameCommand{kind=CommandKind.Ship,item=card};
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);
            Assert.IsTrue(result.accepted,result.reason);
        }
        static void Until(World world,Func<bool> ready,int ticks)
        {
            for(int tick=0;tick<ticks&&!ready();tick++)world.Tick();
            Assert.IsTrue(ready(),"condition after "+world.Time.ToString("F1")+" seconds");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryPaidStateAddsTwoExclusiveCardsWithoutChangingOpeningDeck(bool military)
        {
            var world=Opening();
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            world.Players[0].resources=new Cost(20000,4000,20000);
            var original=world.Players[0].deck.ToArray();
            string[] branches=military?new[]{"virginia","kentucky","ohio","new_jersey"}:
                new[]{"new_york","pennsylvania","louisiana","maryland"};
            string[] choicesRejected=military?new[]{"new_york","pennsylvania","louisiana","maryland"}:
                new[]{"virginia","kentucky","ohio","new_jersey"};
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id==World.AmericanSurveyor));
            Assert.IsFalse(world.Issue(Advance(town.id,"economic")).accepted);
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity("musketeer")));
            var plan=new AiAgePlan(world,0);
            for(int age=2;age<=5;age++)
            {
                string state=branches[age-2],other=choicesRejected[age-2];
                var choices=world.AgeChoices(0,age);
                Assert.AreEqual(5,choices.Count);
                Assert.IsTrue(choices.Any(c=>c.id=="usa_"+new[]{"massachusetts","georgia","michigan","illinois"}[age-2]+"_"+age));
                var preferred=choices.Single(c=>c.id=="usa_"+state+"_"+age);
                var rejected=choices.Single(c=>c.id=="usa_"+other+"_"+age);
                Assert.AreEqual(preferred.id,plan.ChooseBranch(military));
                var offered=world.Rules.cards.Where(c=>c.statehood==preferred.tech).ToArray();
                var banned=world.Rules.cards.Where(c=>c.statehood==rejected.tech).ToArray();
                Assert.AreEqual(2,offered.Length);
                Assert.That(offered.All(c=>!DeckLibrary.CardAllowed(world.Rules,World.UnitedStates,c)));
                int expectedCount=original.Length+2*(age-2);
                Assert.AreEqual(expectedCount,world.ActiveShipmentCards(0).Count);
                Assert.IsFalse(world.Issue(Ship(offered[0].id)).accepted);
                Accept(world,Advance(town.id,preferred.id));
                Assert.AreEqual(world.Rules.Age(age).cost,world.Get(town.id).queue.Single().paid);
                Assert.IsFalse(world.Issue(Advance(town.id,rejected.id)).accepted);
                Assert.AreEqual(expectedCount,world.ActiveShipmentCards(0).Count);
                int targetAge=age;
                Until(world,()=>world.Players[0].age==targetAge,1900);
                Assert.AreEqual(expectedCount+2,world.ActiveShipmentCards(0).Count);
                Assert.That(offered.All(c=>world.ActiveShipmentCards(0).Contains(c.id)));
                Assert.That(banned.All(c=>!world.ActiveShipmentCards(0).Contains(c.id)));
                Assert.IsFalse(world.Issue(Ship(banned[0].id)).accepted);
                CollectionAssert.AreEqual(original,world.Players[0].deck);
            }
            CollectionAssert.AreEqual(world.ActiveShipmentCards(0),World.Restore(world.Rules,world.CaptureState()).ActiveShipmentCards(0));
        }

        [Test]
        public void StateShipmentRestoresInTransitAndCompletesExactlyOnce()
        {
            var world=Opening();
            var player=world.Players[0];
            player.resources+=new Cost(830,0,0);
            int town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town").id;
            Accept(world,Advance(town,"usa_new_york_2"));
            var queued=SnapshotCodec.Clone(world.CaptureState());
            var altered=SnapshotCodec.Clone(queued);
            altered.entities.Single(e=>e.state.id==town).queue.Single().choice="economic";
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,altered));
            world=World.Restore(world.Rules,queued);
            Until(world,()=>world.Players[0].age==2,950);
            world.AwardXp(0,1100,0,"Federal test");
            const string id="usa_new_york_flour_2";
            Accept(world,Ship(id));
            for(int tick=0;tick<55;tick++)world.Tick();
            var full=LanProjection.Full(world,"usa","state",1,0);
            var replica=new LanReplica(world.Rules);
            replica.Install(full);
            Assert.Contains(id,replica.World.ActiveShipmentCards(0));
            Assert.AreEqual(id,replica.World.Players[0].shipments.Single().card);
            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            var invalid=SnapshotCodec.Clone(snapshot);
            invalid.players[0].technologies=invalid.players[0].technologies.Append("usa_state_virginia").ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,invalid));
            invalid=SnapshotCodec.Clone(snapshot);
            invalid.players[0].technologies=invalid.players[0].technologies.Where(t=>t!="usa_state_new_york").ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,invalid));

            world=World.Restore(world.Rules,snapshot);
            Assert.IsFalse(world.Issue(Ship(id)).accepted);
            Until(world,()=>world.Players[0].shipments.Count==0,400);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ShipmentArrived"&&e.player==0&&
                e.message.Contains("New York Flour Contracts")));
            Assert.That(world.Entities.Any(e=>e.owner==0&&e.def.id=="crate_food"&&Mathf.Abs(e.remaining-360)<.01f));
            Assert.IsFalse(world.Issue(Ship(id)).accepted);
        }

        [Test]
        public void ArmorySightingLetsPaidRiflemanHitASelectedUnitAtLongRange()
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=3;
            player.resources=new Cost(1000,1000,1000);
            var trainer=world.Spawn("barracks",0,new Vector2(44,23));
            var armory=world.Spawn(World.AmericanArmory,0,new Vector2(32,39));
            const string item=World.AmericanRifleman;
            Accept(world,new GameCommand{kind=CommandKind.Train,item=item,actors=new[]{trainer.id}});
            Assert.AreEqual(new Cost(55,0,75),trainer.queue.Single().paid);
            Until(world,()=>trainer.queue.Count==0,380);
            var rifleman=world.Entities.Single(e=>e.def.id==item);
            Assert.AreEqual(21,world.WeaponRange(rifleman),.01f);
            Accept(world,new GameCommand{kind=CommandKind.Research,item="usa_rifle_sighting",actors=new[]{armory.id}});
            Until(world,()=>armory.queue.Count==0,400);
            Assert.AreEqual(23,world.WeaponRange(rifleman),.01f);
            var target=world.Spawn("musketeer",1,rifleman.position+Vector2.right*22);
            target.hold=true;
            var observer=world.Spawn(World.AmericanSurveyor,0,rifleman.position+Vector2.right*7);
            observer.hold=true;
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0,target),"The rifleman outranges his own vision and needs a spotter");
            var start=rifleman.position;
            Accept(world,new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{rifleman.id},
                point=target.position,target=target.id});
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==rifleman.id&&e.target==target.id),25);
            Assert.Less(Vector2.Distance(start,rifleman.position),.30f);
        }
    }
}
