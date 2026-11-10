using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class EthiopianMonastery122Tests
    {
        [Test]
        public void MonasteryClaimsOneExistingMineAndDividesExactlyItsRemainingStock()
        {
            var world=Opening();
            var owner=world.Players[0];
            var worker=Worker(world);
            var mine=BuildableMine(world);
            float opening=mine.remaining;
            var monastery=BuildMonastery(world,worker,mine);
            Assert.AreEqual(opening,mine.remaining);
            Assert.AreEqual(mine.id,world.MonasteryMine(monastery).id);
            Assert.IsNotEmpty(world.CanBuild(0,World.MountainMonastery,mine.position));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Rally,actors=new[]{town.id},target=monastery.id}));
            Assert.AreEqual(mine.id,town.rallyTarget);
            var outsider=world.Spawn("villager",1,mine.position+new Vector2(5,0));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(1,mine));
            Assert.IsFalse(world.CanGather(outsider,mine));
            // Check hostile access independently of movement/combat on the mining rim.
            world.Remove(outsider);

            float coin=owner.resources.coin;
            Accept(world.Issue(Gather(worker,monastery)));
            Assert.AreEqual(mine.id,worker.orders.Peek().target);
            Until(world,()=>owner.influence>=1,40);
            Assert.AreEqual(owner.influence,owner.resources.coin-coin,.01f);
            Assert.AreEqual(opening-mine.remaining,owner.influence+owner.resources.coin-coin,.08f);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.EthiopianMonasteryMode,actors=new[]{monastery.id},index=2}));
            coin=owner.resources.coin;
            var state=world.CaptureState();
            var bad=SnapshotCodec.Clone(state);
            bad.entities.Single(e=>e.state.id==monastery.id).state.monasteryMine=outsider.id;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,bad));
            world=World.Restore(world.Rules,state);
            owner=world.Players[0];mine=world.Get(mine.id);monastery=world.Get(monastery.id);
            float influence=owner.influence, stock=mine.remaining;
            Tick(world,3);
            Assert.Greater(owner.influence,influence);
            Assert.AreEqual(coin,owner.resources.coin);
            Assert.AreEqual(stock-mine.remaining,owner.influence-influence,.05f);
            Assert.AreEqual(2,monastery.monasteryMode);

            stock=mine.remaining;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Demolish,actors=new[]{monastery.id}}));
            Assert.IsNull(world.MonasteryAtMine(mine.id));
            Assert.AreEqual(stock,mine.remaining);
            Assert.IsTrue(world.CanGather(world.Get(worker.id),mine));
        }

        [Test]
        public void AbunUsesOrdinaryTrainingCanGatherAndThenHeal()
        {
            var world=Opening();
            var mine=BuildableMine(world);
            var monastery=BuildMonastery(world,Worker(world),mine);
            var owner=world.Players[0];
            var cost=world.Rules.Entity(World.Abun).cost;
            var before=owner.resources;
            Accept(world.Issue(Train(monastery,World.Abun)));
            Assert.AreEqual(before+cost*-1,owner.resources);
            Until(world,()=>monastery.queue.Count==0,45);
            var abun=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.Abun);
            Assert.IsTrue(world.CanHeal(abun));
            Assert.IsTrue(world.CanGather(abun,monastery));
            Accept(world.Issue(Gather(abun,monastery)));
            Until(world,()=>owner.influence>.25f,20);
            var worker=Worker(world);
            world.ApplyDamage(worker,20,DamageKind.Melee,1);
            float hp=worker.hp;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Heal,
                actors=new[]{abun.id},target=worker.id}));
            Until(world,()=>worker.hp>hp,30);
            Assert.IsTrue(world.Events.Any(e=>e.hasHealing&&e.entity==abun.id&&e.target==worker.id));
        }

        [Test]
        public void DepletedMineStopsOutputButRetainsTheMonasteryAndItsInfluenceResearch()
        {
            var world=Opening();var owner=world.Players[0];owner.age=2;
            var worker=Worker(world);var mine=BuildableMine(world);
            var monastery=BuildMonastery(world,worker,mine);
            mine.remaining=.1f;
            Accept(world.Issue(Gather(worker,monastery)));
            Until(world,()=>!mine.Alive,40);
            Assert.IsTrue(monastery.Alive&&monastery.Complete);
            Assert.IsFalse(world.CanGather(worker,monastery));
            Assert.IsNotEmpty(world.CanBuild(0,World.MountainMonastery,mine.position));

            var research=new GameCommand{player=0,kind=CommandKind.Research,actors=new[]{monastery.id},item=World.EthiopianMiningHymns};
            owner.influence=109;
            Assert.IsFalse(world.Issue(research).accepted);
            owner.influence=110;
            var cash=owner.resources;
            Accept(world.Issue(research));
            Assert.AreEqual(0,owner.influence);
            Assert.AreEqual(cash,owner.resources);
            Assert.AreEqual(110,monastery.queue.Single().paidInfluence);
            var cold=World.Restore(world.Rules,world.CaptureState());
            var restored=cold.Get(monastery.id);
            Accept(cold.Issue(new GameCommand{player=0,kind=CommandKind.CancelQueue,actors=new[]{restored.id}}));
            Assert.AreEqual(110,cold.Players[0].influence);
            Accept(cold.Issue(research));
            Until(cold,()=>restored.queue.Count==0,world.Rules.Tech(World.EthiopianMiningHymns).time+2);
            Assert.IsTrue(cold.Players[0].technologies.Contains(World.EthiopianMiningHymns));
        }

        [TestCase("ethiopian_jesuit_alliance_3",World.EthiopianPortugueseMusketeer,World.EthiopianSomaliJavelin,140)]
        [TestCase("ethiopian_somali_alliance_3",World.EthiopianSomaliJavelin,World.EthiopianPortugueseMusketeer,115)]
        public void AllianceChoiceGatesThePalaceAndSpendsExactInfluence(string route,string recruit,string other,int price)
        {
            var world=Opening();var owner=world.Players[0];owner.age=2;owner.resources=new Cost(4000,2000,2000);owner.influence=price;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=route}));
            Until(world,()=>owner.age==3,125);
            var palace=world.Spawn(World.EthiopianPalace,0,town.position+new Vector2(14,2));
            Assert.IsFalse(world.Issue(Train(palace,other)).accepted);
            var cash=owner.resources;
            Accept(world.Issue(Train(palace,recruit)));
            Assert.AreEqual(0,owner.influence);
            Assert.AreEqual(cash,owner.resources);
            var cold=World.Restore(world.Rules,world.CaptureState());
            palace=cold.Get(palace.id);
            Assert.AreEqual(price,palace.queue.Single().paidInfluence);
            Until(cold,()=>palace.queue.Count==0,45);
            Assert.AreEqual(1,cold.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==recruit));
        }

        static World Opening()=>new World(Catalog.Load(),314159,World.Ethiopian,"france",5,MapTopology.Frontier);
        static EntityState Worker(World world)=>world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
        static EntityState BuildableMine(World world)=>world.Entities.First(e=>e.def.id=="mine"&&world.CanBuild(0,World.MountainMonastery,e.position)=="");
        static EntityState BuildMonastery(World world,EntityState worker,EntityState mine)
        {
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,item=World.MountainMonastery,
                actors=new[]{worker.id},point=mine.position+Vector2.right*2}));
            var monastery=world.MonasteryAtMine(mine.id);
            Assert.IsNotNull(monastery);
            Assert.AreEqual(new Cost(0,150,0),monastery.paidConstruction);
            Until(world,()=>monastery.Complete,100);
            return monastery;
        }
        static GameCommand Gather(EntityState actor,EntityState site)=>new GameCommand{player=0,kind=CommandKind.Order,
            order=OrderKind.Gather,actors=new[]{actor.id},target=site.id,point=site.position};
        static GameCommand Train(EntityState site,string item)=>new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{site.id},item=item};
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static void Tick(World world,float seconds){for(int i=0;i<Mathf.CeilToInt(seconds*10);i++)world.Tick(.1f);}
        static void Until(World world,Func<bool> condition,float seconds)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*10)&&!condition();i++)world.Tick(.1f);
            Assert.IsTrue(condition(),"Did not reach condition at "+world.Time);
        }
    }
}
