using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class TexasStatehoodTests
    {
        internal static void RemoveStatehoodCard(RuleCatalog rules)
        {
            TexasCommandTests.RemoveLeadershipRules(rules);
            rules.cards=rules.cards.Where(card=>card.id!=World.TexasStatehoodCard).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.TexasStatehoodPermit).ToArray();
            var route=rules.revolutions.Single(item=>item.id==World.TexasRevolt);
            route.cards=route.cards.Where(card=>card!=World.TexasStatehoodCard).ToArray();
        }

        static void Accept(CommandResult command)=>Assert.IsTrue(command.accepted,command.reason);
        static GameCommand Ship(string card)=>new GameCommand{kind=CommandKind.Ship,item=card};
        static GameCommand Research(EntityState capitol,string tech)=>
            new GameCommand{kind=CommandKind.Research,item=tech,actors=new[]{capitol.id}};

        static World Declared(RuleCatalog rules=null)
        {
            var world=Opening(rules:rules);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{Town(world).id}}));
            world.Tick(15.1f);
            return world;
        }

        static Vector2 Site(World world,EntityState wagon)
        {
            var center=Town(world).position;
            world.Fog.Reveal(0,center,23);
            var project=World.CaliforniaWagonProject(wagon.def.id);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,project,center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.CaliforniaWagonDeploymentReason(0,point,wagon.id)=="")return point;
            }
            throw new AssertionException("No clear "+project+" site");
        }

        [Test]
        public void ThePaidShipmentAndCapitolConstructionSurviveReloadBeforeCivilianRecovery()
        {
            var empire=Opening();
            Assert.IsFalse(empire.Issue(Ship(World.TexasStatehoodCard)).accepted);
            Accept(empire.Issue(Declare(Town(empire))));
            empire.Tick(15.1f);
            Assert.IsFalse(empire.Issue(Ship(World.TexasStatehoodCard)).accepted);

            var world=Declared();
            Assert.IsTrue(world.WorkerSourcesClosed(0));
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(World.CaliforniaCapitol)));
            Assert.IsFalse(world.Issue(Ship(World.CaliforniaStatehoodCard)).accepted);
            Assert.IsFalse(world.Issue(Ship(World.CaliforniaGoldRush)).accepted);
            int tokens=world.Players[0].shipmentTokens;
            Accept(world.Issue(Ship(World.TexasStatehoodCard)));
            world.Tick(12);
            world=Reload(world);
            Assert.IsFalse(world.Players[0].technologies.Contains(World.TexasStatehoodPermit));
            Assert.AreEqual(tokens-1,world.Players[0].shipmentTokens);
            world.Tick(world.Rules.Card(World.TexasStatehoodCard).travel);
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaCapitolWagon);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.TexasStatehoodPermit));
            Assert.IsFalse(world.HasCaliforniaStatehood(0));
            Assert.IsFalse(world.Issue(Ship(World.TexasStatehoodCard)).accepted);

            var site=Site(world,wagon);
            var stock=world.Players[0].resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item=World.CaliforniaCapitol,point=site}));
            Assert.AreEqual(stock,world.Players[0].resources);
            world=Reload(world);
            for(int i=0;i<400&&world.Get(wagon.id).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(wagon.id).Alive,world.Get(wagon.id).status);
            var capitol=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaCapitol);
            Assert.IsTrue(capitol.wagonFoundation);
            world=Reload(world);
            world.Tick(world.Rules.Entity(World.CaliforniaCapitol).time+.1f);
            capitol=world.Get(capitol.id);
            Assert.IsTrue(capitol.Complete);
            Assert.AreEqual(4,world.Players[0].age);
            Assert.IsTrue(world.WorkerSourcesClosed(0));
            Assert.That(world.CanBuild(0,World.CaliforniaCapitol,site),Does.Contain("limit"));
            var trail=world.Rules.Tech(World.CaliforniaTrail);
            Assert.AreEqual("Santa Fe Trail",world.ResearchName(0,trail));
            Assert.IsFalse(world.Issue(Research(capitol,World.MountainGoldRush)).accepted);
            Accept(world.Issue(Research(capitol,trail.id)));
            Assert.AreEqual(new Cost(0,1000,0),capitol.queue.Single().paid);
            world=Reload(world);
            world.Tick(trail.time+.1f);
            capitol=world.Get(capitol.id);
            foreach(var entry in new[]{(World.CaliforniaTownWagon,375f),(World.CaliforniaEstateWagon,225f),
                (World.CaliforniaTradingPostWagon,150f),(World.CaliforniaOutpostWagon,187.5f)})
            {
                Accept(world.Issue(new GameCommand{kind=CommandKind.Train,actors=new[]{capitol.id},item=entry.Item1}));
                Assert.AreEqual(new Cost(0,entry.Item2,0),capitol.queue.Last().paid);
            }
            world=Reload(world);
            world.Tick(10.1f);
            var townWagon=world.Entities.Single(e=>e.owner==0&&e.def.id==World.CaliforniaTownWagon);
            Assert.AreEqual(townWagon.def.speed*1.25f,world.Speed(townWagon),.001f);
            Assert.AreEqual(townWagon.def.hp*1.25f,world.MaxHp(townWagon),.001f);
        }

        [Test]
        public void TexasResearchUsesLiveEnemyPricingAndSharedBlockadeAndSightRules()
        {
            var world=Declared();
            Deliver(world,World.TexasStatehoodCard);
            var capitol=world.Spawn(World.CaliforniaCapitol,0,Town(world).position+new Vector2(9,0));
            var enemyTown=world.Entities.Single(e=>e.owner==1&&e.def.id=="town");
            Assert.IsFalse(world.IsVisible(0,enemyTown));
            int units=world.Entities.Count(e=>e.Alive&&e.owner==1&&e.def.kind==EntityKind.Unit);
            var spies=world.Rules.Tech(World.CaliforniaSpies);
            var blockade=world.Rules.Tech(World.CaliforniaBlockade);
            Assert.AreEqual(75*units,world.ResearchCost(spies,0).coin);
            Assert.AreEqual(100*units,world.ResearchCost(blockade,0).coin);
            Accept(world.Issue(Research(capitol,spies.id)));
            Accept(world.Issue(Research(capitol,blockade.id)));
            world=Reload(world);
            world.Tick(1.1f);
            Assert.IsTrue(world.IsVisible(0,world.Get(enemyTown.id)));
            world.Tick(1.1f);
            Assert.IsTrue(world.IsShipmentBlockaded(1));
            Assert.IsFalse(world.IsShipmentBlockaded(0));
            Assert.AreEqual(World.BlockadeShipmentReason,world.ShipmentReason(1,world.ActiveShipmentCards(1).First()));
            world=Reload(world);
            Assert.IsTrue(world.IsShipmentBlockaded(1));
        }

        [Test]
        public void OlderTexasSavesLoadAndForgedStatehoodPermitsAreRejected()
        {
            var rules=Catalog.Load();
            var old=SnapshotCodec.Clone(rules);
            RemoveStatehoodCard(old);
            var fresh=World.Restore(rules,Declared(old).CaptureState());
            var forged=SnapshotCodec.Clone(fresh.CaptureState());
            forged.players[0].technologies=forged.players[0].technologies.Append(World.TexasStatehoodPermit).ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,forged));
            Assert.IsTrue(fresh.HasTexasRevolt(0));
            Deliver(fresh,World.TexasStatehoodCard);
            var saved=SnapshotCodec.Clone(fresh.CaptureState());
            saved.players[0].technologies=saved.players[0].technologies.Append(World.MountainGoldRush).ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,saved));
        }
    }
}
