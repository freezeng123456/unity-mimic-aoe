using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ItalianGalleassTests
    {
        [Test]
        public void DockAndShipmentsShareTheLimitAndRecruitItalianInfantryAtShore()
        {
            var world = Opening();
            var player = world.Players[0];
            var dock = world.Spawn("dock",0,new Vector2(55,28));
            var ship = Moor(world);
            const string pair = World.Galleass+"_pair_3";
            AddCard(world,pair);
            Assert.That(world.ShipmentReason(0,pair),Does.Contain("age 3"));
            player.age=3;
            Accept(Train(world,dock,World.Galleass));
            Assert.AreEqual(new Cost(0,400,400),dock.queue.Single().paid);
            Assert.That(world.ShipmentReason(0,pair),Does.Contain("limit"));
            Accept(world.Issue(new GameCommand {kind=CommandKind.CancelQueue,player=0,actors=new[]{dock.id}}));
            Accept(Ship(world,pair));
            Assert.That(Train(world,dock,World.Galleass).reason,Does.Contain("limit"));
            Assert.AreEqual(new Cost(5000,5000,4500),player.resources);
            Assert.IsFalse(Train(world,ship,"villager").accepted);
            Accept(Train(world,ship,"italian_billman"));
            Assert.That(Ability(world,ship,true).reason,Does.Contain("anchored"));
            Assert.That(Ability(world,ship,false).reason,Does.Contain("anchored"));
            world=Reload(world);
            Assert.AreEqual("italian_billman",world.Get(ship.id).queue.Single().item);
            world.Tick(world.Rules.Card(pair).travel+.1f);
            Assert.AreEqual(3,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.Galleass));
            Assert.That(world.Entities,Has.Some.Matches<EntityState>(e=>e.Alive&&e.owner==0&&e.def.id=="italian_billman"&&!world.IsWater(e.position)));
            TestContext.WriteLine("GALLEASS_PRODUCTION ageII=400w400c ageIII_pair=500c cap=3 army=Italian_Billman");
        }

        [Test]
        public void RamPursuesOnlyHostileShipsAndStartsCooldownOnImpact()
        {
            var world=Opening();
            var ship=Moor(world);
            var enemy=world.Spawn("frigate",1,new Vector2(60,29));
            var friendly=world.Spawn("gunboat",0,new Vector2(63,29));
            var land=world.Spawn("musketeer",1,new Vector2(54,26));
            foreach(var e in new[]{ship,enemy,friendly,land})e.attackReadyAt=1000;
            world.Tick(.1f);
            Assert.IsFalse(Ability(world,ship,false,friendly.id).accepted);
            Assert.IsFalse(Ability(world,ship,false,land.id).accepted);
            Assert.IsFalse(world.Issue(new GameCommand {kind=CommandKind.Order,player=0,actors=new[]{ship.id},order=OrderKind.GalleassRam,target=enemy.id}).accepted);

            Accept(Ability(world,ship,false,enemy.id));
            world.Tick(.2f);
            Assert.AreEqual(0,ship.galleassRamReadyAt);
            Accept(world.Issue(new GameCommand {kind=CommandKind.Order,player=0,actors=new[]{ship.id},order=OrderKind.Stop}));
            Assert.IsEmpty(ship.orders);
            Assert.AreEqual(0,ship.galleassRamReadyAt);

            var start=ship.position;
            Accept(Ability(world,ship,false,enemy.id));
            world=Reload(world);
            ship=world.Get(ship.id);
            enemy=world.Get(enemy.id);
            float health=enemy.hp;
            float friendlyHealth=world.Get(friendly.id).hp;
            Advance(world,()=>ship.galleassRamReadyAt>0,18);
            Assert.Greater(Vector2.Distance(ship.position,start),5);
            Assert.AreEqual(health-220*(1-enemy.def.siegeResist),enemy.hp,.01);
            Assert.AreEqual(friendlyHealth,world.Get(friendly.id).hp);
            Assert.AreEqual(world.Time+60,ship.galleassRamReadyAt,.001);
            Assert.That(Ability(world,ship,false,enemy.id).reason,Does.Contain("recharging"));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="GalleassRamImpact"&&e.entity==ship.id));
            Assert.AreEqual(ship.galleassRamReadyAt,Reload(world).Get(ship.id).galleassRamReadyAt,.001);
            TestContext.WriteLine($"GALLEASS_RAM travelled={Vector2.Distance(ship.position,start):F2} cooldown=60 damage={health-enemy.hp:F1}");
        }

        [Test]
        public void RamSailsAroundAnObstructedWaterLaneBeforeStriking()
        {
            var world=Opening();
            var ship=Moor(world);
            var enemy=world.Spawn("gunboat",1,new Vector2(60,26));
            ship.attackReadyAt=enemy.attackReadyAt=1000;
            world.WaterNavigation.SetBlocked(new Vector2(60,22),.5f,true);
            world.Tick(.1f);
            Assert.IsFalse(world.WaterNavigation.ClearLine(ship.position,enemy.position,0));
            Accept(Ability(world,ship,false,enemy.id));
            float lateral=0;
            for(int i=0;i<180&&ship.galleassRamReadyAt==0;i++)
            {
                world.Tick(.1f);
                lateral=Math.Max(lateral,Math.Abs(ship.position.x-60));
                Assert.IsTrue(world.WaterNavigation.IsWalkable(ship.position,ship.def.radius));
            }
            Assert.Greater(lateral,1);
            Assert.Greater(ship.galleassRamReadyAt,0);
            Assert.IsTrue(world.WaterNavigation.ClearLine(ship.position,enemy.position,0));
            TestContext.WriteLine($"GALLEASS_CLEARANCE lateral_detour={lateral:F2} struck_after_clear_line=true");
        }

        [Test]
        public void RoundelIsGroundTargetedAndBothUpgradesApplyAfterShipment()
        {
            var world=Opening();
            var ship=Moor(world);
            var north=world.Spawn("gunboat",1,new Vector2(60,24));
            var south=world.Spawn("gunboat",1,new Vector2(60,12));
            var friendly=world.Spawn("gunboat",0,new Vector2(61,24));
            foreach(var e in new[]{ship,north,south,friendly})e.attackReadyAt=1000;
            float northHp=north.hp,southHp=south.hp,friendHp=friendly.hp;
            world.Tick(.1f);
            Accept(Ability(world,ship,true));
            Assert.AreEqual(16,world.Projectiles.Count(p=>p.galleassRoundel&&p.target==0));
            Assert.AreEqual(0,ship.galleassRamReadyAt);
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.projectiles.First(p=>p.galleassRoundel).source=friendly.id;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));

            world=Reload(world);
            ship=world.Get(ship.id);
            var retreat=world.Get(south.id);
            retreat.position-=Vector2.up*4;
            world.Tick(1);
            Assert.Less(world.Get(north.id).hp,northHp);
            Assert.AreEqual(southHp,retreat.hp);
            Assert.AreEqual(friendHp,world.Get(friendly.id).hp);
            Assert.IsFalse(world.Projectiles.Any(p=>p.galleassRoundel));

            world.Players[0].age=3;
            string captain="card_"+World.GalleassSopracomito;
            string drill="card_"+World.GalleassRoundelDrill;
            AddCard(world,captain);
            AddCard(world,drill);
            float originalRange=world.RangedRange(ship);
            Accept(Ship(world,drill));
            world.Tick(world.Rules.Card(drill).travel+.1f);
            Assert.AreEqual(25,world.GalleassRoundelRange(0));
            Assert.AreEqual(originalRange+3,world.RangedRange(ship),.001);
            world.Tick(ship.galleassRoundelReadyAt-world.Time+.01f);
            Accept(Ship(world,captain));
            Accept(Ability(world,ship,true));
            Assert.AreEqual(16,world.Projectiles.Count(p=>p.galleassRoundel&&p.damage==55));
            Assert.AreEqual(16,Reload(world).Projectiles.Count(p=>p.galleassRoundel));
            world.Tick(world.Rules.Card(captain).travel+.1f);
            Assert.AreEqual(30,world.GalleassAbilityRecharge(0));
            Assert.That(ship.galleassRoundelReadyAt-world.Time,Is.InRange(0f,13f));
            world.Tick(14);
            Accept(Ability(world,ship,true));
            Assert.AreEqual(16,world.Projectiles.Count(p=>p.galleassRoundel&&p.damage==55));
            Assert.AreEqual(ship.galleassRoundelReadyAt,world.Time+30,.001);
            Assert.AreEqual(16,Reload(world).Projectiles.Count(p=>p.galleassRoundel));
            TestContext.WriteLine("GALLEASS_ROUNDEL shots=16 saved_midflight ground_hit=1 moved_target=0 friendly_damage=0 upgraded=55/25/30s");
        }

        [TestCase(1)]
        [TestCase(2)]
        public void FleetAiChoosesRamForASingleNearbyThreatAndRoundelForTwo(int enemyShips)
        {
            var world=Opening();
            var ship=Moor(world);
            world.Spawn("gunboat",1,new Vector2(60,23));
            if(enemyShips==2)world.Spawn("gunboat",1,new Vector2(63,14));
            world.Tick(.1f);
            var own=world.Entities.Where(e=>e.Alive&&e.owner==0).ToList();
            var visible=world.Entities.Where(e=>world.AreEnemies(0,e.owner)&&world.IsVisible(0,e)).ToList();
            Assert.AreEqual(enemyShips,visible.Count(e=>e.def.waterborne));
            var fleet=new AiWaterEconomy(world,0);
            fleet.Tick(own,own.Where(e=>e.Worker).ToList(),visible,default,true,false);
            if(enemyShips==1)
            {
                Assert.AreEqual(OrderKind.GalleassRam,ship.orders.Peek().kind);
                Assert.AreEqual(0,ship.galleassRoundelReadyAt);
            }
            else
            {
                Assert.AreEqual(16,world.Projectiles.Count(p=>p.galleassRoundel));
                Assert.AreEqual(0,ship.galleassRamReadyAt);
            }
            TestContext.WriteLine($"GALLEASS_AI visible_ships={enemyShips} choice={(enemyShips==1?"ram":"roundel")}");
        }

        [Test]
        public void Catalog284SaveOpensWithTheExpandedRulesAndForeignDockCannotTrainGalleass()
        {
            var rules=Catalog.Load();
            var before=new World(CatalogBeforeGalleass(rules),314159,"france",World.Italian,5,MapTopology.River);
            var migrated=World.Restore(rules,SnapshotCodec.Clone(before.CaptureState()));
            migrated.Players[0].age=2;
            var dock=migrated.Spawn("dock",0,new Vector2(55,28));
            Assert.IsFalse(Train(migrated,dock,World.Galleass).accepted);
            Assert.AreEqual(World.Italian,migrated.Players[1].civilization);
            TestContext.WriteLine("GALLEASS_MIGRATION candidate284=accepted foreign_dock=denied");
        }

        internal static RuleCatalog CatalogBeforeGalleass(RuleCatalog rules)
        {
            var previous=TexasRevolutionTests.CatalogBeforeTexas(rules);
            previous.entities=previous.entities.Where(e=>e.id!=World.Galleass).ToArray();
            previous.techs=previous.techs.Where(t=>t.id!=World.GalleassSopracomito&&t.id!=World.GalleassRoundelDrill).ToArray();
            previous.cards=previous.cards.Where(c=>c.unit!=World.Galleass&&c.tech!=World.GalleassSopracomito&&c.tech!=World.GalleassRoundelDrill).ToArray();
            return previous;
        }

        private static World Opening()
        {
            var world=new World(Catalog.Load(),314159,World.Italian,"france",5,MapTopology.River);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(5000,5000,5000);
            world.AwardXp(0,3000,0,"Galleass test");
            for(int i=0;i<3;i++)world.Spawn("house",0,world.OpeningTownPosition(0)+new Vector2(-7,-7+i*7));
            return world;
        }

        private static EntityState Moor(World world)
        {
            var ship=world.Spawn(World.Galleass,0,new Vector2(60,18));
            world.Fog.Tick(world.Entities);
            return ship;
        }
        private static World Reload(World world)=>World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
        private static CommandResult Train(World world,EntityState at,string item)=>
            world.Issue(new GameCommand {kind=CommandKind.Train,player=0,actors=new[]{at.id},item=item,count=1});
        private static CommandResult Ship(World world,string item)=>
            world.Issue(new GameCommand {kind=CommandKind.Ship,player=0,item=item});
        private static CommandResult Ability(World world,EntityState ship,bool roundel,int target=0)=>
            world.Issue(new GameCommand {kind=roundel?CommandKind.GalleassRoundel:CommandKind.GalleassRam,
                player=0,actors=new[]{ship.id},target=target});
        private static void AddCard(World world,string id)
        {
            var deck=world.Players[0].deck;
            if(deck.Contains(id))return;
            if(deck.Count>=world.Rules.deckCapacity)deck.RemoveAt(deck.FindLastIndex(card=>!card.Contains(World.Galleass)));
            deck.Add(id);
            Assert.AreEqual("",world.ValidateDeck(0,deck));
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Advance(World world,Func<bool> done,int seconds)
        {
            for(int i=0;i<seconds*10&&!done();i++)world.Tick(.1f);
            Assert.IsTrue(done(),"Simulation timed out at "+world.Time);
        }
    }
}
