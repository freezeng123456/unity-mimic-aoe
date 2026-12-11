using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class MexicanCoastalShipmentTests
    {
        internal static void RemoveCoastalRules(RuleCatalog rules)
        {
            ContractRecruitmentTests.RemoveCurrentContracts(rules);
            rules.entities=rules.entities.Where(unit=>unit.id!=World.DockWagon).ToArray();
            rules.cards=rules.cards.Where(card=>card.id is not (World.GulfOfMexico or World.MichoacanFishermen or World.MichoacanCollege)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id is not (World.MichoacanState or World.MichoacanCollegeTech)).ToArray();
            rules.ageChoices=rules.ageChoices.Where(choice=>choice.id!=World.MichoacanAge).ToArray();
        }

        static World Open(RuleCatalog rules=null,string map=MapTopology.River)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Mexico,"france",5,map);
            Prepare(world);
            var town=Town(world);
            for(int i=0;i<3;i++)world.Spawn("house",0,town.position+new Vector2(-9,-12+i*7));
            return world;
        }

        static void Prepare(World world)
        {
            var player=world.Players[0];
            player.resources=new Cost(5000,5000,5000);
            player.deck.Clear();
            if(world.Rules.Card(World.GulfOfMexico)!=null)player.deck.Add(World.GulfOfMexico);
            player.deck.Add("mx_ranch_timbers_1");
            player.deck.Add("mx_valley_settlers_1");
            world.AwardXp(0,3500,0,"Mexican coastal shipment test");
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static CommandResult Ship(World world,string card)=>world.Issue(new GameCommand{kind=CommandKind.Ship,item=card});

        static void AgeMichoacan(World world)
        {
            var choice=world.AgeChoices(0,2).Single(c=>c.id==World.MichoacanAge);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{Town(world).id},choice=choice.id}));
            world.Tick(Town(world).queue.Single().duration+.1f);
            Assert.Contains(World.MichoacanFishermen,world.ActiveShipmentCards(0));
            Assert.Contains(World.MichoacanCollege,world.ActiveShipmentCards(0));
        }

        static void Until(World world,Func<bool> predicate,int steps)
        {
            for(int i=0;i<steps&&!predicate();i++)world.Tick(.1f);
            Assert.IsTrue(predicate(),"Timed out at "+world.Time);
        }

        [Test]
        public void GulfDeliversAnAgeOneFreeDockWagonAndItsQuayContinuesAfterReload()
        {
            var world=Open();
            var player=world.Players[0];
            player.resources=new Cost(500,2,90);
            Deliver(world,World.GulfOfMexico);
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.DockWagon);
            var point=new Vector2(55,28);
            world.Fog.Reveal(0,point,12);
            StringAssert.Contains("Requires age 2",world.CanBuild(0,"dock",point));
            Assert.AreEqual("",world.DockWagonDeploymentReason(0,point,wagon.id));
            Assert.IsTrue(world.CanConstruct(wagon,"dock"));
            var startFunds=player.resources;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,item="dock",actors=new[]{wagon.id},point=point}));
            world=Reload(world);
            Until(world,()=>world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id=="dock"),270);
            var port=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id=="dock");
            Assert.IsTrue(port.wagonFoundation);
            Assert.AreEqual(default(Cost),port.paidConstruction);
            Assert.IsFalse(world.Get(wagon.id).Alive);
            float at=world.Time;
            float expected=port.def.time*.5f*(1-port.construction);
            world=Reload(world);
            port=world.Get(port.id);
            Until(world,()=>port.Complete,560);
            Assert.That(world.Time-at,Is.EqualTo(expected).Within(.2f));
            Assert.AreEqual(startFunds,world.Players[0].resources);
            Assert.AreEqual(1,world.Players[0].age);
        }

        [Test]
        public void GulfGivesEachActiveAllyOneCartAndOnlyTheTeamSeesTheTimedSurvey()
        {
            var world=new World(Catalog.Load(),314159,new[]{World.Mexico,"france","coast",World.Portuguese},new[]{0,0,1,1},5,MapTopology.Estuary);
            Prepare(world);
            var shipsToReveal=world.Layout.PatrolPoints.Select(point=>world.Spawn("fishing_boat",2,point)).ToArray();
            world.Fog.Tick(world.Entities);
            var target=shipsToReveal.FirstOrDefault(ship=>!world.IsVisible(0,ship)&&!world.IsVisible(1,ship));
            Assert.IsNotNull(target,"Choose a ship outside both allied starting patrols");
            Deliver(world,World.GulfOfMexico);
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id==World.DockWagon&&e.owner==0));
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id==World.DockWagon&&e.owner==1));
            Assert.AreEqual(0,world.Entities.Count(e=>e.Alive&&e.def.id==World.DockWagon&&e.owner>=2));
            Assert.IsTrue(world.IsVisible(0,target));
            Assert.IsTrue(world.IsVisible(1,target));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="GulfSurvey"));
            world=Reload(world);target=world.Get(target.id);
            world.Tick(World.GulfSurveySeconds+.1f);
            Assert.IsFalse(world.IsVisible(0,target));
            Assert.IsFalse(world.IsVisible(1,target));
        }

        [Test]
        public void FishermenLockDispatchCountAndLaunchAfterTheirFirstPortWithHousingWaits()
        {
            var world=Open();
            Assert.IsFalse(Ship(world,World.MichoacanFishermen).accepted);
            Deliver(world,"mx_ranch_timbers_1");
            AgeMichoacan(world);
            Accept(Ship(world,World.MichoacanFishermen));
            Accept(Ship(world,"mx_valley_settlers_1"));
            var player=world.Players[0];
            Assert.AreEqual(2,player.shipments.Single(job=>job.card==World.MichoacanFishermen).quotedUnits);
            Assert.AreEqual(3,player.shipsSent);
            world=Reload(world);
            player=world.Players[0];
            world.Tick(world.Rules.Card(World.MichoacanFishermen).travel+.1f);
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id==World.DockWagon));
            Assert.AreEqual(0,world.Entities.Count(e=>e.Alive&&e.def.id=="fishing_boat"));
            Assert.AreEqual(2,player.rewards.Single().count);
            StringAssert.Contains("harbor",player.rewards.Single().waiting);
            world=Reload(world);player=world.Players[0];
            var dock=world.Spawn("dock",0,new Vector2(55,28));
            int ordinaryUnits=player.populationCap-player.usedPopulation-1;
            for(int i=0;i<ordinaryUnits;i++)
                world.Spawn("pike",0,new Vector2(27+(i%8)*1.5f,14-(i/8)*1.5f));
            Assert.AreEqual(1,player.populationCap-player.usedPopulation);
            world.Tick(.1f);
            Assert.AreEqual(1,player.rewards.Single().count);
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id=="fishing_boat"));
            world.Tick(.1f);
            StringAssert.Contains("population",player.rewards.Single().waiting);
            world.Spawn("house",0,Town(world).position+new Vector2(-9,12));
            world.Tick(.1f);
            Assert.IsFalse(player.rewards.Any(job=>job.shipmentSource==World.MichoacanFishermen));
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==dock.owner&&e.def.id=="fishing_boat"));
        }

        [Test]
        public void CollegeGrantsExperienceAndPermanentSightWithAnExpiringEnemySurvey()
        {
            var world=Open();
            AgeMichoacan(world);
            var town=Town(world);
            var soldier=world.Entities.First(e=>e.Alive&&e.owner==0&&e.Worker);
            var enemy=world.Spawn("musketeer",1,new Vector2(104,108));
            float townVision=world.VisionRange(town);
            float soldierVision=world.VisionRange(soldier);
            Assert.IsFalse(world.IsVisible(0,enemy));
            Deliver(world,World.MichoacanCollege);
            Assert.AreEqual(townVision+8,world.VisionRange(town));
            Assert.AreEqual(soldierVision+4,world.VisionRange(soldier));
            Assert.IsTrue(world.IsVisible(0,enemy));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Experience"&&e.message=="Colegio de San Nicolas"&&e.amount==500));
            world=Reload(world);
            world.Tick(World.MichoacanSurveySeconds+.1f);
            Assert.IsFalse(world.IsVisible(0,world.Get(enemy.id)));
            Assert.AreEqual(townVision+8,world.VisionRange(world.Get(town.id)));
        }

        [Test]
        public void SavedGameFromBeforeMichoacanCanChooseTheNewState()
        {
            var rules=Catalog.Load();
            var old=SnapshotCodec.Clone(rules);
            RemoveCoastalRules(old);
            var world=Open(old);
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            AgeMichoacan(world);
        }
    }
}
