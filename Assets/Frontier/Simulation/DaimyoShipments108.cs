using System;

namespace Frontier
{
    public partial class World
    {
        public string DaimyoShipmentReason(int player,EntityState actor)
        {
            if(!IsPlayerActive(player)||Players[player].civilization!=Japanese||IndependenceActive)
                return "Daimyo shipment delivery requires a Japanese Home City";
            return actor?.owner==player&&IsDaimyo(actor)?"":"Select your active land Daimyo";
        }

        public EntityState LandShipmentDaimyo(int player)
        {
            var state=P(player);
            if(state==null||state.landShipmentDaimyo==0)return null;
            var actor=Get(state.landShipmentDaimyo);
            return DaimyoShipmentReason(player,actor)==""?actor:null;
        }

        private CommandResult SetDaimyoShipmentReceiver(GameCommand command)
        {
            var state=Players[command.player];
            if(command.index==0&&state.landShipmentDaimyo!=0)
            {
                int previous=state.landShipmentDaimyo;state.landShipmentDaimyo=0;
                Emit("DaimyoShipmentReceiver",command.player,previous,"Home City delivery returned to town");
                return CommandResult.Ok("Land shipments return to the town center or watchtower");
            }
            if(command.index!=1||command.actors.Length!=1)return CommandResult.Fail("Choose a land shipment destination");
            var actor=Get(command.actors[0]);string reason=DaimyoShipmentReason(command.player,actor);
            if(reason!="")return CommandResult.Fail(reason);
            if(state.landShipmentDaimyo==actor.id)return CommandResult.Ok("Daimyo already receives land shipments");
            state.landShipmentDaimyo=actor.id;
            Emit("DaimyoShipmentReceiver",command.player,actor.id,"Daimyo now receives land shipments");
            return CommandResult.Ok("Land shipments follow your Daimyo");
        }

        private static void ValidateLandShipmentReceivers(WorldSnapshot snapshot)
        {
            foreach(var player in snapshot.players)
            {
                var state=player.state;
                if(state.LandShipmentReceiverId==0)continue;
                var receiver=Array.Find(snapshot.entities,entity=>entity.state.id==state.LandShipmentReceiverId);
                string definition=state.civilization switch { Japanese=>Daimyo,Haudenosaunee=>HaudRelay,_=>null };
                bool allowed=state.civilization==Inca?receiver?.definition==IncaTambo||
                    receiver?.definition==IncaCourier&&state.age>=3&&Array.IndexOf(player.technologies,IncaCourierNetwork)>=0:
                    definition!=null&&receiver?.definition==definition;
                if(!allowed||receiver.state.owner!=state.id||
                    !receiver.state.Alive||!receiver.state.Complete)
                    throw new ArgumentException("Invalid snapshot: land shipment receiver");
            }
        }
    }
}
