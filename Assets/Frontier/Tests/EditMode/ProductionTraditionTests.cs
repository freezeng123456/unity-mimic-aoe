using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ProductionTraditionTests : TraditionScenario
    {
        void Train(EntityState site,string id)=>
            Accept(new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=id});

        [TestCase(3,false,"azap")] [TestCase(4,true,"janissary")]
        [TestCase(5,false,"janissary")] [TestCase(5,true,World.NizamFusilier)]
        public void SchoolReplacesOneActualWorkerCycleAndRespectsReform(int age,bool reform,string recruit)
        {
            var mosque=Begin("ottoman");p.age=age;
            if(reform)p.technologies.Add(World.NewOrderInfantryTechnology);
            Assert.IsTrue(w.EntityAvailable(0,w.Rules.Entity(recruit)));
            var period=w.AutoRecruitInterval(0);
            var workers=w.Entities.Count(e=>e.owner==0&&e.Worker);
            At("house",mosque,10);
            Use(mosque);
            Assert.AreEqual(recruit,w.AutoRecruitUnit(0).id);
            Assert.AreEqual(period*1.35f,w.AutoRecruitInterval(0),.001);
            var first=w.Entities.Count;
            w.TickEconomy(period);
            Assert.IsFalse(w.Entities.Skip(first).Any(e=>e.owner==0&&e.def.id==recruit));
            w.TickEconomy(period*.36f);
            Assert.AreEqual(1,w.Entities.Skip(first).Count(e=>e.owner==0&&e.def.id==recruit));
            Assert.AreEqual(workers,w.Entities.Count(e=>e.owner==0&&e.Worker));
            w.Remove(mosque,1);
            Assert.AreEqual("yoruk",w.AutoRecruitUnit(0).id);
        }

        [Test] public void WorkshopBorrowsRealManufacturingLaborAndStopsWhenThereIsNoFoundation()
        {
            var shop=Begin("highland");w.ApplyTechnology(0,"highland_standard_jigs");p.prefabCharges=1;
            var worker=At("villager",shop,shop.def.width*.5f+1);
            w.Fog.Tick(w.Entities);
            Order(worker,OrderKind.Manufacture,shop);
            Accept(new GameCommand{kind=CommandKind.Manufacture,actors=new[]{shop.id},item="construction_prefab"});
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,shop)).accepted);
            var target=w.Spawn("tower",0,shop.position+Vector2.right*14,false);
            float progress=target.construction;
            Use(shop);
            Assert.AreEqual(0,p.prefabCharges);
            w.TickEconomy(1);
            Assert.Greater(target.construction,progress);
            Assert.AreEqual(0,shop.queue[0].elapsed);
            w.Remove(target);
            w.TickEconomy(1);
            Assert.Greater(shop.queue[0].elapsed,0);
        }

        [TestCase(false)] [TestCase(true)]
        public void SettlersTravelToTheChosenTownAndCoastalArrivalsBringWood(bool port)
        {
            var colony=Begin("portuguese",new Vector2(65,32));
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,town)).accepted);
            if(port)At("dock",colony,14);
            Use(colony);
            Train(town,w.WorkerDefinition(0).id);
            int first=w.Entities.Count;
            float wood=p.resources.wood;
            w.TickEconomy(50);
            var worker=w.Entities.Skip(first).Single(e=>e.Worker&&e.owner==0);
            Assert.Less(Vector2.Distance(colony.position,worker.position),12);
            Assert.AreEqual(wood+(port?30:0),p.resources.wood,.001);
        }

        [Test] public void WinterTrainingPreservesGarrisonIdentityPopulationAndWounds()
        {
            var block=Begin("russia");var guard=At(World.Strelet,block,5);
            guard.hp=w.MaxHp(guard)*.4f;
            w.Tick();Order(guard,OrderKind.Garrison,block);
            Until(()=>guard.garrisonedIn!=0,100);
            var before=p.resources;int people=p.usedPopulation;
            Use(block);
            Assert.AreEqual(World.RussianMusketeer,guard.def.id);
            Assert.AreEqual(before.food-20,p.resources.food,.001);
            Assert.AreEqual(before.coin-18,p.resources.coin,.001);
            Assert.AreEqual(people,p.usedPopulation);
            Restore();guard=w.Get(guard.id);
            Assert.AreEqual(World.RussianMusketeer,guard.def.id);
            Assert.AreEqual(.4f,guard.hp/w.MaxHp(guard),.001);
            Assert.AreEqual(block.id,guard.garrisonedIn);
            Assert.Contains(guard.id,w.Get(block.id).occupants);
        }

        [Test] public void BannerBonusRequiresACompletedDifferentPaidRosterInTheVillageDistrict()
        {
            var village=Begin("chinese",new Vector2(42,24));
            var academy=At(World.WarAcademy,village,12);
            var remote=At(World.WarAcademy,village,24);
            At("village",village,0,12);At("village",village,0,23);
            Use(village);
            const string first="banner_old_han",second="banner_standard";
            Train(academy,first);w.TickEconomy(World.GetBannerArmy(first).seconds);
            Assert.AreEqual(first,p.tradition.lastBanner);
            Assert.AreEqual(1,w.BannerRotationRate(academy,first));
            Assert.AreEqual(1,w.BannerRotationRate(remote,second));
            Assert.AreEqual(1.5f,w.BannerRotationRate(academy,second));
            Train(academy,second);w.TickEconomy(World.GetBannerArmy(second).seconds*.7f);
            Assert.AreEqual(second,p.tradition.lastBanner);
            Assert.IsEmpty(academy.queue);
        }

        [Test] public void FullRanchKeepsOneCalfInReserveAndPaysOnlyExcessFood()
        {
            var ranch=Begin("mexico");
            int Cows()=>w.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.BeefCattle);
            int limit=w.UnitLimit(0,w.Rules.Entity(World.BeefCattle));
            Assert.AreEqual(6,limit);
            while(Cows()<limit)At(World.BeefCattle,ranch,13,Cows());
            Use(ranch);
            var rate=w.MexicanHaciendaFoodRate(ranch);
            Assert.Greater(rate,0);
            float before=p.resources.food;
            w.TickEconomy(84/rate);
            Assert.AreEqual(84,p.tradition.fodder,.002);
            Assert.AreEqual(before,p.resources.food,.002);
            w.TickEconomy(5/rate);
            Assert.AreEqual(85,p.tradition.fodder);
            Assert.AreEqual(before+4,p.resources.food,.002);
            Assert.AreEqual(limit,Cows());
            w.Remove(w.Entities.First(e=>e.owner==0&&e.Alive&&e.def.id==World.BeefCattle));
            w.TickEconomy(1/rate);
            Assert.AreEqual(limit,Cows());
            Assert.AreEqual(1,p.tradition.fodder,.002);
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="HaciendaCalf"));
        }
    }
}
