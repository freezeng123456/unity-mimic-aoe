using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string IncaCourier="inca_road_courier";
        public const string IncaCourierNetwork="inca_courier_network";
        public const string IncaDispatchRoute="inca_dispatch_2";

        public static int IncaCourierLimit(int age)=>Mathf.Max(0,age-1);

        private string IncaCourierLimitReason(int player,int count,RewardJob arrivingReward=null)
        {
            var owner=Players[player];
            int limit=IncaCourierLimit(owner.age);
            int committed=UnitCountIncludingProduction(player,IncaCourier)+count;
            foreach(var reward in owner.rewards)
                if(reward.unit==IncaCourier&&reward!=arrivingReward)committed+=reward.count;
            return committed>limit?"Road Courier limit reached ("+limit+")":"";
        }

        public static bool CanShelterInTambo(EntityDef unit)=>unit.kind==EntityKind.Unit&&!unit.waterborne&&
            ((unit.tags&(Tags.Villager|Tags.Explorer))!=0||unit.id==IncaCourier);

        public string IncaShipmentReceiverReason(int player,EntityState receiver)
        {
            if(!IsPlayerActive(player)||Players[player].civilization!=Inca||IndependenceActive)
                return "Requires an Inca Home City";
            if(receiver==null||!receiver.Alive||!receiver.Complete||receiver.owner!=player)
                return "Choose your completed Tambo or available Road Courier";
            if(receiver.def.id==IncaTambo)
                return IncaRoadToTown(receiver.id)?"":"Requires an intact Tambo road to a town center";
            if(receiver.def.id!=IncaCourier)return "Choose a Tambo or Road Courier";
            if(Players[player].age<3||!Players[player].technologies.Contains(IncaCourierNetwork))
                return "Requires Highland Dispatch and Age III";
            if(receiver.garrisonedIn!=0||receiver.stealth||IsWater(receiver.position))
                return "Courier must be visible and on open land";
            return "";
        }

        public EntityState LandShipmentInca(int player)
        {
            if(P(player)?.civilization!=Inca)return null;
            var receiver=Get(Players[player].LandShipmentReceiverId);
            return receiver!=null&&IncaShipmentReceiverReason(player,receiver)==""?receiver:null;
        }

        private CommandResult SetIncaShipmentReceiver(GameCommand command)
        {
            if(IndependenceActive)return CommandResult.Fail("Home City shipments are disabled in Independence");
            var player=Players[command.player];
            if(command.index==0)
            {
                int previous=player.LandShipmentReceiverId;
                player.LandShipmentReceiverId=0;
                if(previous!=0)Emit("IncaShipmentReceiver",player.id,previous,"Land delivery returned to town");
                return CommandResult.Ok("Land shipments return to your home settlement");
            }
            if(command.index!=1||command.actors.Length!=1)return CommandResult.Fail("Choose one delivery point");
            var receiver=Get(command.actors[0]);
            string reason=IncaShipmentReceiverReason(player.id,receiver);
            if(reason!="")return CommandResult.Fail(reason);
            if(player.LandShipmentReceiverId!=receiver.id)
            {
                player.LandShipmentReceiverId=receiver.id;
                Emit("IncaShipmentReceiver",player.id,receiver.id,receiver.def.name+" receives land shipments");
            }
            return CommandResult.Ok("Land shipments will arrive at this delivery point");
        }
    }
}
