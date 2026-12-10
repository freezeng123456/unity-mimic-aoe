using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class TexasFortificationsTests
    {
        internal static void RemoveFortificationCards(RuleCatalog rules)
        {
            TexasEconomyTests.RemoveEconomyCards(rules);
            rules.cards=rules.cards.Where(card=>card.id is not (World.TexasAlamoCard or World.TexasGonzalesCard)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.TexasAlamoPermit).ToArray();
            rules.entities=rules.entities.Where(unit=>unit.id!=World.TexasNapoleonGun).ToArray();
            var route=rules.revolutions.Single(revolt=>revolt.id==World.TexasRevolt);
            route.cards=route.cards.Where(id=>id is not (World.TexasAlamoCard or World.TexasGonzalesCard)).ToArray();
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static World Revolt(World world)
        {
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasAlamoCard}).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasGonzalesCard}).accepted);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{Town(world).id}}));
            world.Tick(15.1f);
            return world;
        }

        static EntityState Build(World world,string definition,float x,float y,bool complete=true)=>
            world.Spawn(definition,0,Town(world).position+new Vector2(x,y),complete);
        static bool Loss(World world,int id)=>
            world.Events.Any(e=>e.kind=="TexasAlamoMustered"&&e.entity==id);

        [Test]
        public void TheAlamoSendsSixteenAndMustersFromCompletedHostileLosses()
        {
            var world=Revolt(Opening());
            var old=Build(world,"tower",12,1);
            world.ApplyDamage(old,10000,DamageKind.Siege,1);
            Assert.IsFalse(Loss(world,old.id));
            var fort=Build(world,World.IndependenceFort,16,17);
            var town=Town(world);
            world.Fog.Reveal(0,town.position,28);
            var line=Enumerable.Range(-8,17).Select(x=>town.position+new Vector2(x,14))
                .Select(point=>world.PreviewPalisadeLine(0,point,point)).First(preview=>preview.Valid);
            var wall=world.Spawn(line.Wall,0,line.Center(0));
            var cancelled=Build(world,"tower",19,-3,false);
            var abandoned=Build(world,"tower",28,-12);
            var foundation=Build(world,"tower",16,-13,false);
            Deliver(world,World.TexasAlamoCard);
            Assert.AreEqual(16,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMinuteman));
            Assert.AreEqual(12,world.TexasAlamoDefenders(fort));
            world=Reload(world);

            world.ApplyDamage(world.Get(fort.id),10000,DamageKind.Siege,1);
            var fortMuster=world.Events.Single(e=>e.kind=="TexasAlamoMustered"&&e.entity==fort.id);
            Assert.AreEqual(12,fortMuster.amount);
            Assert.AreEqual(World.TexasMinuteman,world.Get(fortMuster.target).def.id);
            world.ApplyDamage(world.Get(wall.id),10000,DamageKind.Siege,1);
            Assert.AreEqual(1,world.Events.Single(e=>e.kind=="TexasAlamoMustered"&&e.entity==wall.id).amount);
            world.ApplyDamage(world.Get(foundation.id),10000,DamageKind.Siege,1);
            Accept(world.Issue(new GameCommand{kind=CommandKind.CancelBuilding,actors=new[]{cancelled.id}}));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Demolish,actors=new[]{abandoned.id}}));
            world.Remove(world.Get(fort.id),1);
            Assert.AreEqual(2,world.Events.Count(e=>e.kind=="TexasAlamoMustered"));
            Assert.AreEqual(29,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMinuteman));
            Assert.AreEqual(0,world.TexasLevyCooldownRemaining(0));
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.TexasAlamoCard}).accepted);
        }

        [Test]
        public void MarinesReplaceBothTheAlamoShipmentAndDefendersFromRuins()
        {
            var world=Revolt(Opening());
            Deliver(world,World.TexasMarinesCard);
            Deliver(world,World.TexasAlamoCard);
            Assert.AreEqual(16,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMarine));
            var tower=Build(world,"tower",19,12);
            world.ApplyDamage(tower,10000,DamageKind.Siege,1);
            var response=world.Events.Single(e=>e.kind=="TexasAlamoMustered");
            Assert.AreEqual(World.TexasMarine,response.message);
            Assert.AreEqual(3,response.amount);
            world=Reload(world);
            Assert.AreEqual(19,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMarine));
        }

        [Test]
        public void GunsUseTheCompletedSitesAtArrivalAcrossRestoreAndCapacityWait()
        {
            var world=Revolt(Opening());
            var card=world.Rules.Card(World.TexasGonzalesCard);
            var old=Build(world,World.IndependenceFort,15,2);
            var newFort=Build(world,World.IndependenceFort,25,17,false);
            var tower=Build(world,"tower",0,19);
            int originalTownId=Town(world).id;
            var newTown=Build(world,"town",27,-10);
            Assert.AreEqual(3,world.ShipmentCargoCount(0,card));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item=card.id}));
            world.Tick(10);
            world.Remove(old,1);
            world.Remove(newTown,1);
            newFort.construction=1;
            newFort.hp=world.MaxHp(newFort);
            Assert.AreEqual(2,world.ShipmentCargoCount(0,card));
            world=Reload(world);
            foreach(var house in world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id=="house").ToArray())world.Remove(house,1);
            // Existing workers plus the two guns require more than the town's housing.
            int infantry=Mathf.Max(0,world.Players[0].populationCap-world.Players[0].usedPopulation-4);
            for(int i=0;i<infantry;i++)world.Spawn(World.TexasVolunteer,0,world.Get(originalTownId).position+new Vector2(-8-i%5,-6-i/5));
            world.Tick(card.travel);
            Assert.IsFalse(world.Entities.Any(e=>e.def.id==World.TexasNapoleonGun));
            StringAssert.Contains("population",world.Players[0].shipments.Single().waiting);
            world=Reload(world);
            world.Spawn("house",0,world.Get(originalTownId).position+new Vector2(-12,13));
            world.Spawn("house",0,world.Get(originalTownId).position+new Vector2(-12,19));
            world.Tick(.1f);

            var guns=world.Entities.Where(e=>e.Alive&&e.def.id==World.TexasNapoleonGun).ToArray();
            Assert.AreEqual(2,guns.Length);
            Assert.AreEqual(1,guns.Count(e=>Vector2.Distance(e.position,world.Get(originalTownId).position)<10));
            Assert.AreEqual(1,guns.Count(e=>Vector2.Distance(e.position,world.Get(newFort.id).position)<10));
            Assert.IsFalse(guns.Any(e=>Vector2.Distance(e.position,world.Get(tower.id).position)<7));
            Assert.AreEqual(0,world.Players[0].shipments.Count);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=card.id}).accepted);
        }

        [Test]
        public void NapoleonGunBombardsAndKeepsTheCommittedCaseShotThroughRestore()
        {
            var world=Revolt(Opening());
            Deliver(world,World.TexasGonzalesCard);
            var gun=world.Entities.Single(e=>e.def.id==World.TexasNapoleonGun);
            gun.position=world.Navigation.NearestWalkable(new Vector2(47,30),gun.def.radius);
            var start=gun.position;
            var distant=world.Spawn("pike",1,start+Vector2.right*17);
            distant.hold=true;
            world.Fog.Reveal(0,start,25);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{gun.id},target=distant.id}));
            for(int i=0;i<22&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==gun.id&&e.target==distant.id);i++)world.Tick(.1f);
            Assert.AreEqual(225,world.Events.Single(e=>e.kind=="Fire"&&e.entity==gun.id&&e.target==distant.id).amount,.001f);
            for(int i=0;i<20&&distant.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(distant.Alive);

            var near=world.Spawn("pike",1,start+Vector2.right*8);
            var second=world.Spawn("pike",1,near.position+new Vector2(0,1.7f));
            var horse=world.Spawn("hussar",1,near.position+new Vector2(0,-1.7f));
            near.hold=second.hold=horse.hold=true;
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{gun.id},target=near.id}));
            for(int i=0;i<45&&!world.Projectiles.Any(p=>p.source==gun.id&&p.target==near.id);i++)world.Tick(.1f);
            var shot=world.Projectiles.Single(p=>p.source==gun.id&&p.target==near.id);
            Assert.IsTrue(shot.napoleonCaseShot);
            Assert.AreEqual(7.5,shot.damage,.001f);
            world=Reload(world);
            for(int i=0;i<12&&!world.Events.Any(e=>e.kind=="Impact"&&e.entity==gun.id&&e.target==near.id);i++)world.Tick(.1f);
            var victims=world.Events.Where(e=>e.kind=="Damage"&&e.entity==gun.id).ToArray();
            Assert.AreEqual(7.5,victims.Single(e=>e.target==near.id).amount,.001f);
            Assert.AreEqual(3.75,victims.Single(e=>e.target==second.id).amount,.001f);
            Assert.AreEqual(1.875,victims.Single(e=>e.target==horse.id).amount,.001f);
        }

        [Test]
        public void Candidate296SaveOffersBothNewShipments()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            RemoveFortificationCards(previous);
            var world=Revolt(Opening(rules:previous));
            Deliver(world,World.TexasMarinesCard);
            world=World.Restore(rules,SnapshotCodec.Clone(world.CaptureState()));
            Deliver(world,World.TexasAlamoCard);
            Deliver(world,World.TexasGonzalesCard);
            Assert.AreEqual(16,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasMarine));
            Assert.AreEqual(1,world.Entities.Count(e=>e.Alive&&e.def.id==World.TexasNapoleonGun));
        }
    }
}
