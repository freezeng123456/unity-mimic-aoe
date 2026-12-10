using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // Restore interrupted jobs through ordinary commands; never create a second
    // foundation or add progress, income, or population outside the simulation.
    public sealed class AiConstruction
    {
        private readonly World world;
        private readonly int player;
        public AiConstruction(World world,int player){this.world=world;this.player=player;}

        internal static bool TownAtRisk(World world,int player,EntityState town,List<EntityState> threats)
            =>town!=null&&town.Complete&&town.hp<=world.MaxHp(town)*.42f&&TownUnderThreat(world,player,town,threats);

        internal static bool TownUnderThreat(World world,int player,EntityState town,List<EntityState> threats)
        {
            foreach(var threat in threats)
                if(AiResourceContinuity072.EconomicThreat(world,player,threat)&&world.CanAttackTarget(threat,town)&&
                    world.EdgeDistance(threat,town)<=Mathf.Max(14,world.WeaponRange(threat,town)+5))return true;
            return false;
        }

        internal void RepairTown(EntityState town,List<EntityState> workers,List<EntityState> threats)
        {
            if(town==null||!town.Complete||town.hp>=world.MaxHp(town)-.01f)return;

            var routes=new AiGatherRoutes074(world,player,threats);
            bool safeTown=!TownUnderThreat(world,player,town,threats)&&routes.PointSafe(town.position);
            int assigned=0;
            foreach(var worker in workers)
            {
                if(!worker.Alive||worker.orders.Count!=1||worker.orders.Peek().kind!=OrderKind.Repair||
                    worker.orders.Peek().target!=town.id)continue;
                if(safeTown&&SafeWorkApproach(world,routes,worker,town,OrderKind.Repair))assigned++;
                else world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Stop});
            }
            if(!safeTown||assigned>=2||town.hp>world.MaxHp(town)*.72f||
                !AiResourceContinuity072.MayRepair(world,player,town))return;

            var candidates=workers.FindAll(worker=>!worker.def.waterborne&&AiCivilizationEconomy.CanReassign(worker));
            candidates.Sort((a,b)=>
            {
                int distance=(a.position-town.position).sqrMagnitude.CompareTo((b.position-town.position).sqrMagnitude);
                return distance==0?a.id.CompareTo(b.id):distance;
            });
            foreach(var worker in candidates)
            {
                if(!SafeWorkApproach(world,routes,worker,town,OrderKind.Repair))continue;
                var result=world.Issue(new GameCommand{player=player,kind=CommandKind.Order,
                    actors=new[]{worker.id},order=OrderKind.Repair,target=town.id});
                if(result.accepted&&++assigned>=2)break;
            }

        }

        internal static bool SafeWorkApproach(World world,AiGatherRoutes074 routes,EntityState worker,EntityState target,OrderKind work)
        {
            if(worker.garrisonedIn!=0||!routes.PointSafe(worker.position)||!routes.PointSafe(target.position))return false;
            bool adjacent=world.EdgeDistance(worker,target)<=1.35f;
            var stand=adjacent?worker.position:world.WorkPoint(target,worker);
            if(!adjacent&&!routes.OrdinaryPathSafe(worker,stand))return false;
            return !world.TryPreferredWorkContact(worker,target,work,stand,out var contact)||routes.SegmentSafe(stand,contact);
        }

        public void ResumeOne(List<EntityState> own,List<EntityState> workers,List<EntityState> visibleEnemies)
        {
            if(world.Paused||world.IsMatchEnded||!world.IsPlayerActive(player))return;
            foreach(var foundation in own)
            {
                if(!foundation.Alive||foundation.owner!=player||foundation.def.kind!=EntityKind.Building||foundation.Complete||
                    world.Fog.At(player,foundation.position)!=VisibilityState.Visible)continue;
                if(!AiResourceContinuity072.Safe(world,player,foundation.position,visibleEnemies))continue;
                bool assigned=false;
                foreach(var worker in workers)
                {
                    if(!worker.Alive||worker.owner!=player||worker.garrisonedIn!=0)continue;
                    foreach(var order in worker.orders)if(order.kind==OrderKind.Build&&order.target==foundation.id)
                    {
                        // Preserve explicit queues. A single blocked AI builder
                        // must not permanently claim a paid foundation.
                        if(worker.orders.Count>1||AiResourceContinuity072.TryConstructionWorker(world,player,foundation.def,foundation.position,
                            new List<EntityState>{worker},visibleEnemies,out _,foundation.id))assigned=true;
                        else world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Stop});
                        break;
                    }
                    if(assigned)break;
                }
                if(assigned)continue;
                if(!AiResourceContinuity072.TryConstructionWorker(world,player,foundation.def,foundation.position,
                    workers,visibleEnemies,out var replacement,foundation.id))continue;
                var result=world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{replacement.id},order=OrderKind.Build,target=foundation.id,point=foundation.position});
                if(result.accepted)world.Emit("AIConstructionResumed",player,replacement.id,"Resuming the existing foundation",1,foundation.id,foundation.position);
                // Bound recovery work and accepted orders to one foundation per decision.
                return;
            }
        }
    }
}
