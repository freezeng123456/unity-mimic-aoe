using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ItalianApprenticeTests
    {
        static void Seconds(World w,float n){for(int i=0;i<Mathf.CeilToInt(n*10);i++)w.Tick();}

        [Test]
        public void OnlyPaidFirstCompletionsInviteApprenticesAndHousingBacklogSurvivesLoad()
        {
            var w=new World(Catalog.Load(),314159,World.Italian,"france",5);
            var p=w.Players[0];
            p.resources=new Cost(5000,5000,5000);
            var market=w.Spawn("market",0,new Vector2(35,36));
            var research=new GameCommand{kind=CommandKind.Research,actors=new[]{market.id},player=0,item="survival"};
            Assert.IsTrue(w.Issue(research).accepted);
            Assert.IsTrue(w.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=research.actors,player=0,index=0}).accepted);
            Assert.AreEqual(0,p.apprenticesWaiting);
            Assert.IsFalse(w.Events.Any(e=>e.kind=="ApprenticeInvited"));
            while(p.usedPopulation<p.populationCap)w.Spawn("villager",0,new Vector2(28,23));
            int before=w.WorkerCountIncludingProduction(0);
            var result=w.Issue(research);
            Assert.IsTrue(result.accepted,result.reason);
            Seconds(w,w.ResearchSeconds(w.Rules.Tech("survival"),0)+3);
            Assert.IsTrue(p.technologies.Contains("survival"));
            Assert.AreEqual(1,p.apprenticesWaiting);
            Assert.IsEmpty(market.queue);
            Assert.IsFalse(w.Issue(research).accepted);
            Assert.AreEqual(before,w.WorkerCountIncludingProduction(0));
            w=World.Restore(w.Rules,w.CaptureState());
            w.Spawn("house",0,new Vector2(16,35));
            Seconds(w,3);
            Assert.AreEqual(before+1,w.WorkerCountIncludingProduction(0));
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="ApprenticeArrived"));
            w.ApplyTechnology(0,"steel");
            Seconds(w,3);
            Assert.AreEqual(before+1,w.WorkerCountIncludingProduction(0),"Free grants are not paid research");
            Assert.IsFalse(w.AttractsApprentice(1,w.Rules.Tech("survival")));
            Assert.AreEqual(0,w.Players[0].apprenticesWaiting);
        }
    }
}
