using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class CaliforniaBearFlagTests
    {
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static EntityState General(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id==World.MexicanSurveyor);
        static World Reload(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        static GameCommand Raise(World world,Vector2 point)=>new GameCommand
            { kind=CommandKind.CaliforniaBearFlag,actors=new[]{General(world).id},point=point };
        static GameCommand Ship(string card)=>new GameCommand{kind=CommandKind.Ship,item=card};

        static World Rebuilt()
        {
            var world=new World(Catalog.Load(),314159,World.Mexico,"france",5);
            var player=world.Players[0];
            player.age=4;
            player.resources=new Cost(6500,6500,6500);
            world.AwardXp(0,5000,0,"Bear Flag test");
            var town=Town(world);
            for(int i=0;i<4;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.CaliforniaRevolt,actors=new[]{town.id}}));
            world.Tick(15.1f);
            Accept(world.Issue(Ship(World.CaliforniaGoldRush)));
            world.Tick(36.1f);
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,player.politicalPhase);
            return world;
        }

        static World Mobilized()
        {
            var world=Rebuilt();
            Accept(world.Issue(Ship(World.CaliforniaBearFlagCard)));
            world.Tick(38.1f);
            Assert.IsTrue(world.HasBearFlag(0));
            return world;
        }

        internal static Vector2 ClearField(World world)
        {
            var point=Town(world).position+new Vector2(2,17);
            General(world).position=point+new Vector2(-4,0);
            world.Fog.Reveal(0,point,24);
            return point;
        }

        [Test]
        public void PaidSecondMobilizationConvertsCurrentWorkersAndKeepsTheGoldRush()
        {
            var world=Rebuilt();
            var p=world.Players[0];
            var worker=world.Spawn("villager",0,Town(world).position+new Vector2(0,7));
            worker.hp=world.MaxHp(worker)*.43f;
            int id=worker.id;
            var district=world.Spawn(World.MexicanHacienda,0,Town(world).position+new Vector2(9,2));
            Assert.IsFalse(world.Issue(Raise(world,ClearField(world))).accepted);
            Cost full=p.resources;
            int token=p.shipmentTokens;
            Accept(world.Issue(Ship(World.CaliforniaBearFlagCard)));
            Assert.AreEqual(full,p.resources+new Cost(1000,1000,1000));
            Assert.AreEqual(token-1,p.shipmentTokens);
            Assert.IsFalse(world.Issue(Ship(World.CaliforniaBearFlagCard)).accepted);
            Assert.AreEqual("villager",world.Get(id).def.id);

            world=Reload(world);
            world.Tick(38.1f);
            Assert.AreEqual(World.Californio,world.Get(id).def.id);
            Assert.AreEqual(.43f,world.Get(id).hp/world.MaxHp(world.Get(id)),.001f);
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,world.Players[0].politicalPhase);
            Assert.IsTrue(world.HasBearFlag(0));
            Assert.IsFalse(world.Issue(Ship(World.CaliforniaBearFlagCard)).accepted);

            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,item="villager",actors=new[]{district.id}}));
            world=Reload(world);
            world.Tick(38.1f);
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id=="villager"));
        }

        [Test]
        public void PlantingIsAtomicAndRechargesWhileAlliedLandTroopsReceiveSupport()
        {
            var world=Mobilized();
            var point=ClearField(world);
            var general=General(world);
            int count=world.Players[0].usedPopulation;
            Assert.IsFalse(world.Issue(Raise(world,Town(world).position)).accepted);
            Assert.Zero(world.BearFlagCooldownRemaining(general));
            Accept(world.Issue(Raise(world,point)));
            Assert.AreEqual(count+12,world.Players[0].usedPopulation);
            Assert.AreEqual(6,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaGrizzly));
            Assert.AreEqual(160,world.BearFlagCooldownRemaining(general));
            Assert.IsFalse(world.Issue(Raise(world,point+new Vector2(5,0))).accepted);
            var rider=world.Spawn(World.Californio,0,point+new Vector2(0,7));
            var outside=world.Spawn(World.Californio,0,point+new Vector2(0,22));
            Assert.AreEqual(world.Attack(outside)*1.1f,world.Attack(rider),.01f);
            int generalId=general.id, riderId=rider.id;
            world=Reload(world);
            Assert.AreEqual(160,world.BearFlagCooldownRemaining(world.Get(generalId)));
            Assert.Greater(world.Attack(world.Get(riderId)),world.Attack(world.Get(outside.id)));

            world.Spawn("hussar",1,point+new Vector2(0,3));
            world.Tick(.1f);
            Assert.IsFalse(world.Entities.Any(e=>e.Alive&&e.def.id==World.CaliforniaStandard));
            Assert.AreEqual(world.Attack(world.Get(outside.id)),world.Attack(world.Get(riderId)),.01f);
        }

        [Test]
        public void SecondPlantingReplacesTheFlagAndBoostsOnlyNearbyConstructionAndTraining()
        {
            var world=Mobilized();
            var point=ClearField(world);
            Accept(world.Issue(Raise(world,point)));
            var first=world.Entities.Single(e=>e.Alive&&e.def.id==World.CaliforniaStandard);
            var local=world.Spawn("stable",0,point+new Vector2(7,3));
            var distant=world.Spawn("stable",0,point+new Vector2(0,24));
            foreach(var stable in new[]{local,distant})
                Accept(world.Issue(new GameCommand{kind=CommandKind.Train,item=World.Californio,actors=new[]{stable.id}}));
            var localHouse=world.Spawn("house",0,point+new Vector2(-6,3),false);
            var farHouse=world.Spawn("house",0,point+new Vector2(-6,22),false);
            foreach(var house in new[]{localHouse,farHouse})
            {
                var builder=world.Spawn("villager",0,house.position+new Vector2(-3,0));
                Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Build,actors=new[]{builder.id},
                    target=house.id,point=house.position}));
            }
            for(int i=0;i<10;i++)world.Tick(.1f);
            Assert.That(local.queue.Single().elapsed,Is.EqualTo(distant.queue.Single().elapsed*1.25f).Within(.001f));
            Assert.Greater(farHouse.construction,0);
            Assert.That(localHouse.construction,Is.EqualTo(farHouse.construction*1.5f).Within(.001f));
            world.Tick(160.1f);
            var next=point+new Vector2(0,8);
            world.Fog.Reveal(0,next,20);
            Accept(world.Issue(Raise(world,next)));
            Assert.IsFalse(first.Alive);
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id==World.CaliforniaStandard));
            Assert.AreEqual(12,world.Entities.Count(e=>e.Alive&&e.def.id==World.CaliforniaGrizzly));
            world.Tick(160.1f);
            Assert.That(world.Issue(Raise(world,point)).reason,Does.Contain("grizzly limit"));
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id==World.CaliforniaStandard));
        }

        [Test]
        public void FailedPopulationCheckKeepsTheFlagAndForgedDeploymentIsRejected()
        {
            var world=Mobilized();
            var point=ClearField(world);
            foreach(var house in world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="house").ToArray())
                world.Remove(house);
            for(int i=0;i<6;i++)world.Spawn(World.Californio,0,Town(world).position+new Vector2(3+i,8));
            Assert.That(world.Issue(Raise(world,point)).reason,Does.Contain("12 free population"));
            Assert.Zero(world.BearFlagCooldownRemaining(General(world)));
            Assert.IsFalse(world.Entities.Any(e=>e.Alive&&e.def.id==World.CaliforniaStandard));
            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            var general=snapshot.entities.Single(e=>e.definition==World.MexicanSurveyor);
            general.state.bearFlagReadyAt=snapshot.time+200;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,snapshot));
        }
    }
}
