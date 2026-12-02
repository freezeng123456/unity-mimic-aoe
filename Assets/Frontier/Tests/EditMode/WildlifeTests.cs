using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class WildlifeTests
    {
        [Test]
        public void MixedLivestockDeliverySpawnsEachAnimalEscortAndWagonOnce()
        {
            var world=new World(Catalog.Load(),314156,World.German,World.Indian,5,mapId:MapTopology.Frontier);
            var player=world.Players[0];
            player.age=2;
            player.shipmentTokens=1;
            player.deck.Clear();
            player.deck.Add(World.DroversPassage);
            player.resources=new Cost(450,0,150);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.DroversPassage}).accepted);
            for(int i=0;i<400&&player.shipments.Count>0;i++)world.Tick();
            Assert.IsEmpty(player.shipments);
            Assert.AreEqual(5,world.Entities.Count(e=>e.owner==0&&e.def.id==World.Sheep));
            Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.def.id==World.Uhlan));
            var wagon=world.Entities.Single(e=>e.owner==0&&e.def.id==World.PastureWagon);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="PastureWagonArrived"&&e.target==wagon.id));
            var placement=Enumerable.Range(8,7).Select(x=>town.position+new Vector2(x,11))
                .First(point=>world.PastureWagonDeploymentReason(0,point,wagon.id)=="");
            var result=world.Issue(new GameCommand{kind=CommandKind.Build,item=World.Sheepfold,actors=new[]{wagon.id},point=placement});
            Assert.IsTrue(result.accepted,result.reason);
            Assert.AreEqual(OrderKind.DeployPasture,wagon.orders.Peek().kind);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            for(int i=0;i<300&&restored.Get(wagon.id).Alive;i++)restored.Tick();
            Assert.IsFalse(restored.Get(wagon.id).Alive);
            var fold=restored.Entities.Single(e=>e.owner==0&&e.def.id==World.Sheepfold);
            Assert.IsTrue(fold.wagonFoundation);
            Assert.AreEqual(0,restored.Players[0].resources.wood);
            Assert.AreEqual(0,restored.Players[0].losses);
            restored=World.Restore(restored.Rules,SnapshotCodec.Clone(restored.CaptureState()));
            for(int i=0;i<360&&!restored.Get(fold.id).Complete;i++)restored.Tick();
            Assert.IsTrue(restored.Get(fold.id).Complete);
            Assert.AreEqual(1,restored.Entities.Count(e=>e.owner==0&&e.def.id==World.Sheepfold));
        }

        [Test]
        public void CattleShipmentAndPaidBreedingShareCapacityThenFeedVillagers()
        {
            var world=new World(Catalog.Load(),314156,"coast",World.Indian,5,mapId:MapTopology.Winding);
            var player=world.Players[0];
            player.age=3;
            player.shipmentTokens=1;
            player.deck.Clear();
            player.deck.Add(World.CattleDrive);
            player.resources=new Cost(600,400,200);
            foreach(var guardian in world.Entities.Where(World.Guardian))world.Remove(guardian);
            var fold=world.Spawn(World.Sheepfold,0,new Vector2(31,44));
            var train=new GameCommand{kind=CommandKind.Train,actors=new[]{fold.id},item=World.BeefCattle};
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.CattleDrive}).accepted);
            Assert.IsTrue(world.Issue(train).accepted);
            Assert.IsTrue(world.Issue(train).accepted);
            StringAssert.Contains("limit",world.Issue(train).reason);
            Assert.AreEqual(290,player.resources.food);
            for(int i=0;i<1250&&(fold.queue.Count>0||player.shipments.Count>0);i++)world.Tick();
            Assert.IsEmpty(fold.queue,fold.status);
            Assert.IsEmpty(player.shipments);
            var cows=world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id==World.BeefCattle).ToArray();
            Assert.AreEqual(6,cows.Length,string.Join(", ",world.Entities.Where(e=>e.def.id==World.BeefCattle)
                .Select(e=>$"{e.id} owner {e.owner} hp {e.hp:0} at {e.position}")));
            Assert.AreEqual(4,world.Events.Single(e=>e.kind=="ShipmentArrived").amount);
            Assert.IsTrue(cows.All(e=>!world.IsWater(e.position)));
            Assert.AreEqual(4,cows.Count(e=>e.remaining>=260&&world.LivestockFatteningRate(e)==2));
            var shipped=cows.OrderByDescending(e=>e.remaining).Take(4).First();
            Assert.Greater(shipped.remaining,260);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var gather=world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,target=shipped.id,actors=new[]{worker.id}});
            Assert.IsTrue(gather.accepted,gather.reason);
            for(int i=0;i<300&&!shipped.livestockHarvesting;i++)world.Tick();
            Assert.IsTrue(shipped.livestockHarvesting);
            Assert.AreEqual(0,world.LivestockFatteningRate(shipped));
            Assert.Greater(player.resources.food,290);
        }

        [Test]
        public void SheepShipmentReservesCapacityThroughColdLoadAndLandsAtThePaddock()
        {
            var world=new World(Catalog.Load(),314156,"coast",World.Indian,5,mapId:MapTopology.Winding);
            var player=world.Players[0];
            player.age=3;
            player.shipmentTokens=3;
            player.deck.Clear();
            player.deck.Add(World.DroversPassage);
            player.deck.Add(World.DownlandFlocks);
            player.resources=new Cost(500,400,200);
            var fold=world.Spawn(World.Sheepfold,0,new Vector2(31,44));
            for(int i=0;i<6;i++)world.Spawn(World.Sheep,0,new Vector2(16+i*2,28));
            var ship=new GameCommand{kind=CommandKind.Ship,item=World.DroversPassage};
            var train=new GameCommand{kind=CommandKind.Train,item=World.Sheep,actors=new[]{fold.id}};
            Assert.IsTrue(world.Issue(ship).accepted);
            Assert.IsTrue(world.Issue(train).accepted);
            StringAssert.Contains("limit",world.Issue(train).reason);
            StringAssert.Contains("limit",world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.DownlandFlocks}).reason);
            Assert.AreEqual(2,player.shipmentTokens,"A rejected shipment leaves the token in the Home City");
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var wild=world.Spawn(World.Sheep,-1,worker.position+Vector2.right*2);
            for(int i=0;i<185;i++)world.Tick();
            Assert.AreEqual(-1,wild.owner,"A neutral sheep cannot take a place already reserved in transit");
            Assert.AreEqual(6,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.Sheep));

            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            Assert.That(restored.Players[0].shipments.Single().elapsed,Is.GreaterThan(15));
            StringAssert.Contains("limit",restored.Issue(train).reason);
            for(int i=0;i<290;i++)restored.Tick();
            var arrival=restored.Events.Single(e=>e.kind=="ShipmentArrived"&&e.player==0);
            Assert.AreEqual(5,arrival.amount);
            Assert.AreEqual(fold.id,arrival.entity);
            var flock=restored.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id==World.Sheep).ToArray();
            Assert.AreEqual(12,flock.Length);
            var delivered=flock.OrderByDescending(e=>e.id).Take(5).ToArray();
            Assert.IsTrue(delivered.All(e=>restored.LivestockFatteningRate(e)==1.25f));
            Assert.IsTrue(delivered.All(e=>!restored.IsWater(e.position)));
            Assert.IsEmpty(restored.Players[0].shipments);
        }

        [Test]
        public void SheepShipmentWaitsForAReceiverAndResearchSpeedsOnlyPaddockGrowth()
        {
            var world=new World(Catalog.Load(),314156,"france",World.Indian,5,mapId:MapTopology.Frontier);
            var player=world.Players[0];
            player.age=2;
            player.shipmentTokens=1;
            player.deck.Clear();
            player.deck.Add(World.DroversPassage);
            player.resources=new Cost(500,400,200);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var card=world.Rules.Card(World.DroversPassage);
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,World.Indian,card));
            Assert.IsFalse(DeckLibrary.CardAllowed(world.Rules,World.Japanese,card));
            Assert.IsTrue(world.Issue(new GameCommand{kind=CommandKind.Ship,item=card.id}).accepted);
            world.Remove(town);
            for(int i=0;i<390;i++)world.Tick();
            StringAssert.Contains("receiver",player.shipments.Single().waiting);
            var fold=world.Spawn(World.Sheepfold,0,town.position);
            world.Tick();
            Assert.AreEqual(fold.id,world.Events.Single(e=>e.kind=="ShipmentArrived").entity);
            var livestock=world.Entities.First(e=>e.owner==0&&e.def.id==World.Sheep);
            Assert.AreEqual(1.25f,world.LivestockFatteningRate(livestock));
            var research=world.Issue(new GameCommand{kind=CommandKind.Research,item=World.MeadowRotation,actors=new[]{fold.id}});
            Assert.IsTrue(research.accepted,research.reason);
            Assert.AreEqual(new Cost(500,325,125),player.resources);
            for(int i=0;i<360;i++)world.Tick();
            Assert.That(player.technologies,Does.Contain(World.MeadowRotation));
            Assert.AreEqual(1.625f,world.LivestockFatteningRate(livestock));
            var openPasture=world.Spawn(World.Sheep,0,town.position+Vector2.up*12);
            world.Tick();
            Assert.AreEqual(.24f,world.LivestockFatteningRate(openPasture));
        }

        [Test]
        public void DeerAndSheepGrazeOnLandResumeAfterLoadingAndStandForGathering()
        {
            var world=new World(Catalog.Load(),314156,World.Hausa,World.Indian,5,mapId:MapTopology.Winding);
            var sheep=world.Entities.First(e=>e.def.id==World.Sheep&&world.IsVisible(0,e));
            var deer=world.Entities.First(e=>e.def.id=="deer"&&world.IsVisible(0,e));
            var animals=new[]{sheep,deer};
            var moved=new bool[2];
            for(int i=0;i<120;i++)
            {
                world.Tick();
                for(int index=0;index<animals.Length;index++)
                {
                    var animal=animals[index];
                    moved[index]|=(animal.position-animal.origin).sqrMagnitude>.1f;
                    Assert.IsFalse(world.IsWater(animal.position));
                    Assert.AreEqual(world.Layout.LandRegion(animal.origin),world.Layout.LandRegion(animal.position));
                }
            }
            Assert.IsTrue(moved.All(x=>x));
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            for(int i=0;i<70;i++)
            {
                world.Tick();
                restored.Tick();
                foreach(var animal in animals)
                {
                    Assert.AreEqual(animal.position,restored.Get(animal.id).position);
                    Assert.AreEqual(animal.facing,restored.Get(animal.id).facing);
                }
            }

            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            Assert.AreEqual(-1,sheep.owner);
            Assert.IsFalse(world.CanGather(worker,sheep));
            worker.position=world.Navigation.NearestWalkable(sheep.position+Vector2.right*1.4f,worker.def.radius);
            for(int i=0;i<4&&sheep.owner<0;i++)world.Tick();
            Assert.AreEqual(0,sheep.owner);
            var gather=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{worker.id},
                order=OrderKind.Gather,target=sheep.id});
            Assert.IsTrue(gather.accepted,gather.reason);
            Vector2 position=sheep.position;
            float food=world.Players[0].gathered.food;
            for(int i=0;i<90;i++)world.Tick();
            Assert.AreEqual(position,sheep.position,"An animal already within the hunter's work area stays in place");
            Assert.Greater(world.Players[0].gathered.food,food);
            Assert.IsTrue(sheep.livestockHarvesting);
        }

        [Test]
        public void SheepfoldFattensLiveSheepAndColdLoadKeepsHarvestStopped()
        {
            var world=new World(Catalog.Load(),314156,"france","ottoman",5,mapId:MapTopology.Frontier);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var town=world.Entities.First(e=>e.owner==0&&e.def.id=="town");
            world.Players[0].resources=new Cost(400,300,100);
            var foldPoint=Enumerable.Range(8,7).Select(x=>town.position+new Vector2(x,11))
                .First(point=>world.CanBuild(0,World.Sheepfold,point)=="");
            var goal=foldPoint-Vector2.up*4;
            var start=goal-Vector2.up*6;
            var build=world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{worker.id},
                item=World.Sheepfold,point=foldPoint});
            Assert.IsTrue(build.accepted,build.reason);
            var fold=world.Entities.Single(e=>e.owner==0&&e.def.id==World.Sheepfold);
            Assert.AreEqual(150,world.Players[0].resources.wood);
            for(int i=0;i<1100&&!fold.Complete;i++)world.Tick();
            Assert.IsTrue(fold.Complete,"The sheepfold must be built through the ordinary construction order");
            var sheep=world.Spawn(World.Sheep,0,start);
            Assert.That(world.LivestockFatteningRate(sheep),Is.EqualTo(.24f));
            var move=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{sheep.id},
                order=OrderKind.Move,point=goal});
            Assert.IsTrue(move.accepted,move.reason);
            Assert.AreEqual(0,world.LivestockFatteningRate(sheep));
            for(int i=0;i<260&&sheep.orders.Count>0;i++)world.Tick();
            Assert.Less(Vector2.Distance(sheep.position,goal),1);
            Assert.That(world.LivestockFatteningRate(sheep),Is.EqualTo(1.25f));
            var owner=world.Players[0];
            float bank=owner.resources.food;
            for(int i=0;i<3300&&sheep.remaining<World.SheepMatureFood;i++)world.Tick();
            Assert.AreEqual(World.SheepMatureFood,sheep.remaining);
            Assert.AreEqual(bank,owner.resources.food);

            var gather=world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{worker.id},
                order=OrderKind.Gather,target=sheep.id});
            Assert.IsTrue(gather.accepted,gather.reason);
            for(int i=0;i<260&&!sheep.livestockHarvesting;i++)world.Tick();
            Assert.IsTrue(sheep.livestockHarvesting);
            Assert.Greater(owner.resources.food,bank);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            var carcass=restored.Get(sheep.id);
            Assert.AreEqual(0,carcass.owner);
            Assert.IsTrue(carcass.livestockHarvesting);
            Assert.AreEqual(sheep.remaining,carcass.remaining);
            Assert.AreEqual(0,restored.LivestockFatteningRate(carcass));
            Assert.IsFalse(restored.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{sheep.id},
                order=OrderKind.Move,point=start}).accepted);
            int losses=restored.Players[0].losses;
            carcass.remaining=.1f;
            for(int i=0;i<5;i++)restored.Tick();
            Assert.IsFalse(carcass.Alive);
            Assert.AreEqual(losses,restored.Players[0].losses);
            Assert.AreEqual(1,restored.Events.Count(e=>e.kind=="ResourceDepleted"&&e.entity==sheep.id));
        }
    }
}
