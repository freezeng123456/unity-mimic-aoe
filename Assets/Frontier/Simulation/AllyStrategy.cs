using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public enum AllyStrategy { Balanced, Rush, Turtle }

    public sealed partial class MatchSimulation
    {
        internal AllyStrategy GetAllyStrategy(int ally)
            =>controllers.Find(ai=>ai.Player==ally)?.Strategy??AllyStrategy.Balanced;

        CommandResult IssueAllyStrategy(GameCommand command)
        {
            if(World.Paused||World.IsMatchEnded)return CommandResult.Fail("Ally orders need a running match");
            if(!World.SupportsAiDiplomacy)return CommandResult.Fail("Ally strategy is available in standard battles");
            if(command.player==command.target||!World.IsPlayerActive(command.player)||!World.IsPlayerActive(command.target)||
                !World.AreAllies(command.player,command.target))return CommandResult.Fail("Choose an active ally");
            var ally=controllers.Find(ai=>ai.Player==command.target);
            if(ally==null)return CommandResult.Fail("Only AI allies accept strategy requests");
            var strategy=(AllyStrategy)command.index;
            if(!Enum.IsDefined(typeof(AllyStrategy),strategy)||!ValidAllyPolicyPayload(command))
                return CommandResult.Fail("Choose rush, turtle or balanced strategy");
            if(strategy!=AllyStrategy.Balanced&&World.Players[command.target].age<2)
                return CommandResult.Fail("The ally can take a strategy request from Age II");

            ally.SetStrategy(strategy);
            return CommandResult.Ok($"Player {ally.Player+1} adopted the {strategy.ToString().ToLowerInvariant()} strategy");
        }

        static bool ValidAllyPolicyPayload(GameCommand command)
            =>!(command.actors?.Length>0)&&SnapshotCodec.Finite(command.point)&&Frontier.World.FormationOrderValid(command)&&
                string.IsNullOrEmpty(command.item)&&string.IsNullOrEmpty(command.choice);
    }

    public sealed partial class SkirmishAI
    {
        internal AllyStrategy Strategy=>armyPlan.Strategy;
        internal void SetStrategy(AllyStrategy strategy)=>armyPlan.Strategy=strategy;

        EntityDef StrategyDefenseNeeded(List<EntityState> own,EntityState town)
        {
            if(town?.Complete!=true||armyPlan.ActiveStrategy!=AllyStrategy.Turtle)return null;
            string building=world.FieldWorksDefense(player);
            // A battery covering a distant harbor does not cover the town.
            var defenses=own.FindAll(site=>site.def.id==building&&(site.position-town.position).sqrMagnitude<=26*26);
            return defenses.Count>=2||defenses.Exists(site=>!site.Complete)?null:world.Rules.Entity(building);
        }

        void DevelopStrategyDefenses(List<EntityState> own,List<EntityState> workers,EntityState town,EntityDef definition,Cost cost,Cost reserve)
        {
            if(!CanSpend(cost,reserve))return;
            var defenses=own.FindAll(site=>site.def.id==definition.id);
            Vector2 towardsEnemy=(enemyStart-town.position).normalized;
            Build(own,workers,definition.id,eligibleSite:point=>Vector2.Dot(point-town.position,towardsEnemy)>=2&&
                !defenses.Exists(site=>(point-site.position).sqrMagnitude<8*8));
        }
    }
}
