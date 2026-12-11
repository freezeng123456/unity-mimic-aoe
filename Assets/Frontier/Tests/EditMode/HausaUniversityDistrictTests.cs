using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HausaUniversityDistrictTests
    {
        internal static void RemoveDistrictRules(RuleCatalog rules)
        {
            HausaGriotTests.RemoveGriotRules(rules);
            rules.cards=rules.cards.Where(card=>card.id is not (World.GobarauMinaretCard or World.MassinaMadrasahsCard)).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id is not (World.GobarauMinaret or World.MassinaMadrasahs)).ToArray();
            rules.Entity(World.HausaUniversity).description=
                "Generates Influence or experience. Nearby Town Centers, Trading Posts and Palaces on the same bank increase its output.";
        }

        [Test]
        public void TownPalaceAndTradeSiteAddIncomeWithoutSharingTheSameBuildings()
        {
            var world=Opening();
            var town=Town(world);
            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(11,5));
            var palace=world.Spawn(World.HausaPalace,0,campus.position+new Vector2(8,0));
            var post=world.Spawn("trade_post",0,campus.position+new Vector2(0,10));
            var nearby=campus.position+new Vector2(2,6);
            Assert.AreEqual(.75f,world.PreviewHausaUniversityLinks(0,nearby).Income,.001f);
            var second=world.Spawn(World.HausaUniversity,0,nearby);

            var links=world.HausaUniversityLinks(campus);
            Assert.AreEqual(town.id,links.Town);
            Assert.AreEqual(palace.id,links.Palace);
            Assert.AreEqual(post.id,links.TradingPost);
            Assert.AreEqual(2.60f,world.HausaUniversityRate(campus),.001f);
            Assert.AreEqual(.75f,world.HausaUniversityRate(second),.001f);
            world.Remove(campus);
            Assert.AreEqual(2.60f,world.HausaUniversityRate(second),.001f);
            world.Remove(post);
            Assert.AreEqual(2.25f,world.HausaUniversityRate(second),.001f);
        }

        [Test]
        public void CampusWithTwoOptionsMakesRoomForOneWithoutAnAlternative()
        {
            var world=Opening();
            var central=world.Spawn(World.HausaPalace,0,new Vector2(30,37));
            var east=world.Spawn(World.HausaPalace,0,new Vector2(56,37));
            var first=world.Spawn(World.HausaUniversity,0,new Vector2(38,40));
            Assert.AreEqual(central.id,world.HausaUniversityLinks(first).Palace);

            var west=new Vector2(14,37);
            Assert.AreEqual(central.id,world.PreviewHausaUniversityLinks(0,west).Palace);
            var second=world.Spawn(World.HausaUniversity,0,west);
            Assert.AreEqual(east.id,world.HausaUniversityLinks(first).Palace);
            Assert.AreEqual(central.id,world.HausaUniversityLinks(second).Palace);
            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(east.id,cold.HausaUniversityLinks(cold.Get(first.id)).Palace);
            Assert.AreEqual(central.id,cold.HausaUniversityLinks(cold.Get(second.id)).Palace);
        }

        [Test]
        public void ClosePalaceAcrossTheRiverDoesNotSupportCampus()
        {
            var world=Opening(map:MapTopology.River);
            var campus=world.Spawn(World.HausaUniversity,0,new Vector2(55,28));
            var palace=world.Spawn(World.HausaPalace,0,new Vector2(75,28));
            Assert.IsFalse(world.IsWater(campus.position));
            Assert.IsFalse(world.IsWater(palace.position));
            Assert.Less(Vector2.Distance(campus.position,palace.position),World.HausaUniversityRadius);
            Assert.AreEqual(0,world.HausaUniversityLinks(campus).Palace);
            var near=world.Spawn(World.HausaPalace,0,new Vector2(48,22));
            Assert.AreEqual(near.id,world.HausaUniversityLinks(campus).Palace);
        }

        [Test]
        public void GobarauShipmentSpeedsRealTrainingAndConstructionWithoutStacking()
        {
            var world=Opening();
            var town=Town(world);
            var home=town.position;
            world.Spawn(World.HausaUniversity,0,home+new Vector2(10,4));
            world.Spawn(World.HausaUniversity,0,home+new Vector2(18,6));
            var camp=world.Spawn("barracks",0,home+new Vector2(4,15));
            var remote=world.Spawn("barracks",0,home+new Vector2(0,49));
            Ship(world,World.GobarauMinaretCard);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.GobarauMinaret));

            Queue(world,town,world.WorkerDefinition(0).id);
            Queue(world,camp,"fulani_archer");
            Queue(world,remote,"fulani_archer");
            world.Tick(1);
            Assert.AreEqual(1.10f,town.queue.Single().elapsed,.001f);
            Assert.AreEqual(1.25f,camp.queue.Single().elapsed,.001f);
            Assert.AreEqual(1.00f,remote.queue.Single().elapsed,.001f);

            var site=Enumerable.Range(0,24).Select(bearing=>bearing*Mathf.PI/12)
                .Select(angle=>world.BuildPoint(0,"house",home+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*12))
                .First(point=>world.CanBuild(0,"house",point)=="");
            var worker=world.Entities.First(unit=>unit.owner==0&&unit.Worker);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Build,player=0,actors=new[]{worker.id},item="house",point=site}));
            var house=world.Entities.Single(building=>building.owner==0&&building.def.id=="house");
            for(int i=0;i<300&&house.construction==0;i++)world.Tick(.1f);
            Assert.Greater(house.construction,0);
            Assert.AreEqual(1.25f,world.GobarauRate(house,true),.001f);
            float previous=house.construction;
            world.Tick(.2f);
            Assert.AreEqual(.2f*1.25f/house.def.time,house.construction-previous,.0002f);

            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(1.25f,cold.GobarauRate(cold.Get(camp.id),false),.001f);
        }

        [Test]
        public void MassinaShipmentBoostsWoodAndCoinOnlyInsideAnActiveDistrict()
        {
            var world=Opening();
            var p=world.Players[0];p.age=3;
            var home=Town(world).position;
            var campus=world.Spawn(World.HausaUniversity,0,home+new Vector2(9,4));
            var overlap=world.Spawn(World.HausaUniversity,0,home+new Vector2(15,9));
            var worker=world.Entities.First(unit=>unit.owner==0&&unit.Worker);
            var wood=world.Entities.First(e=>e.def.id=="tree");
            var gold=world.Entities.First(e=>e.def.id=="mine");
            var berries=world.Entities.First(e=>e.def.id=="berry");
            float baseWood=world.GatherRate(worker,wood),baseGold=world.GatherRate(worker,gold),
                baseFood=world.GatherRate(worker,berries),baseVision=world.VisionRange(campus);
            Ship(world,World.MassinaMadrasahsCard);

            Assert.AreEqual(baseVision+10,world.VisionRange(campus),.001f);
            Assert.AreEqual(baseWood*1.3f,world.GatherRate(worker,wood),.001f);
            Assert.AreEqual(baseGold*1.3f,world.GatherRate(worker,gold),.001f);
            Assert.AreEqual(baseFood,world.GatherRate(worker,berries),.001f);
            world.Remove(campus);
            Assert.AreEqual(baseGold*1.3f,world.GatherRate(worker,gold),.001f);
            world.Remove(overlap);
            Assert.AreEqual(baseGold,world.GatherRate(worker,gold),.001f);
        }

        [Test]
        public void PriorSaveKeepsBalancesAndExistingModesAndRebuiltCampusesInheritTheNewChoice()
        {
            var rules=Catalog.Load();
            var prior=SnapshotCodec.Clone(rules);
            RemoveDistrictRules(prior);
            var world=Opening(prior);
            var home=Town(world).position;
            var first=world.Spawn(World.HausaUniversity,0,home+new Vector2(12,0));
            var second=world.Spawn(World.HausaUniversity,0,home+new Vector2(5,8));
            Mode(world,first,true);
            world.Tick(3);
            float influence=world.Players[0].influence, xp=world.Players[0].xp;
            var restored=World.Restore(rules,world.CaptureState());
            Assert.AreEqual(influence,restored.Players[0].influence);
            Assert.AreEqual(xp,restored.Players[0].xp);
            Assert.IsTrue(restored.Get(first.id).hausaUniversityXp);
            Assert.IsFalse(restored.Get(second.id).hausaUniversityXp);
            Mode(restored,restored.Get(second.id),true);
            Assert.IsTrue(restored.Get(first.id).hausaUniversityXp);
            Assert.IsTrue(restored.Get(second.id).hausaUniversityXp);
            restored.Remove(restored.Get(first.id));
            restored.Remove(restored.Get(second.id));
            var rebuilt=restored.Spawn(World.HausaUniversity,0,home+new Vector2(10,2));
            Assert.IsTrue(rebuilt.hausaUniversityXp);
        }

        [Test]
        public void UniversityLimitIncludesUnfinishedFoundations()
        {
            var world=Opening();
            var home=Town(world).position;
            for(int i=0;i<World.HausaUniversityLimit;i++)
                world.Spawn(World.HausaUniversity,0,home+new Vector2(12,i*5),i!=0);
            StringAssert.Contains("University limit reached",world.CanBuild(0,World.HausaUniversity,home+new Vector2(-9,0)));
        }

        [Test]
        public void LanDeltaRefreshesTheCampusLinksAndSynchronizedOutput()
        {
            var world=Opening();
            var home=Town(world).position;
            var first=world.Spawn(World.HausaUniversity,0,home+new Vector2(10,1));
            var second=world.Spawn(World.HausaUniversity,0,home+new Vector2(14,8));
            var palace=world.Spawn(World.HausaPalace,0,home+new Vector2(16,2));
            const string match="university-districts",epoch="districts-epoch";
            var before=LanProjection.Full(world,match,epoch,1,0);
            var replica=new LanReplica(world.Rules);
            replica.Install(LanWire.Body<LanFullState>(LanWire.Decode(LanWire.Encode("full",before,match,epoch))));
            Assert.AreEqual(palace.id,replica.World.HausaUniversityLinks(replica.World.Get(first.id)).Palace);

            world.Remove(first);
            Mode(world,second,true);
            var after=LanProjection.Full(world,match,epoch,2,0);
            var delta=LanProjection.Delta(before,after,world.Events);
            Assert.IsTrue(replica.Apply(LanWire.Body<LanStateDelta>(LanWire.Decode(LanWire.Encode("delta",delta,match,epoch)))),replica.Error);
            Assert.IsFalse(replica.World.Get(first.id).Alive);
            Assert.IsTrue(replica.World.Get(second.id).hausaUniversityXp);
            Assert.AreEqual(2.25f,replica.World.HausaUniversityRate(replica.World.Get(second.id)),.001f);
        }

        private static World Opening(RuleCatalog rules=null,string map=MapTopology.Frontier)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,map);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(5000,5000,5000);
            return world;
        }

        private static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");

        private static void Queue(World world,EntityState building,string id)
            =>Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{building.id},item=id}));

        private static void Mode(World world,EntityState campus,bool scholarship)
            =>Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.HausaUniversityMode,actors=new[]{campus.id},index=scholarship?1:0}));

        private static void Ship(World world,string id)
        {
            var player=world.Players[0];
            player.deck.Clear();player.deck.Add(id);
            world.AwardXp(0,300,0,"University shipment test");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=id}));
            world.Tick(world.Rules.Card(id).travel+.1f);
            Assert.That(player.shipments,Is.Empty);
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
