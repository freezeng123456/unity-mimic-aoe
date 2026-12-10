using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class AiArmyPlan072
    {
        private const float BreachWindow=24;
        private const int AssaultLimit=3;
        private const int ApproachProbeLimit=8;
        private int siegeBreachTarget;
        private float siegeBreachUntil;
        private readonly List<int> siegeBreachParty=new List<int>(AssaultLimit);

        private void ClearSiegeBreach()
        {
            siegeBreachTarget=0;
            siegeBreachUntil=0;
            siegeBreachParty.Clear();
        }

        private void RememberSiegeBreach(EntityState target)
        {
            if(!World.IsPalisade(target.def.id)){ClearSiegeBreach();return;}
            if(siegeBreachTarget!=target.id)
            {
                ClearSiegeBreach();
                siegeBreachTarget=target.id;
            }
        }

        private void RestoreSiegeBreach(AiArmyPlan072Snapshot state)
        {
            var members=state.siegeBreachParty??Array.Empty<int>();
            var site=world.Get(state.siegeBreachTarget);
            AiSaveValidation.Require(AiSaveValidation.Clock(state.siegeBreachUntil)&&
                state.siegeBreachUntil<=world.Time+BreachWindow+.01f&&members.Length<=AssaultLimit&&
                (state.siegeBreachTarget==0?state.siegeBreachUntil==0&&members.Length==0:
                    state.phase==AiArmyPhase072.March&&site!=null&&world.AreEnemies(player,site.owner)&&World.IsPalisade(site.def.id)&&
                    (state.siegeBreachUntil>0?!site.Alive:members.Length==0)),"siege breach state");
            var membersSeen=new HashSet<int>();
            foreach(int id in members)
                AiSaveValidation.Require(id>0&&membersSeen.Add(id)&&Array.IndexOf(state.wave,id)>=0&&
                    !AiArmySiege105.IsSiegeGun(world.Get(id)),"siege breach member");
            siegeBreachTarget=state.siegeBreachTarget;
            siegeBreachUntil=state.siegeBreachUntil;
            siegeBreachParty.Clear();
            siegeBreachParty.AddRange(members);
        }

        private bool DispatchSiegeBreach(List<EntityState> marching,List<EntityState> visibleEnemies,Vector2 objective)
        {
            if(siegeBreachTarget==0)return false;
            var wall=world.Get(siegeBreachTarget);
            if(wall==null||wall.Alive)return false;

            var gun=marching.Find(unit=>AiArmySiege105.IsSiegeGun(unit)&&(unit.position-wall.position).sqrMagnitude<=32*32);
            Vector2 normal=wall.def.width>wall.def.depth?Vector2.up:Vector2.right;
            float direction=Vector2.Dot(objective-wall.position,normal);
            if(gun==null||Mathf.Abs(direction)<4||world.Fog.At(player,wall.position)!=VisibilityState.Visible||
                siegeBreachUntil>0&&world.Time>=siegeBreachUntil)
            {
                ClearSiegeBreach();
                return false;
            }
            Vector2 forward=normal*Mathf.Sign(direction);
            Vector2 before=wall.position-forward*3;
            Vector2 beyond=wall.position+forward*3;
            if(!world.Navigation.ClearLine(before,beyond,.45f))
            {
                // A new foundation can seal a breach while the party is moving.
                foreach(var id in siegeBreachParty)
                {
                    var soldier=world.Get(id);
                    if(soldier?.Alive==true&&Vector2.Dot(soldier.position-wall.position,forward)<0&&soldier.orders.Count>0&&
                        soldier.orders.Peek().kind==OrderKind.Move)
                        Send(new GameCommand{kind=CommandKind.Order,actors=new[]{id},order=OrderKind.Stop});
                }
                ClearSiegeBreach();
                return false;
            }

            if(siegeBreachParty.Count==0)
            {
                if(siegeBreachUntil>0){ClearSiegeBreach();return false;}
                var escort=marching.FindAll(unit=>!AiArmySiege105.IsSiegeGun(unit)&&
                    (unit.position-gun.position).sqrMagnitude<=11*11&&
                    world.NavigationFor(unit).ClearLine(unit.position,gun.position,unit.def.radius));
                escort.Sort((a,b)=>
                {
                    int distance=(a.position-gun.position).sqrMagnitude.CompareTo((b.position-gun.position).sqrMagnitude);
                    return distance==0?a.id.CompareTo(b.id):distance;
                });
                if(escort.Count<2)return false;
                var candidates=marching.FindAll(unit=>!AiArmySiege105.IsSiegeGun(unit)&&unit!=escort[0]&&unit!=escort[1]&&
                    (unit.position-before).sqrMagnitude<=26*26&&Vector2.Dot(unit.position-wall.position,forward)<0);
                candidates.Sort((a,b)=>
                {
                    int distance=(a.position-before).sqrMagnitude.CompareTo((b.position-before).sqrMagnitude);
                    return distance==0?a.id.CompareTo(b.id):distance;
                });
                for(int index=0;index<Math.Min(candidates.Count,ApproachProbeLimit);index++)
                {
                    var soldier=candidates[index];
                    var nav=world.NavigationFor(soldier);
                    if(!nav.ClearLine(before,beyond,soldier.def.radius))continue;
                    var path=nav.FindPath(soldier.position,before,soldier.def.radius,maxExpandedNodes:2048);
                    if(path.Count<2||(path[path.Count-1]-before).sqrMagnitude>.01f)continue;
                    siegeBreachParty.Add(soldier.id);
                    if(siegeBreachParty.Count==AssaultLimit)break;
                }
                if(siegeBreachParty.Count==0)return false;
                siegeBreachUntil=world.Time+BreachWindow;
                world.Emit("AISiegeBreachAssault",player,gun.id,"Infantry and cavalry move through the breach",
                    siegeBreachParty.Count,wall.id,wall.position);
            }

            var support=marching.FindAll(unit=>!siegeBreachParty.Contains(unit.id));
            if(!AiArmySiege105.TryDispatch(world,player,support,visibleEnemies,Send,out _))
                AiArmySiege105.HoldBreachSupport(world,player,support,gun,visibleEnemies,Send);

            Vector2 tangent=new Vector2(-forward.y,forward.x);
            for(int index=0;index<siegeBreachParty.Count;index++)
            {
                var soldier=world.Get(siegeBreachParty[index]);
                Vector2 exit=beyond+tangent*(index-1)*.85f;
                if(Vector2.Dot(soldier.position-wall.position,forward)>2.2f)
                {
                    AiArmySiege105.Order(soldier,OrderKind.AttackMove,objective,0,Send);
                    continue;
                }
                Vector2 entry=before+tangent*(index-1)*.85f;
                var navigation=world.NavigationFor(soldier);
                if(!navigation.ClearLine(entry,exit,soldier.def.radius))
                {
                    entry=before;
                    exit=beyond;
                    if(!navigation.ClearLine(entry,exit,soldier.def.radius))continue;
                }

                bool queued=false;
                foreach(var order in soldier.orders)
                    if(order.kind==OrderKind.Move&&(order.point-exit).sqrMagnitude<.25f){queued=true;break;}
                if(queued)continue;
                bool needsEntry=Vector2.Dot(soldier.position-wall.position,forward)<-1.5f;
                if(needsEntry)
                {
                    var first=soldier.orders.Count==0?null:soldier.orders.Peek();
                    if((first?.kind!=OrderKind.Move||(first.point-entry).sqrMagnitude>.25f)&&
                        !Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{soldier.id},point=entry}).accepted)continue;
                }
                Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{soldier.id},point=exit,append=needsEntry});
            }
            return true;
        }
    }
}
