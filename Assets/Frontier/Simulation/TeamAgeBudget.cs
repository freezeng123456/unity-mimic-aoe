using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable] public struct TeamAgeBudgetSnapshot
    {
        public int player,age;
        public float expiresAt;
    }

    public partial class World
    {
        int teamBudgetSpender=-1;
        Cost protectedTeamBudget;

        internal bool SupportsTeamAgeBudget=>SharedTeamResources&&SupportsAiDiplomacy;

        internal bool CanPlanTeamAgeBudget(int player)
            =>IsPlayerActive(player)&&Players[player].age<MaxAge&&Players[player].politicalPhase==PoliticalPhase.Empire&&
                Entities.Exists(e=>e.Alive&&e.Complete&&e.owner==player&&e.def.id=="town")&&!PoliticalCommitmentQueued(player);

        internal void ProtectTeamAgeBudget(int spender,Cost budget)
        {
            teamBudgetSpender=spender;
            protectedTeamBudget=budget;
        }

        internal void ReleaseTeamAgeBudget()
        {
            teamBudgetSpender=-1;
            protectedTeamBudget=default;
        }

        internal bool TeamAgeBudgetAllows(int player,Cost cost)
        {
            if(teamBudgetSpender!=player)return true;
            var balance=Players[player].resources;
            return CanUseSurplus(balance.food,protectedTeamBudget.food,cost.food)&&
                CanUseSurplus(balance.wood,protectedTeamBudget.wood,cost.wood)&&
                CanUseSurplus(balance.coin,protectedTeamBudget.coin,cost.coin);
        }

        static bool CanUseSurplus(float balance,float reserve,float cost)
            =>reserve<=0||cost<=0||balance-cost>=Mathf.Min(balance,reserve);

        internal void LetAiSpendForTeamEmergency(int player)
        {
            if(teamBudgetSpender==player)ReleaseTeamAgeBudget();
        }

        internal Cost TeamAgeGatheringTarget(int player)=>teamBudgetSpender==player?protectedTeamBudget:default;
    }

    public sealed partial class MatchSimulation
    {
        internal const float TeamAgeBudgetSeconds=120;
        internal bool CoordinatesTeamAgeBudgets {get;private set;}
        readonly List<TeamAgeBudgetSnapshot> teamAgeBudgets=new List<TeamAgeBudgetSnapshot>();

        bool HasAiBudgetAlly(int player)
            =>controllers.Exists(ai=>ai.Player!=player&&World.IsPlayerActive(ai.Player)&&World.AreAllies(player,ai.Player));

        internal bool CanRequestTeamAgeBudget(int player)
            =>CoordinatesTeamAgeBudgets&&!World.IsMatchEnded&&World.IsPlayerActive(player)&&!HasAiPlayer(player)&&HasAiBudgetAlly(player);

        bool IsActiveTeamAgeBudget(TeamAgeBudgetSnapshot budget)
            =>CanRequestTeamAgeBudget(budget.player)&&budget.expiresAt>World.Time&&
                World.Players[budget.player].age+1==budget.age&&World.CanPlanTeamAgeBudget(budget.player);

        void PruneTeamAgeBudgets()=>teamAgeBudgets.RemoveAll(budget=>!IsActiveTeamAgeBudget(budget));

        internal TeamAgeBudgetSnapshot? GetTeamAgeBudget(int player)
        {
            if(!CoordinatesTeamAgeBudgets||!World.IsPlayerActive(player))return null;
            foreach(var budget in teamAgeBudgets)
                if(World.AreAllies(player,budget.player)&&IsActiveTeamAgeBudget(budget))return budget;

            // One commitment per treasury. An ally catching up gets the next
            // turn, with lower slot numbers resolving ties deterministically.
            TeamAgeBudgetSnapshot? chosen=null;
            foreach(var ai in controllers)
            {
                int age=ai.TeamAgeBudgetTarget;
                if(age==0||!World.IsPlayerActive(ai.Player)||!World.AreAllies(player,ai.Player)||
                    World.Players[ai.Player].age+1!=age||!World.CanPlanTeamAgeBudget(ai.Player))continue;
                if(!chosen.HasValue||age<chosen.Value.age||age==chosen.Value.age&&ai.Player<chosen.Value.player)
                    chosen=new TeamAgeBudgetSnapshot{player=ai.Player,age=age};
            }
            return chosen;
        }

        CommandResult SetTeamAgeBudget(GameCommand command)
        {
            int player=command.player;
            if(!CanRequestTeamAgeBudget(player))return CommandResult.Fail("A shared treasury with an AI ally is required");
            if(World.Paused||World.IsMatchEnded)return CommandResult.Fail("Team budget requests need a running match");
            if(command.index<0||command.index>1||!ValidAllyPolicyPayload(command))
                return CommandResult.Fail("Choose whether to reserve or release age funds");
            PruneTeamAgeBudgets();
            int position=teamAgeBudgets.FindIndex(budget=>World.AreAllies(player,budget.player));
            if(position>=0&&teamAgeBudgets[position].player!=player)
                return CommandResult.Fail("A teammate already reserved funds for an age");
            if(command.index==0)
            {
                if(position<0)return CommandResult.Fail("No personal age budget to release");
                teamAgeBudgets.RemoveAt(position);
                return CommandResult.Ok("Your age funds were released");
            }
            if(position>=0)return CommandResult.Fail("Your age funds are already reserved");
            if(!World.CanPlanTeamAgeBudget(player))return CommandResult.Fail("A new age and a completed town center are required");
            int age=World.Players[player].age+1;
            teamAgeBudgets.Add(new TeamAgeBudgetSnapshot{player=player,age=age,expiresAt=World.Time+TeamAgeBudgetSeconds});
            return CommandResult.Ok($"AI allies will save team funds for your Age {age}");
        }

        void TickWithTeamAgeBudget(SkirmishAI controller)
        {
            if(!CoordinatesTeamAgeBudgets||!controller.ReviewsAfter(StepSeconds))
            {controller.Tick(StepSeconds);return;}
            var budget=GetTeamAgeBudget(controller.Player);
            if(!budget.HasValue||budget.Value.player==controller.Player)
            {controller.Tick(StepSeconds);return;}
            var claim=budget.Value;
            World.ProtectTeamAgeBudget(controller.Player,World.AgeCommitmentCost(claim.player,claim.age));
            try{controller.Tick(StepSeconds);}
            finally{World.ReleaseTeamAgeBudget();}
        }

        void RestoreTeamAgeBudgets(MatchSimulationSnapshot state)
        {
            CoordinatesTeamAgeBudgets=state.coordinatesTeamAgeBudgets;
            AiSaveValidation.Require(!CoordinatesTeamAgeBudgets||World.SupportsTeamAgeBudget,"team age budget rules");
            var budgets=state.teamAgeBudgets??Array.Empty<TeamAgeBudgetSnapshot>();
            AiSaveValidation.Require(budgets.Length<=World.Players.Length,"team age budget collection");
            var teams=new HashSet<int>();
            foreach(var budget in budgets)
            {
                AiSaveValidation.Require(IsActiveTeamAgeBudget(budget)&&SnapshotCodec.Finite(budget.expiresAt)&&
                    budget.expiresAt<=World.Time+TeamAgeBudgetSeconds+.01f&&teams.Add(World.Players[budget.player].team),"team age budget");
                teamAgeBudgets.Add(budget);
            }
        }
    }
}
