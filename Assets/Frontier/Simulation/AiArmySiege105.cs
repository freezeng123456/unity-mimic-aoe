using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // The normal army planner owns commitment, transport, and emergency defense.
    // Siege orders are reconstructed from visible threats and the current wave.
    internal static class AiArmySiege105
    {
        const float TargetReach=44,ScreenReach=11,InterceptReach=12,AdvanceStep=7;
        const int RouteBudget=8,TargetBudget=5;

        internal static bool IsSiegeGun(EntityState unit)=>!unit.def.waterborne&&!unit.forceMelee&&
            (unit.def.tags&Tags.Artillery)!=0&&unit.def.siegeDamage>=50&&unit.def.range>=10;

        internal static bool TryDispatch(World world,int player,List<EntityState> marching,List<EntityState> visibleEnemies,
            Func<GameCommand,CommandResult> send,out EntityState siegeTarget,Vector2? marchDestination=null)
        {
            siegeTarget=null;
            if(world.TreatyActive||marching.Count==0)return false;
            var guns=marching.FindAll(IsSiegeGun);
            if(guns.Count==0)return false;
            var targets=new List<(EntityState building,float score)>();
            var obstruction=marchDestination.HasValue?FindPalisadeObstruction(world,player,guns[0],visibleEnemies,marchDestination.Value):null;
            if(obstruction!=null)targets.Add((obstruction,120));
            foreach(var enemy in visibleEnemies)
            {
                if(enemy.def.kind!=EntityKind.Building||World.IsPalisade(enemy.def.id)||!VisibleRival(world,player,enemy))continue;
                float best=float.NegativeInfinity;
                foreach(var gun in guns)
                {
                    float distance=world.EdgeDistance(gun,enemy);
                    if(distance>TargetReach||!world.CanAttackTarget(gun,enemy))continue;
                    float retained=gun.orders.Count>0&&gun.orders.Peek().kind==OrderKind.Attack&&
                        gun.orders.Peek().target==enemy.id?12:0;
                    best=Mathf.Max(best,BuildingPriority(enemy)+retained-distance);
                }
                if(!float.IsNegativeInfinity(best))targets.Add((enemy,best));
            }
            targets.Sort((a,b)=>a.score!=b.score?b.score.CompareTo(a.score):a.building.id.CompareTo(b.building.id));
            int routes=RouteBudget;
            for(int index=0;index<Math.Min(TargetBudget,targets.Count);index++)
            {
                var target=targets[index].building;
                EntityState lead=null;Vector2 point=Vector2.zero;
                foreach(var gun in guns)
                    if(world.EdgeDistance(gun,target)<=TargetReach&&world.CanAttackTarget(gun,target)&&
                        TryFiringPoint(world,gun,target,ref routes,out point)){lead=gun;break;}
                if(lead==null)continue;
                siegeTarget=target;
                Dispatch(world,player,marching,visibleEnemies,guns,lead,target,point,ref routes,send);
                return true;
            }
            return false;
        }

        private static EntityState FindPalisadeObstruction(World world,int player,EntityState gun,List<EntityState> visibleEnemies,Vector2 destination)
        {
            if(!SameShore(world,gun.position,destination))return null;

            var navigation=world.Navigation;
            float radius=gun.def.radius;
            Vector2 end=navigation.NearestWalkable(Vector2.MoveTowards(gun.position,destination,TargetReach),radius);
            Vector2 direction=(end-gun.position).normalized;
            EntityState blocker=null;
            float first=1;
            foreach(var wall in visibleEnemies)
            {
                if(!World.IsPalisade(wall.def.id)||!VisibleRival(world,player,wall)||!world.CanAttackTarget(gun,wall)||
                    !World.PalisadeBlocksSegment(wall,gun.position,end,radius,out float entry))continue;
                Vector2 normal=wall.def.width>wall.def.depth?Vector2.up:Vector2.right;
                float crossing=Vector2.Dot(direction,normal);
                if(Mathf.Abs(crossing)<.25f||entry>first||entry==first&&blocker!=null&&wall.id>=blocker.id)continue;
                Vector2 exit=wall.position+normal*(Mathf.Sign(crossing)*2.5f);
                Vector2 approach=wall.position-normal*(Mathf.Sign(crossing)*2.5f);
                // A segment against a cliff or river does not make a usable
                // breach even if the geometric line crosses it.
                if(!navigation.IsWalkable(exit,radius)||!navigation.IsWalkable(approach,radius))continue;
                first=entry;
                blocker=wall;
            }
            if(blocker==null)return null;

            // Probe only once per review, after a visible wall crosses the march
            // line. A nearby opening is cheaper than stopping the wave to siege.
            var detour=navigation.FindPath(gun.position,end,radius,maxExpandedNodes:4096);
            if(detour.Count<2||(detour[detour.Count-1]-end).sqrMagnitude>.01f)return blocker;
            float travel=0;
            for(int i=1;i<detour.Count;i++)travel+=Vector2.Distance(detour[i-1],detour[i]);
            float direct=Vector2.Distance(gun.position,end);
            return travel-direct>=Mathf.Max(10,direct*.3f)?blocker:null;
        }

        static bool VisibleRival(World world,int player,EntityState enemy)=>enemy.Alive&&
            world.IsPlayerActive(enemy.owner)&&world.AreEnemies(player,enemy.owner)&&world.IsVisible(player,enemy);

        static float BuildingPriority(EntityState target)
        {
            if(target.Complete&&(target.def.damage>0||target.def.siegeDamage>0))return 58;
            switch(target.def.id)
            {
                case "town":return 49;
                case "fort":case "factory":case "foundry":return 44;
                case "barracks":case "stable":case "dock":return 38;
                case "farm":case "estate":case "bank":return 32;
                default:return 21;
            }
        }

        static bool InRange(EntityState unit,float edge)=>edge>=unit.def.minRange&&edge<=unit.def.range+.1f;

        static bool SameShore(World world,Vector2 from,Vector2 to)=>
            !world.Layout.RequiresTransport||world.Layout.LandRegion(from)==world.Layout.LandRegion(to);

        static bool TryAdvancePoint(World world,EntityState actor,Vector2 point,ref int routes,out Vector2 advance)
        {
            var nav=world.Navigation;
            float radius=actor.def.radius;
            advance=actor.position;
            if(!nav.IsWalkable(point,radius)||!SameShore(world,actor.position,point))return false;
            if(nav.ClearLine(actor.position,point,radius))
            {
                advance=Vector2.MoveTowards(actor.position,point,AdvanceStep);
                return true;
            }
            if(routes<=0)return false;
            routes--;
            var path=nav.FindPath(actor.position,point,radius);
            if(path.Count<2||(path[path.Count-1]-point).sqrMagnitude>=.01f)return false;
            float left=AdvanceStep;
            foreach(var waypoint in path)
            {
                float distance=Vector2.Distance(advance,waypoint);
                advance=Vector2.MoveTowards(advance,waypoint,left);
                if(distance>=left)break;
                left-=distance;
            }
            return (advance-actor.position).sqrMagnitude>1;
        }

        static bool FiringTile(World world,EntityState gun,EntityState building,Vector2 point)
        {
            float edge=world.BuildingFootprintDistance(building.def,building.position,point)-gun.def.radius;
            float commandRadius=Mathf.Max(1.8f,gun.def.radius*4+.3f)*.38f;
            return edge>=gun.def.minRange+.35f&&edge<=gun.def.range-.35f&&
                world.Navigation.IsWalkable(point,commandRadius);
        }

        internal static bool TryFiringPoint(World world,EntityState gun,EntityState building,ref int routes,out Vector2 point)
        {
            point=gun.position;
            if(InRange(gun,world.EdgeDistance(gun,building)))return true;
            var current=gun.orders.Count>0?gun.orders.Peek():null;
            if(current?.kind==OrderKind.Move&&FiringTile(world,gun,building,current.point)&&
                TryAdvancePoint(world,gun,current.point,ref routes,out point))return true;
            var ray=gun.position-building.position;
            float angle=Mathf.Atan2(ray.y,ray.x);
            float radius=Mathf.Max(building.def.width,building.def.depth)*.5f+gun.def.radius+gun.def.range*.78f;
            for(int slot=0;slot<8;slot++)
            {
                int step=slot==0?0:(slot+1)/2*(slot%2==0?-1:1);
                float direction=angle+step*Mathf.PI/4;
                var candidate=building.position+new Vector2(Mathf.Cos(direction),Mathf.Sin(direction))*radius;
                if(FiringTile(world,gun,building,candidate)&&TryAdvancePoint(world,gun,candidate,ref routes,out point))return true;
            }
            return false;
        }

        static bool NearbyScreen(World world,EntityState unit,EntityState gun)=>
            (unit.position-gun.position).sqrMagnitude<=ScreenReach*ScreenReach&&
            SameShore(world,unit.position,gun.position)&&world.Navigation.ClearLine(unit.position,gun.position,unit.def.radius);

        static EntityState LocalThreat(World world,int player,EntityState gun,List<EntityState> visibleEnemies)
        {
            EntityState nearest=null;float closest=InterceptReach*InterceptReach;
            foreach(var enemy in visibleEnemies)
            {
                if(enemy.def.kind!=EntityKind.Unit||enemy.Worker||!VisibleRival(world,player,enemy)||
                    !world.CanAttackTarget(enemy,gun))continue;
                float distance=(enemy.position-gun.position).sqrMagnitude;
                bool canReach=InRange(enemy,world.EdgeDistance(enemy,gun))||!enemy.def.waterborne&&
                    SameShore(world,enemy.position,gun.position)&&world.Navigation.ClearLine(enemy.position,gun.position,enemy.def.radius);
                if(canReach&&(distance<closest||distance==closest&&nearest!=null&&enemy.id<nearest.id))
                {nearest=enemy;closest=distance;}
            }
            return nearest;
        }

        static void Dispatch(World world,int player,List<EntityState> marching,List<EntityState> visibleEnemies,List<EntityState> guns,
            EntityState lead,EntityState building,Vector2 leadPoint,ref int routes,Func<GameCommand,CommandResult> send)
        {
            var screen=marching.FindAll(unit=>!IsSiegeGun(unit)&&SameShore(world,unit.position,lead.position));
            screen.Sort((a,b)=>
            {
                int distance=(a.position-lead.position).sqrMagnitude.CompareTo((b.position-lead.position).sqrMagnitude);
                return distance!=0?distance:a.id.CompareTo(b.id);
            });
            bool supported=screen.FindAll(unit=>NearbyScreen(world,unit,lead)).Count>=2;
            var threat=LocalThreat(world,player,lead,visibleEnemies);
            bool advancing=supported&&(leadPoint-lead.position).sqrMagnitude>1;
            foreach(var gun in guns)
            {
                if(gun!=lead&&!NearbyScreen(world,gun,lead))continue;
                bool inRange=InRange(gun,world.EdgeDistance(gun,building));
                if(inRange&&(supported||threat==null))
                {
                    bool focused=Order(gun,OrderKind.Attack,building.position,building.id,send);
                    if(gun==lead&&focused)
                        world.Emit("AISiegeFocus",player,gun.id,World.IsPalisade(building.def.id)?
                            "Artillery focuses on a route-blocking palisade":"Artillery focuses on a visible structure",0,building.id,building.position);
                }
                else if(advancing&&gun==lead)
                    Order(gun,OrderKind.Move,leadPoint,0,send);
                else if(supported&&!inRange&&gun!=lead&&
                    TryFiringPoint(world,gun,building,ref routes,out var firingPoint))
                    Order(gun,OrderKind.Move,firingPoint,0,send);
                else Order(gun,OrderKind.Hold,gun.position,0,send);
            }
            Vector2 forward=Vector2.ClampMagnitude(leadPoint-lead.position,4);
            if(forward.sqrMagnitude<1)forward=(building.position-lead.position).normalized*4;
            Vector2 side=new Vector2(-forward.y,forward.x).normalized;
            for(int index=0;index<screen.Count;index++)
            {
                var escort=screen[index];
                if(threat!=null&&world.CanAttackTarget(escort,threat)&&
                    (InRange(escort,world.EdgeDistance(escort,threat))||!threat.def.waterborne&&
                    (escort.position-lead.position).sqrMagnitude<=16*16&&
                    world.Navigation.ClearLine(escort.position,world.WorkPoint(threat,escort),escort.def.radius)))
                {Order(escort,OrderKind.Attack,threat.position,threat.id,send);continue;}
                if(index<4&&!advancing&&NearbyScreen(world,escort,lead)&&(escort.position-lead.position).sqrMagnitude<7*7)
                {Order(escort,OrderKind.Hold,escort.position,0,send);continue;}
                int row=index%5-2;
                var point=world.Navigation.NearestWalkable(lead.position+forward+side*(row*2),escort.def.radius);
                if(SameShore(world,escort.position,point)&&(point-lead.position).sqrMagnitude<=ScreenReach*ScreenReach)
                    Order(escort,index<4?OrderKind.Move:OrderKind.AttackMove,point,0,send);
            }
        }

        internal static void HoldBreachSupport(World world,int player,List<EntityState> support,EntityState lead,
            List<EntityState> visibleEnemies,Func<GameCommand,CommandResult> send)
        {
            var threat=LocalThreat(world,player,lead,visibleEnemies);
            foreach(var unit in support)
            {
                if(!IsSiegeGun(unit)&&threat!=null&&world.CanAttackTarget(unit,threat)&&NearbyScreen(world,unit,lead))
                    Order(unit,OrderKind.Attack,threat.position,threat.id,send);
                else Order(unit,OrderKind.Hold,unit.position,0,send);
            }
        }

        internal static bool Order(EntityState unit,OrderKind order,Vector2 point,int target,Func<GameCommand,CommandResult> send)
        {
            if(order==OrderKind.Hold&&unit.hold)return false;
            var current=unit.orders.Count>0?unit.orders.Peek():null;
            if(current?.kind==order&&(order==OrderKind.Attack?current.target==target:(current.point-point).sqrMagnitude<=2.25f))return false;
            return send(new GameCommand{kind=CommandKind.Order,actors=new[]{unit.id},order=order,point=point,target=target}).accepted;
        }
    }
}
