using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class LandTraditionTests : TraditionScenario
    {
        [Test] public void TorpPlantsFiniteNeutralTimberOnlyAfterExhaustion()
        {
            var farm=Begin("swedish",new Vector2(43,88));
            w.Fog.Tick(w.Entities);
            foreach(var tree in w.Entities.Where(e=>e.def.id=="tree"&&Vector2.Distance(e.position,farm.position)<=8).ToArray())
                w.Remove(tree);
            int count=w.Entities.Count;
            float before=p.resources.food;
            Use(farm);
            var timber=w.Entities.Skip(count).Single(e=>e.def.id=="tree");
            Assert.AreEqual(-1,timber.owner);
            Assert.AreEqual(360,timber.remaining);
            Assert.AreEqual(before-85,p.resources.food);
            w.Fog.Tick(w.Entities);
            Assert.Greater(w.TorpIncomeRates(farm).wood,0);
            w.Time=p.tradition.readyAt;
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,farm)).accepted);
        }

        [Test] public void ShrineConvertsOnlyItsOwnClaimedAnimalsIntoExport()
        {
            var shrine=Begin("japanese",new Vector2(44,88));
            var animal=At("deer",shrine,5,0,-1);
            w.Fog.Tick(w.Entities);
            Use(shrine);
            int heads=w.ShrineAnimalCount(shrine);
            Assert.Greater(heads,0);
            float before=p.export;
            w.Tick(1);
            Assert.AreEqual(before+heads*.09f,p.export,.001);
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="PilgrimExport"&&e.entity==shrine.id));
            w.Remove(animal);
            Assert.AreEqual((heads-1)*.09f,w.PilgrimExport(shrine),.001);
        }

        [Test] public void SacredHerdGivesUpExperienceAndSharesOnePoolOfHealing()
        {
            var yard=Begin("indian",new Vector2(40,90));
            var cow=At(World.SacredCow,yard,5);
            At(World.SacredField,yard,10);
            var first=At(World.FlailElephant,yard,-6);
            var second=At(World.FlailElephant,yard,-10);
            first.hp=30;second.hp=60;
            Assert.Greater(w.SacredCowXpRate(cow),0);
            Use(yard);
            Assert.AreEqual(0,w.SacredCowXpRate(cow));
            w.Tick(1);
            Assert.AreEqual(35,first.hp,.001);Assert.AreEqual(60,second.hp,.001);
            w.Remove(yard);
            Assert.Greater(w.SacredCowXpRate(cow),0);
        }

        [Test] public void HerdFairRequiresMaturityAndAUniversityForInfluence()
        {
            var market=Begin("hausa",new Vector2(40,90));
            At(World.HausaUniversity,market,16);
            var left=At(World.HausaZebu,market,-5);var right=At(World.HausaZebu,market,5);
            left.hausaCattleAge=World.HausaMatureAge;
            right.hausaCattleAge=0;
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,market)).accepted);
            right.hausaCattleAge=World.HausaMatureAge*.5f;
            float before=p.influence;
            Use(market);
            Assert.AreEqual(before+60,p.influence,.001);
            Assert.IsTrue(left.Alive&&right.Alive);
            Assert.AreEqual(0,left.hausaCattleAge+right.hausaCattleAge);
        }

        [Test] public void DeepeningIsPaidOncePerVeinEvenIfTheMonasteryIsRebuilt()
        {
            var site=Begin("ethiopia",new Vector2(43,88));
            var mine=At("mine",site,0,0,-1);
            site.monasteryMine=mine.id;
            p.influence=200;mine.remaining=401;
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,site)).accepted);
            mine.remaining=300;
            Use(site);
            Assert.AreEqual(90,p.influence);
            Assert.AreEqual(840,mine.remaining);
            Restore();mine=w.Get(mine.id);
            w.Remove(w.Get(site.id));
            var replacement=At(World.MountainMonastery,mine,0);
            replacement.monasteryMine=mine.id;
            mine.remaining=320;p.influence=200;
            w.Time=p.tradition.readyAt;
            Assert.IsTrue(mine.deepShaft);
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,replacement)).accepted);
        }

        [Test] public void BrokenCanalImmediatelyDisconnectsTheOuterFarm()
        {
            var pump=Begin("aztec",new Vector2(35,87));
            var link=At(World.AztecChinampa,pump,12);
            var field=At(World.AztecChinampa,pump,24);
            float before=p.resources.wood;
            Use(pump);
            Assert.AreEqual(before-120,p.resources.wood);
            Assert.AreEqual(.5f,w.CanalFactor(pump));
            Assert.AreEqual(1.4f,w.CanalFactor(field),.001);
            w.Remove(link,1);
            Assert.AreEqual(1,w.CanalFactor(field));
            var work=w.Spawn(World.AztecChinampa,0,link.position,false);
            Assert.AreEqual(1,w.CanalFactor(field));
            w.Remove(work);
            At(World.AztecChinampa,pump,12);
            Assert.AreEqual(1.4f,w.CanalFactor(field),.001);
            w.Remove(pump,1);
            Assert.AreEqual(1,w.CanalFactor(field));
        }

        [Test] public void HarvestAtGrainEstateFundsARecoveringLancerAtTheRemountYard()
        {
            var yard=Begin("poland",new Vector2(42,88));
            var farm=At(World.PolishFolwark,yard,14);
            void Charter(EntityState site,FolwarkCharter charter)=>Accept(new GameCommand{
                kind=CommandKind.FolwarkCharter,actors=new[]{site.id},index=(int)charter});
            Charter(yard,FolwarkCharter.Remount);Charter(farm,FolwarkCharter.Grain);
            var worker=At(w.WorkerDefinition(0).id,farm,farm.def.width*.5f+1);
            var horse=At(World.PolishLancer,yard,-6);horse.hp=20;horse.polishChargeReadyAt=30;
            w.Fog.Tick(w.Entities);
            Use(yard);
            Order(worker,OrderKind.Gather,farm);
            w.TickEconomy(180);
            Order(worker,OrderKind.Stop);
            float stock=p.tradition.remounts;
            Assert.GreaterOrEqual(stock,45);
            w.Tick(1);
            Assert.AreEqual(130,horse.hp,.001);Assert.AreEqual(0,horse.polishChargeReadyAt);
            Assert.AreEqual(stock-45,p.tradition.remounts,.001);
            Charter(yard,FolwarkCharter.Grain);
            Assert.IsNull(w.TraditionSite(0));
        }
    }
}
