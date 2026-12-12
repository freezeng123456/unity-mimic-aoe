using System;
using System.Linq;
using NUnit.Framework;

namespace Frontier.Tests
{
    public sealed class RegionalShipmentTests
    {
        internal static void UsePreviousCatalog(RuleCatalog rules)
        {
            rules.techs=rules.techs.Where(t=>!World.IsCivicOrder(t.id)&&!World.DevelopmentResearch(t.id)&&!t.id.StartsWith("routes_",StringComparison.Ordinal)).ToArray();
            rules.cards=rules.cards.Where(c=>!c.id.StartsWith("routes_",StringComparison.Ordinal)).ToArray();
        }

        [TestCase(World.Aztec)]
        [TestCase(World.Haudenosaunee)]
        [TestCase(World.Inca)]
        public void DifferentRoutesKeepDistinctShipmentsAndOldSavesKeepTheirOriginalDeck(string civ)
        {
            var rules=Catalog.Load();
            var routes=new[]{"economy","military","technology"};
            var decks=routes.Select(route=>DeckLibrary.Preset(rules,civ,route)).ToArray();
            var cards=DeckLibrary.Available(rules,civ).Where(c=>c.id.StartsWith("routes_",StringComparison.Ordinal)).ToArray();
            Assert.AreEqual(12,cards.Length);
            foreach(var card in cards)
            {
                Assert.AreEqual(civ,card.civilization);
                Assert.AreEqual(1,decks.Count(deck=>deck.Contains(card.id)),card.id);
                Assert.IsFalse(DeckLibrary.CardAllowed(rules,"france",card));
                int route=Array.FindIndex(routes,r=>card.id.StartsWith("routes_"+r+"_",StringComparison.Ordinal));
                Assert.Contains(card.id,decks[route]);
            }
            var common=decks[0].Intersect(decks[1]).Intersect(decks[2]).Count();
            Assert.LessOrEqual(common,17,civ);
            var prior=SnapshotCodec.Clone(rules);
            UsePreviousCatalog(prior);
            var old=new World(prior,42,civ,"france",5,MapTopology.Frontier);
            var loaded=World.Restore(rules,SnapshotCodec.Clone(old.CaptureState()));
            CollectionAssert.AreEqual(old.Players[0].deck,loaded.Players[0].deck);
            Assert.IsFalse(loaded.Players[0].deck.Any(id=>id.StartsWith("routes_",StringComparison.Ordinal)));
        }

        [TestCase(World.Aztec,"economy")]
        [TestCase(World.Aztec,"military")]
        [TestCase(World.Aztec,"technology")]
        [TestCase(World.Haudenosaunee,"economy")]
        [TestCase(World.Haudenosaunee,"military")]
        [TestCase(World.Haudenosaunee,"technology")]
        [TestCase(World.Inca,"economy")]
        [TestCase(World.Inca,"military")]
        [TestCase(World.Inca,"technology")]
        public void StandardAiUsesItsRouteFromAnUnmodifiedOpening(string civ,string preset)
        {
            var world=new World(Catalog.Load(),314159,civ,"france",5,MapTopology.Winding);
            var p=world.Players[0];
            p.deck.Clear();
            p.deck.AddRange(DeckLibrary.Preset(world.Rules,civ,preset));
            var opponent=world.Players[1];
            opponent.deck.Clear();
            opponent.deck.AddRange(DeckLibrary.Preset(world.Rules,"france","military"));
            var simulation=new MatchSimulation(world,new[]{0,1},"standard");
            int cursor=world.Events.Count;
            string firstSoldier="";
            int workersAtAge=0;
            bool delivered=false;
            for(int i=0;i<4200&&simulation.Step();i++)
            {
                for(;cursor<world.Events.Count;cursor++)
                {
                    var e=world.Events[cursor];
                    if(e.player!=0)continue;
                    if(e.kind=="AgeRouteChosen"&&workersAtAge==0)
                        workersAtAge=world.Entities.Count(unit=>unit.Alive&&unit.owner==0&&unit.Worker);
                    if(e.kind=="UnitTrained"&&firstSoldier==""&&world.Get(e.target)?.Military==true)
                        firstSoldier=e.message;
                    if(e.kind=="ShipmentArrived"&&p.sentCards.Any(id=>id.StartsWith("routes_"+preset+"_",StringComparison.Ordinal)&&
                        e.message.StartsWith(world.Rules.Card(id).name,StringComparison.Ordinal)))delivered=true;
                }
                if(delivered&&firstSoldier!=""&&workersAtAge>0&&p.sentCards.Count>=3)break;
            }
            var opening=world.Events.Where(e=>e.player==0&&e.kind is "AgeRouteChosen" or "ShipmentSent" or "ShipmentArrived")
                .Select(e=>$"{e.time:F1} {e.kind} {e.message}").Take(10);
            TestContext.WriteLine($"{civ} {preset} workers={workersAtAge} trained={firstSoldier} seconds={world.Time:F1} | "+string.Join(" | ",opening));
            Assert.IsTrue(delivered,"No shipment from this route arrived");
            Assert.Greater(workersAtAge,0);
            Assert.IsNotEmpty(firstSoldier,"No locally trained soldier");
        }

        internal static World DeliverEconomyUpgrade(World world,string key)
        {
            var owner=world.Players[0];
            owner.age=2;
            owner.shipmentTokens=1;
            owner.deck.Clear();
            owner.deck.AddRange(DeckLibrary.Preset(world.Rules,owner.civilization,"economy"));
            var card="routes_economy_"+key;
            var result=world.Issue(new GameCommand{kind=CommandKind.Ship,item=card});
            Assert.IsTrue(result.accepted,result.reason);
            for(int i=0;i<80;i++)world.Tick();
            Assert.AreEqual(1,owner.shipments.Count);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            for(int i=0;i<300&&restored.Players[0].shipments.Count>0;i++)restored.Tick();
            Assert.Contains("routes_"+key,restored.Players[0].technologies.ToList());
            return restored;
        }
    }
}
