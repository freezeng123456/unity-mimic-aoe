using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class CaliforniaCapitolResearchTests
    {
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static GameCommand Research(EntityState capitol,string item) =>
            new GameCommand{kind=CommandKind.Research,actors=new[]{capitol.id},item=item};

        static GameCommand Ship(int player,string item) => new GameCommand{player=player,kind=CommandKind.Ship,item=item};

        static World CapitolMatch(RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,new[]{World.Mexico,"france","france","france"},
                new[]{0,1,0,2},5,MapTopology.Frontier);
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(12000,12000,12000);
            for(int player=0;player<4;player++)world.AwardXp(player,4000,0,"State Capitol test");
            Accept(world.Issue(Declare(Town(world))));
            world.Tick(15.1f);
            Deliver(world,World.CaliforniaStatehoodCard);
            world.Spawn(World.CaliforniaCapitol,0,Town(world).position+new Vector2(9,0));
            return world;
        }

        static EntityState Capitol(World world)=>world.Entities.Single(e=>e.def.id==World.CaliforniaCapitol);

        static string Supplies(World world,int player)=>world.ActiveShipmentCards(player).First(id=>
        {
            var card=world.Rules.Card(id);
            return string.IsNullOrEmpty(card.unit)&&string.IsNullOrEmpty(card.tech)&&card.travel>=8&&
                card.crates.food+card.crates.wood+card.crates.coin>0&&world.ShipmentReason(player,id)=="";
        });

        [Test]
        public void QuotesCountHostileUnitsAndPaymentsSurviveQueueReloadAndCancellation()
        {
            var world=CapitolMatch();
            var spies=world.Rules.Tech(World.CaliforniaSpies);
            var blockade=world.Rules.Tech(World.CaliforniaBlockade);
            int enemies=world.Entities.Count(e=>e.Alive&&e.owner is 1 or 3&&e.def.kind==EntityKind.Unit);
            Assert.Greater(enemies,0);
            Assert.AreEqual(75*enemies,world.ResearchCost(spies,0).coin);
            Assert.AreEqual(100*enemies,world.ResearchCost(blockade,0).coin);
            var position=Town(world).position+new Vector2(8,11);
            world.Spawn("villager",2,position);
            world.Spawn("house",1,position);
            world.Spawn("sheep",-1,position);
            Assert.AreEqual(75*enemies,world.ResearchCost(spies,0).coin);
            var capitol=Capitol(world);
            Assert.IsFalse(world.Issue(Research(Town(world),spies.id)).accepted);
            var bank=world.Players[0].resources;
            Accept(world.Issue(Research(capitol,spies.id)));
            Assert.AreEqual(new Cost(0,0,75*enemies),capitol.queue.Single().paid);
            Assert.IsFalse(world.Issue(Research(capitol,spies.id)).accepted);

            var enemy=world.Spawn("villager",1,position);
            Assert.AreEqual(75*(enemies+1),world.ResearchCost(spies,0).coin);
            int enemyId=enemy.id;
            world=Reload(world);
            Assert.AreEqual(enemies,Capitol(world).queue.Single().capitolEnemyUnitQuote);
            Assert.AreEqual(bank.coin-75*enemies,world.Players[0].resources.coin);
            var altered=SnapshotCodec.Clone(world.CaptureState());
            altered.entities.Single(e=>e.definition==World.CaliforniaCapitol).queue.Single().capitolEnemyUnitQuote++;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,altered));
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{capitol.id}}));
            Assert.AreEqual(bank,world.Players[0].resources);
            world.Get(enemyId).hp=0;
            Assert.AreEqual(75*enemies,world.ResearchCost(spies,0).coin,"A dead hostile unit is no longer included");
        }

        [Test]
        public void BlockadePausesEnemyOnlyAndResumesTheSameShipmentAfterTheResearcherResigns()
        {
            var world=CapitolMatch();
            foreach(var p in world.Players)p.age=4;
            string shipment=Supplies(world,1),allySupply=Supplies(world,2);
            var enemy=world.Players[1];
            int tokens=enemy.shipmentTokens;
            Accept(world.Issue(Ship(1,shipment)));
            world.Tick(2.1f);
            Accept(world.Issue(Research(Capitol(world),World.CaliforniaBlockade)));
            world.Tick(1.1f);
            Assert.IsTrue(world.IsShipmentBlockaded(1));
            Assert.IsTrue(world.IsShipmentBlockaded(3));
            Assert.IsFalse(world.IsShipmentBlockaded(2));
            Assert.AreEqual(World.BlockadeShipmentReason,world.Issue(Ship(1,shipment)).reason);
            Assert.AreEqual(tokens-1,enemy.shipmentTokens);
            float elapsed=enemy.shipments.Single().elapsed;
            Assert.Greater(elapsed,0);
            Accept(world.Issue(Ship(2,allySupply)));
            world=Reload(world);
            world.Tick(world.Rules.Card(shipment).travel+world.Rules.Card(allySupply).travel);
            Assert.AreEqual(elapsed,world.Players[1].shipments.Single().elapsed);
            Assert.IsEmpty(world.Players[2].shipments);

            Accept(world.Issue(new GameCommand{kind=CommandKind.Resign,player=0}));
            Assert.IsFalse(world.IsMatchEnded);
            Assert.IsFalse(world.IsShipmentBlockaded(1));
            world.Tick(world.Rules.Card(shipment).travel-elapsed+.2f);
            Assert.IsEmpty(world.Players[1].shipments);
            Assert.AreEqual(tokens-1,world.Players[1].shipmentTokens);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="ShipmentArrived"&&e.player==1));
        }

        [Test]
        public void SpiesSharesLiveEnemySightWithoutRevealingAllTerrainAndStopsOnResignation()
        {
            var world=CapitolMatch();
            var hidden=Enumerable.Range(8,13).SelectMany(x=>Enumerable.Range(8,13).Select(y=>new Vector2(x*5,y*5)))
                .Where(p=>world.Players.All(side=>world.Fog.At(side.id,p)==VisibilityState.Unexplored))
                .Where(p=>world.Entities.Where(e=>e.owner>=0).All(e=>
                    Vector2.Distance(e.position,p)>Mathf.CeilToInt(world.VisionRange(e))+3)).ToArray();
            Assert.IsNotEmpty(hidden);
            var scout=world.Spawn("villager",1,hidden[0]);
            var remote=hidden.OrderByDescending(p=>Vector2.Distance(p,scout.position)).First();
            Assert.IsFalse(world.IsVisible(0,scout));
            Assert.IsFalse(world.IsVisible(2,scout));
            Accept(world.Issue(Research(Capitol(world),World.CaliforniaSpies)));
            world.Tick(1.1f);
            Assert.IsTrue(world.IsVisible(0,scout));
            Assert.IsTrue(world.IsVisible(2,scout));
            Assert.IsFalse(world.IsVisible(3,scout));
            Assert.AreEqual(VisibilityState.Unexplored,world.Fog.At(0,remote));
            world=Reload(world);
            scout=world.Get(scout.id);
            Assert.IsTrue(world.IsVisible(0,scout));
            Vector2 old=scout.position;
            scout.position=remote;
            world.Tick(.5f);
            Assert.IsTrue(world.IsVisible(2,scout));
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,old));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Resign,player=0}));
            Assert.IsFalse(world.IsVisible(2,scout));
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(2,remote));
        }

        [Test]
        public void PreviousStatehoodRulesRestoreAndAllowTheNewResearch()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            TexasStatehoodTests.RemoveStatehoodCard(previous);
            CaliforniaUtilityWagonTests.RemoveUtilityWagons(previous);
            previous.techs=previous.techs.Where(t=>t.id is not (World.CaliforniaSpies or World.CaliforniaBlockade)).ToArray();
            var original=CapitolMatch(previous);
            var imported=World.Restore(rules,original.CaptureState());
            Assert.IsTrue(imported.HasCaliforniaStatehood(0));
            Assert.IsFalse(imported.IsShipmentBlockaded(1));
            Accept(imported.Issue(Research(Capitol(imported),World.CaliforniaSpies)));
        }
    }
}
