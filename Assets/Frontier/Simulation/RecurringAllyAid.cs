using System.Collections.Generic;

namespace Frontier
{
    public sealed partial class MatchSimulation
    {
        internal const int RecurringAidAmount=100;
        internal const int RecurringAidIntervalSteps=600;
        readonly List<RecurringAllyAidSnapshot> recurringAllyAid=new List<RecurringAllyAidSnapshot>();

        int RecurringAidIndex(int recipient,int donor)
            =>recurringAllyAid.FindIndex(aid=>aid.recipient==recipient&&aid.donor==donor);

        internal RecurringAllyAidSnapshot? GetRecurringAllyAid(int recipient,int donor)
        {
            int position=RecurringAidIndex(recipient,donor);
            return position>=0?recurringAllyAid[position]:(RecurringAllyAidSnapshot?)null;
        }

        CommandResult SetRecurringAllyAid(GameCommand command)
        {
            string reason=World.RecurringAllyAidReason(command);
            if(reason!="")return CommandResult.Fail(reason);
            if(!HasAiPlayer(command.target))return CommandResult.Fail("Only AI allies can schedule aid");
            int position=RecurringAidIndex(command.player,command.target);
            if(command.kind==CommandKind.CancelRecurringAllyAid)
            {
                if(position<0)return CommandResult.Fail("No recurring aid to cancel");
                recurringAllyAid.RemoveAt(position);
                return CommandResult.Ok("Recurring aid canceled");
            }

            var resource=(ResourceKind)command.index;
            if(position>=0)
            {
                var aid=recurringAllyAid[position];
                aid.resource=resource;
                recurringAllyAid[position]=aid;
            }
            else
            {
                recurringAllyAid.Add(new RecurringAllyAidSnapshot{recipient=command.player,donor=command.target,
                    resource=resource,nextReviewStep=(long)StepCount+RecurringAidIntervalSteps});
                OrderRecurringAllyAid();
            }
            return CommandResult.Ok($"Player {command.target+1} will check for spare {resource.ToString().ToLowerInvariant()} every minute");
        }

        void OrderRecurringAllyAid()
        {
            // Lower recipient slots get first access to a donor's surplus if requests are due together.
            recurringAllyAid.Sort((first,second)=>first.recipient!=second.recipient
                ?first.recipient.CompareTo(second.recipient):first.donor.CompareTo(second.donor));
        }

        void PruneRecurringAllyAid()
        {
            if(recurringAllyAid.Count==0)return;
            if(World.IsMatchEnded||!World.SupportsAiDiplomacy){recurringAllyAid.Clear();return;}
            recurringAllyAid.RemoveAll(aid=>!World.CanExchangeWithAlly(aid.recipient,aid.donor));
        }

        void ReviewRecurringAllyAid()
        {
            PruneRecurringAllyAid();
            for(int i=0;i<recurringAllyAid.Count;i++)
            {
                var aid=recurringAllyAid[i];
                if(StepCount<aid.nextReviewStep)continue;
                aid.nextReviewStep=(long)StepCount+RecurringAidIntervalSteps;
                recurringAllyAid[i]=aid;
                if(World.Players[aid.donor].age>=2)
                    controllers.Find(ai=>ai.Player==aid.donor).RespondToAidRequest(aid.recipient,aid.resource,RecurringAidAmount);
            }
        }

        void RestoreRecurringAllyAid(RecurringAllyAidSnapshot[] saved)
        {
            if(saved==null||saved.Length==0)return;
            AiSaveValidation.Require(World.SupportsAiDiplomacy&&!World.IsMatchEnded&&
                saved.Length<=controllers.Count*(World.Players.Length-1),"recurring aid collection");
            foreach(var aid in saved)
            {
                AiSaveValidation.Require(World.CanExchangeWithAlly(aid.recipient,aid.donor)&&HasAiPlayer(aid.donor)&&
                    Frontier.World.IsAllyAidResource(aid.resource)&&RecurringAidIndex(aid.recipient,aid.donor)<0&&
                    aid.nextReviewStep>StepCount&&aid.nextReviewStep-StepCount<=RecurringAidIntervalSteps,"recurring aid order");
                recurringAllyAid.Add(aid);
            }
            OrderRecurringAllyAid();
        }
    }
}
