using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class LakotaCeremonyTests
    {
        [Test]
        public void OnePaidPlazaAcceptsOnlyTenVillagersAndReleasesThemOnDestruction()
        {
            var world=NewWorld();
            var worker=world.Entities.First(entity=>entity.owner==0&&entity.Worker);
            var point=FindOpenPlazaPoint(world);
            var before=world.Players[0].resources;
            var cost=world.Rules.Entity(World.LakotaCommunityPlaza).cost;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{worker.id},item=World.LakotaCommunityPlaza,point=point}));
            Assert.AreEqual(before+cost*-1,world.Players[0].resources);
            var plaza=world.Entities.Single(entity=>entity.def.id==World.LakotaCommunityPlaza);
            Assert.AreEqual("Community Plaza limit reached",world.CanBuild(0,World.LakotaCommunityPlaza,point+Vector2.right*6));
            Until(world,()=>plaza.Complete,125);
            var chief=world.Entities.Single(entity=>entity.def.id==World.LakotaWarChief);
            Assert.IsFalse(Assign(world,plaza,chief).accepted);
            var villagers=new EntityState[World.LakotaCeremonyCapacity+1];
            for(int i=0;i<villagers.Length;i++)villagers[i]=SpawnAttendee(world,plaza,i);
            Accept(Assign(world,plaza,villagers));
            Tick(world,3);
            Assert.AreEqual(World.LakotaCeremonyCapacity,world.LakotaCeremonyWorkers(plaza));
            Assert.AreEqual(1,villagers.Count(villager=>villager.garrisonedIn==0));
            world.Remove(plaza);
            Assert.IsTrue(villagers.All(villager=>villager.Alive&&villager.garrisonedIn==0));
            Assert.IsEmpty(plaza.occupants);
        }

        [Test]
        public void GiftPaysOnlyForRealParticipationAndRetainsPartialReceiptAcrossRestore()
        {
            var world=NewWorld();
            var plaza=SpawnPlaza(world);
            var first=SpawnAttendee(world,plaza,0);
            var second=SpawnAttendee(world,plaza,1);
            Accept(SetMode(world,plaza,LakotaCeremonyMode.Gift));
            float before=world.Players[0].xp;
            Tick(world,10);
            Assert.AreEqual(before,world.Players[0].xp);
            Accept(Assign(world,plaza,first,second));
            Tick(world,5);
            Assert.AreEqual(2,world.LakotaCeremonyWorkers(plaza));
            Assert.AreEqual(.2f,plaza.lakotaGiftXp,.001f);
            Assert.AreEqual(before,world.Players[0].xp);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Tick(world,5);Tick(restored,5);
            Assert.AreEqual(before+.4f,world.Players[0].xp,.001f);
            Assert.AreEqual(world.Players[0].xp,restored.Players[0].xp,.001f);
            var receipt=restored.Events.Single(ev=>ev.kind=="Experience"&&ev.message=="Gift Ceremony");
            Assert.AreEqual(.4f,receipt.amount,.001f);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ungarrison,actors=new[]{plaza.id}}));
            Assert.AreEqual(0,world.LakotaCeremonyWorkers(plaza));
            Tick(world,20);
            Assert.AreEqual(before+.4f,world.Players[0].xp,.001f);
        }

        [Test]
        public void HarvestSpeedsAnExistingPaidMilitaryQueueButNeverSettlerProduction()
        {
            var world=NewWorld();
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(1400,1400,1400);
            var plaza=SpawnPlaza(world);
            var corral=world.Spawn(World.LakotaCorral,0,new Vector2(43,23));
            var town=world.Entities.Single(entity=>entity.owner==0&&entity.def.id=="town");
            var before=world.Players[0].resources;
            var rider=world.Rules.Entity(World.LakotaBowRider);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{corral.id},item=rider.id}));
            Assert.AreEqual(before+world.UnitCost(0,rider)*-1,world.Players[0].resources);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{town.id},item="villager"}));
            var military=corral.queue[0];
            var civilian=town.queue[0];
            var originalDuration=military.duration;
            Accept(SetMode(world,plaza,LakotaCeremonyMode.Harvest));
            Tick(world,10);
            Assert.AreEqual(1,military.elapsed,.001f);
            Accept(Assign(world,plaza,SpawnAttendee(world,plaza,0),SpawnAttendee(world,plaza,1)));
            Tick(world,10);
            Assert.AreEqual(2.08f,military.elapsed,.001f);
            Assert.AreEqual(2,civilian.elapsed,.001f);
            Assert.AreEqual(originalDuration,military.duration);
            Accept(SetMode(world,plaza,LakotaCeremonyMode.Gift));
            Tick(world,10);
            Assert.AreEqual(3.08f,military.elapsed,.001f);
            Assert.AreEqual(3,civilian.elapsed,.001f);
        }

        [Test]
        public void RestoreRejectsForgedParticipantAndUnknownCeremony()
        {
            var world=NewWorld();
            var plaza=SpawnPlaza(world);
            var worker=SpawnAttendee(world,plaza,0);
            Accept(Assign(world,plaza,worker));
            Tick(world,1);
            var saved=SnapshotCodec.Clone(world.CaptureState());
            saved.entities.Single(entity=>entity.state.id==plaza.id).state.lakotaCeremony=(LakotaCeremonyMode)99;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,saved));
            saved=SnapshotCodec.Clone(world.CaptureState());
            saved.entities.Single(entity=>entity.state.id==worker.id).state.garrisonedIn=0;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,saved));
        }

        private static World NewWorld()=>new World(Catalog.Load(),314159,World.Lakota,"france",5);
        private static EntityState SpawnPlaza(World world)=>world.Spawn(World.LakotaCommunityPlaza,0,FindOpenPlazaPoint(world));

        private static Vector2 FindOpenPlazaPoint(World world)
        {
            var home=world.OpeningTownPosition(0);
            return Enumerable.Range(6,13).SelectMany(y=>Enumerable.Range(-13,27).Select(x=>home+new Vector2(x,y)))
                .First(point=>world.CanBuild(0,World.LakotaCommunityPlaza,point)=="");
        }

        private static EntityState SpawnAttendee(World world,EntityState plaza,int index)
        {
            float angle=index*Mathf.PI/6;
            var edge=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*3.25f;
            return world.Spawn("villager",0,plaza.position+edge);
        }

        private static CommandResult Assign(World world,EntityState plaza,params EntityState[] people)=>world.Issue(new GameCommand
        {player=0,kind=CommandKind.Order,order=OrderKind.Garrison,actors=people.Select(person=>person.id).ToArray(),target=plaza.id});

        private static CommandResult SetMode(World world,EntityState plaza,LakotaCeremonyMode mode)=>world.Issue(new GameCommand
        {player=0,kind=CommandKind.LakotaCeremony,actors=new[]{plaza.id},index=(int)mode});

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Tick(World world,int count){for(int i=0;i<count;i++)world.Tick(.1f);}
        private static void Until(World world,Func<bool> complete,int seconds)
        {
            for(int i=0;i<seconds*10&&!complete();i++)world.Tick(.1f);
            Assert.IsTrue(complete());
        }
    }
}
