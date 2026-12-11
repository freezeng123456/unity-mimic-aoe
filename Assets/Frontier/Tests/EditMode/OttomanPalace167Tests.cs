using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class OttomanPalace167Tests
    {
        [Test]
        public void NewOrderChangesShipmentsKeepsJanissariesAndRespectsTheTwentyUnitLimit()
        {
            var world = Match();
            var player = world.Players[0];
            var town = world.Entities.Single(e => e.owner == 0 && e.def.id == "town");
            Assert.IsFalse(world.Issue(new GameCommand { kind = CommandKind.Ship, item = World.PalaceIntrigueCard }).accepted);
            Advance(world, town, 2);
            var mosque = BuildMosque(world);
            var barracks = world.Spawn("barracks", 0, new Vector2(29, 33));
            var janissary = world.Spawn("janissary", 0, new Vector2(40, 29));
            Ship(world, World.PalaceIntrigueCard);
            Assert.IsFalse(world.HasPalaceIntrigue(0));
            Until(world, () => world.HasPalaceIntrigue(0), 36);
            Assert.IsNotEmpty(world.ProductionReason(0, mosque, World.NewOrderInfantryTechnology, true));
            Advance(world, town, 3);
            Ship(world, "ottoman_nizam_six_3");
            Until(world, () => Troops(world, World.NizamFusilier).Length == 6, 36);
            Assert.IsNotEmpty(world.ProductionReason(0, barracks, World.NizamFusilier));
            Ship(world, World.MosqueConstructionCard);
            Until(world, () => player.shipments.Single().elapsed >= 28, 30);
            var reform = world.Rules.Tech(World.NewOrderInfantryTechnology);
            Research(world, mosque, reform.id);
            Assert.AreEqual(2200, mosque.queue.Single().paid.wood);
            Until(world, () => player.technologies.Contains(World.MosqueConstructionTechnology), 8);
            Assert.AreEqual(1540, world.ResearchCost(reform,0).wood);
            var ordinary = world.Rules.Tech("mosque_galata");
            Assert.AreEqual(ordinary.cost * .5f, world.ResearchCost(ordinary,0));
            world = Restore(world);
            player = world.Players[0];mosque = world.Get(mosque.id);town = world.Get(town.id);
            barracks = world.Get(barracks.id);janissary = world.Get(janissary.id);
            Assert.AreEqual(2200, mosque.queue.Single().paid.wood);
            float wood = player.resources.wood;
            Accept(world, new GameCommand { kind = CommandKind.CancelQueue, actors = new[] { mosque.id }, index = 0 });
            Assert.AreEqual(2200, player.resources.wood - wood);
            Research(world, mosque, reform.id);
            Assert.AreEqual(1540, mosque.queue.Single().paid.wood);
            Until(world, () => world.HasNewOrderInfantry(0), 16);
            Assert.AreEqual("janissary", janissary.def.id);
            Assert.AreEqual("", world.ProductionReason(0, barracks, "janissary"));
            Assert.AreEqual(20, Troops(world, World.NizamFusilier).Length);
            Assert.AreEqual(6, player.rewards.Single(r => r.technology == reform.id).count);
            var replica = new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world, "palace167", "test", 1, 0));
            Assert.AreEqual(6, replica.World.Players[0].rewards.Single(r => r.technology == reform.id).count);
            world = Restore(world);
            player = world.Players[0];barracks = world.Get(barracks.id);town = world.Get(town.id);
            foreach (var troop in Troops(world,World.NizamFusilier).Take(6)) world.ApplyDamage(troop,10000,DamageKind.Melee,1);
            Until(world, () => !player.rewards.Any(r => r.technology == reform.id), 5);
            Assert.AreEqual(20, Troops(world,World.NizamFusilier).Length);
            Assert.AreEqual(20, world.Events.Where(e => e.kind == "OttomanPalaceReinforcementsArrived" && e.message == reform.name).Sum(e => e.amount));
            var shipment = world.Rules.Card("ottoman_janissaries_2");
            Assert.AreEqual("4 Nizam Fusiliers", world.ShipmentName(0,shipment));
            Ship(world, shipment.id);
            Until(world, () => player.shipments.Single().elapsed >= shipment.travel, 36);
            Assert.That(player.shipments.Single().waiting, Does.Contain("limit"));
            foreach (var troop in Troops(world,World.NizamFusilier).Take(4)) world.ApplyDamage(troop,10000,DamageKind.Melee,1);
            Until(world, () => player.shipments.Count == 0, 5);
            Assert.AreEqual(20, Troops(world,World.NizamFusilier).Length);
            Assert.AreEqual(1, Troops(world,"janissary").Length);
            var veteran = Troops(world,World.NizamFusilier).Last();
            veteran.hp *= .65f;
            Assert.AreEqual(258,world.MaxHp(veteran),.001f);
            Advance(world,town,4);
            Assert.AreEqual(322.5f,world.MaxHp(veteran),.001f);
            Assert.AreEqual(.65f,veteran.hp/world.MaxHp(veteran),.001f);
            Assert.That(world.ProductionReason(0,barracks,World.NizamFusilier), Does.Contain("limit"));
            world.ApplyDamage(Troops(world,World.NizamFusilier).First(),10000,DamageKind.Melee,1);
            var treasury = player.resources;
            Accept(world,new GameCommand { kind=CommandKind.Train, item=World.NizamFusilier, actors=new[]{barracks.id}, count=1 });
            Assert.AreEqual(60,treasury.food-player.resources.food);
            Assert.AreEqual(70,treasury.coin-player.resources.coin);
            Assert.AreEqual(1,player.reservedPopulation);
            Until(world,() => barracks.queue.Count == 0, 55);
            Assert.AreEqual(20,Troops(world,World.NizamFusilier).Length);
        }

        [Test]
        public void KapikuluAndTopcuUseThePaidMosqueQueueAndApplyToExistingAndFutureTroops()
        {
            var world = Match();
            var player = world.Players[0];
            player.age = 4;
            for (int i=0;i<4;i++) world.Spawn("house",0,new Vector2(10+i*5,11));
            var mosque = BuildMosque(world);
            Ship(world,World.PalaceIntrigueCard);
            Ship(world,World.MosqueConstructionCard);
            Until(world,() => player.shipments.Count==0,72);
            var oldHorse = world.Spawn("spahi",0,new Vector2(40,29));
            var oldBombard = world.Spawn(World.GreatBombard,0,new Vector2(41,32));
            float coin = player.resources.coin, food = player.resources.food;
            Research(world,mosque,World.KapikuluCorpsTechnology);
            Research(world,mosque,World.TopcuCorpsTechnology);
            Assert.AreEqual(1750,food-player.resources.food);
            Assert.AreEqual(1400,coin-player.resources.coin);
            Assert.AreEqual(7,world.PopulationCost(0,oldBombard.def));
            Until(world,() => Troops(world,"spahi").Length==6,16);
            Assert.AreEqual(.1f,world.MeleeResistance(oldHorse),.001f);
            Assert.IsTrue(Troops(world,"spahi").All(e => world.MeleeResistance(e)==.1f));
            float hp = oldHorse.hp;
            world.ApplyDamage(oldHorse,100,DamageKind.Melee,1);
            Assert.AreEqual(90,hp-oldHorse.hp,.001f);
            int previousPopulation = player.usedPopulation;
            Until(world,() => Troops(world,World.GreatBombard).Length==4,16);
            Assert.AreEqual(6,world.PopulationCost(0,oldBombard.def));
            Assert.AreEqual(previousPopulation+17,player.usedPopulation);
            Assert.AreEqual(6,world.ShipmentPopulation(0,world.Rules.Card("ottoman_imperial_foundry_4")));
            world = Restore(world);
            player = world.Players[0];oldBombard = world.Get(oldBombard.id);
            Assert.AreEqual(previousPopulation+17,player.usedPopulation);
            world.ApplyDamage(oldBombard,10000,DamageKind.Melee,1);
            Assert.AreEqual(previousPopulation+11,player.usedPopulation);
            var factory = world.Spawn("factory",0,new Vector2(41,36));
            Accept(world,new GameCommand { kind=CommandKind.FactoryMode, actors=new[]{factory.id}, item="artillery" });
            Until(world,() => world.Events.Any(e => e.kind=="FactoryArtilleryProduced"&&e.entity==factory.id),100);
            Assert.AreEqual(previousPopulation+17,player.usedPopulation);
            int beforeShipment=Troops(world,World.GreatBombard).Length;
            Ship(world,"ottoman_imperial_foundry_4");
            Until(world,() => player.shipments.Count==0,56);
            Assert.AreEqual(beforeShipment+1,Troops(world,World.GreatBombard).Length);
            Assert.AreEqual(previousPopulation+23,player.usedPopulation);
        }

        [TestCase(NizamStance.Volley,"musketeer",2)]
        [TestCase(NizamStance.Stagger,"cannon",2)]
        [TestCase(NizamStance.Defend,"hussar",2.5f)]
        public void NizamStancesChangeActualDamageAgainstSelectedTargets(NizamStance stance,string targetId,float multiplier)
        {
            var world = Match();
            world.Players[0].age = 3;
            var fusilier = world.Spawn(World.NizamFusilier,0,new Vector2(40,33));
            var target = world.Spawn(targetId,1,new Vector2(49,33));
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand {kind=CommandKind.NizamStance,actors=new[]{fusilier.id},index=(int)stance});
            Accept(world,new GameCommand {kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{fusilier.id},target=target.id,point=target.position});
            Until(world,() => world.Events.Any(e=>e.kind=="Damage"&&e.entity==fusilier.id&&e.target==target.id),4);
            var hit = world.Events.First(e=>e.kind=="Damage"&&e.entity==fusilier.id&&e.target==target.id);
            Assert.AreEqual(24*multiplier*(1-target.def.rangedResist),hit.amount,.002f);
        }

        [Test]
        public void StandGroundAndSuratAssaultRetainTheirStateAfterRestore()
        {
            var world=Match();
            world.Players[0].age=3;
            var guard=world.Spawn(World.NizamFusilier,0,new Vector2(40,33));
            var wing=world.Spawn(World.NizamFusilier,0,new Vector2(36,35));
            var target=world.Spawn("musketeer",1,new Vector2(56,33));
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand {kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{guard.id}});
            var origin=guard.position;
            Assert.AreEqual(18,world.WeaponRange(guard));
            Until(world,() => world.Events.Any(e=>e.kind=="Damage"&&e.entity==guard.id&&e.target==target.id),4);
            Assert.AreEqual(origin,guard.position);
            Assert.AreEqual(24,world.Events.First(e=>e.kind=="Damage"&&e.entity==guard.id&&e.target==target.id).amount,.002f);
            Accept(world,new GameCommand {kind=CommandKind.NizamStance,index=(int)NizamStance.Stagger,actors=new[]{wing.id}});
            Accept(world,new GameCommand {kind=CommandKind.NizamAssault,actors=new[]{guard.id}});
            Assert.IsTrue(world.IsMeleeMode(wing));
            Assert.AreEqual(5.25f,world.Speed(wing),.001f);
            Assert.AreEqual(1.5f,world.WeaponPeriod(wing,true));
            Assert.IsFalse(world.Issue(new GameCommand {kind=CommandKind.NizamAssault,actors=new[]{wing.id}}).accepted);
            world=Restore(world);
            wing=world.Get(wing.id);
            Assert.IsTrue(world.NizamAssaultActive(wing));
            var horse=world.Spawn("hussar",1,wing.position+Vector2.up*6);
            world.Fog.Tick(world.Entities);
            Accept(world,new GameCommand {kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{wing.id},target=horse.id,point=horse.position});
            Until(world,()=>world.Events.Any(e=>e.kind=="Damage"&&e.entity==wing.id&&e.target==horse.id),5);
            var bayonet=world.Events.First(e=>e.kind=="Damage"&&e.entity==wing.id&&e.target==horse.id);
            Assert.AreEqual("Melee",bayonet.message);
            Assert.AreEqual(54*(1-world.MeleeResistance(horse)),bayonet.amount,.002f);
            Until(world,()=>!world.NizamAssaultActive(wing),9);
            Assert.AreEqual(NizamStance.Stagger,wing.nizamStance);
            float snare=world.MeleeSnareRemaining(wing)>0?World.MeleeSnaredSpeed:1;
            Assert.AreEqual(4.25f*snare,world.Speed(wing),.001f);
            Assert.That(world.NizamAssaultCooldownRemaining(0),Is.InRange(81.8f,82f));
        }

        static World Match()
        {
            var rules=Catalog.Load();
            var world=new World(rules,42,"ottoman","coast",5);
            var player=world.Players[0];
            player.resources=new Cost(8500,8000,9000);
            player.deck.Clear();
            player.deck.AddRange(DeckLibrary.Preset(rules,"ottoman","military"));
            foreach(string id in new[]{World.PalaceIntrigueCard,World.MosqueConstructionCard,"ottoman_nizam_six_3","ottoman_janissaries_2"})
                CollectionAssert.Contains(player.deck,id);
            world.Spawn("house",0,new Vector2(16,20));
            world.Spawn("house",0,new Vector2(32,23));
            world.AwardXp(0,1900,0,"Controlled Ottoman Palace setup");
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Accept(world,new GameCommand {kind=CommandKind.ToggleRecruitment,actors=new[]{town.id}});
            return world;
        }

        static EntityState BuildMosque(World world)
        {
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var site=Enumerable.Range(0,100).Select(i=>new Vector2(13+i%10*2,24+i/10*2))
                .First(p=>world.CanBuild(0,"mosque",p)=="");
            Accept(world,new GameCommand {kind=CommandKind.Build,item="mosque",point=site,actors=new[]{worker.id}});
            var mosque=world.Entities.Single(e=>e.owner==0&&e.def.id=="mosque");
            Until(world,()=>mosque.Complete,90);
            return mosque;
        }

        static EntityState[] Troops(World world,string id)=>world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==id).ToArray();
        static void Research(World world,EntityState site,string id)=>Accept(world,new GameCommand {kind=CommandKind.Research,item=id,actors=new[]{site.id}});
        static void Ship(World world,string id)=>Accept(world,new GameCommand {kind=CommandKind.Ship,item=id});
        static void Advance(World world,EntityState town,int age)
        {
            Accept(world,new GameCommand {kind=CommandKind.AdvanceAge,actors=new[]{town.id},
                choice=world.AgeChoices(0,age).First(choice=>string.IsNullOrEmpty(choice.unit)).id});
            Until(world,()=>world.Players[0].age==age,145);
        }
        static void Accept(World world,GameCommand command)
        {
            var result=world.Issue(command);Assert.IsTrue(result.accepted,result.reason);
        }
        static void Until(World world,Func<bool> condition,float seconds)
        {
            float until=world.Time+seconds;
            while(!condition()&&world.Time<until)world.Tick(.1f);
            Assert.IsTrue(condition(),"Condition not reached by "+world.Time);
        }
        static World Restore(World world)
        {
            string path=Path.Combine(Path.GetTempPath(),"frontier-palace-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                MatchSaveStore.Write(path,new SavedMatch {matchId="palace",appVersion=Application.version,
                    world=world.CaptureState(),simulation=new MatchSimulation(world).CaptureState()});
                return World.Restore(world.Rules,MatchSaveStore.Read(path,Application.version).world);
            }
            finally { File.Delete(path); }
        }
    }
}
