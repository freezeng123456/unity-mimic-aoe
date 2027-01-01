using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ForeignMissionTests
    {
        private static GameCommand Order(EntityState site,CommandKind kind,string id)=>
            new GameCommand{kind=kind,player=site.owner,actors=new[]{site.id},item=id};

        private static void Accept(CommandResult r)=>Assert.IsTrue(r.accepted,r.reason);
        private static void Seconds(World w,float n){for(int i=0;i<Mathf.CeilToInt(10*n);i++)w.Tick();}

        [TestCase(World.Chinese)]
        [TestCase(World.Indian)]
        public void PaidConstructionActivatesRealExportTradeoffAndDestructionRestoresGathering(string civ)
        {
            var w=new World(Catalog.Load(),314159,civ,"france",5);
            var p=w.Players[0];p.resources=new Cost(5000,5000,5000);
            var builder=w.Entities.First(e=>e.owner==0&&e.Worker);
            var point=new Vector2(40,26);
            var construct=Order(builder,CommandKind.Build,World.Consulate);
            construct.point=point;
            w.Fog.Reveal(0,point,12);
            Assert.IsFalse(w.Issue(construct).accepted);
            p.age=2;
            Accept(w.Issue(construct));
            var site=w.Entities.Single(e=>e.owner==0&&e.def.id==World.Consulate);
            Assert.AreEqual(w.EntityCost(0,site.def),site.paidConstruction);
            Seconds(w,65);
            Assert.IsTrue(site.Complete);
            var wood=w.Entities.First(e=>e.def.id=="tree");
            builder.position=wood.position+Vector2.right;
            w.Fog.Tick(w.Entities);
            var harvest=Order(builder,CommandKind.Order,"");
            harvest.order=OrderKind.Gather;harvest.target=wood.id;
            Accept(w.Issue(harvest));
            float rate=w.GatherRate(builder,wood);
            Seconds(w,5);
            Assert.Greater(p.export,.01f);
            Assert.AreEqual(.05f*p.gathered.wood,p.export,.001f);
            Accept(w.Issue(Order(site,CommandKind.ExportPolicy,"foreign")));
            Assert.AreEqual(rate*.92f,w.GatherRate(builder,wood),.0001f);
            float before=p.export,lumber=p.gathered.wood;
            Seconds(w,4);
            Assert.Greater(p.export,before);
            Assert.AreEqual(.1f*(p.gathered.wood-lumber),p.export-before,.001f);
            var copy=World.Restore(w.Rules,w.CaptureState());
            Assert.IsTrue(copy.Players[0].intensiveExport);
            copy.Remove(copy.Get(site.id));
            Assert.IsFalse(copy.Players[0].intensiveExport);
            Assert.AreEqual(rate,copy.GatherRate(copy.Get(builder.id),copy.Get(wood.id)),.0001f);
        }

        [TestCase(World.Chinese,World.MissionBritain)]
        [TestCase(World.Chinese,World.MissionFrance)]
        [TestCase(World.Chinese,World.MissionRussia)]
        [TestCase(World.Chinese,World.MissionGermany)]
        [TestCase(World.Indian,World.MissionBritain)]
        [TestCase(World.Indian,World.MissionFrance)]
        [TestCase(World.Indian,World.MissionPortugal)]
        [TestCase(World.Indian,World.MissionOttomans)]
        public void EachPartnerRequiresNegotiationAndOnlyItsOwnContingentsArrive(string civ,string mission)
        {
            var w=new World(Catalog.Load(),314159,civ,World.Japanese,5);
            var p=w.Players[0];p.age=4;p.export=900;
            for(int i=0;i<3;i++)w.Spawn(civ==World.Chinese?World.ChineseVillage:"house",0,new Vector2(14+i*7,52));
            var site=w.Spawn(World.Consulate,0,new Vector2(40,26));
            var foreign=w.Spawn(World.Consulate,1,new Vector2(91,108));
            w.Players[1].age=4;w.Players[1].export=900;
            Assert.AreEqual(4,World.RelationsFor(civ).Count);
            Assert.IsFalse(w.Issue(Order(foreign,CommandKind.ConsulateRelation,mission)).accepted);
            Assert.IsFalse(w.Issue(Order(site,CommandKind.ConsulateRelation,civ==World.Chinese?
                World.MissionOttomans:World.MissionRussia)).accepted);
            Assert.IsFalse(w.Issue(Order(site,CommandKind.ConsulateRelation,"isolation")).accepted);
            Assert.IsFalse(w.Issue(Order(site,CommandKind.ConsulateRecruit,World.MeijiRestorationTechnology)).accepted);
            var partner=World.GetConsulateRelation(mission);
            Assert.IsFalse(w.Issue(Order(site,CommandKind.ConsulateRecruit,partner.offers.First().id)).accepted);
            Accept(w.Issue(Order(site,CommandKind.ConsulateRelation,mission)));
            Assert.AreEqual(850,p.export);
            Assert.IsEmpty(w.ActiveConsulateRelation(0));
            Seconds(w,10);
            w=World.Restore(w.Rules,w.CaptureState());
            Seconds(w,21);
            Assert.AreEqual(mission,w.ActiveConsulateRelation(0));
            float remaining=850;
            foreach(var offer in partner.offers)
            {
                Accept(w.Issue(Order(w.Get(site.id),CommandKind.ConsulateRecruit,offer.id)));
                remaining-=offer.exportCost;
                Assert.AreEqual(remaining,w.Players[0].export);
            }
            Assert.Greater(w.Players[0].reservedPopulation,0);
            w=World.Restore(w.Rules,w.CaptureState());
            Seconds(w,partner.offers.Sum(o=>o.seconds)+2);
            foreach(var offer in partner.offers)
                Assert.AreEqual(offer.count,w.Entities.Count(e=>e.owner==0&&e.def.id==offer.unit&&e.Alive),offer.unit);
            Assert.AreEqual(0,w.Players[0].reservedPopulation);
            Assert.AreEqual(2,w.Events.Count(e=>e.kind=="ConsulateContingentArrived"));
            w.Remove(w.Get(site.id));
            Assert.IsEmpty(w.ActiveConsulateRelation(0));
        }
    }
}
