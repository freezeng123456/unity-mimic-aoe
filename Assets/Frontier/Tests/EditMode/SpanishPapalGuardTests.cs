using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SpanishPapalGuardTests
    {
        [Test]
        public void PaidIndustrialAgeUnlocksSeparateWorkAndPreservesReceiptsAcrossSave()
        {
            var world=Opening();
            var home=world.OpeningTownPosition(0);
            var pike=world.Spawn("pike",0,home+new Vector2(-7,4));
            var crossbow=world.Spawn(World.SpanishCrossbowman,0,home+new Vector2(-9,4));
            var barracks=Barracks(world);
            var second=world.Spawn("barracks",0,home+new Vector2(-12,-6));
            world.ApplyTechnology(0,"veteran_pike");
            world.ApplyTechnology(0,World.SpanishVeteranCrossbowmen);
            Assert.AreEqual(120,world.MaxHp(crossbow),.001f);
            Assert.AreEqual(216,world.MaxHp(pike),.001f);
            QueueAge(world,World.SpanishPapalGuardAge);
            Assert.AreEqual(90,Town(world).queue.Single().duration);
            Assert.AreEqual(new Cost(2000,0,1200),Town(world).queue.Single().paid);
            Assert.IsFalse(world.HasSpanishPapalGuard(0));
            world=Reload(world);
            Advance(world,()=>world.Players[0].age==4,92);
            Assert.IsTrue(world.HasSpanishPapalGuard(0));
            pike=world.Get(pike.id);crossbow=world.Get(crossbow.id);
            barracks=world.Get(barracks.id);second=world.Get(second.id);
            crossbow.hp=60;
            Assert.AreEqual(120,world.MaxHp(crossbow),.001f);
            Assert.AreEqual(216,world.MaxHp(pike),.001f);

            var resources=world.Players[0].resources;
            Accept(Research(world,barracks,World.SpanishGuardCrossbowmen));
            Assert.AreEqual(new Cost(),barracks.queue.Single().paid);
            Assert.AreEqual(resources,world.Players[0].resources);
            Assert.IsFalse(Research(world,second,World.SpanishGuardCrossbowmen).accepted);
            Accept(Research(world,second,World.GuardPike));
            Assert.AreEqual(15,second.queue.Single().duration);
            Assert.AreEqual(new Cost(0,300,300),second.queue.Single().paid);
            world.Tick(4);
            var corrupt=SnapshotCodec.Clone(world.CaptureState());
            corrupt.entities.Single(e=>e.state.id==second.id).queue.Single().paid=new Cost();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,corrupt));
            world=Reload(world);
            second=world.Get(second.id);barracks=world.Get(barracks.id);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{second.id},index=0}));
            Assert.AreEqual(resources,world.Players[0].resources);
            Accept(Research(world,second,World.GuardPike));
            Advance(world,()=>world.Players[0].technologies.Contains(World.SpanishGuardCrossbowmen)&&
                world.Players[0].technologies.Contains(World.GuardPike),40);
            Assert.AreEqual(150,world.MaxHp(world.Get(crossbow.id)),.001f);
            Assert.AreEqual(75,world.Get(crossbow.id).hp,.001f);
            Assert.AreEqual(288,world.MaxHp(world.Get(pike.id)),.001f);
            var future=world.Spawn(World.SpanishCrossbowman,0,home+new Vector2(-8,4));
            Assert.AreEqual(150,future.hp,.001f);
            Assert.AreEqual(24,world.Attack(future),.001f);
            TestContext.WriteLine("PAPAL_INDUSTRIAL age=90s crossbow=0w/0c hp=150 tercio=300w/300c time=15s hp=288");
        }

        [Test]
        public void PapalChoiceAndVeteranTrainingGateBothCrossbowRanks()
        {
            var world=Opening();
            var barracks=Barracks(world);
            QueueAge(world,"spanish_trade_consul_4");
            Advance(world,()=>world.Players[0].age==4,131);
            Assert.IsFalse(world.HasSpanishPapalGuard(0));
            StringAssert.Contains("Papal Guard",Research(world,barracks,World.SpanishGuardCrossbowmen).reason);
            Assert.IsFalse(Research(world,barracks,World.SpanishImperialCrossbowmen).accepted);
            Assert.AreEqual(new Cost(0,750,750),world.ResearchCost(world.Rules.Tech(World.GuardPike),0));
            Assert.AreEqual(new Cost(300,0,300),world.ResearchCost(world.Rules.Tech(World.GuardPike),1));

            world=Opening();
            barracks=Barracks(world);
            QueueAge(world,World.SpanishPapalGuardAge);
            Advance(world,()=>world.Players[0].age==4,92);
            Assert.IsFalse(Research(world,barracks,World.SpanishGuardCrossbowmen).accepted);
            Accept(Research(world,barracks,World.SpanishVeteranCrossbowmen));
            Advance(world,()=>barracks.queue.Count==0,41);
            Assert.IsFalse(Research(world,barracks,World.SpanishImperialCrossbowmen).accepted);
            Accept(Research(world,barracks,World.SpanishGuardCrossbowmen));
            Advance(world,()=>barracks.queue.Count==0,36);
            QueueAge(world,"spanish_royal_treasury_5");
            Advance(world,()=>world.Players[0].age==5,160);
            Accept(Research(world,barracks,World.SpanishImperialCrossbowmen));
            Assert.AreEqual(new Cost(0,1500,1500),barracks.queue.Single().paid);
            Advance(world,()=>barracks.queue.Count==0,71);
            var archer=world.Spawn(World.SpanishCrossbowman,0,world.OpeningTownPosition(0)+Vector2.right*6);
            Assert.AreEqual(200,archer.hp,.001f);
            Assert.AreEqual(32,world.Attack(archer),.001f);
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.players[0].technologies=forged.players[0].technologies.Where(id=>id!=World.SpanishPapalGuard).ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));
            TestContext.WriteLine("PAPAL_IMPERIAL wood=1500 coin=1500 hp=200 attack=32 policy=required");
        }

        [Test]
        public void FormerPikeResearchKeepsItsPaidOrderAndCanBeRefunded()
        {
            var old=Opening(CatalogBeforeSpanishPapalGuard(Catalog.Load()));
            old.Players[0].age=4;
            old.ApplyTechnology(0,"veteran_pike");
            var barracks=Barracks(old);
            Accept(Research(old,barracks,World.GuardPike));
            var oldReceipt=barracks.queue.Single();
            Assert.AreEqual(new Cost(300,0,300),oldReceipt.paid);
            Assert.AreEqual(55,oldReceipt.duration);
            var world=World.Restore(Catalog.Load(),SnapshotCodec.Clone(old.CaptureState()));
            var loaded=world.Get(barracks.id);
            Assert.AreEqual(oldReceipt.paid,loaded.queue.Single().paid);
            Assert.AreEqual(oldReceipt.duration,loaded.queue.Single().duration);
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,player=0,actors=new[]{loaded.id},index=0}));
            Assert.AreEqual(new Cost(9000,9000,9000),world.Players[0].resources);
        }

        [Test]
        public void IndustrialShipmentAddsTwentyFourArchersThroughTheMilitaryDeck()
        {
            var world=Opening();
            var player=world.Players[0];
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(world.Rules,World.Spanish,"military"));
            CollectionAssert.Contains(player.deck,World.SpanishCrossbowCompany);
            world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Spanish reinforcement fixture");
            var command=new GameCommand{player=0,kind=CommandKind.Ship,item=World.SpanishCrossbowCompany};
            Assert.IsFalse(world.Issue(command).accepted);
            QueueAge(world,World.SpanishPapalGuardAge);
            Advance(world,()=>player.age==4,92);
            var home=world.OpeningTownPosition(0);
            for(int i=0;i<4;i++)world.Spawn("house",0,home+new Vector2(-8+i*4,-8));
            world.ApplyTechnology(0,World.SpanishVeteranCrossbowmen);
            var barracks=Barracks(world);
            Accept(Research(world,barracks,World.SpanishGuardCrossbowmen));
            Accept(world.Issue(command));
            Assert.AreEqual(24,world.ShipmentPopulation(0,world.Rules.Card(World.SpanishCrossbowCompany)));
            world=Reload(world);
            Advance(world,()=>world.Entities.Count(e=>e.owner==0&&e.def.id==World.SpanishCrossbowman)==24,60);
            Assert.IsTrue(world.Entities.Where(e=>e.owner==0&&e.def.id==World.SpanishCrossbowman)
                .All(e=>Mathf.Abs(e.hp-150)<.001f));
            Assert.IsFalse(world.Issue(command).accepted);
            TestContext.WriteLine("PAPAL_SHIPMENT arrived=24 guard_hp=150");
        }

        [Test]
        public void AiUpgradesAnExistingMixedForceThroughItsOwnOrders()
        {
            var world=Opening();
            var player=world.Players[0];
            var home=world.OpeningTownPosition(0);
            Accept(world.ConfigureMapObjective("treaty_10"));
            var plan=new AiAgePlan(world,0);
            Assert.AreEqual("spanish_trade_consul_4",plan.ChooseBranch(false));
            for(int i=0;i<4;i++)
            {
                world.Spawn("pike",0,home+new Vector2(i-2,6));
                world.Spawn(World.SpanishCrossbowman,0,home+new Vector2(i-2,8));
            }
            Assert.AreEqual(World.SpanishPapalGuardAge,plan.ChooseBranch(false));
            for(int i=0;i<12;i++)world.Spawn("villager",0,home+new Vector2(i-6,-6));
            for(int i=0;i<4;i++)world.Spawn("house",0,home+new Vector2(i*4-7,-9));
            Barracks(world);
            world.Spawn("barracks",0,home+new Vector2(-12,-6));
            world.ApplyTechnology(0,World.SpanishVeteranCrossbowmen);
            world.ApplyTechnology(0,"veteran_pike");
            var simulation=new MatchSimulation(world,0);
            for(int i=0;i<3000&&!world.IsMatchEnded&&(!player.technologies.Contains(World.GuardPike)||
                !player.technologies.Contains(World.SpanishGuardCrossbowmen));i++)simulation.Step();
            Assert.IsTrue(world.HasSpanishPapalGuard(0),"AI took another route or did not advance by "+world.Time);
            var crossbows=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="ResearchComplete"&&e.message=="Guard Crossbowmen");
            var tercio=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="ResearchComplete"&&e.message=="Tercio");
            string trace=string.Join(" | ",world.Events.Where(e=>e.player==0&&e.kind is "AgeAdvanced" or "ResearchComplete" or "Technology" or "AiAgePlan")
                .Select(e=>$"{e.time:F1} {e.kind} {e.message}"));
            TestContext.WriteLine($"time={world.Time:F1} pikes={world.UnitCountIncludingProduction(0,"pike")} crossbows={world.UnitCountIncludingProduction(0,World.SpanishCrossbowman)} {trace}");
            Assert.IsNotNull(crossbows);
            Assert.IsNotNull(tercio);
            Assert.Less(crossbows.time,200);
            Assert.Less(tercio.time,200);
            TestContext.WriteLine($"PAPAL_AI guard_crossbows={crossbows.time:F1}s tercio={tercio.time:F1}s");
        }

        internal static RuleCatalog CatalogBeforeSpanishPapalGuard(RuleCatalog rules)
        {
            var old=PortugueseOrdenancaTests.CatalogBeforeOrdenanca(rules);
            old.techs=old.techs.Where(t=>t.id is not (World.SpanishPapalGuard or World.SpanishGuardCrossbowmen or World.SpanishImperialCrossbowmen)).ToArray();
            old.cards=old.cards.Where(c=>c.id!=World.SpanishCrossbowCompany).ToArray();
            old.ageChoices=old.ageChoices.Where(a=>a.id!=World.SpanishPapalGuardAge).ToArray();
            return old;
        }

        private static World Opening(RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Spanish,"france",5,MapTopology.Frontier);
            world.Players[0].age=3;
            world.Players[0].resources=new Cost(9000,9000,9000);
            return world;
        }

        private static EntityState Barracks(World world)
            =>world.Spawn("barracks",0,world.OpeningTownPosition(0)+new Vector2(-7,-6));

        private static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        private static void QueueAge(World world,string choice)
            =>Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,player=0,actors=new[]{Town(world).id},choice=choice}));

        private static CommandResult Research(World world,EntityState barracks,string id)
            =>world.Issue(new GameCommand{kind=CommandKind.Research,player=0,actors=new[]{barracks.id},item=id});

        private static World Reload(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        private static void Advance(World world,Func<bool> done,int seconds)
        {
            for(int i=0;i<seconds*10&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not reached at "+world.Time);
        }

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
