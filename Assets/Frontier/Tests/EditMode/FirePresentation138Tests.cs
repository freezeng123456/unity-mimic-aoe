using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FirePresentation138Tests
    {
        [Test] public void LegacyEventsUseOnlyTheirRecordedCategoryAndOptionalModeHasPriority()
        {
            Assert.IsTrue(CombatFeedback.IsMeleeFire(new SimEvent{kind="Fire",message="Melee"}));
            Assert.IsFalse(CombatFeedback.IsMeleeFire(new SimEvent{kind="Fire",message="Siege"}));
            Assert.IsFalse(CombatFeedback.IsMeleeFire(new SimEvent{kind="Fire",message="Ranged"}));
            Assert.IsTrue(CombatFeedback.IsMeleeFire(new SimEvent{kind="Fire",message="Siege",hasFireMode=true,fireMelee=true}));
            Assert.IsFalse(CombatFeedback.IsMeleeFire(new SimEvent{kind="Fire",message="Siege",hasFireMode=true,fireMelee=false}));
            Assert.IsFalse(CombatFeedback.IsMeleeFire(new SimEvent{kind="Damage",message="Melee",hasFireMode=true,fireMelee=true}));
        }

        [TestCase(false)] [TestCase(true)]
        public void RealSiegeModeSurvivesRecordingAndWireWhileLegacyLedgersStillReplay(bool melee)
        {
            var rules=Catalog.Load();var world=new World(rules,42,"coast","ottoman",5);
            foreach(var guardian in world.Entities.Where(World.Guardian).ToArray())world.Remove(guardian);
            var actor=world.Spawn("musketeer",0,new Vector2(70,25));
            var target=world.Spawn("house",1,new Vector2(80,25));world.Fog.Tick(world.Entities);
            var simulation=new MatchSimulation(world);var identity=ReplayIdentity.Create(rules,"fire138-test","controlled-siege","test-unity");
            var before=LanProjection.Full(world,"fire138","epoch",1,0);
            ReplayDocument document;
            using(var recorder=new ReplayRecorder(simulation,identity,segmentId:"fire138",anchorInterval:7))
            {
                if(melee)Assert.IsTrue(recorder.Issue(new GameCommand{player=0,kind=CommandKind.ToggleMode,actors=new[]{actor.id}}).accepted);
                Assert.IsTrue(recorder.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{actor.id},order=OrderKind.Attack,target=target.id,point=target.position}).accepted);
                for(int i=0;i<100&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==actor.id);i++)Assert.IsTrue(simulation.Step());
                var fired=world.Events.First(e=>e.kind=="Fire"&&e.entity==actor.id);
                Assert.AreEqual("Siege",fired.message);Assert.IsTrue(fired.hasFireMode);Assert.AreEqual(melee,fired.fireMelee);
                document=SnapshotCodec.Clone(recorder.Finish());
            }
            var recorded=document.events.First(e=>e.kind=="Fire"&&e.entity==actor.id);
            Assert.IsTrue(recorded.hasFireMode);Assert.AreEqual(melee,recorded.fireMelee);
            var after=LanProjection.Full(world,"fire138","epoch",2,simulation.StepCount);
            var delta=SnapshotCodec.Clone(LanProjection.Delta(before,after,world.Events));
            var replica=new LanReplica(rules);replica.Install(SnapshotCodec.Clone(before));
            Assert.IsTrue(replica.Apply(delta),replica.Error);
            var received=replica.World.Events.First(e=>e.kind=="Fire"&&e.entity==actor.id);
            Assert.IsTrue(received.hasFireMode);Assert.AreEqual(melee,received.fireMelee);
            Replay(rules,document,identity);
            // Recreate the pre-field JSON shape without changing its recorded event hashes.
            string legacy=JsonUtility.ToJson(document).Replace(",\"hasFireMode\":true","").Replace(",\"hasFireMode\":false","")
                .Replace(",\"fireMelee\":true","").Replace(",\"fireMelee\":false","");
            var old=JsonUtility.FromJson<ReplayDocument>(legacy);
            Assert.IsTrue(old.events.All(e=>!e.hasFireMode));
            Replay(rules,old,identity);
        }

        static void Replay(RuleCatalog rules,ReplayDocument document,ReplayIdentity identity)
        {
            using(var replay=new ReplaySession(rules,document,identity))
            {
                int budget=100;
                while(replay.CurrentStep<replay.EndStep&&replay.Error==""&&budget-->0)Assert.Greater(replay.Advance(5),0);
                Assert.IsEmpty(replay.Error);Assert.AreEqual(replay.EndStep,replay.CurrentStep);Assert.IsTrue(replay.Verified);
            }
        }
    }
}
