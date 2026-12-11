using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public bool GatherableResource(int player,EntityState target)=>IsVisible(player,target)&&target.Complete&&
            target.def.resource!=ResourceKind.None&&(target.def.kind==EntityKind.Resource||target.owner==player)&&
            (target.def.resource!=ResourceKind.Influence||UsesInfluence(P(player)?.civilization))&&
            (target.def.resource!=ResourceKind.Experience||target.owner==player)&&
            (target.remaining>0||Sustainable(target))&&
            (target.def.id!="mine"||P(player)?.civilization!=Lakota||TribalMarketplaceCanWork(player,target));

        private static bool CanTrainFromPathfinder(EntityDef producer,EntityDef recruit)=>
            producer.id=="explorer"&&recruit?.kind==EntityKind.Unit&&recruit.producer==producer.id;

        public bool CanRallyFromPathfinder(EntityState actor)=>actor!=null&&actor.Alive&&actor.Complete&&actor.garrisonedIn==0&&
            actor.def.id=="explorer"&&IsPlayerActive(actor.owner)&&Array.Exists(Rules.entities,unit=>
                CanTrainFromPathfinder(actor.def,unit)&&EntityAvailable(actor.owner,unit));

        private CommandResult SetRally(GameCommand command)
        {
            bool Eligible(EntityState actor)=>actor!=null&&actor.Alive&&actor.owner==command.player&&
                (actor.def.kind==EntityKind.Building||CanRallyFromPathfinder(actor));
            var target=Get(command.target);
            if(target?.def.id==MountainMonastery)
            {
                target=MonasteryGatherTarget(command.player,target);
                if(target!=null)command.target=target.id;
            }
            if(target?.def.id==LakotaTribalMarketplace)
            {
                target=TribalMarketplaceGatherTarget(command.player,target);
                if(target!=null)command.target=target.id;
            }
            // Validate before touching any selected building. Hidden or invalid
            // targets cannot overwrite a previously valid player intention.
            if(command.target!=0&&!GatherableResource(command.player,target))
                return CommandResult.Fail("Choose a visible available resource or ordinary terrain");
            // Validate every eligible producer before changing any flags.
            foreach(int id in command.actors)
            {
                var building=Get(id);
                if(!Eligible(building))continue;
                if(building.def.kind==EntityKind.Unit&&target!=null)return CommandResult.Fail("Pathfinder recruits rally to terrain");
                if(target!=null&&(building.def.id=="dock")!=target.def.waterborne)return CommandResult.Fail("Docks rally to water resources; land buildings rally to land resources");
            }
            int count=0;
            foreach(int id in command.actors)
            {
                var building=Get(id);
                if(!Eligible(building))continue;
                var fishingShip=building.def.id=="dock"?FishingShipDefinition(building.owner):null;
                var navigation=fishingShip!=null?NavigationFor(fishingShip):Navigation;
                Vector2 point=navigation.NearestWalkable((P(command.player)?.civilization==Lakota?MiningWorkplace(target,command.player):target)?.position??command.point,fishingShip?.radius??.5f);
                building.rally=point;building.rallyTarget=command.target;building.rallyResource=target?.def.resource??ResourceKind.None;count++;
                Emit("RallySet",command.player,building.id,command.target==0?"Location rally set":"Resource rally set",1,command.target,point);
            }
            if(count==0)return CommandResult.Fail("Select a building or a Pathfinder with recruitment");
            return CommandResult.Ok(command.target==0?"Rally point set":"Resource rally set — eligible workers will gather");
        }

        private EntityState NearbyRallyResource(EntityState producer,EntityState worker)
        {
            // Only use the resource kind observed when the command was accepted.
            // A remembered area outside current sight cannot reveal replacements.
            if(producer.rallyResource==ResourceKind.None||Fog.At(producer.owner,producer.rally)!=VisibilityState.Visible)return null;
            EntityState nearest=null;float best=18*18;
            foreach(var candidate in Entities)
            {
                if(candidate.def.resource!=producer.rallyResource||!GatherableResource(producer.owner,candidate)||!CanGather(worker,candidate))continue;
                float distance=(candidate.position-producer.rally).sqrMagnitude;
                if(distance<=best&&(nearest==null||distance<best)){best=distance;nearest=candidate;}
            }
            return nearest;
        }

        private void AssignProducerRally(EntityState producer,List<EntityState> group)
        {
            if(group.Count==0)return;
            var moving=new List<EntityState>(group);
            if(producer.rallyTarget!=0)
            {
                var workers=new List<int>();foreach(var unit in group)if(unit.Worker||unit.def.fishingBoat||unit.def.id==Abun)workers.Add(unit.id);
                var resource=Get(producer.rallyTarget);bool retargeted=false;
                if(!GatherableResource(producer.owner,resource)||workers.Count>0&&!CanGather(Get(workers[0]),resource))
                {
                    resource=workers.Count>0?NearbyRallyResource(producer,Get(workers[0])):null;
                    retargeted=resource!=null;
                }
                bool assigned=false;
                if(resource!=null&&workers.Count>0)
                {
                    var result=Issue(new GameCommand{player=producer.owner,kind=CommandKind.Order,actors=workers.ToArray(),order=OrderKind.Gather,target=resource.id});
                    if(result.accepted)
                    {
                        assigned=true;moving.RemoveAll(unit=>unit.Worker||unit.def.fishingBoat||unit.def.id==Abun);
                        if(retargeted)Emit("RallyRetargeted",producer.owner,producer.id,"Gathering the same resource near the original flag",workers.Count,resource.id,resource.position);
                        foreach(int id in workers)Emit("RallyAssigned",producer.owner,id,"Automatic resource gathering",0,resource.id,resource.position);
                    }
                }
                if(!assigned&&(resource==null||workers.Count>0))
                    Emit("RallyFallback",producer.owner,producer.id,"Resource unavailable — moving to the recorded rally point",group.Count,producer.rallyTarget,producer.rally);
            }
            // Keep the player's flag and military formation at the recorded point.
            if((producer.rally-producer.position).sqrMagnitude>1)AssignAutomaticRally(moving,producer.rally);
        }
    }
}
