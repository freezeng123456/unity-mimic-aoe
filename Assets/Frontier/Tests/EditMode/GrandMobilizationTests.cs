using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class GrandMobilizationTests
    {
        [Test]
        public void EveryNationDeploysOnLandWithEightMilitaryPopulationAndRealReserves()
        {
            var rules=Catalog.Load();
            string[] maps={MapTopology.CedarPass,MapTopology.ThreeBridges,MapTopology.BisonRange,MapTopology.PearlSound};
            int checkedCivs=0;
            for(int first=0;first<rules.civs.Length;first+=4)
            {
                var roster=rules.civs.Skip(first).Take(4).Select(c=>c.id).ToArray();
                var w=new World(rules,314159,roster,new[]{0,1,0,1}.Take(roster.Length).ToArray(),5,maps[first/4%4]);
                var start=w.Players.Select(p=>p.resources).ToArray();
                int cursor=w.Entities.Count;
                var result=w.ConfigureMapObjective(World.GrandMobilizationMode);
                Assert.IsTrue(result.accepted,string.Join(", ",roster)+" "+result.reason);
                foreach(var p in w.Players)
                {
                    string civ=p.civilization;
                    var company=World.OpeningCompany(civ);
                    var troops=w.Entities.Skip(cursor).Where(e=>e.owner==p.id&&!e.Worker).ToArray();
                    Assert.AreEqual(company.count,troops.Count(e=>e.def.id==company.line),civ);
                    Assert.AreEqual(company.auxiliaries,troops.Count(e=>e.def.id==company.support),civ);
                    Assert.AreEqual(8,troops.Sum(e=>w.PopulationCost(p.id,e.def)),civ);
                    Assert.IsTrue(w.Entities.Skip(cursor).Any(e=>e.owner==p.id&&e.Worker),civ);
                    foreach(var body in w.Entities.Skip(cursor).Where(e=>e.owner==p.id))
                    {
                        Assert.IsFalse(w.IsWater(body.position),civ);
                        Assert.IsTrue(w.Navigation.IsWalkable(body.position,body.def.radius),civ);
                        Assert.AreEqual(w.Layout.LandRegion(w.OpeningTownPosition(p.id)),w.Layout.LandRegion(body.position));
                    }
                    Assert.AreEqual(3,p.age,civ);Assert.AreEqual(2,p.shipmentTokens,civ);
                    Assert.AreEqual(start[p.id]+World.MobilizationReserve,p.resources,civ);
                    Assert.LessOrEqual(p.usedPopulation,p.populationCap,civ);
                    checkedCivs++;
                }
                var copy=World.Restore(rules,w.CaptureState());
                Assert.IsTrue(copy.MobilizationActive);
                Assert.IsFalse(copy.ConfigureMapObjective(World.GrandMobilizationMode).accepted);
                for(int i=0;i<10;i++){w.Tick();copy.Tick();}
                Assert.AreEqual(w.Entities.Count,copy.Entities.Count);
                Assert.AreEqual(w.Players[0].resources,copy.Players[0].resources);
            }
            Assert.AreEqual(rules.civs.Length,checkedCivs);
        }

        [Test]
        public void RejectedStartDoesNotSpendOrDeployAndResignationStillEndsTheMode()
        {
            var w=new World(Catalog.Load(),maxAge:2);
            var assets=w.Players[0].resources;
            int before=w.Entities.Count;
            Assert.IsFalse(w.ConfigureMapObjective(World.GrandMobilizationMode).accepted);
            Assert.AreEqual(before,w.Entities.Count);Assert.AreEqual(assets,w.Players[0].resources);
            Assert.AreEqual(1,w.Players[0].age);
            w=new World(Catalog.Load(),maxAge:3);
            Assert.IsTrue(w.ConfigureMapObjective(World.GrandMobilizationMode).accepted);
            Assert.IsTrue(w.Issue(new GameCommand{player=1,kind=CommandKind.Resign}).accepted);
            w.Tick();
            Assert.IsTrue(w.IsMatchEnded);
            Assert.AreEqual("ended",w.MapObjective.status);
            World.Restore(w.Rules,w.CaptureState());
        }
    }
}
