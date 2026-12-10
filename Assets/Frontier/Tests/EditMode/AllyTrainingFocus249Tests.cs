using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AllyTrainingFocus249Tests
    {
        const int Ally=2;

        static World CreateBattle(int age=3,Cost? resources=null)
        {
            var world=new World(Catalog.Load(),314159,new[]{"coast","coast","france","ottoman"},
                new[]{0,1,0,1},5,MapTopology.Frontier);
            world.Players[Ally].age=age;
            var home=world.OpeningTownPosition(Ally);
            world.Spawn("barracks",Ally,home+new Vector2(9,0));
            world.Spawn("stable",Ally,home+new Vector2(-9,0));
            if(age>=3)world.Spawn("foundry",Ally,home+new Vector2(0,9));
            world.Spawn("market",Ally,home+new Vector2(9,9));
            for(int i=0;i<4;i++)world.Spawn("house",Ally,home+new Vector2(-10+6*i,-9));
            world.Players[Ally].resources=resources??new Cost(5000,5000,5000);
            return world;
        }

        static GameCommand Focus(AllyTrainingFocus focus,int ally=Ally)
            =>new GameCommand{player=0,target=ally,kind=CommandKind.SetAllyTrainingFocus,index=(int)focus};

        static SimEvent[] MilitaryQueues(World world)
            =>world.Events.Where(e=>e.player==Ally&&e.kind=="ProductionQueued"&&
                world.Get(e.entity)?.def.id is "barracks" or "stable" or "foundry").ToArray();

        [TestCase(AllyTrainingFocus.Infantry,"barracks",Tags.Infantry)]
        [TestCase(AllyTrainingFocus.Cavalry,"stable",Tags.Cavalry)]
        [TestCase(AllyTrainingFocus.Artillery,"foundry",Tags.Artillery)]
        public void SelectedBranchGetsPriorityAndCompletesPaidProduction(AllyTrainingFocus focus,string facility,Tags tag)
        {
            var world=CreateBattle();
            var match=new MatchSimulation(world,Ally);
            var order=match.Issue(Focus(focus));
            Assert.IsTrue(order.accepted,order.reason);
            Assert.IsTrue(match.Step());
            var queues=MilitaryQueues(world);
            Assert.GreaterOrEqual(queues.Length,2,"The non-preferred branches can continue to train");
            var producer=world.Get(queues[0].entity);
            Assert.AreEqual(facility,producer.def.id);
            var job=producer.queue[0];
            var unit=world.Rules.Entity(job.item);
            Assert.That(unit.tags&tag,Is.Not.EqualTo(Tags.None));
            Assert.IsTrue(world.Events.Any(e=>e.player==Ally&&e.kind=="Payment"&&e.entity==producer.id));
            Assert.IsFalse(world.Entities.Any(e=>e.owner==Ally&&e.def.id==unit.id));
            for(int i=0;i<Mathf.CeilToInt((job.duration+1)/MatchSimulation.StepSeconds);i++)
                Assert.IsTrue(match.Step());
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==Ally&&e.def.id==unit.id),"The preferentially queued unit must train normally");
        }

        [Test] public void AgeLockedArtilleryFallsBackToNormalProductionAndEmptyTreasuryBlocksTraining()
        {
            var early=CreateBattle(2);
            var match=new MatchSimulation(early,Ally);
            Assert.IsTrue(match.Issue(Focus(AllyTrainingFocus.Artillery)).accepted);
            Assert.IsTrue(match.Step());
            var queues=MilitaryQueues(early);
            Assert.IsNotEmpty(queues);
            Assert.IsTrue(queues.All(e=>(early.Rules.Entity(early.Get(e.entity).queue[0].item).tags&Tags.Artillery)==0));

            var poor=CreateBattle(resources:new Cost());
            match=new MatchSimulation(poor,Ally);
            Assert.IsTrue(match.Issue(Focus(AllyTrainingFocus.Cavalry)).accepted);
            Assert.IsTrue(match.Step());
            Assert.IsEmpty(MilitaryQueues(poor));
        }

        [TestCase(AllyTrainingFocus.Infantry,false)]
        [TestCase(AllyTrainingFocus.Cavalry,true)]
        public void ChineseBannersUseTheirActualCompositionForTheFocus(AllyTrainingFocus focus,bool includesCavalry)
        {
            var world=new World(Catalog.Load(),314159,new[]{"coast","river","chinese","ottoman"},
                new[]{0,1,0,1},5,MapTopology.Frontier);
            world.Players[Ally].age=2;
            var home=world.OpeningTownPosition(Ally);
            var academy=world.Spawn(World.WarAcademy,Ally,home+new Vector2(9,0));
            world.Spawn("market",Ally,home+new Vector2(9,9));
            world.Spawn(World.ChineseVillage,Ally,home+new Vector2(-9,-9));
            world.Players[Ally].resources=new Cost(5000,5000,5000);
            var match=new MatchSimulation(world,Ally);
            Assert.IsTrue(match.Issue(Focus(focus)).accepted);
            Assert.IsTrue(match.Step());
            var job=academy.queue.Single(item=>item.kind==World.BannerArmyJob);
            var banner=World.GetBannerArmy(job.item);
            Assert.AreEqual(includesCavalry,banner.units.Any(unit=>(world.Rules.Entity(unit.unit).tags&Tags.Cavalry)!=0));
            Assert.IsTrue(world.Events.Any(e=>e.player==Ally&&e.kind=="Payment"&&e.entity==academy.id));
        }

        [Test] public void AHomeRaidAndAnAlreadyHeavyCavalryArmyBothUseTheUsualRecruitment()
        {
            foreach(bool raid in new[]{true,false})
            {
                var world=CreateBattle();
                var home=world.OpeningTownPosition(Ally);
                if(raid)
                {
                    for(int i=0;i<4;i++)world.Spawn("longbow",1,home+new Vector2(-3+i*2,6));
                    world.Fog.Reveal(Ally,home,16);
                }
                else
                    for(int i=0;i<5;i++)world.Spawn("hussar",Ally,home+new Vector2(-4+i*2,5));
                var baseline=MatchSimulation.Restore(World.Restore(world.Rules,world.CaptureState()),new MatchSimulation(world,Ally).CaptureState());
                var focused=new MatchSimulation(world,Ally);
                Assert.IsTrue(focused.Issue(Focus(AllyTrainingFocus.Cavalry)).accepted);
                Assert.IsTrue(focused.Step());
                Assert.IsTrue(baseline.Step());
                var established=MilitaryQueues(baseline.World);
                var compared=MilitaryQueues(world);
                Assert.IsNotEmpty(established);
                CollectionAssert.AreEqual(established.Select(e=>(e.entity,e.message,e.amount)),
                    compared.Select(e=>(e.entity,e.message,e.amount)),raid?"Defense keeps its usual counter selection":"The roster is already mostly cavalry");
            }
        }

        [Test] public void FocusSwitchesAndClearsAndCannotCommandAHumanEnemyOrExplorationAlly()
        {
            var world=CreateBattle();
            var match=new MatchSimulation(world,Ally,1);
            Assert.IsFalse(match.Issue(Focus(AllyTrainingFocus.Cavalry,1)).accepted);
            Assert.IsFalse(new MatchSimulation(world,1).Issue(Focus(AllyTrainingFocus.Cavalry)).accepted);
            Assert.IsFalse(match.Issue(Focus((AllyTrainingFocus)99)).accepted);
            world.Players[Ally].age=1;
            Assert.IsFalse(match.Issue(Focus(AllyTrainingFocus.Infantry)).accepted);
            world.Players[Ally].age=3;
            Assert.IsTrue(match.Issue(Focus(AllyTrainingFocus.Infantry)).accepted);
            Assert.IsTrue(match.Issue(Focus(AllyTrainingFocus.Cavalry)).accepted);
            Assert.AreEqual(AllyTrainingFocus.Cavalry,match.CaptureState().controllers.Single(ai=>ai.player==Ally).trainingFocus);
            Assert.IsTrue(match.Issue(Focus(AllyTrainingFocus.Balanced)).accepted);
            Assert.AreEqual(AllyTrainingFocus.Balanced,match.CaptureState().controllers.Single(ai=>ai.player==Ally).trainingFocus);
        }

        [Test] public void DiskSaveAndReplayRetainFocusAndReplayTheSamePaidQueues()
        {
            var world=CreateBattle();
            var match=new MatchSimulation(world,Ally);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","army-focus-test","army-focus-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"army-focus-249",anchorInterval:3);
            Assert.IsTrue(recorder.Issue(Focus(AllyTrainingFocus.Cavalry)).accepted);
            string saveFile=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json");
            string replayFile=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".frreplay");
            try
            {
                MatchSaveStore.Write(saveFile,new SavedMatch{world=world.CaptureState(),simulation=match.CaptureState(),matchId="army-focus"});
                var save=MatchSaveStore.Read(saveFile);
                var restored=MatchSimulation.Restore(World.Restore(world.Rules,save.world),save.simulation);
                Assert.AreEqual(AllyTrainingFocus.Cavalry,restored.CaptureState().controllers.Single().trainingFocus);
                Assert.IsTrue(restored.Step());
                Assert.IsTrue(match.Step());
                CollectionAssert.AreEqual(MilitaryQueues(world).Select(e=>e.message),MilitaryQueues(restored.World).Select(e=>e.message));
                for(int i=0;i<3;i++)Assert.IsTrue(match.Step());
                Assert.IsTrue(recorder.Issue(Focus(AllyTrainingFocus.Balanced)).accepted);
                Assert.IsTrue(match.Step());
                ReplayStore.Write(replayFile,recorder.Capture(),world.Rules,identity);
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(replayFile,world.Rules,identity),identity);
                replay.Advance(10);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(ReplayDigest.Compute(world,match),ReplayDigest.Compute(replay.World,replay.Simulation));
            }
            finally
            {
                File.Delete(saveFile);
                File.Delete(replayFile);
            }
        }

        [Test] public void CompatibleReplayWithoutTheDiplomacyFieldsKeepsBalancedTraining()
        {
            var world=CreateBattle();
            var match=new MatchSimulation(world,Ally);
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","army-focus-legacy-test","army-focus-test-engine");
            using var recorder=new ReplayRecorder(match,identity,segmentId:"army-focus-legacy");
            Assert.IsTrue(match.Step());
            string json=JsonUtility.ToJson(recorder.Capture());
            string legacy=json.Replace(",\"trainingFocus\":0","").Replace(",\"recurringAllyAid\":[]","").Replace(",\"allyStrategy\":0","")
                .Replace(",\"allyNavalAttacks\":[]","");
            StringAssert.DoesNotContain("\"trainingFocus\"",legacy);
            StringAssert.DoesNotContain("\"recurringAllyAid\"",legacy);
            StringAssert.DoesNotContain("\"allyStrategy\"",legacy);
            StringAssert.DoesNotContain("\"allyNavalAttacks\"",legacy);
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".replay.json");
            try
            {
                File.WriteAllText(path,JsonUtility.ToJson(new SaveEnvelope{schema=1,payload=legacy,sha256=SnapshotCodec.Hash(legacy)}));
                using var replay=new ReplaySession(world.Rules,ReplayStore.Read(path,world.Rules,identity),identity);
                replay.Advance(2);
                Assert.IsTrue(replay.Verified,replay.Error);
                Assert.AreEqual(AllyTrainingFocus.Balanced,replay.Simulation.CaptureState().controllers.Single().trainingFocus);
            }
            finally{File.Delete(path);}
        }
    }
}
