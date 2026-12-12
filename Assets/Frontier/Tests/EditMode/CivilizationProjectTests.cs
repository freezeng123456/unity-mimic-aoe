using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class CivilizationProjectTests
    {
        static GameCommand Order(EntityState site,TechDef order)=>
            new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=order.id};

        static World Setup(RuleCatalog rules,string civ,bool military,out EntityState site)
        {
            var w=new World(rules,42,civ,civ=="france"?"ottoman":"france",5,MapTopology.TwinTrails);
            var path=World.DevelopmentFor(civ);
            var owner=w.Players[0];owner.age=3;owner.resources=new Cost(5000,5000,5000);
            site=path.building=="town"?w.Entities.First(e=>e.owner==0&&e.def.id=="town"):
                w.Spawn(path.building,0,new Vector2(29,17));
            Assert.IsNull(w.CivicOrderFor(0));
            owner.technologies.Add(military?path.military:path.economy);
            var tech=w.CivicOrderFor(0);
            Assert.NotNull(tech,civ);
            Assert.IsFalse(w.Issue(Order(site,tech)).accepted,civ);
            owner.age=4;
            return w;
        }

        [TestCase(true)] [TestCase(false)]
        public void PaidOrdersDeliverForEveryCivilizationAndRepeatAtImperial(bool military)
        {
            var rules=Catalog.Load();
            foreach(var civ in rules.civs)
            {
                var w=Setup(rules,civ.id,military,out var site);
                var path=World.DevelopmentFor(civ.id);
                var owner=w.Players[0];
                if(military)for(int i=0;i<4;i++)w.Spawn("house",0,new Vector2(37+6*i,12));
                var tech=w.CivicOrderFor(0);var command=Order(site,tech);
                for(int age=4;age<=5;age++)
                {
                    owner.age=age;
                    int first=w.Entities.Count;
                    int before=owner.reservedPopulation;
                    var balance=owner.resources;
                    var issue=w.Issue(command);
                    Assert.IsTrue(issue.accepted,civ.id+" "+issue.reason);
                    Assert.AreEqual(balance.food-tech.cost.food,owner.resources.food,civ.id);
                    Assert.AreEqual(balance.wood-tech.cost.wood,owner.resources.wood,civ.id);
                    Assert.AreEqual(balance.coin-tech.cost.coin,owner.resources.coin,civ.id);
                    Assert.IsFalse(w.Issue(command).accepted,civ.id);
                    if(!military&&age==5)w.Spawn(path.partner,0,new Vector2(39,14));
                    w.TickEconomy(tech.time+1);
                    Assert.IsFalse(owner.technologies.Contains(tech.id),civ.id);
                    Assert.IsFalse(site.queue.Any(j=>j.item==tech.id),civ.id+" "+site.status);
                    Assert.AreEqual(before,owner.reservedPopulation,civ.id);
                    var delivered=w.Entities.Skip(first).Where(e=>e.owner==0&&e.Alive).ToArray();
                    if(military)
                    {
                        Assert.AreEqual(path.leadCount,delivered.Count(e=>e.def.id==path.lead),civ.id);
                        Assert.AreEqual(path.escortCount+age-4,delivered.Count(e=>e.def.id==path.escort),civ.id);
                    }
                    else
                    {
                        float Crates(ResourceKind kind)=>delivered.Where(e=>e.def.id=="crate_"+kind.ToString().ToLowerInvariant()).Sum(e=>e.remaining);
                        Assert.AreEqual(age==4?290:410,Crates(path.output),civ.id);
                        Assert.AreEqual(age==4?0:100,Crates(path.bonus),civ.id);
                    }
                }
            }
        }

        [Test] public void PaidStrengthSurvivesAgeChangeSaveAndCancellation()
        {
            var w=Setup(Catalog.Load(),"ottoman",true,out var site);
            var tech=w.CivicOrderFor(0);var owner=w.Players[0];
            for(int i=0;i<3;i++)w.Spawn("house",0,new Vector2(37+6*i,12));
            int freeCap=owner.populationCap;
            owner.populationCap=owner.usedPopulation;
            Assert.IsFalse(w.Issue(Order(site,tech)).accepted);
            Assert.AreEqual(0,owner.reservedPopulation);
            owner.populationCap=freeCap;
            var money=owner.resources;
            Assert.IsTrue(w.Issue(Order(site,tech)).accepted);
            int population=owner.reservedPopulation;
            Assert.Greater(population,0);
            owner.age=5;w.TickEconomy(4);
            var saved=SnapshotCodec.Clone(w.CaptureState());
            var copy=World.Restore(w.Rules,saved);
            Assert.IsTrue(copy.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{site.id},index=0}).accepted);
            Assert.AreEqual(0,copy.Players[0].reservedPopulation);
            Assert.AreEqual(money,copy.Players[0].resources);
            var first=w.Entities.Count;
            w.TickEconomy(tech.time);
            Assert.AreEqual(2,w.Entities.Skip(first).Count(e=>e.def.id=="abus"));
            saved.entities.First(e=>e.state.id==site.id).queue[0].count++;
            Assert.Throws<ArgumentException>(()=>World.ValidateSnapshot(w.Rules,saved));
        }

        [Test] public void Earlier325MatchPreservesItsRoute()
        {
            var current=Catalog.Load();var old=SnapshotCodec.Clone(current);
            old.techs=old.techs.Where(t=>!World.IsCivicOrder(t.id)).ToArray();
            var w=new World(old,42,"france","ottoman",5,MapTopology.TwinTrails);
            w.Players[0].age=4;w.Players[0].technologies.Add("prosperity_france");
            var copy=World.Restore(current,SnapshotCodec.Clone(w.CaptureState()));
            Assert.AreEqual("supply_order_france",copy.CivicOrderFor(0).id);
        }
    }
}
