using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FrontierShipmentTests
    {
        static readonly string[] Nations={
            "coast","river","france","ottoman","wayfarer","highland","portuguese",
            "spanish","german","swedish","japanese","chinese","indian","russia",
            "hausa","ethiopia","inca","haudenosaunee","aztec","italian","malta",
            "lakota","usa","mexico","denmark","poland"
        };
        static CommandResult Ship(World world,string id,int player=0)=>
            world.Issue(new GameCommand{kind=CommandKind.Ship,player=player,item=id});

        static void Run(World world,int count)
        {for(int i=0;i<count;i++)world.Tick();}

        [TestCaseSource(nameof(Nations))]
        public void PresetsAndTeamDeliverySurviveReload(string civ)
        {
            var rules=Catalog.Load();
            string team="team_pact_"+civ,muster="muster_"+civ;
            var pact=rules.Card(team);
            Assert.IsTrue(pact.teamTech);
            var ally=civ=="france"?"river":"france";
            Assert.IsFalse(DeckLibrary.CardAllowed(rules,ally,pact));
            Assert.IsFalse(DeckLibrary.CardAllowed(rules,ally,rules.Card(muster)));
            foreach(string name in new[]{"military","technology","economy"})
            {
                var preset=DeckLibrary.Preset(rules,civ,name);
                Assert.AreEqual(rules.deckCapacity,preset.Count);
                Assert.AreEqual("",DeckLibrary.Validate(rules,civ,preset));
                Assert.Contains(team,preset,name);
                if(name=="military")Assert.Contains(muster,preset);
            }
            var world=new World(rules,314159,new[]{civ,ally,ally,civ},new[]{0,1,0,1},5);
            var p=world.Players[0];
            p.deck.Clear();p.deck.Add(team);p.shipmentTokens=1;p.age=3;
            Assert.IsFalse(Ship(world,team).accepted);
            Assert.AreEqual(1,p.shipmentTokens);
            p.age=4;
            var result=Ship(world,team);
            Assert.IsTrue(result.accepted,result.reason);
            Assert.IsFalse(Ship(world,team).accepted);
            Assert.AreEqual(0,p.shipmentTokens);
            Run(world,140);
            Assert.IsFalse(world.Players[2].technologies.Contains(pact.tech));
            world=World.Restore(rules,world.CaptureState());
            Run(world,330);
            Assert.IsEmpty(world.Players[0].shipments);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="AlliedShipment"&&e.player==2));
            world=World.Restore(rules,world.CaptureState());
            foreach(var owner in world.Players)
                Assert.AreEqual(owner.team==0,owner.technologies.Contains(pact.tech),owner.civilization);
            Assert.AreEqual(0,world.Players[2].shipsSent);
            Assert.AreEqual(1,world.Players[2].age);
        }

        [TestCaseSource(nameof(Nations))]
        public void RealMusterScalesWithTheSelectedEconomy(string civ)
        {
            var w=new World(Catalog.Load(),314159,civ,"coast",5);
            var owner=w.Players[0];owner.age=3;owner.shipmentTokens=1;
            var card=w.Rules.Card("muster_"+civ);
            owner.deck.Clear();owner.deck.Add(card.id);
            int max=card.musterStep*card.musterCap;
            Assert.That(w.ShipmentCargoCount(0,card),Is.InRange(card.count,card.count+card.musterCap));
            switch(card.musterBasis)
            {
                case "treasures":owner.treasuresClaimed=max;break;
                case "shipments":owner.shipsSent=max;break;
                case "gathered_food":owner.gathered.food=max;break;
                case "research":
                    foreach(var tech in w.Rules.techs.Where(t=>t.id.StartsWith("pact_",StringComparison.Ordinal)).Take(max))
                        w.ApplyTechnology(0,tech.id);
                    break;
                default:
                    string type=card.musterBasis switch {
                        "workers"=>w.WorkerDefinition(0).id,"defenses"=>"tower","harbors"=>"dk_customs_house",_=>card.musterBasis};
                    for(int i=0;i<max;i++)
                        w.Spawn(type,0,new Vector2(8+(i%4)*7,52+7*(i/4)));
                    break;
            }
            int expected=card.count+card.musterCap;
            Assert.AreEqual(expected,w.ShipmentCargoCount(0,card));
            owner.populationCap=200;
            int before=w.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==card.unit);
            var result=Ship(w,card.id);
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(expected,owner.shipments.Single().quotedUnits);
            Assert.AreEqual(0,owner.shipmentTokens);
            Run(w,420);
            Assert.IsTrue(owner.shipments.Count==0,owner.shipments.FirstOrDefault()?.waiting);
            Assert.AreEqual(before+expected,w.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==card.unit));
        }

        [Test] public void LostManorsDoNotShrinkCargoAndDuplicateTeamOrdersCostNothing()
        {
            var w=new World(Catalog.Load(),314159,new[]{"coast","ottoman","coast","france"},new[]{0,1,0,1},5);
            var p=w.Players[0];var ally=w.Players[2];p.age=ally.age=4;p.shipmentTokens=2;ally.shipmentTokens=1;
            var muster=w.Rules.Card("muster_coast");var team=w.Rules.Card("team_pact_coast");
            p.deck.Clear();p.deck.Add(muster.id);p.deck.Add(team.id);
            ally.deck.Clear();ally.deck.Add(team.id);
            var first=w.Spawn("house",0,new Vector2(12,38));
            w.Spawn("house",0,new Vector2(21,37));
            Assert.IsTrue(Ship(w,muster.id).accepted);
            var order=p.shipments.Single();
            Assert.AreEqual(6,order.quotedUnits);
            w.Remove(first);
            Assert.AreEqual(5,w.ShipmentCargoCount(0,muster));
            Assert.AreEqual(6,w.ShipmentCargoCount(0,muster,order));
            Assert.IsTrue(Ship(w,team.id).accepted);
            Assert.IsFalse(Ship(w,team.id,2).accepted);
            Assert.AreEqual(1,ally.shipmentTokens);
            Run(w,60);
            var state=w.CaptureState();
            var broken=SnapshotCodec.Clone(state);
            broken.players[0].shipments[0].quotedUnits+=20;
            Assert.Throws<ArgumentException>(()=>World.Restore(w.Rules,broken));
            w=World.Restore(w.Rules,state);
            var wood=w.Entities.First(e=>e.def.id=="tree");
            var worker=w.Entities.First(e=>e.owner==2&&e.Worker);
            float baseline=w.GatherRate(worker,wood);
            Run(w,760);
            Assert.AreEqual(6,w.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id=="longbow"));
            Assert.IsFalse(Ship(w,team.id,2).accepted);
            Assert.AreEqual(1,w.Players[2].shipmentTokens);
            Assert.AreEqual(baseline*1.12f,w.GatherRate(worker,wood),.001f);
        }
    }
}
