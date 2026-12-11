using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class MonasteryBuilderTests
    {
        static World Opening(RuleCatalog rules=null)=>new World(rules??Catalog.Load(),314159,World.Ethiopian,"france",5,MapTopology.Frontier);
        static EntityState Town(World world)=>world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
        static EntityState[] Builders(World world)=>world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==World.MountainMonasteryBuilder).ToArray();
        static EntityState Mine(World world,EntityState builder)=>world.Entities.First(e=>e.def.id=="mine"&&
            world.MonasteryBuilderDeploymentReason(0,e.position,builder.id)=="");
        static GameCommand Deploy(EntityState builder,Vector2 point)=>new GameCommand{kind=CommandKind.Build,
            actors=new[]{builder.id},item=World.MountainMonastery,point=point};
        static void Accept(CommandResult command)=>Assert.IsTrue(command.accepted,command.reason);

        static void Advance(World world,int age)
        {
            var p=world.Players[0];
            p.resources=new Cost(9000,9000,9000);
            var town=Town(world);
            var choice=world.AgeChoices(0,age).First();
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice.id}));
            Assert.AreEqual(age-1,p.age);
            world.Tick(town.queue.Single().duration+.1f);
            world.Tick(.1f);
            Assert.AreEqual(age,p.age);
        }

        [Test]
        public void EveryAgeArrivesWithOneBuilderAndKeepsTheAllianceReward()
        {
            var world=Opening();
            Assert.IsEmpty(Builders(world));
            for(int age=2;age<=5;age++)
            {
                var choice=world.AgeChoices(0,age).First();
                Advance(world,age);
                Assert.AreEqual(age-1,Builders(world).Length);
                Assert.AreEqual(age-1,world.Events.Count(e=>e.kind=="MonasteryBuilderArrived"&&e.player==0));
                Assert.IsTrue(world.Events.Any(e=>e.kind=="AgeRouteChosen"&&e.player==0&&e.message==choice.id));
                if(!string.IsNullOrEmpty(choice.tech))Assert.Contains(choice.tech,world.Players[0].technologies.ToArray());
                Assert.AreEqual(0,world.PopulationCost(0,Builders(world)[0].def));
            }
        }

        [Test]
        public void DeploymentAndFreeFoundationSurviveSnapshotAndKeepTheOriginalMine()
        {
            var world=Opening();Advance(world,2);
            var builder=Builders(world).Single();
            var mine=Mine(world,builder);
            world.Players[0].resources=default;
            Assert.IsFalse(world.Issue(Deploy(builder,Town(world).position)).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Order,actors=new[]{builder.id},
                order=OrderKind.DeployMonastery,point=mine.position}).accepted);
            Accept(world.Issue(Deploy(builder,mine.position)));
            Assert.IsNull(world.MonasteryAtMine(mine.id));
            var lan=new LanReplica(world.Rules);
            lan.Install(LanProjection.Full(world,"monastery310","test",1,0,new LanQueueTracker().Capture(world)));
            Assert.AreEqual(OrderKind.DeployMonastery,lan.World.Get(builder.id).orders.Single().kind);
            world=World.Restore(world.Rules,world.CaptureState());
            for(int i=0;i<480&&world.Get(builder.id).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(builder.id).Alive);
            var foundation=world.MonasteryAtMine(mine.id);
            Assert.IsTrue(foundation.wagonFoundation);
            Assert.IsFalse(foundation.Complete);
            Assert.AreEqual(default(Cost),foundation.paidConstruction);
            world=World.Restore(world.Rules,world.CaptureState());
            world.Tick(14);
            foundation=world.Get(foundation.id);
            Assert.IsTrue(foundation.Complete);
            Assert.IsFalse(foundation.wagonFoundation);
            Assert.AreEqual(mine.id,world.MonasteryMine(foundation).id);
            Assert.AreEqual(default(Cost),world.Players[0].resources);
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Gather,
                target=mine.id,point=mine.position}));
            for(int i=0;i<300&&world.Players[0].influence<=0;i++)world.Tick(.1f);
            Assert.Greater(world.Players[0].influence,0);
            Assert.Greater(world.Players[0].resources.coin,0);
        }

        [Test]
        public void ContestedMineStopsTheOrderWithoutSpendingOrConsumingTheSecondBuilder()
        {
            var world=Opening();Advance(world,2);Advance(world,3);
            var builders=Builders(world);
            var mine=Mine(world,builders[0]);
            Accept(world.Issue(Deploy(builders[0],mine.position)));
            StringAssert.Contains("Another Monastery Builder",world.Issue(Deploy(builders[1],mine.position)).reason);
            var worker=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},
                item=World.MountainMonastery,point=mine.position}));
            var paid=world.MonasteryAtMine(mine.id);
            Assert.AreEqual(150,paid.paidConstruction.wood);
            for(int i=0;i<480&&builders[0].orders.Count>0;i++)world.Tick(.1f);
            Assert.IsEmpty(builders[0].orders);
            Assert.AreEqual(2,Builders(world).Length);
            Assert.AreEqual(paid.id,world.MonasteryAtMine(mine.id).id);
        }

        [Test]
        public void AiUsesTheAwardedBuilderWithNoWoodAfterAdvancing()
        {
            var world=Opening();Advance(world,2);
            var builder=Builders(world).Single();
            world.Players[0].resources=default;
            var ai=new SkirmishAI(world,0);
            for(int i=0;i<550&&!world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.MountainMonastery&&e.Complete);i++)
            {
                ai.Tick(.1f);world.Tick(.1f);
            }
            var site=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.MountainMonastery);
            Assert.IsTrue(site.Complete);
            Assert.AreEqual(default(Cost),site.paidConstruction);
            Assert.IsFalse(builder.Alive);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="MonasteryBuilderOrdered"&&e.entity==builder.id));
        }

        [Test]
        public void PreviousVersionStartsGrantingOnTheNextAgeAfterLoad()
        {
            var rules=Catalog.Load();
            var older=SnapshotCodec.Clone(rules);
            AfricanColonialAllianceTests.RemoveColonialRules(older);
            older.entities=older.entities.Where(unit=>unit.id!=World.MountainMonasteryBuilder).ToArray();
            var world=Opening(older);Advance(world,2);
            world=World.Restore(rules,world.CaptureState());
            Assert.IsEmpty(Builders(world));
            Advance(world,3);
            Assert.AreEqual(1,Builders(world).Length);
            var invalid=SnapshotCodec.Clone(world.CaptureState());
            invalid.players[0].rewards=new[]{new RewardJob{unit=World.MountainMonasteryBuilder,count=2}};
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,invalid));
        }
    }
}
