using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private (EntityState source,PalisadeLine line) PlanPalisadeRebuild(List<EntityState> own,EntityState town,List<EntityState> threats)
        {
            if(town?.Complete!=true||world.HasScenario)return default;
            var surviving=new List<EntityState>();
            foreach(var site in own)
            {
                if(!World.IsPalisade(site.def.id)||(site.position-town.position).sqrMagnitude>26*26)continue;
                if(!site.Complete)return default;
                surviving.Add(site);
            }
            if(surviving.Count==0)return default;
            var result=default((EntityState source,PalisadeLine line));
            float best=float.PositiveInfinity;
            foreach(var lost in world.Entities)
            {
                if(lost.owner!=player||!lost.palisadeBreached)continue;
                float distance=(lost.position-town.position).sqrMagnitude;
                if(distance>26*26)continue;
                bool horizontal=lost.def.width>lost.def.depth;
                bool gate=World.IsPalisadeGate(lost.def.id);
                float priority=distance-(gate?26*26:0);
                if(priority>=best||!AiResourceContinuity072.Safe(world,player,lost.position,threats))continue;
                Vector2 along=horizontal?Vector2.right:Vector2.up;
                var next=along*World.PalisadeSegmentLength;
                if(!surviving.Exists(site=>(site.def.width>site.def.depth)==horizontal&&
                    ((site.position-lost.position-next).sqrMagnitude<.01f||(site.position-lost.position+next).sqrMagnitude<.01f)))continue;
                // Only the most recent foundation at this location can cause
                // a rebuild. Cancelling a replacement retires the older loss.
                if(world.Entities.Exists(site=>site.id>lost.id&&site.owner==player&&World.IsPalisade(site.def.id)&&
                    (site.position-lost.position).sqrMagnitude<.01f))continue;
                var line=world.CheckPalisadeLine(player,lost.position-along*1.5f,horizontal?"east":"north",1,gate?1:0,costCovered:true);
                if(!line.Valid)continue;
                best=priority;
                result=(lost,line);
            }
            return result;
        }

        private void RebuildPalisade(EntityState source,PalisadeLine line,EntityState town,List<EntityState> workers,List<EntityState> threats)
        {
            var candidates=workers.FindAll(worker=>OnTownSide(worker,source,town)&&world.CanConstruct(worker,line.Wall));
            if(!AiResourceContinuity072.TryConstructionWorker(world,player,world.Rules.Entity(line.Wall),source.position,
                candidates,threats,out var builder))return;
            int gate=World.IsPalisadeGate(source.def.id)?1:0;
            if(!Send(new GameCommand{kind=CommandKind.BuildPalisadeLine,actors=new[]{builder.id},point=line.Start,
                choice=line.Heading,count=1,index=gate}).accepted)return;
            var replacement=world.Entities.FindLast(site=>site.owner==player&&World.IsPalisade(site.def.id)&&
                (site.position-source.position).sqrMagnitude<.01f);
            world.Emit("AIPalisadeRebuild",player,replacement.id,"Rebuilding the breached fortification",1,source.id,source.position);
        }

        private void MaintainTownPalisades(EntityState town,List<EntityState> own,List<EntityState> workers,List<EntityState> threats)
        {
            if(!own.Exists(site=>World.IsPalisade(site.def.id)))return;
            var routes=new AiGatherRoutes074(world,player,threats);
            bool repairing=false;
            foreach(var worker in workers)
            {
                if(worker.orders.Count==0)continue;
                var order=worker.orders.Peek();
                if(order.kind!=OrderKind.Repair&&order.kind!=OrderKind.Build)continue;
                var target=world.Get(order.target);
                if(target?.Alive!=true||target.owner!=player||!World.IsPalisade(target.def.id))continue;
                if(!AiConstruction.SafeWorkApproach(world,routes,worker,target,order.kind))
                    Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Stop,actors=new[]{worker.id}});
                else if(order.kind==OrderKind.Repair)repairing=true;
            }
            if(repairing)return;

            EntityState damaged=null;
            float condition=.65f;
            foreach(var site in own)
            {
                if(!site.Complete||!World.IsPalisade(site.def.id)||(site.position-town.position).sqrMagnitude>26*26||
                    !routes.PointSafe(site.position))continue;
                float fraction=site.hp/world.MaxHp(site);
                if(fraction>=condition)continue;
                damaged=site;
                condition=fraction;
            }
            if(damaged==null||!AiResourceContinuity072.MayRepair(world,player,damaged))return;
            EntityState chosen=null;
            float closest=float.PositiveInfinity;
            foreach(var worker in workers)
            {
                if(worker.def.waterborne||!AiCivilizationEconomy.CanReassign(worker)||!OnTownSide(worker,damaged,town))continue;
                float distance=(worker.position-damaged.position).sqrMagnitude;
                if(distance>=closest||!AiConstruction.SafeWorkApproach(world,routes,worker,damaged,OrderKind.Repair))continue;
                chosen=worker;
                closest=distance;
            }
            if(chosen!=null)
                Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Repair,actors=new[]{chosen.id},target=damaged.id});
        }

        private static bool OnTownSide(EntityState worker,EntityState wall,EntityState town)
        {
            Vector2 inward=wall.def.width>wall.def.depth?Vector2.up:Vector2.right;
            return Vector2.Dot(worker.position-wall.position,inward)*Vector2.Dot(town.position-wall.position,inward)>0;
        }
    }
}
