using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private (PalisadeLine line,Vector2 outward) PlanTownPalisade(List<EntityState> own,EntityState town,
            List<EntityState> visibleEnemies,List<EntityState> threats)
        {
            if(town?.Complete!=true||world.HasScenario||world.Layout.RequiresTransport||
                world.Rules.Entity(World.PalisadeGate)==null||world.Rules.Entity(World.PalisadeGateNorth)==null)return default;
            int nearbyWalls=0;
            foreach(var site in own)
            {
                if(!World.IsPalisade(site.def.id)||(site.position-town.position).sqrMagnitude>24*24)continue;
                if(!site.Complete||World.IsPalisadeGate(site.def.id)||++nearbyWalls>=3)return default;
            }

            Vector2 facing=(enemyStart-town.position).normalized;
            Vector2 approach=enemyStart;
            float nearest=46*46;
            foreach(var enemy in visibleEnemies)
            {
                if(!enemy.Military||enemy.def.waterborne||(enemy.def.tags&Tags.Explorer)!=0)continue;
                float distance=(enemy.position-town.position).sqrMagnitude;
                if(distance<=18*18||distance>=nearest)continue;
                approach=enemy.position;
                nearest=distance;
            }
            if(nearest==46*46)
            {
                nearest=34*34;
                foreach(var bridge in world.Layout.Bridges)
                {
                    float sign=Mathf.Sign(bridge.Local(town.position).x);
                    var mouth=bridge.Point(sign*(bridge.HalfLength+bridge.RampLength+4),0);
                    Vector2 delta=mouth-town.position;
                    if(delta.sqrMagnitude>=nearest||Vector2.Dot(delta,facing)<5)continue;
                    approach=mouth;
                    nearest=delta.sqrMagnitude;
                }
            }

            Vector2 direction=(approach-town.position).normalized;
            bool eastWest=Mathf.Abs(direction.y)>Mathf.Abs(direction.x);
            Vector2 along=eastWest?Vector2.right:Vector2.up;
            Vector2 outward=eastWest?Vector2.up*Mathf.Sign(direction.y):Vector2.right*Mathf.Sign(direction.x);
            var navigation=world.Navigation;
            const int segments=3;
            const float standBack=2;
            float best=float.NegativeInfinity;
            var chosen=default(PalisadeLine);
            for(int forward=10;forward<=18;forward+=4)
                for(int offset=-4;offset<=4;offset+=2)
                {
                    Vector2 desired=town.position+direction*forward+along*offset;
                    Vector2 start=Vector2Int.RoundToInt(desired-along*(World.PalisadeSegmentLength+1.5f));
                    var line=world.CheckPalisadeLine(player,start,eastWest?"east":"north",segments,2,costCovered:true);
                    if(!line.Valid)continue;
                    Vector2 gate=line.Center(1);
                    Vector2 inner=gate-outward*standBack;
                    if(!navigation.ClearLine(gate-outward*4,gate+outward*4,.55f)||
                        !navigation.ClearLine(line.Center(0)-outward*standBack,line.Center(2)-outward*standBack,.55f)||
                        !AiResourceContinuity072.Safe(world,player,gate,threats)||
                        !AiResourceContinuity072.SegmentSafe(world,player,line.Center(0)-outward*standBack,line.Center(2)-outward*standBack,threats))continue;
                    var support=own.Find(site=>site.def.kind==EntityKind.Building&&site.Complete&&site.def.damage>0&&
                        (site.position-inner).sqrMagnitude<=world.WeaponRange(site)*world.WeaponRange(site));
                    if(support==null)continue;
                    float score=10-Mathf.Abs(offset)*.24f-Mathf.Abs(forward-14)*.3f;
                    if(!navigation.IsWalkable(line.Center(0)-along*3,.55f))score+=3;
                    if(!navigation.IsWalkable(line.Center(2)+along*3,.55f))score+=3;
                    if(score>best){best=score;chosen=line;}
                }
            return (chosen,outward);
        }

        private void BuildTownPalisade(EntityState town,PalisadeLine line,Vector2 outward,List<EntityState> workers,List<EntityState> threats)
        {
            int centerIndex=line.Count/2;
            Vector2 opening=line.Center(centerIndex);
            Vector2 inside=opening-outward*2;
            var candidates=workers.FindAll(worker=>AiCivilizationEconomy.CanReassign(worker)&&world.CanConstruct(worker,line.Wall)&&
                Vector2.Dot(worker.position-opening,outward)<0);
            if(candidates.Count==0)return;
            candidates.Sort((a,b)=>
            {
                int distance=(a.position-inside).sqrMagnitude.CompareTo((b.position-inside).sqrMagnitude);
                return distance==0?a.id.CompareTo(b.id):distance;
            });

            var navigation=world.NavigationFor(candidates[0]);
            var state=navigation.CaptureState();
            var construction=new GridNavigation(state.width,state.height);
            construction.RestoreState(state);
            var wall=world.Rules.Entity(line.Wall);
            for(int index=0;index<line.Count;index++)
                foreach(var cell in world.BuildingFootprintCells(wall,line.Center(index)))construction.SetBlocked(cell,0,true);
            // The wall must buy a detour for an enemy using this approach.
            // Preview the same obstacle cells the accepted line will place.
            var detour=construction.FindPath(opening-outward*4,opening+outward*4,.4f);
            float distance=0;
            for(int i=1;i<detour.Count;i++)distance+=Vector2.Distance(detour[i-1],detour[i]);
            if(detour.Count>0&&distance<11)return;
            foreach(var worker in candidates)
            {
                if(!construction.IsWalkable(worker.position,worker.def.radius))continue;
                var path=construction.FindPath(worker.position,inside,worker.def.radius);
                if(path.Count<2||(path[path.Count-1]-inside).sqrMagnitude>.01f)continue;
                bool safe=true;
                for(int i=1;i<path.Count&&safe;i++)
                    safe=AiResourceContinuity072.SegmentSafe(world,player,path[i-1],path[i],threats);
                if(!safe)continue;
                var result=Send(new GameCommand{kind=CommandKind.BuildPalisadeLine,actors=new[]{worker.id},point=line.Start,
                    choice=line.Heading,count=line.Count,index=centerIndex+1});
                if(!result.accepted)return;
                var gate=world.Entities.FindLast(site=>site.owner==player&&site.Alive&&World.IsPalisadeGate(site.def.id));
                world.Emit("AITownPalisade",player,town.id,"Fortifying the town approach",line.Count,gate.id,gate.position);
                return;
            }
        }
    }
}
