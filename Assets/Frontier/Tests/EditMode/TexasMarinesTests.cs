using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class TexasMarinesTests
    {
        internal static void RemoveMarines(RuleCatalog rules)
        {
            TexasFortificationsTests.RemoveFortificationCards(rules);
            rules.cards=rules.cards.Where(card=>card.id!=World.TexasMarinesCard).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.TexasMarinesPermit).ToArray();
            rules.entities=rules.entities.Where(entity=>entity.id!=World.TexasMarine).ToArray();
            rules.Tech(World.TexasLevy).description="Pays for six emergency defenders. Once per player.";
            rules.Entity(World.TexasMinuteman).description="Emergency defender raised at the town center. Health falls over time.";
            var route=rules.revolutions.Single(revolt=>revolt.id==World.TexasRevolt);
            route.cards=route.cards.Where(card=>card!=World.TexasMarinesCard).ToArray();
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static World Revolt(World world)
        {
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasMarinesCard}).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{Town(world).id}}));
            world.Tick(15.1f);
            return world;
        }

        static CommandResult Levy(World world,EntityState producer)=>world.Issue(new GameCommand{
            kind=CommandKind.Research,item=World.TexasLevy,actors=new[]{producer.id}});

        [Test]
        public void OutpostAndFortShareAPaidLevyAndPersistTheCooldown()
        {
            var world=Revolt(Opening());
            var town=Town(world);
            int outpost=world.Spawn("tower",0,town.position+new Vector2(12,0)).id;
            int fort=world.Spawn(World.IndependenceFort,0,town.position+new Vector2(0,17)).id;
            var treasury=world.Players[0].resources;
            Accept(Levy(world,world.Get(outpost)));
            Assert.AreEqual(6,world.Players[0].reservedPopulation);
            Assert.AreEqual(new Cost(treasury.food-150,treasury.wood,treasury.coin-150),world.Players[0].resources);
            Assert.IsFalse(Levy(world,world.Get(fort)).accepted);
            world=Reload(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{outpost}}));
            Assert.AreEqual(treasury,world.Players[0].resources);
            Assert.AreEqual(0,world.Players[0].reservedPopulation);
            Assert.AreEqual(0,world.TexasLevyCooldownRemaining(0));

            Accept(Levy(world,world.Get(fort)));
            world.Tick(5.1f);
            Assert.AreEqual(6,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMinuteman));
            Assert.AreEqual(fort,world.Events.Last(e=>e.kind=="TownLevyMustered").entity);
            Assert.AreEqual(World.TexasLevyCooldown,world.TexasLevyCooldownRemaining(0),.001f);
            world=Reload(world);
            Assert.AreEqual(World.TexasLevyCooldown,world.TexasLevyCooldownRemaining(0),.001f);
            world.Tick(World.TexasLevyCooldown-1);
            StringAssert.Contains("Levy recharging",Levy(world,Town(world)).reason);
            world.Tick(1.1f);
            Accept(Levy(world,world.Get(outpost)));
            Assert.IsFalse(Levy(world,Town(world)).accepted);
            world=Reload(world);
            world.Tick(5.1f);
            Assert.AreEqual(12,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMinuteman));
        }

        [Test]
        public void ShipmentConvertsExistingMinutemenAndAffectsAPendingLevy()
        {
            var world=Revolt(Opening());
            var town=Town(world);
            int fort=world.Spawn(World.IndependenceFort,0,town.position+new Vector2(14,12)).id;
            Accept(Levy(world,town));
            world.Tick(5.1f);
            var original=world.Entities.First(e=>e.def.id==World.TexasMinuteman);
            var originalId=original.id;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{originalId}}));
            world.Tick(World.TexasLevyCooldown+.1f);
            string ship=World.TexasMarinesCard;
            int shipments=world.Players[0].shipmentTokens;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=ship}));
            world.Tick(world.Rules.Card(ship).travel-1);
            Accept(Levy(world,world.Get(fort)));
            world=Reload(world);
            original=world.Get(originalId);
            original.hp=world.MaxHp(original)*.52f;
            int pop=world.Players[0].usedPopulation;
            world.Tick(1.1f);
            Assert.AreEqual(World.TexasMarine,original.def.id);
            Assert.IsTrue(original.hold);
            Assert.AreEqual(330,world.MaxHp(original),.001f);
            Assert.That(original.hp/world.MaxHp(original),Is.InRange(.49f,.521f));
            Assert.AreEqual(pop,world.Players[0].usedPopulation);
            Assert.AreEqual(shipments-1,world.Players[0].shipmentTokens);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=ship}).accepted);
            Assert.AreEqual(World.TexasLevy,world.Get(fort).queue.Single().item);
            world=Reload(world);
            float hp=world.Get(originalId).hp;
            world.Tick(4.1f);
            Assert.AreEqual(hp,world.Get(originalId).hp,.001f);
            Assert.AreEqual(12,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMarine));
            Assert.AreEqual(World.TexasMarine,world.Events.Last(e=>e.kind=="TownLevyMustered").message);
            Assert.IsFalse(world.Get(originalId).def.canReceiveHealing);
        }

        [Test]
        public void HoldingMarineFiresFromLandBeyondOrdinaryMusketRange()
        {
            var world=Revolt(Opening(map:MapTopology.River));
            Deliver(world,World.TexasMarinesCard);
            var marine=world.Spawn(World.TexasMarine,0,new Vector2(55,28));
            var ship=world.Spawn("gunboat",1,new Vector2(65,40));
            ship.hold=true;
            var start=marine.position;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{marine.id}}));
            world.Fog.Reveal(0,marine.position,24);
            Assert.IsFalse(world.IsWater(start));
            Assert.IsTrue(world.IsWater(ship.position));
            Assert.Greater(Vector2.Distance(start,ship.position)-ship.def.radius-marine.def.radius,world.RangedRange(marine));
            Assert.AreEqual(20,world.RangedRange(marine,ship));
            Assert.AreEqual(12,world.RangedRange(marine));
            float hull=ship.hp;
            for(int i=0;i<30&&!world.Events.Any(e=>e.kind=="Damage"&&e.entity==marine.id&&e.target==ship.id);i++)world.Tick(.1f);
            var shot=world.Events.Single(e=>e.kind=="Fire"&&e.entity==marine.id&&e.target==ship.id);
            Assert.AreEqual(117,shot.amount,.001f);
            Assert.AreEqual(DamageKind.Siege.ToString(),shot.message);
            Assert.AreEqual(hull-117*(1-ship.def.siegeResist),ship.hp,.001f);
            Assert.AreEqual(start,marine.position);

            world.Remove(ship,0);
            var gun=world.Spawn("culverin",1,start+Vector2.left*7);
            gun.hold=true;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{marine.id},target=gun.id,point=gun.position}));
            for(int i=0;i<45&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==marine.id&&e.target==gun.id);i++)world.Tick(.1f);
            var musket=world.Events.First(e=>e.kind=="Fire"&&e.entity==marine.id&&e.target==gun.id);
            Assert.AreEqual(84,musket.amount,.001f);
            Assert.AreEqual(DamageKind.Ranged.ToString(),musket.message);
        }

        [Test]
        public void Candidate295SaveCanSendTheNewShipment()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            RemoveMarines(previous);
            var world=Revolt(Opening(rules:previous));
            var veteran=world.Spawn(World.TexasMinuteman,0,Town(world).position+Vector2.right*8);
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Deliver(world,World.TexasMarinesCard);
            Assert.AreEqual(World.TexasMarine,world.Get(veteran.id).def.id);
        }
    }
}
