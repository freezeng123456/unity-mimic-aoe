using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TwinWatchTests
    {
        static World Opening()
        {
            var r=Catalog.Load();
            var doc=TwinWatch.Create(r);
            Assert.AreEqual("",ScenarioCompiler.Validate(doc,r,4,new[]{0,1,0,1}));
            return new World(r,doc,doc.starts.Select(x=>x.civilization).ToArray(),doc.starts.Select(x=>x.team).ToArray());
        }

        static void BreakTown(World w,int player)=>w.ApplyDamage(w.ScenarioEntity(ScenarioCodec.StartTownId(player)),
            99999,DamageKind.Siege,player%2==0?1:0);

        [TestCase(0)]
        [TestCase(2)]
        public void LosingEitherTownEndsDefenseEvenDuringTheCounterstroke(int ally)
        {
            var w=Opening();w.Tick();
            BreakTown(w,1);BreakTown(w,3);BreakTown(w,ally);w.Tick();
            Assert.IsTrue(w.IsMatchEnded);
            Assert.IsTrue(w.IsPlayerWinner(1));
            Assert.IsFalse(w.IsPlayerWinner(2));
            Assert.AreEqual(w.Winner,World.Restore(w.Rules,w.CaptureState()).Winner);
        }

        [Test] public void OneDestroyedEnemyTownIsInsufficientButBothWinEarly()
        {
            var w=Opening();w.Tick();
            BreakTown(w,1);w.Tick();Assert.IsFalse(w.IsMatchEnded);
            w=World.Restore(w.Rules,w.CaptureState());
            BreakTown(w,3);w.Tick();
            Assert.IsTrue(w.IsPlayerWinner(0)&&w.IsPlayerWinner(2));
            Assert.AreEqual("completed",w.ScenarioObjectiveStates[0].status);
            Assert.Less(w.Time,1);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void AlliedUnitsShareBridgeDutyAndReceiveTheConvoyExactlyOnce(int bridge)
        {
            var w=Opening();w.Tick();
            var p=w.ScenarioDocument.regions[bridge].center;
            // Keep the northern explorer out until the deliberate contest below.
            foreach(var e in w.Entities.Where(e=>e.owner>0&&w.AreEnemies(0,e.owner)&&(e.def.tags&Tags.Explorer)!=0))
            {
                Assert.IsTrue(w.Issue(new GameCommand{player=e.owner,kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{e.id}}).accepted);
                Assert.IsTrue(w.Issue(new GameCommand{player=e.owner,kind=CommandKind.FireDiscipline,actors=new[]{e.id},
                    index=(int)FireDiscipline.Silent}).accepted);
            }
            void Guard(int owner,Vector2 point)
            {
                var unit=w.Spawn("pike",owner,point);
                var result=w.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Hold,player=owner,actors=new[]{unit.id}});
                Assert.IsTrue(result.accepted,result.reason);
                Assert.IsTrue(unit.hold);
            }
            Guard(0,p+Vector2.right*2);Guard(2,p-Vector2.right*2);
            for(int i=0;i<40;i++)w.Tick();
            Assert.Zero(w.ScenarioObjectiveStates[bridge+1].progress);
            Guard(0,p);
            for(int i=0;i<70;i++)w.Tick();
            Assert.Greater(w.ScenarioObjectiveStates[bridge+1].progress,6,
                "Bridge "+p+" near "+string.Join("; ",w.Entities.Where(e=>Vector2.Distance(p,e.position)<15&&e.def.kind==EntityKind.Unit)
                    .Select(e=>e.def.id+" "+e.owner+" "+e.position)));
            var enemy=w.Spawn("janissary",1,p+Vector2.right*5);
            w.Tick(.1f);Assert.Zero(w.ScenarioObjectiveStates[bridge+1].progress);
            w.ApplyDamage(enemy,9000,DamageKind.Siege,0);
            for(int i=0;i<100;i++)w.Tick();
            w=World.Restore(w.Rules,w.CaptureState());
            for(int i=0;i<130;i++)w.Tick();
            Assert.AreEqual("completed",w.ScenarioObjectiveStates[bridge+1].status);
            foreach(int owner in new[]{0,2})
                Assert.AreEqual(1,w.Events.Count(e=>e.kind=="ScenarioResourceGranted"&&e.player==owner&&e.message.Contains(bridge==0?"400":"350")));
            var paid=w.Players[0].resources;
            w=World.Restore(w.Rules,w.CaptureState());w.Tick();
            Assert.AreEqual(paid,w.Players[0].resources);
        }

        [Test] public void ArmyPlanningRespectsBothMarchOrdersUntilContact()
        {
            var w=Opening();w.Tick();w.Tick(50);
            var march=new[]{1,3}.SelectMany(player=>w.ScenarioEntities("column-0-"+player))
                .Select(w.Get).ToDictionary(t=>t.id,t=>t.orders.Peek().point);
            Assert.AreEqual(12,march.Count);
            w=World.Restore(w.Rules,w.CaptureState());
            var sim=new MatchSimulation(w,1,3);
            for(int i=0;i<30;i++)sim.Step();
            foreach(var pair in march)
            {
                var unit=w.Get(pair.Key);
                if(!unit.Alive)continue;
                Assert.IsNotEmpty(unit.orders,"Unit left its assault column "+unit.id);
                Assert.AreEqual(OrderKind.AttackMove,unit.orders.Peek().kind);
                Assert.AreEqual(pair.Value,unit.orders.Peek().point,"New destination for "+unit.id);
            }
        }

        [Test] public void FourPairedAttacksHaveRealOrdersAndTheClockEndsTheBattle()
        {
            var w=Opening();w.Tick();
            Assert.AreEqual(3,w.ScenarioEntities("west-shot").Length);
            for(int wave=0;wave<4;wave++)
            {
                int next=TwinWatch.NextWave(w.Time);
                Assert.Greater(next,0);
                w.Tick(next-w.Time+.1f);
                foreach(int attacker in new[]{1,3})
                {
                    string name="column-"+wave+"-"+attacker;
                    var ids=w.ScenarioEntities(name);
                    Assert.IsNotEmpty(ids,name);
                    if(wave==3)ids=ids.Concat(w.ScenarioEntities(name+"-guns")).ToArray();
                    foreach(var id in ids)
                    {
                        var troop=w.Get(id);
                        Assert.AreEqual(attacker,troop.owner);
                        Assert.IsTrue(troop.orders.Any(o=>o.kind==OrderKind.AttackMove));
                        // This isolates trigger timing from army balance.
                        w.ApplyDamage(troop,9999,DamageKind.Siege,0);
                    }
                }
                Assert.IsFalse(w.IsMatchEnded);
                w=World.Restore(w.Rules,w.CaptureState());
            }
            w.Tick(TwinWatch.Duration-w.Time-1);
            Assert.IsFalse(w.IsMatchEnded);
            w.Tick(1.01f);
            Assert.IsTrue(w.IsPlayerWinner(0)&&w.IsPlayerWinner(2));
            Assert.AreEqual(8,w.ScenarioState.triggerStates.Count(t=>t.id.StartsWith("attack-")&&t.fires==1&&t.lastError==""));
        }
    }
}
