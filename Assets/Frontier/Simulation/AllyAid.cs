using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const int MaximumAllyAid=1000;

        public static int AllyAidArrival(int amount,int senderAge)
            =>amount*(80+2*(Mathf.Clamp(senderAge,1,5)-1))/100;

        public bool CanExchangeWithAlly(int player,int ally)
            =>!SharedTeamResources&&player!=ally&&IsPlayerActive(player)&&IsPlayerActive(ally)&&AreAllies(player,ally);

        private string AllyAidAvailability(int player,int ally)
        {
            if(IsMatchEnded)return "Match has ended";
            if(Paused)return "Resume before sending or requesting aid";
            if(SharedTeamResources)return "This team already shares resources";
            return CanExchangeWithAlly(player,ally)?"":"Choose an active ally";
        }

        internal static bool IsAllyAidResource(ResourceKind resource)
            =>resource==ResourceKind.Food||resource==ResourceKind.Wood||resource==ResourceKind.Coin;

        private static bool AllyAidPayloadValid(GameCommand command)
            =>SnapshotCodec.Finite(command.point)&&FormationOrderValid(command)&&!(command.actors?.Length>0);

        internal string AllyAidReason(GameCommand command)
        {
            string unavailable=AllyAidAvailability(command.player,command.target);
            if(unavailable!="")return unavailable;
            if(!IsAllyAidResource((ResourceKind)command.index))return "Choose food, wood or coin";
            if(command.count<2||command.count>MaximumAllyAid)return "Choose 2 to "+MaximumAllyAid+" resources";
            if(!AllyAidPayloadValid(command))return "Aid does not target a map object";
            int donor=command.kind==CommandKind.RequestAllyAid?command.target:command.player;
            if(!string.IsNullOrEmpty(command.choice)&&command.choice!=Players[donor].age.ToString())
                return "Transfer rate changed after advancement. Reopen Ally Aid for the new amount";
            return "";
        }

        internal string RecurringAllyAidReason(GameCommand command)
        {
            string unavailable=AllyAidAvailability(command.player,command.target);
            if(unavailable!="")return unavailable;
            if(!SupportsAiDiplomacy)return "Recurring aid is available in standard battles";
            if(!AllyAidPayloadValid(command)||!string.IsNullOrEmpty(command.choice)||!string.IsNullOrEmpty(command.item))
                return "Invalid recurring aid request";
            if(command.kind==CommandKind.CancelRecurringAllyAid)return "";
            if(!IsAllyAidResource((ResourceKind)command.index))return "Choose food, wood or coin";
            return Players[command.target].age>=2?"":"The ally can schedule aid from Age II";
        }

        private CommandResult SendAllyAid(GameCommand command)
        {
            string reason=AllyAidReason(command);
            if(reason!="")return CommandResult.Fail(reason);
            var from=Players[command.player];
            var to=Players[command.target];
            var resource=(ResourceKind)command.index;
            int gross=command.count;
            int received=AllyAidArrival(gross,from.age);
            var fromBefore=from.resources;
            var toBefore=to.resources;
            var cost=ResourceCost(resource,gross);
            var credit=ResourceCost(resource,received);
            float available=resource==ResourceKind.Food?fromBefore.food:resource==ResourceKind.Wood?fromBefore.wood:fromBefore.coin;
            if(available<gross)return CommandResult.Fail("Need "+gross+" "+resource.ToString().ToLowerInvariant());
            var fromAfter=Sub(fromBefore,cost);
            var toAfter=toBefore+credit;
            if(fromAfter.Equals(fromBefore)||toAfter.Equals(toBefore)||!SnapshotCodec.Finite(toAfter))
                return CommandResult.Fail("The stockpile is too large for this transfer");
            from.resources=fromAfter;
            to.resources=toAfter;

            string resourceName=resource.ToString().ToLowerInvariant();
            string sent=$"Player {to.id+1} received {received} {resourceName} ({gross-received} lost in transit)";
            string arrived=$"Received {received} {resourceName} from player {from.id+1}";
            int participants=(1<<from.id)|(1<<to.id);
            RecordTransaction("AllyAidSent",from,0,to.id,sent,cost*-1,fromBefore).visibilityMask=participants;
            RecordTransaction("AllyAidReceived",to,0,from.id,arrived,credit,toBefore).visibilityMask=participants;
            return CommandResult.Ok(sent);
        }
    }
}
