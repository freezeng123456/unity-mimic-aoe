using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TraditionAiTests : TraditionScenario
    {
        [Test] public void CashShortageTriggersOneAdvanceAndProsperityDoesNot()
        {
            var bank=Begin("river");
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            Assert.AreEqual(0,p.tradition.debt);
            p.resources.coin=0;
            for(int i=0;i<50&&p.tradition.debt==0;i++){ai.Tick(.1f);w.Tick();}
            Assert.Greater(p.tradition.debt,0);
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="TraditionUsed"&&e.entity==bank.id));
        }

        [Test] public void SchoolWaitsForWorkersAndRestoresRecruitmentWhenTheyAreLost()
        {
            var mosque=Begin("ottoman");
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            Assert.IsFalse(w.SchoolRecruiting(0));
            for(int i=0;i<4;i++)At("house",town,12+6*i,11);
            for(int i=0;i<24;i++)At("yoruk",town,6+i%7,6+i/7);
            for(int i=0;i<60&&!w.SchoolRecruiting(0);i++){ai.Tick(.1f);w.Tick();}
            Assert.IsTrue(w.SchoolRecruiting(0));
            Assert.AreEqual(mosque.id,w.TraditionSite(0).id);
            foreach(var worker in w.Entities.Where(e=>e.owner==0&&e.Worker).Skip(8).ToArray())w.Remove(worker,1);
            w.Time=p.tradition.readyAt;
            for(int i=0;i<60&&w.SchoolRecruiting(0);i++){ai.Tick(.1f);w.Tick();}
            Assert.IsFalse(w.SchoolRecruiting(0));
            Assert.AreEqual("yoruk",w.AutoRecruitUnit(0).id);
        }

        [Test] public void FrenchAiChoosesThePostClosestToItsWorkers()
        {
            var far=Begin("france",new Vector2(45,92));
            var near=At("trade_post",town,12);
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            Assert.AreNotEqual(far.id,p.tradition.site);
            Assert.AreEqual(near.id,p.tradition.site);
        }
    }
}
