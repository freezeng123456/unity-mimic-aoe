using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Haudenosaunee="haudenosaunee";
        public const string HaudLonghouse="haud_longhouse";
        public const string HaudRelay="haud_relay";
        public const string HaudLodge="haud_woodland_lodge";
        public const string HaudYard="haud_ordnance_yard";
        public const string HaudGuide="haud_guide";
        public const string HaudGuard="haud_stockade_guard";
        public const string HaudArcher="haud_forest_archer";
        public const string HaudMarksman="haud_woodland_marksman";
        public const string HaudTradeGun="haud_trade_gun";
        public const float RelayHouseReach=14;

        public EntityState RelayLonghouse(int player,Vector2 point)
        {
            return Entities.Find(entity=>entity.Alive&&entity.Complete&&entity.owner==player&&entity.def.id==HaudLonghouse&&
                (entity.position-point).sqrMagnitude<=RelayHouseReach*RelayHouseReach&&DryResourceConnection(point,entity.position));
        }

        public string RelayShipmentReason(int player,EntityState relay)
        {
            var state=P(player);
            if(state==null||!IsPlayerActive(player)||state.civilization!=Haudenosaunee||IndependenceActive)
                return "Relay delivery requires a Haudenosaunee Home City";
            if(relay==null||Get(relay.id)!=relay||!relay.Alive||!relay.Complete||relay.owner!=player||relay.def.id!=HaudRelay)
                return "Select your completed Relay Storehouse";
            return RelayLonghouse(player,relay.position)==null?"Requires a completed Longhouse within 14 m on the same bank":"";
        }

        public EntityState LandShipmentRelay(int player)
        {
            var relay=Get(P(player)?.LandShipmentReceiverId??0);
            return relay!=null&&RelayShipmentReason(player,relay)==""?relay:null;
        }

        public EntityState SpecialLandShipmentReceiver(int player)=>LandShipmentRelay(player)??LandShipmentDaimyo(player)??LandShipmentInca(player);

        CommandResult SetRelayShipmentReceiver(GameCommand command)
        {
            var state=Players[command.player];
            if(IndependenceActive)return CommandResult.Fail("Home City shipments are disabled in Independence");
            if(command.index==0)
            {
                int previous=state.LandShipmentReceiverId;
                state.LandShipmentReceiverId=0;
                if(previous!=0)Emit("RelayShipmentReceiver",command.player,previous,"Land delivery returned to town");
                return CommandResult.Ok("Land shipments return to your home settlement");
            }
            if(command.index!=1||command.actors.Length!=1)return CommandResult.Fail("Choose one completed relay");
            var relay=Get(command.actors[0]);
            string reason=RelayShipmentReason(command.player,relay);
            if(reason!="")return CommandResult.Fail(reason);
            if(state.LandShipmentReceiverId==relay.id)return CommandResult.Ok("This relay receives land shipments");
            state.LandShipmentReceiverId=relay.id;
            Emit("RelayShipmentReceiver",command.player,relay.id,"Relay now receives land shipments");
            return CommandResult.Ok("Land shipments will arrive at this relay");
        }
    }
}
