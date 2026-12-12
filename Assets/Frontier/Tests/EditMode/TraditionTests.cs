using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    // The scenario fixtures set up age, buildings and stock. Every action still
    // goes through the same command, price, simulation and save paths as a match.
    public abstract class TraditionScenario
    {
        protected World w;
        protected PlayerState p=>w.Players[0];
        protected EntityState town=>w.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id=="town");
        protected EntityState Begin(string civ,Vector2? location=null)
        {
            w=new World(Catalog.Load(),314159,civ,civ=="france"?"ottoman":"france",5,MapTopology.TwinTrails);
            p.age=4;p.resources=new Cost(5000,5000,5000);
            string building=World.DevelopmentFor(civ).building;
            return !location.HasValue&&w.Entities.Exists(e=>e.owner==0&&e.def.id==building)
                ?w.Entities.First(e=>e.owner==0&&e.def.id==building)
                :w.Spawn(building,0,location??new Vector2(38,32));
        }
        protected void Use(EntityState site)=>Accept(w.TraditionCommand(0,site));
        protected void Accept(GameCommand c)
        {
            var result=w.Issue(c);
            Assert.IsTrue(result.accepted,p.civilization+" "+result.reason);
        }
        protected void Order(EntityState unit,OrderKind kind,EntityState target=null)=>
            Accept(new GameCommand{kind=CommandKind.Order,actors=new[]{unit.id},order=kind,
                target=target?.id??0,point=target?.position??unit.position});
        protected void Until(Func<bool> ready,int maxTicks=700)
        {
            for(int i=0;i<maxTicks&&!ready();i++)w.Tick();
            Assert.IsTrue(ready(),p.civilization+" t="+w.Time);
        }
        protected void Restore()=>w=World.Restore(w.Rules,SnapshotCodec.Clone(w.CaptureState()));
        protected EntityState At(string id,EntityState origin,float x,float y=0,int owner=0)=>
            w.Spawn(id,owner,origin.position+new Vector2(x,y));
    }

    public sealed class TraditionTests : TraditionScenario
    {
        [Test] public void EveryCivilizationHasItsOwnActionLockedBeforeFortress()
        {
            var rules=Catalog.Load();
            var ids=new HashSet<string>();var names=new HashSet<string>();
            foreach(var civ in rules.civs)
            {
                var site=Begin(civ.id);var spec=World.TraditionFor(civ.id);
                Assert.NotNull(spec,civ.id);
                Assert.IsTrue(ids.Add(spec.id)&&names.Add(spec.name),civ.id);
                Assert.NotNull(rules.Entity(spec.portrait),civ.id);
                Assert.IsNotEmpty(spec.description,civ.id);
                Assert.IsTrue(World.TraditionBuilding(p,site),civ.id);
                p.age=3;
                Assert.IsTrue(w.EntityAvailable(0,site.def),civ.id);
                Assert.LessOrEqual(w.UnitAge(0,site.def),3,civ.id);
                Assert.IsTrue(w.Entities.Any(e=>e.owner==0&&w.CanConstruct(e,site.def.id)),civ.id+" cannot build "+site.def.id);
                p.age=2;
                var result=w.Issue(w.TraditionCommand(0,site));
                Assert.IsFalse(result.accepted,civ.id);
                Assert.AreEqual("Requires age 3",result.reason,civ.id);
                Assert.AreEqual(0,p.tradition.site);
            }
            Assert.AreEqual(26,ids.Count);
        }

        [Test] public void RejectsSpoofsAndDuplicateIntentsAndValidatesPersistentSite()
        {
            var site=Begin("france");
            var cmd=w.TraditionCommand(0,site);
            cmd.item=World.TraditionFor("river").id;
            Assert.IsFalse(w.Issue(cmd).accepted);
            cmd=w.TraditionCommand(0,site);cmd.actors=new[]{site.id,town.id};
            Assert.IsFalse(w.Issue(cmd).accepted);
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,At("trade_post",site,20,0,1))).accepted);
            cmd=w.TraditionCommand(0,site);
            Accept(cmd);
            Assert.IsFalse(w.Issue(cmd).accepted);
            Until(()=>w.Time>=p.tradition.readyAt);
            Assert.IsFalse(w.Issue(cmd).accepted);
            var saved=SnapshotCodec.Clone(w.CaptureState());
            saved.players[0].state.tradition.site=town.id;
            Assert.Throws<ArgumentException>(()=>World.ValidateSnapshot(w.Rules,saved));
            saved.players[0].state.tradition.site=site.id;
            saved.players[0].state.tradition.debt=1;
            Assert.Throws<ArgumentException>(()=>World.ValidateSnapshot(w.Rules,saved));
            Restore();
            Assert.AreEqual(site.id,w.TraditionSite(0).id);
            Use(w.Get(site.id));
            Assert.IsNull(w.TraditionSite(0));
        }
    }
}
