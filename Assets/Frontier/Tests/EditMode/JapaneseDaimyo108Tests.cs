using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class JapaneseDaimyo108Tests
    {
        [Test]
        public void ShogunateGrantsOneCommanderAndPaysToReplaceHim()
        {
            var world=Japan();
            var player=world.Players[0];
            player.age=2;
            player.resources=new Cost(15000,15000,15000);
            var town=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="town");
            var worker=world.Spawn("villager",0,new Vector2(37,25));
            for(int i=0;i<17;i++)world.Spawn("villager",0,new Vector2(25+i%6,15+i/6));
            world.Fog.Tick(world.Entities);

            CompleteShogunate(world,town,worker,new Vector2(42,25),3);
            var shogunate=world.Entities.Single(e=>e.Alive&&e.def.id=="shogunate");
            Assert.AreEqual(0,world.UnitCountIncludingProduction(0,World.Daimyo));
            Assert.IsTrue(player.rewards.Any(r=>r.unit==World.Daimyo),"The paid age reward awaits housing");
            StringAssert.Contains("already on the way",world.Issue(Train(shogunate,World.Daimyo)).reason);
            var cold=World.Restore(world.Rules,world.CaptureState());
            foreach(var state in new[]{world,cold})
            {
                state.Spawn(World.Shrine,0,new Vector2(36,13));
                Until(state,()=>state.UnitCountIncludingProduction(0,World.Daimyo)==1,2);
                Assert.IsFalse(state.Players[0].rewards.Any(r=>r.unit==World.Daimyo));
            }

            var daimyo=world.Entities.Single(e=>e.Alive&&e.def.id==World.Daimyo);
            player.age=4;
            CompleteShogunate(world,town,worker,new Vector2(42,34),5);
            Assert.AreEqual(1,world.UnitCountIncludingProduction(0,World.Daimyo));
            Assert.IsFalse(player.rewards.Any(r=>r.unit==World.Daimyo),"A later Shogunate must not enqueue a second commander");
            Assert.IsFalse(world.Issue(Train(shogunate,World.Daimyo)).accepted);

            world.Remove(daimyo,1);
            float coin=player.resources.coin;
            Accept(world.Issue(Train(shogunate,World.Daimyo)));
            Assert.AreEqual(coin-daimyo.def.cost.coin,player.resources.coin);
            Assert.AreEqual(daimyo.def.population,player.reservedPopulation);
            Assert.IsFalse(world.Issue(Train(shogunate,World.Daimyo)).accepted);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
            Until(world,()=>shogunate.queue.Count==0,80);
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id==World.Daimyo));
        }

        [Test]
        public void MobilePaidTrainingSpawnsAtTheFrontAndReleasesPopulationOnCancelOrLoss()
        {
            var world=Japan();
            var player=world.Players[0];
            player.age=3;
            player.resources=new Cost(3000,3000,3000);
            var commander=world.Spawn(World.Daimyo,0,new Vector2(40,25));
            var recruit=world.Rules.Entity("ashigaru");
            Assert.IsFalse(world.Issue(Train(commander,"villager")).accepted);
            Assert.IsFalse(world.Issue(Train(commander,"cannon")).accepted);
            Accept(world.Issue(Train(commander,recruit.id,2)));
            Assert.AreEqual(recruit.cost*2,commander.queue.Single().paid);
            Assert.AreEqual(recruit.population*2,player.reservedPopulation);

            Vector2 origin=commander.position,destination=new Vector2(60,25);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{commander.id},order=OrderKind.Move,point=destination}));
            Until(world,()=>Vector2.Distance(commander.position,destination)<1,12);
            Assert.Greater(Vector2.Distance(commander.position,origin),18);
            var saved=world.CaptureState();
            var tampered=SnapshotCodec.Clone(saved);
            tampered.entities.Single(e=>e.state.id==commander.id).queue[0].paid=new Cost();
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,tampered));
            var cold=World.Restore(world.Rules,saved);
            var coldCommander=cold.Get(commander.id);
            Until(cold,()=>coldCommander.queue.Count==0,35);
            var troops=cold.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==recruit.id).ToArray();
            Assert.AreEqual(2,troops.Length);
            Assert.AreEqual(0,cold.Players[0].reservedPopulation);
            Assert.IsTrue(troops.All(unit=>Vector2.Distance(unit.position,coldCommander.position)<6&&unit.orders.Count==0));

            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{commander.id},index=0}));
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(recruit.cost*2,player.refunded);
            Accept(world.Issue(Train(commander,recruit.id,2)));
            var paid=player.resources;
            world.Remove(commander,1);
            Assert.AreEqual(0,player.reservedPopulation);
            Assert.AreEqual(paid,player.resources);
        }

        [Test]
        public void AuraChangesRealCombatDamageForNearbyOwnLandMilitary()
        {
            var world=Japan();
            world.Players[0].age=3;
            var commander=world.Spawn(World.Daimyo,0,new Vector2(35,25));
            var nearby=world.Spawn("ashigaru",0,new Vector2(40,25));
            var outside=world.Spawn("ashigaru",0,new Vector2(68,25));
            var target=world.Spawn("villager",1,new Vector2(48,25));
            var distantTarget=world.Spawn("villager",1,new Vector2(76,25));
            var worker=world.Spawn("villager",0,new Vector2(39,21));
            world.Fog.Tick(world.Entities);
            Assert.AreEqual(World.DaimyoAuraBonus,world.DaimyoAttackBonus(nearby));
            foreach(var unit in new[]{commander,outside,target,worker})Assert.AreEqual(0,world.DaimyoAttackBonus(unit));
            Attack(nearby,target);
            Attack(outside,distantTarget);
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==nearby.id&&e.target==target.id)&&
                world.Events.Any(e=>e.kind=="Damage"&&e.entity==outside.id&&e.target==distantTarget.id),10);
            float buffed=world.Events.First(e=>e.kind=="Damage"&&e.entity==nearby.id).amount;
            float baseDamage=world.Events.First(e=>e.kind=="Damage"&&e.entity==outside.id).amount;
            Assert.AreEqual(baseDamage*(1+World.DaimyoAuraBonus),buffed,.001f);
            world.Remove(commander,1);
            Assert.AreEqual(0,world.DaimyoAttackBonus(nearby));

            void Attack(EntityState unit,EntityState enemy)
            {
                Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{unit.id},order=OrderKind.Attack,target=enemy.id}));
            }
        }

        private static void CompleteShogunate(World world,EntityState town,EntityState worker,Vector2 site,int age)
        {
            var choice=world.AgeChoices(0,age).Single(route=>route.wonder=="shogunate");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id,worker.id},
                choice=choice.id,point=site}));
            Until(world,()=>world.Players[0].age==age,140);
        }

        private static World Japan()
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"france",5,MapTopology.Frontier);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town"))world.Remove(entity);
            return world;
        }

        private static GameCommand Train(EntityState producer,string unit,int count=1)=>
            new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{producer.id},item=unit,count=count};

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static void Until(World world,Func<bool> predicate,int seconds)
        {
            for(int tick=0;tick<seconds*10&&!predicate();tick++)world.Tick();
            Assert.IsTrue(predicate(),"Expected simulation state within "+seconds+" seconds");
        }
    }
}
