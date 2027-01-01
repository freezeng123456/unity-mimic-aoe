using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FourPortsCampaignTests
    {
        GuidedPlaySession session;
        World W=>session.World;
        [TearDown] public void Close(){session?.Dispose();session=null;}

        void Issue(GameCommand c)
        {
            var result=session.Issue(c);
            Assert.IsTrue(result.accepted,$"{session.Stage?.Id} {W.Time:0.0} {c.kind}/{c.item} {c.point} {result.reason}");
        }
        void Wait(Func<bool> done,int seconds)
        {
            for(int tick=0;tick<seconds*10&&!done()&&session.Status==GuidedPlayStatus.Running;tick++)session.Simulation.Step();
            if(done())return;
            string units=string.Join(" ",W.Entities.Where(e=>e.owner>=0&&e.Alive&&!e.Worker&&e.def.kind==EntityKind.Unit).
                Select(e=>$"{e.def.id}@{e.position}({e.hp:0}){e.status}"));
            Assert.Fail($"{session.Definition.Id} {session.Stage?.Id} at {W.Time:0.0}s {session.Status}/{session.Reason} {units}");
        }
        void Next(string id,int seconds=100)=>Wait(()=>session.Stage?.Id!=id,seconds);
        void Build(string type)
        {
            var stage=session.Stage.Id;
            Issue(new GameCommand{kind=CommandKind.Build,actors=session.SuggestedActors,item=type,point=session.ObjectivePoint});
            Next(stage);
        }
        void Restore()
        {
            var saved=session.CaptureState();var state=W.CaptureState();
            var original=JsonUtility.ToJson(state);
            var copy=World.Restore(W.Rules,state);
            var cold=GuidedPlaySession.Restore(copy,MatchSimulation.Restore(copy,session.Simulation.CaptureState()),saved);
            session.Dispose();session=cold;
            Assert.IsTrue(original==JsonUtility.ToJson(W.CaptureState()),"A restored chapter must not deploy a second crew or pay twice");
        }

        [TestCase(FourPortsCampaign.Pelts)]
        [TestCase(FourPortsCampaign.Pass)]
        [TestCase(FourPortsCampaign.Bridge)]
        [TestCase(FourPortsCampaign.Sound)]
        public void RealOrdersCompleteEachChapterAcrossAReload(string chapter)
        {
            session=GuidedPlaySession.Start(Catalog.Load(),chapter);
            Assert.IsTrue(session.Stage!=null);
            Restore();
            if(chapter==FourPortsCampaign.Pelts)
            {
                Assert.Greater(session.SuggestedTarget,0);
                Issue(new GameCommand{kind=CommandKind.Order,actors=session.SuggestedActors,order=OrderKind.Gather,
                    point=session.ObjectivePoint,target=session.SuggestedTarget});
                Next("hunt");
                Restore();
                Build("trade_post");
                Next("payout",240);
                Assert.IsTrue(W.Players[0].tradeIncome.coin>=12);
            }
            else if(chapter==FourPortsCampaign.Bridge)
            {
                Build(World.Consulate);
                Issue(new GameCommand{kind=CommandKind.ConsulateRelation,actors=session.SuggestedActors,item=World.MissionBritain});
                Next("mission");
                var offer=World.GetConsulateRelation(World.MissionBritain).offers.First();
                Issue(new GameCommand{kind=CommandKind.ConsulateRecruit,actors=session.SuggestedActors,item=offer.id});
                Restore();Next("arrivals");
                Assert.AreEqual("silence",session.Stage.Id);
                Issue(new GameCommand{kind=CommandKind.FireDiscipline,actors=session.SuggestedActors,index=(int)FireDiscipline.ArtilleryFirst});
                Issue(new GameCommand{kind=CommandKind.Order,actors=session.SuggestedActors,order=OrderKind.AttackMove,point=session.ObjectivePoint});
                Next("silence",150);
            }
            else
            {
                bool naval=chapter==FourPortsCampaign.Sound;
                if(naval)
                {
                    Build("dock");
                    Issue(new GameCommand{kind=CommandKind.Train,actors=session.SuggestedActors,item="fishing_boat"});
                    EntityState Ship()=>W.Entities.FirstOrDefault(e=>e.owner==0&&e.def.id=="fishing_boat");
                    Wait(()=>Ship()!=null,40);
                    var ship=Ship();
                    var fish=W.Entities.Where(e=>e.Alive&&e.def.id=="fish"&&W.IsVisible(0,e)).OrderBy(e=>(e.position-ship.position).sqrMagnitude).First();
                    Issue(new GameCommand{kind=CommandKind.Order,actors=new[]{ship.id},order=OrderKind.Gather,point=fish.position,target=fish.id});
                    Next("fish",70);
                }
                Build("trade_post");
                int site=session.CaptureState().neutralSite;
                Issue(new GameCommand{kind=CommandKind.NeutralAlliance,target=site});
                Next("treaty",30);
                Assert.IsTrue(session.CaptureState().raidIssued);
                Restore();
                if(naval)
                {
                    Wait(()=>W.NeutralCommandReason(0,site,CommandKind.SettlementSupport)=="",80);
                    Issue(new GameCommand{kind=CommandKind.SettlementSupport,target=site});
                }
                var ids=W.Entities.Where(e=>e.owner==0&&e.Military&&e.Alive&&(e.def.tags&Tags.Explorer)==0).Select(e=>e.id).ToArray();
                Issue(new GameCommand{kind=CommandKind.Order,actors=ids,order=OrderKind.Hold});
                Wait(()=>session.Status!=GuidedPlayStatus.Running,210);
                Assert.AreEqual(1,W.Events.Count(e=>e.kind=="GuidedRaid"));
            }
            Assert.AreEqual(GuidedPlayStatus.Completed,session.Status,session.Reason);
            Restore();
            Assert.AreEqual(session.Definition.Stages.Count,W.Events.Count(e=>e.kind=="GuidedStageCompleted"));
            var incomplete=session.CaptureState();
            incomplete.commands=Array.Empty<GuidedPlayCommandProof>();
            Assert.Throws<ArgumentException>(()=>GuidedPlaySession.Restore(W,session.Simulation,incomplete));
            Debug.Log($"FOUR_PORTS chapter={chapter} completed={W.Time:0.0} issued={session.CaptureState().commands.Length}");
        }

        [Test] public void AResignationCannotUnlockTheNextPort()
        {
            var progress=AccountProgressStore.Load(memoryOnly:true);
            session=GuidedPlaySession.Start(Catalog.Load(),FourPortsCampaign.Pelts);
            Assert.IsTrue(progress.IsUnlocked(session.Definition.Id));
            Issue(new GameCommand{kind=CommandKind.Resign});
            Assert.AreEqual(GuidedPlayStatus.Failed,session.Status);
            Assert.IsFalse(progress.IsUnlocked(FourPortsCampaign.Pass));
            Assert.IsEmpty(session.NextId);
        }
    }
}
