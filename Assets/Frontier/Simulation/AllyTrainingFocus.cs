using System;
using System.Collections.Generic;

namespace Frontier
{
    public enum AllyTrainingFocus { Balanced, Infantry, Cavalry, Artillery }

    public sealed partial class MatchSimulation
    {
        internal AllyTrainingFocus GetAllyTrainingFocus(int ally)
            =>controllers.Find(ai=>ai.Player==ally)?.TrainingFocus??AllyTrainingFocus.Balanced;

        CommandResult IssueAllyTrainingFocus(GameCommand command)
        {
            if(World.Paused||World.IsMatchEnded)return CommandResult.Fail("Ally orders need a running match");
            if(!World.SupportsAiDiplomacy)return CommandResult.Fail("Army focus is available in standard battles");
            if(command.player==command.target||!World.IsPlayerActive(command.player)||!World.IsPlayerActive(command.target)||
                !World.AreAllies(command.player,command.target))return CommandResult.Fail("Choose an active ally");
            var ally=controllers.Find(ai=>ai.Player==command.target);
            if(ally==null)return CommandResult.Fail("Only AI allies accept army focus requests");
            var focus=(AllyTrainingFocus)command.index;
            if(!Enum.IsDefined(typeof(AllyTrainingFocus),focus)||command.actors?.Length>0||
                !SnapshotCodec.Finite(command.point)||!Frontier.World.FormationOrderValid(command)||
                !string.IsNullOrEmpty(command.item)||!string.IsNullOrEmpty(command.choice))
                return CommandResult.Fail("Choose infantry, cavalry, artillery or balanced training");
            if(focus!=AllyTrainingFocus.Balanced&&World.Players[command.target].age<2)
                return CommandResult.Fail("The ally can take an army focus from Age II");

            ally.SetTrainingFocus(focus);
            return CommandResult.Ok(focus==AllyTrainingFocus.Balanced?$"Player {ally.Player+1} resumed balanced training":
                $"Player {ally.Player+1} will favor {focus.ToString().ToLowerInvariant()}");
        }
    }

    public sealed partial class SkirmishAI
    {
        internal AllyTrainingFocus TrainingFocus { get; private set; }

        internal void SetTrainingFocus(AllyTrainingFocus focus)=>TrainingFocus=focus;

        static AllyTrainingFocus TrainingFamily(EntityDef unit)
        {
            if(unit==null||unit.kind!=EntityKind.Unit||unit.civilian||unit.scout||unit.healer||unit.waterborne||
                (unit.tags&(Tags.Explorer|Tags.Villager))!=0)return AllyTrainingFocus.Balanced;
            if((unit.tags&Tags.Artillery)!=0)return AllyTrainingFocus.Artillery;
            if((unit.tags&(Tags.Cavalry|Tags.LightCavalry|Tags.HeavyCavalry))!=0)return AllyTrainingFocus.Cavalry;
            if((unit.tags&(Tags.Infantry|Tags.LightInfantry|Tags.HeavyInfantry))!=0)return AllyTrainingFocus.Infantry;
            return AllyTrainingFocus.Balanced;
        }

        static bool MatchesTrainingFocus(EntityDef unit,AllyTrainingFocus focus)
            =>focus!=AllyTrainingFocus.Balanced&&TrainingFamily(unit)==focus;

        AllyTrainingFocus ChooseTrainingBias(List<EntityState> own,bool underAttack)
        {
            if(TrainingFocus==AllyTrainingFocus.Balanced||underAttack||world.Players[player].age<2)
                return AllyTrainingFocus.Balanced;
            int focused=0,total=0;
            void Count(EntityDef unit,int count)
            {
                var family=TrainingFamily(unit);
                if(family==AllyTrainingFocus.Balanced)return;
                total+=count;
                if(family==TrainingFocus)focused+=count;
            }
            foreach(var entity in own)
            {
                Count(entity.def,1);
                foreach(var job in entity.queue)
                {
                    if(job.kind=="Train")Count(world.Rules.Entity(job.item),job.count);
                    else if(job.kind==World.BannerArmyJob||job.kind==World.SummerPalaceArmyJob)
                    {
                        var banner=World.GetBannerArmy(job.item);
                        if(banner!=null)foreach(var member in banner.units)Count(world.Rules.Entity(member.unit),member.count);
                    }
                }
            }
            return total==0||focused*2<total?TrainingFocus:AllyTrainingFocus.Balanced;
        }

        float ArmyTrainingScore(EntityDef unit,List<EntityState> visible,AllyTrainingFocus focus)
            =>CounterScore(unit,visible)+(MatchesTrainingFocus(unit,focus)?24:0);
    }
}
