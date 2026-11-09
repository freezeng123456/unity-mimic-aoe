using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ChineseBanner113Tests
    {
        private const string OldHan="banner_old_han", Standard="banner_standard", Mongolian="banner_mongolian",
            Forbidden="banner_forbidden";

        [Test]
        public void EveryFormationDeliversItsRosterAtItsOwnProducerAndAge()
        {
            var world=China(2,out var town);
            var academy=world.Spawn(World.WarAcademy,0,town.position+new Vector2(12,5));
            var castle=world.Spawn(World.ChineseCastle,0,town.position+new Vector2(-12,5));
            var state=world.Players[0];
            Assert.AreEqual(8,World.BannerArmies.Count);
            foreach(var banner in World.BannerArmies)
            {
                var site=banner.producer==World.WarAcademy?academy:castle;
                var other=site==academy?castle:academy;
                state.resources=banner.cost;
                state.age=banner.age-1;
                Assert.IsFalse(world.Issue(Train(site,banner.id)).accepted,banner.id);
                state.age=banner.age;
                Assert.IsFalse(world.Issue(Train(other,banner.id)).accepted,banner.id);
                Accept(world.Issue(Train(site,banner.id)));
                world.TickEconomy(banner.seconds);
                Assert.AreEqual(0,state.reservedPopulation,banner.id);
                Assert.AreEqual(new Cost(),state.resources,banner.id);
                foreach(var member in banner.units)Assert.AreEqual(member.count,Alive(world,member.unit),banner.id);
                foreach(var recruit in world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.kind==EntityKind.Unit))world.Remove(recruit);
            }
        }

        [Test]
        public void AnEntireBannerUsesOnePaidQueueSlotAndFollowsTheRally()
        {
            var world=China(1,out var town);
            var academy=world.Spawn(World.WarAcademy,0,town.position+new Vector2(12,5));
            var castle=world.Spawn(World.ChineseCastle,0,town.position+new Vector2(-12,5));
            var player=world.Players[0];
            var banner=World.GetBannerArmy(OldHan);
            Assert.IsFalse(world.Issue(Train(academy,OldHan)).accepted);
            player.age=2;
            Assert.IsFalse(world.Issue(Train(academy,"chu_ko_nu")).accepted);
            Assert.IsFalse(world.Issue(Train(castle,OldHan)).accepted);
            Assert.IsFalse(world.Issue(Train(academy,Forbidden)).accepted);
            Assert.AreEqual(int.MaxValue,world.MinimumTrainingAge(0,world.Rules.Entity("chu_ko_nu"),World.WarAcademy));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Rally,player=0,actors=new[]{academy.id},point=academy.position+new Vector2(12,5)}));

            var funds=player.resources;var spent=player.spent;
            int population=world.BannerArmyPopulation(OldHan);
            Accept(world.Issue(Train(academy,OldHan)));
            Assert.AreEqual(funds+banner.cost*-1,player.resources);
            Assert.AreEqual(spent+banner.cost,player.spent);
            Assert.AreEqual(population,player.reservedPopulation);
            Assert.AreEqual(1,academy.queue.Count);
            Assert.AreEqual(3,world.UnitCountIncludingProduction(0,"chu_ko_nu"));

            world.TickEconomy(banner.seconds-1);
            Assert.AreEqual(0,Alive(world,"chu_ko_nu"));
            Assert.AreEqual(0,Alive(world,"qiang_pikeman"));
            world.TickEconomy(1);
            Assert.AreEqual(3,Alive(world,"chu_ko_nu"));
            Assert.AreEqual(3,Alive(world,"qiang_pikeman"));
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(population,player.usedPopulation);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="BannerArmyTrained"&&e.entity==academy.id&&e.amount==6));
            foreach(var member in world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.kind==EntityKind.Unit))
                Assert.AreEqual(OrderKind.Move,member.orders.Peek().kind);
        }

        [Test]
        public void FullHousingRejectsTheBannerAndCancelOrLossReleaseReservedPopulation()
        {
            var world=China(3,out var town);
            var castle=world.Spawn(World.ChineseCastle,0,town.position+new Vector2(12,5));
            var banner=World.GetBannerArmy(Mongolian);
            var state=world.Players[0];
            int need=world.BannerArmyPopulation(Mongolian);
            int fillers=state.populationCap-need+1;
            for(int i=0;i<fillers;i++)world.Spawn("villager",0,town.position+new Vector2(-10,i));
            var funds=state.resources;
            Assert.IsFalse(world.Issue(Train(castle,Mongolian)).accepted);
            Assert.AreEqual(funds,state.resources);
            world.Remove(world.Entities.Last(e=>e.Alive&&e.def.id=="villager"));
            Accept(world.Issue(Train(castle,Mongolian)));
            Assert.AreEqual(need,state.reservedPopulation);
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,player=0,actors=new[]{castle.id},index=0}));
            Assert.AreEqual(0,state.reservedPopulation);
            Assert.AreEqual(funds,state.resources);
            Accept(world.Issue(Train(castle,Mongolian)));
            world.Remove(castle);
            Assert.AreEqual(0,state.reservedPopulation);
            Assert.AreEqual(funds+banner.cost*-1,state.resources);
            Assert.AreEqual(0,Alive(world,"hand_mortar"));
        }

        [Test]
        public void ABlockedMixedExitKeepsThePaidBannerAtomicAcrossSaveAndLan()
        {
            var world=China(2,out var town);
            var academy=world.Spawn(World.WarAcademy,0,town.position+new Vector2(12,5));
            var banner=World.GetBannerArmy(Standard);
            var state=world.Players[0];
            Accept(world.Issue(Train(academy,Standard)));
            int population=state.reservedPopulation;
            world.Navigation.SetTerrainBlocked(academy.position,15,true);
            world.TickEconomy(banner.seconds);
            Assert.AreEqual("Banner Army exit blocked",academy.status);
            Assert.AreEqual(population,state.reservedPopulation);
            Assert.AreEqual(0,Alive(world,"steppe_rider"));
            Assert.AreEqual(0,Alive(world,"chu_ko_nu"));

            var tracker=new LanQueueTracker();
            var replica=new LanReplica(world.Rules);
            var waiting=LanProjection.Full(world,"banners-match","banners-epoch",1,0,tracker.Capture(world));
            replica.Install(Wire("full",waiting));
            Assert.AreEqual(population,replica.World.Players[0].reservedPopulation);

            var snapshot=world.CaptureState();
            var row=snapshot.entities.Single(e=>e.state.id==academy.id);
            row.queue[0].paid=new Cost();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,snapshot));
            row.queue[0].paid=banner.cost;
            var restored=World.Restore(world.Rules,snapshot);
            restored.Navigation.SetTerrainBlocked(academy.position,15,false);
            restored.TickEconomy(.1f);
            Assert.AreEqual(0,restored.Players[0].reservedPopulation);
            Assert.AreEqual(3,Alive(restored,"chu_ko_nu"));
            Assert.AreEqual(2,Alive(restored,"steppe_rider"));

            world.Navigation.SetTerrainBlocked(academy.position,15,false);
            world.TickEconomy(.1f);
            var delivered=LanProjection.Full(world,"banners-match","banners-epoch",2,1,tracker.Capture(world));
            Assert.IsTrue(replica.Apply(Wire("delta",LanProjection.Delta(waiting,delivered,world.Events))),replica.Error);
            Assert.AreEqual(0,replica.World.Players[0].reservedPopulation);
            Assert.AreEqual(3,Alive(replica.World,"chu_ko_nu"));
            Assert.AreEqual(2,Alive(replica.World,"steppe_rider"));
        }

        [Test]
        public void SummerPalacePausesWaitsForHousingAndRepeatsForFree()
        {
            var world=China(2,out var town);
            var palace=world.Spawn(World.SummerPalace,0,town.position+new Vector2(12,5));
            var state=world.Players[0];var funds=state.resources;var xp=state.xp;
            int population=world.BannerArmyPopulation(OldHan);
            for(int i=0;i<state.populationCap-population+1;i++)world.Spawn("villager",0,town.position+new Vector2(-10,i));
            Assert.IsFalse(world.Issue(Mode(palace,Forbidden)).accepted);
            Assert.IsFalse(world.Issue(Train(palace,OldHan)).accepted);
            Accept(world.Issue(Mode(palace,OldHan)));
            var job=World.SummerPalaceBannerJob(palace);
            world.TickEconomy(40);
            Accept(world.Issue(Mode(palace,"")));
            Assert.IsTrue(World.SummerPalaceBannerPaused(palace));
            world.TickEconomy(200);
            Assert.AreEqual(40,job.elapsed);
            Accept(world.Issue(Mode(palace,OldHan)));
            Assert.AreEqual(40,job.elapsed);
            world.TickEconomy(job.duration);
            Assert.AreEqual("Summer Palace waiting for housing",palace.status);
            Assert.AreEqual(job.duration,job.elapsed);
            Assert.AreEqual(0,state.reservedPopulation);

            world.Remove(world.Entities.Last(e=>e.Alive&&e.def.id=="villager"));
            world.TickEconomy(.1f);
            Assert.AreEqual(0,job.elapsed);
            Assert.AreEqual(3,Alive(world,"qiang_pikeman"));
            Assert.AreEqual(3,Alive(world,"chu_ko_nu"));
            Assert.AreEqual(funds,state.resources);
            Assert.AreEqual(xp,state.xp);
            world.Spawn(World.ChineseVillage,0,town.position+new Vector2(0,18));
            world.TickEconomy(job.duration);
            Assert.AreEqual(6,Alive(world,"qiang_pikeman"));
            Assert.AreEqual(6,Alive(world,"chu_ko_nu"));
            Assert.AreEqual(2,world.Events.Count(e=>e.kind=="SummerPalaceBannerArrived"));
        }

        private static World China(int age,out EntityState town)
        {
            var world=new World(Catalog.Load(),314159,World.Chinese,"coast",5,MapTopology.Frontier);
            foreach(var actor in world.Entities.Where(e=>e.def.id!="town"))world.Remove(actor);
            world.Players[0].age=age;
            world.Players[0].resources=new Cost(2000,2000,2000);
            town=world.Entities.Single(e=>e.Alive&&e.def.id=="town"&&e.owner==0);
            world.Fog.Tick(world.Entities);
            return world;
        }

        private static int Alive(World world,string id)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==id);
        private static GameCommand Train(EntityState site,string item)=>new GameCommand{kind=CommandKind.Train,player=0,actors=new[]{site.id},item=item};
        private static GameCommand Mode(EntityState site,string item)=>new GameCommand{kind=CommandKind.SummerPalaceMode,player=0,actors=new[]{site.id},item=item};
        private static T Wire<T>(string kind,T value)=>LanWire.Body<T>(LanWire.Decode(LanWire.Encode(kind,value,"banners-match","banners-epoch")));
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
