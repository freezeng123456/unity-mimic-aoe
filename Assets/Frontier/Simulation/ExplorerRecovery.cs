using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const float ExplorerRecoveryDelay = 18;
        public static readonly Cost ExplorerRansomCost = new Cost(0,0,100);
        private const float ExplorerRescueRange = 6;
        private const float ExplorerDangerRange = 9;

        private static bool RecoverableExplorer(string definition,PlayerState player) =>
            definition==OpeningScoutDefinition(player.civilization) || definition==TexasGeneral&&player.revolutionId==TexasRevolt;

        private bool TryDownExplorer(EntityState explorer)
        {
            if(HasScenario||!explorer.Complete||!IsPlayerActive(explorer.owner)||
                !RecoverableExplorer(explorer.def.id,Players[explorer.owner]))return false;

            // Keep this entity for recovery, but release its vision, orders and population.
            explorer.explorerRecoverAt=Time+ExplorerRecoveryDelay;
            explorer.orders.Clear();
            InvalidateCommandPath(explorer);
            explorer.work=default;
            explorer.hold=explorer.isDeployed=explorer.shielded=false;
            explorer.fireAt=-1;
            explorer.attackTarget=0;
            explorer.status="Downed";
            RemoveEntity(explorer,-1,false,incapacitated:true);
            return true;
        }

        public EntityState DownedExplorer(int player)
        {
            if(HasScenario||!IsPlayerActive(player))return null;
            EntityState first=null;
            foreach(var entity in Entities)
                if(entity.ExplorerDowned&&entity.owner==player&&(first==null||
                    entity.explorerRecoverAt<first.explorerRecoverAt||
                    entity.explorerRecoverAt==first.explorerRecoverAt&&entity.id<first.id))
                    first=entity;
            return first;
        }

        private string ExplorerRecoveryReason(EntityState explorer)
        {
            if(HasScenario||explorer?.ExplorerDowned!=true||!IsPlayerActive(explorer.owner))return "No downed explorer";
            if(Time<explorer.explorerRecoverAt)return "Explorer is still recovering";
            var player=Players[explorer.owner];
            int population=PopulationCost(player.id,explorer.def);
            if(population>0&&player.usedPopulation+player.reservedPopulation+population>player.populationCap)
                return "Need population space";
            int limit=UnitLimit(player.id,explorer.def);
            if(limit<int.MaxValue&&UnitCountIncludingProduction(player.id,explorer.def.id)>=limit)
                return explorer.def.name+" limit reached";
            return "";
        }

        public string ExplorerRansomReason(int player,EntityState town,EntityState explorer)
        {
            if(town?.Alive!=true||!town.Complete||town.owner!=player||town.def.id!="town")
                return "Select your completed Town Center";
            if(explorer?.owner!=player)return "No downed explorer";
            string reason=ExplorerRecoveryReason(explorer);
            if(reason!="")return reason;
            return CanAfford(player,ExplorerRansomCost)?"":"Need "+ExplorerRansomCost;
        }

        private CommandResult RansomExplorer(GameCommand command)
        {
            var town=command.actors.Length==1?Get(command.actors[0]):null;
            var explorer=Get(command.target);
            string reason=ExplorerRansomReason(command.player,town,explorer);
            if(reason!="")return CommandResult.Fail(reason);
            if(!FindSpawnPositions(town,1,explorer.def.radius,out var exits,null,0,sameDryLand:true))
                return CommandResult.Fail("Town Center exit blocked");

            Pay(command.player,ExplorerRansomCost,town.id,"Explorer ransom",explorer.id);
            RecoverExplorer(explorer,exits[0],town);
            return CommandResult.Ok(explorer.def.name+" ransomed");
        }

        private void TickExplorerRescues()
        {
            if(HasScenario)return;
            foreach(var explorer in Entities)
            {
                if(!explorer.ExplorerDowned||ExplorerRecoveryReason(explorer)!="")continue;
                var rescuer=ExplorerRescuer(explorer);
                if(rescuer!=null&&TryExplorerFooting(explorer,out var point))
                    RecoverExplorer(explorer,point,rescuer);
            }
        }

        private EntityState ExplorerRescuer(EntityState explorer)
        {
            EntityState rescuer=null;
            float best=ExplorerRescueRange*ExplorerRescueRange;
            foreach(var neighbor in Nearby(explorer.position,ExplorerDangerRange))
            {
                if(!neighbor.Complete||neighbor.garrisonedIn!=0)continue;
                if((neighbor.owner<0?Guardian(neighbor):IsPlayerActive(neighbor.owner))&&
                    IsHostileTarget(explorer.owner,neighbor)&&HasFirepower(neighbor)&&IsVisible(explorer.owner,neighbor))
                    return null;
                if(neighbor.def.kind!=EntityKind.Unit||neighbor.def.waterborne||IsEdibleLivestock(neighbor.def.id)||
                    !IsPlayerActive(neighbor.owner)||!AreAllies(explorer.owner,neighbor.owner))continue;
                float distance=(neighbor.position-explorer.position).sqrMagnitude;
                if(distance>best||distance==best&&rescuer!=null&&neighbor.id>=rescuer.id)continue;
                if(!Navigation.ClearLine(neighbor.position,explorer.position,explorer.def.radius))continue;
                rescuer=neighbor;
                best=distance;
            }
            return rescuer;
        }

        private bool TryExplorerFooting(EntityState explorer,out Vector2 point)
        {
            if(ExplorerFootingFree(explorer.position,explorer.def.radius))
            {point=explorer.position;return true;}
            for(int ring=1;ring<=3;ring++)
                for(int direction=0;direction<8;direction++)
                {
                    float angle=direction*Mathf.PI/4;
                    point=explorer.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*ring;
                    float radius=explorer.def.radius;
                    if(Navigation.ClearLine(explorer.position,point,radius)&&ExplorerFootingFree(point,radius))return true;
                }
            point=default;
            return false;
        }

        private bool ExplorerFootingFree(Vector2 point,float radius)
        {
            if(!Navigation.IsWalkable(point,radius))return false;
            foreach(var entity in Entities)
            {
                if(!entity.Alive||entity.garrisonedIn!=0||entity.def.kind==EntityKind.Building)continue;
                float clearance=radius+entity.def.radius+.15f;
                if((entity.position-point).sqrMagnitude<clearance*clearance)return false;
            }
            return true;
        }

        private void RecoverExplorer(EntityState explorer,Vector2 point,EntityState source)
        {
            explorer.explorerRecoverAt=0;
            explorer.dead=false;
            explorer.hp=MaxHp(explorer);
            explorer.previousPosition=explorer.position=point;
            explorer.attackReadyAt=explorer.scanAt=Time;
            explorer.autoHeal=explorer.Healer;
            explorer.status="Idle";
            InvalidateCommandPath(explorer);
            OnEntitySpawned(explorer);
            Emit("ExplorerRecovered",explorer.owner,explorer.id,explorer.def.name+" recovered",explorer.hp,source.id);
        }
    }
}
