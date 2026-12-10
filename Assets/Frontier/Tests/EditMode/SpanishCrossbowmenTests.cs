using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SpanishCrossbowmenTests
    {
        [Test]
        public void SpanishBarracksTakesPaymentAndTrainsOnceCommerceIsReached()
        {
            var world=Opening();
            var barracks=Barracks(world);
            var player=world.Players[0];
            player.resources=new Cost(40,40,0);
            Assert.IsFalse(world.Issue(Train(barracks)).accepted);
            Assert.AreEqual(new Cost(40,40,0),player.resources);
            player.age=2;
            world.Players[1].age=2;
            Assert.IsFalse(world.Issue(Train(Barracks(world,1),1)).accepted);
            Accept(world.Issue(Train(barracks)));
            var order=barracks.queue.Single();
            Assert.AreEqual(new Cost(40,40,0),order.paid);
            Assert.AreEqual(1,order.population);
            Assert.AreEqual(27,order.duration);
            Assert.AreEqual(new Cost(),player.resources);
            Advance(world,()=>Crossbows(world)==1,28);
            var recruited=world.Events.Single(e=>e.kind=="UnitTrained"&&e.message==World.SpanishCrossbowman);
            TestContext.WriteLine($"CROSSBOW_PAID food=40 wood=40 trained={recruited.time:F1}s");
        }

        [Test]
        public void BoltsCounterHeavyInfantryAndRangedCavalryButLoseDamageAgainstHeavyCavalry()
        {
            float infantry=FirstHit("musketeer");
            float heavyCavalry=FirstHit("hussar");
            float rangedCavalry=FirstHit("dragoon");
            Assert.AreEqual(20,infantry,.001f);
            Assert.AreEqual(9.6f,heavyCavalry,.001f);
            Assert.AreEqual(24,rangedCavalry,.001f);
            TestContext.WriteLine($"CROSSBOW_DAMAGE musketeer={infantry:F1} hussar={heavyCavalry:F1} dragoon={rangedCavalry:F1}");
        }

        [Test]
        public void AdventurerDeliversEightThenBarracksAndTercioDrillImproveTheFieldedUnit()
        {
            var world=Opening();
            var player=world.Players[0];
            player.age=2;
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(world.Rules,World.Spanish,"technology"));
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var barracks=Barracks(world);
            var research=new GameCommand{player=0,kind=CommandKind.Research,actors=new[]{barracks.id},item=World.SpanishVeteranCrossbowmen};
            Assert.IsFalse(world.Issue(research).accepted);
            player.resources=world.AgeCommitmentCost(0,3)+new Cost(0,200,200);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=World.SpanishAdventurer}));
            Assert.AreEqual(world.Rules.Age(3).cost,town.queue.Single().paid);
            Advance(world,()=>player.age==3,111);
            Assert.AreEqual(8,Crossbows(world));
            var first=world.Entities.First(e=>e.owner==0&&e.def.id==World.SpanishCrossbowman);
            Assert.AreEqual(100,world.MaxHp(first));
            Accept(world.Issue(research));
            Assert.AreEqual(new Cost(0,200,200),barracks.queue.Single().paid);
            Advance(world,()=>player.technologies.Contains(World.SpanishVeteranCrossbowmen),41);
            Assert.AreEqual(120,world.MaxHp(first),.001f);
            Assert.AreEqual(24,FirstHit("musketeer",World.SpanishVeteranCrossbowmen),.001f);
            Ship(world,"card_spanish_tercio_drill");
            Advance(world,()=>player.technologies.Contains("spanish_tercio_drill"),38);
            Assert.AreEqual(138,world.MaxHp(first),.001f);
            Assert.AreEqual(26,FirstHit("musketeer",World.SpanishVeteranCrossbowmen,"spanish_tercio_drill"),.001f);
            player.resources=new Cost(40,40,0);
            Accept(world.Issue(Train(barracks)));
            Advance(world,()=>Crossbows(world)==9,28);
            Assert.IsTrue(world.Entities.Where(e=>e.owner==0&&e.def.id==World.SpanishCrossbowman)
                .All(e=>Mathf.Abs(world.MaxHp(e)-138)<.001f));
            TestContext.WriteLine("CROSSBOW_FORTRESS reward=8 veteran=120hp drill=138hp upgraded_new=1");
        }

        [Test]
        public void ReconquistaCountsEnemyKillsOfCrossbowsAndPreservesOldSaves()
        {
            var world=Opening();
            world.Players[0].age=2;
            var home=world.OpeningTownPosition(0)+Vector2.up*6;
            for(int i=0;i<3;i++)
                world.ApplyDamage(world.Spawn(World.SpanishCrossbowman,0,home),1000,DamageKind.Ranged,1);
            world.Remove(world.Spawn(World.SpanishCrossbowman,0,home),0);
            Ship(world,World.SpanishReconquistaCard);
            Assert.AreEqual(1,world.Players[0].shipments.Single().quotedUnits);
            Advance(world,()=>world.HasSpanishReconquista(0),40);
            Assert.AreEqual(1,world.UnitCountIncludingProduction(0,World.SpanishConquistador));
            var saved=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.AreEqual(3,saved.Players[0].spanishReconquistaLosses);

            var old=Opening(CatalogBeforeSpanishCrossbowmen(Catalog.Load()));
            var restored=World.Restore(Catalog.Load(),SnapshotCodec.Clone(old.CaptureState()));
            CollectionAssert.AreEqual(old.Players[0].deck,restored.Players[0].deck);
            Assert.IsFalse(old.AgeChoices(0,3).Any(choice=>choice.id==World.SpanishAdventurer));
            Assert.IsNotNull(restored.Rules.Entity(World.SpanishCrossbowman));
            TestContext.WriteLine("CROSSBOW_RECONQUISTA enemy_losses=3 friendly_losses_ignored=1 riders=1");
        }

        [Test]
        public void SpanishAgePlanChoosesAdventurerAgainstObservedHeavyInfantry()
        {
            var world=Opening();
            world.Players[0].age=2;
            var plan=new AiAgePlan(world,0);
            Assert.AreEqual(World.SpanishAdventurer,plan.ChooseBranch(true,enemyHeavyInfantry:true));
            Assert.AreEqual("spanish_lancer_captain_3",plan.ChooseBranch(true));
            Assert.AreEqual("spanish_bishop_3",plan.ChooseBranch(false));
        }

        [Test]
        public void StandardAiPaysForCrossbowsFromTheNormalSpanishFrenchOpening()
        {
            var world=Opening();
            var simulation=new MatchSimulation(world,0,1);
            SimEvent trained=null;
            for(int step=0;step<9500&&!world.IsMatchEnded;step++)
            {
                simulation.Step();
                if(step%10!=0)continue;
                trained=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="UnitTrained"&&e.message==World.SpanishCrossbowman);
                if(trained!=null)break;
            }
            var queued=world.Events.FirstOrDefault(e=>e.player==0&&e.kind=="ProductionQueued"&&e.message.StartsWith(World.SpanishCrossbowman));
            Assert.IsNotNull(queued,"No normal training order by "+world.Time);
            Assert.IsNotNull(trained,"No crossbowman completed by "+world.Time);
            Assert.AreEqual(27,trained.time-queued.time,.12f);
            TestContext.WriteLine($"CROSSBOW_NATURAL queued={queued.time:F1}s first_trained={trained.time:F1}s");
        }

        internal static RuleCatalog CatalogBeforeSpanishCrossbowmen(RuleCatalog rules)
        {
            var older=SpanishPapalGuardTests.CatalogBeforeSpanishPapalGuard(rules);
            older.entities=older.entities.Where(e=>e.id!=World.SpanishCrossbowman).ToArray();
            older.techs=older.techs.Where(t=>t.id!=World.SpanishVeteranCrossbowmen).ToArray();
            older.ageChoices=older.ageChoices.Where(a=>a.id!=World.SpanishAdventurer).ToArray();
            var reconquista=older.Tech(World.SpanishReconquista);
            reconquista.description=older.Card(World.SpanishReconquistaCard).description=
                "For every 3 Pikemen or Rodeleros lost to enemies, receive one mounted arquebusier, up to 10. Unlocks the Recruitment Mission even with no losses.";
            var tercio=older.Tech("spanish_tercio_drill");
            tercio.units=new[]{"pike","rodelero"};
            tercio.description=older.Card("card_spanish_tercio_drill").description=
                "Pikemen and Rodeleros gain 18% base health and 10% base attack.";
            return older;
        }

        private static float FirstHit(string opponent,params string[] upgrades)
        {
            var world=Opening();
            var crossbow=world.Spawn(World.SpanishCrossbowman,0,new Vector2(53,43));
            var target=world.Spawn(opponent,1,new Vector2(65,43));
            target.hold=true;
            target.attackReadyAt=1000;
            foreach(var tech in upgrades)world.ApplyTechnology(0,tech);
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{crossbow.id},target=target.id}));
            bool Hit(SimEvent e)=>e.kind=="Damage"&&e.entity==crossbow.id&&e.target==target.id;
            Advance(world,()=>world.Events.Any(e=>e.kind=="Fire"&&e.entity==crossbow.id&&e.target==target.id),5);
            Assert.IsFalse(world.Events.Any(Hit),"A bolt takes time to reach its target");
            Advance(world,()=>world.Events.Any(Hit),5);
            return world.Events.First(Hit).amount;
        }

        private static World Opening(RuleCatalog rules=null)
            =>new World(rules??Catalog.Load(),314159,World.Spanish,"france",5,MapTopology.Frontier);

        private static EntityState Barracks(World world,int player=0)
            =>world.Spawn("barracks",player,world.OpeningTownPosition(player)+new Vector2(-7,-6));

        private static GameCommand Train(EntityState barracks,int player=0)
            =>new GameCommand{player=player,kind=CommandKind.Train,actors=new[]{barracks.id},item=World.SpanishCrossbowman,count=1};

        private static int Crossbows(World world)
            =>world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.SpanishCrossbowman);

        private static void Ship(World world,string card)
        {
            if(world.Players[0].shipmentTokens==0)world.AwardXp(0,world.ShipmentXpThreshold(0),0,"Crossbow fixture");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=card}));
        }

        private static void Advance(World world,Func<bool> done,int seconds)
        {
            for(int step=0;step<seconds*10&&!done();step++)world.Tick(.1f);
            Assert.IsTrue(done(),"Condition not met at "+world.Time);
        }

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
