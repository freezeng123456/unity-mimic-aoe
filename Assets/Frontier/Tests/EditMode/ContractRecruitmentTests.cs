using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class ContractRecruitmentTests
    {
        internal static void RemoveCurrentContracts(RuleCatalog rules)
        {
            RegionalRecruitmentTests.RemoveRegionalRules(rules);
            rules.entities=rules.entities.Where(entity=>entity.id!=World.Saloon&&!World.IsContractTroop(entity.id)).ToArray();
            var tavern=rules.Entity(World.BritishTavern);
            tavern.civilization="coast";
            tavern.description="Recruit Black Watch Highlanders for coin after researching The Black Watch. One Tavern per player.";
        }

        static World Open(string first="france",string second=World.Mexico,string map=MapTopology.Frontier,
            int seed=314159,int age=3,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),seed,first,second,4,map);
            for(int i=0;i<2;i++)
            {
                world.Players[i].age=age;
                world.Players[i].resources=new Cost(7000,7000,7000);
            }
            return world;
        }

        static string[] Offers(World world,int player)=>world.ContractRoster(player).Select(unit=>unit.id).ToArray();

        [Test]
        public void BothSidesShareMercenaryDrawsWhileLocalIrregularsFollowTheirRegion()
        {
            var world=Open(map:MapTopology.Estuary);
            var european=world.ContractRoster(0).ToArray();
            var federal=world.ContractRoster(1).ToArray();
            CollectionAssert.AreEqual(new[]{World.WharfPistolier,World.TidewayScout},european.Take(2).Select(unit=>unit.id));
            CollectionAssert.AreEqual(new[]{World.RoadCarbineer,World.BorderRider},federal.Take(2).Select(unit=>unit.id));
            CollectionAssert.AreEqual(european.Skip(2).Select(unit=>unit.id),federal.Skip(2).Select(unit=>unit.id));
            CollectionAssert.AreEqual(new[]{2,2,3,3,4},european.Select(unit=>unit.age));
            Assert.AreEqual(5,european.Select(unit=>unit.id).Distinct().Count());
            Assert.IsTrue(european.Skip(2).All(unit=>(unit.tags&Tags.Mercenary)!=0));
            Assert.IsTrue(european.Take(2).All(unit=>(unit.tags&Tags.Mercenary)==0));
            CollectionAssert.AreEqual(Offers(world,0),Offers(Reload(world),0));
            Assert.IsTrue(Enumerable.Range(20,6).Any(seed=>
                !Offers(Open(map:MapTopology.Estuary,seed:seed),0).SequenceEqual(Offers(world,0))));
            Assert.IsEmpty(Offers(Open("wayfarer"),0));
        }

        [Test]
        public void PaidRecruitmentEnforcesHouseRosterAgeAndHousingAndReloadsAQueuedContract()
        {
            var world=Open(age:2);
            var player=world.Players[1];
            var town=world.Entities.Single(e=>e.owner==1&&e.def.id=="town");
            var saloon=world.Spawn(World.Saloon,1,town.position+new Vector2(-9,-9));
            var barracks=world.Spawn("barracks",1,town.position+new Vector2(-9,9));
            var roster=world.ContractRoster(1).ToArray();
            var unlisted=world.Rules.entities.First(unit=>World.IsContractTroop(unit.id)&&unit.age==3&&!roster.Contains(unit));
            var command=new GameCommand{player=1,kind=CommandKind.Train,actors=new[]{saloon.id},item=roster[2].id,count=1};
            StringAssert.Contains("age 3",world.Issue(command).reason);
            StringAssert.Contains("Saloon limit",world.CanBuild(1,World.Saloon,town.position));
            Assert.IsFalse(world.EntityAvailable(1,world.Rules.Entity(World.BritishTavern)));
            player.age=3;
            StringAssert.Contains("contract roster",world.ProductionReason(1,saloon,unlisted.id));
            Assert.IsNotEmpty(world.ProductionReason(1,barracks,command.item));
            player.resources=new Cost(7000,7000,0);
            StringAssert.Contains("Need",world.Issue(command).reason);
            player.resources=new Cost(7000,7000,7000);
            int free=player.populationCap-player.usedPopulation;
            for(int i=0;i<free-1;i++)world.Spawn(World.MexicanGuard,1,new Vector2(73+i,14));
            Assert.IsFalse(world.Issue(command).accepted);
            world.Spawn("house",1,town.position+new Vector2(8,-8));
            var before=player.resources;
            var accepted=world.Issue(command);
            Assert.IsTrue(accepted.accepted,accepted.reason);
            Assert.AreEqual(roster[2].cost.coin,before.coin-player.resources.coin);
            Assert.AreEqual(before.food,player.resources.food);
            Assert.AreEqual(before.wood,player.resources.wood);
            Assert.AreEqual(roster[2].population,player.reservedPopulation);

            var replica=new LanReplica(world.Rules);
            var queueTracker=new LanQueueTracker();
            replica.Install(LanProjection.Full(world,"contracts","test",1,0,queueTracker.Capture(world)));
            CollectionAssert.AreEqual(Offers(world,1),Offers(replica.World,1));
            Assert.AreEqual(command.item,replica.World.Get(saloon.id).queue.Single().item);
            var bad=SnapshotCodec.Clone(world.CaptureState());
            bad.entities.Single(entity=>entity.state.id==saloon.id).queue[0].item=unlisted.id;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,bad));

            world=Reload(world);
            world.Tick(roster[2].time+.1f);
            Assert.AreEqual(0,world.Players[1].reservedPopulation);
            Assert.IsTrue(world.Entities.Any(unit=>unit.owner==1&&unit.Alive&&unit.def.id==command.item));
        }

        [Test]
        public void PreviousRulesSaveReceivesThePublicRosterWithoutAChurchReform()
        {
            var rules=Catalog.Load();
            var old=SnapshotCodec.Clone(rules);
            RemoveCurrentContracts(old);
            var world=Open("coast",rules:old);
            Assert.IsFalse(world.EntityAvailable(0,old.Entity(World.BritishTavern)));
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.IsTrue(world.EntityAvailable(0,rules.Entity(World.BritishTavern)));
            Assert.AreEqual(5,Offers(world,0).Length);
            Assert.IsFalse(world.EntityAvailable(0,rules.Entity(World.BlackWatchHighlander)));
        }

        [Test]
        public void AiPaysForAContractHouseAndRecruitsAnAvailableUnit()
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",3);
            var player=world.Players[0];
            var town=Town(world);
            player.age=3;
            player.resources=new Cost(6500,6500,6500);
            world.Spawn("barracks",0,town.position+new Vector2(10,0));
            world.Spawn("market",0,town.position+new Vector2(0,10));
            world.Spawn("stable",0,town.position+new Vector2(-9,0));
            world.Spawn("foundry",0,town.position+new Vector2(0,-10));
            for(int i=0;i<18;i++)world.Spawn(world.WorkerDefinition(0).id,0,town.position+new Vector2(-7+i%6,6+i/6));
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(12,i*5-8));
            var ai=new SkirmishAI(world,0);
            for(int i=0;i<1000&&!world.Entities.Any(e=>e.owner==0&&World.IsContractTroop(e.def.id));i++)
            {
                ai.Tick(.1f);
                world.Tick(.1f);
            }
            var tavern=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.Complete&&e.def.id==World.BritishTavern);
            Assert.AreEqual(200,tavern.paidConstruction.wood);
            var hired=world.Entities.First(e=>e.owner==0&&World.IsContractTroop(e.def.id));
            Assert.Contains(hired.def.id,Offers(world,0));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Payment"&&e.player==0&&e.entity==tavern.id&&
                e.hasEconomy&&e.economy.requestedDelta.coin<0));
        }
    }
}
