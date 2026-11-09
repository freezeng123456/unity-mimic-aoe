using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class DaimyoShipments108Tests
    {
        [Test]
        public void PendingTroopsAndCratesFollowTheCommanderAfterMovingAndRestoring()
        {
            var world=Match(out var daimyo);
            int id=daimyo.id;
            Accept(world.Issue(Receiver(id)));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item="japanese_ashigaru_company_2"}));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item="japanese_orchard_food_1"}));
            var destination=new Vector2(58,23);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,point=destination,actors=new[]{id}}));
            world=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(id,world.LandShipmentDaimyo(0).id);
            Until(world,()=>world.Players[0].shipments.Count==0);
            Assert.Less(Vector2.Distance(world.Get(id).position,destination),2);
            var deliveries=world.Events.Where(e=>e.kind=="ShipmentArrived"&&e.player==0).ToArray();
            Assert.AreEqual(2,deliveries.Length);
            Assert.IsTrue(deliveries.All(e=>e.entity==id&&Vector2.Distance(e.position,destination)<3));
            var troops=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.def.id=="ashigaru").ToArray();
            Assert.AreEqual(world.Rules.Card("japanese_ashigaru_company_2").count,troops.Length);
            Assert.IsTrue(troops.All(e=>Vector2.Distance(e.position,destination)<9));
            var food=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id=="crate_food");
            Assert.Less(Vector2.Distance(food.position,destination),9);
        }

        [Test]
        public void SelectionReplicatesAndDeathReturnsPendingShipmentToTown()
        {
            var world=Match(out var daimyo);
            var town=world.Entities.Single(e=>e.owner==0&&e.Alive&&e.def.id=="town");
            Assert.IsFalse(world.Issue(Receiver(town.id)).accepted);
            var opponent=Receiver(daimyo.id);opponent.player=1;
            Assert.IsFalse(world.Issue(opponent).accepted);

            var replica=new LanReplica(world.Rules);
            var first=LanProjection.Full(world,"daimyo","test",1,0);
            replica.Install(first);
            Accept(world.Issue(Receiver(daimyo.id)));
            var selected=LanProjection.Full(world,"daimyo","test",2,0);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(first,selected,world.Events)),replica.Error);
            Assert.AreEqual(daimyo.id,replica.World.LandShipmentDaimyo(0).id);

            var invalid=world.CaptureState();
            invalid.players[0].state.landShipmentDaimyo=town.id;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,invalid));
            Accept(world.Issue(new GameCommand{kind=CommandKind.SetShipmentReceiver,index=0}));
            Assert.IsNull(world.LandShipmentDaimyo(0));
            Accept(world.Issue(Receiver(daimyo.id)));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item="japanese_ashigaru_company_2"}));
            world.Remove(daimyo,1);
            Assert.AreEqual(0,world.Players[0].landShipmentDaimyo);
            var lost=LanProjection.Full(world,"daimyo","test",3,0);
            Assert.IsTrue(replica.Apply(LanProjection.Delta(selected,lost,world.Events)),replica.Error);
            Assert.IsNull(replica.World.LandShipmentDaimyo(0));
            Until(world,()=>world.Players[0].shipments.Count==0);
            Assert.AreEqual(town.id,world.Events.Last(e=>e.kind=="ShipmentArrived"&&e.player==0).entity);
        }

        [Test]
        public void AiUsesTheEscortedForwardReceiverUntilEnemyArtilleryThreatensIt()
        {
            var world=Match(out var daimyo);
            daimyo.position=new Vector2(56,25);
            for(int i=0;i<4;i++)world.Spawn("ashigaru",0,daimyo.position+new Vector2(3,i-2));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Ship,item="japanese_ashigaru_company_2"}));
            var ai=new SkirmishAI(world,0);
            ai.Tick(ai.Difficulty.DecisionSeconds);
            Assert.AreEqual(daimyo.id,world.LandShipmentDaimyo(0)?.id);
            var cannon=world.Spawn("cannon",1,daimyo.position+new Vector2(18,0));
            world.Fog.Tick(world.Entities);
            Assert.IsTrue(world.IsVisible(0,cannon));
            ai.Tick(ai.Difficulty.DecisionSeconds);
            Assert.IsNull(world.LandShipmentDaimyo(0));
        }

        private static World Match(out EntityState daimyo)
        {
            var world=new World(Catalog.Load(),314159,World.Japanese,"coast",5,MapTopology.Frontier);
            foreach(var entity in world.Entities.Where(e=>e.def.id!="town"))world.Remove(entity);
            var player=world.Players[0];
            player.age=3;
            player.deck.Clear();
            player.deck.AddRange(new[]{"japanese_ashigaru_company_2","japanese_orchard_food_1"});
            daimyo=world.Spawn(World.Daimyo,0,new Vector2(38,23));
            world.AwardXp(0,600,0,"Shipment test setup");
            world.Fog.Tick(world.Entities);
            return world;
        }

        private static GameCommand Receiver(int id)=>new GameCommand{kind=CommandKind.SetShipmentReceiver,index=1,actors=new[]{id}};
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        private static void Until(World world,Func<bool> complete)
        {
            for(int i=0;i<1600&&!complete();i++)world.Tick();
            Assert.IsTrue(complete(),"Shipments did not arrive");
        }
    }
}
