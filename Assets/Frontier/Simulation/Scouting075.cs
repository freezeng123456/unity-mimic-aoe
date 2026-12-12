using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        const float ScoutReviewSeconds075=1.2f;
        const float ScoutDetectorMargin075=1.5f;
        private static bool ScoutUnitDefinition(EntityDef definition)=>definition.kind==EntityKind.Unit&&
            (definition.waterborne?PatrolUnitDefinition(definition):definition.scout||(definition.tags&Tags.Explorer)!=0);

        public bool CanScout(EntityState actor)=>actor!=null&&actor.Alive&&actor.Complete&&actor.owner>=0&&
            IsPlayerActive(actor.owner)&&actor.garrisonedIn==0&&ScoutUnitDefinition(actor.def)&&
            (!actor.def.waterborne||actor.occupants.Count==0&&!IsTrainingTransportRecruiting(actor));

        bool HasOtherSurvivingUnit075(EntityState actor)
        {
            foreach(var other in Entities)if(other.id!=actor.id&&other.owner==actor.owner&&other.Alive&&other.def.kind==EntityKind.Unit)return true;
            return false;
        }
        public string StealthReason(int player,EntityState actor)
        {
            if(actor==null||actor.owner!=player||!CanScout(actor)||!actor.Scout||!actor.def.canStealth)return "Select your active stealth scout";
            if(actor.stealth)return "";
            if(!HasOtherSurvivingUnit075(actor))return "Your last surviving unit cannot hide";
            if(Time<actor.stealthReadyAt)return "Stealth is recovering";
            var order=actor.orders.Count>0?actor.orders.Peek():null;
            if(actor.fireAt>=0||order!=null&&(order.kind==OrderKind.Attack||order.kind==OrderKind.AttackMove||order.kind==OrderKind.Build||order.kind==OrderKind.Claim))
                return "Finish the attack or construction before hiding";
            return "";
        }
        CommandResult ToggleStealth075(GameCommand command)
        {
            int changed=0;string reason="Select a stealth scout";
            var seen=new HashSet<int>();foreach(int id in command.actors)
            {
                if(!seen.Add(id))continue;
                var actor=Get(id);reason=StealthReason(command.player,actor);if(reason!="")continue;
                if(actor.stealth)BreakStealth075(actor);
                else
                {
                    actor.stealth=true;actor.attackTarget=0;actor.fireAt=-1;
                    ReviewScoutLegNow075(actor);
                }
                Emit("Stealth",actor.owner,actor.id,actor.stealth?"Scout concealed":"Scout visible",actor.stealth?1:0);changed++;
            }
            return changed>0?CommandResult.Ok("Scout stealth changed"):CommandResult.Fail(reason);
        }
        void BreakStealth075(EntityState actor)
        {
            if(!actor.stealth)return;actor.stealth=false;actor.stealthReadyAt=Mathf.Max(actor.stealthReadyAt,Time+3);
            ReviewScoutLegNow075(actor);
        }
        void MaintainStealth075()
        {
            foreach(var actor in Entities)if(actor.stealth&&(!CanScout(actor)||!actor.Scout||!actor.def.canStealth||!HasOtherSurvivingUnit075(actor)))BreakStealth075(actor);
        }
        bool CanObserveStealth075(int player,EntityState target)
        {
            if(target.owner==player||AreAllies(player,target.owner)||Time<target.revealedUntil)return true;
            bool woodland=InWoodlandCover(target);
            if(!target.stealth&&!woodland)return true;
            foreach(var detector in Entities)
            {
                if(!detector.Alive||!detector.Complete||detector.garrisonedIn!=0||detector.owner<0||!IsPlayerActive(detector.owner)||
                    !AreAllies(player,detector.owner)||!woodland&&detector.def.detectionRange<=0||
                    detector.def.kind!=EntityKind.Unit&&detector.def.kind!=EntityKind.Building||Fog.At(player,detector.position)!=VisibilityState.Visible)continue;
                float range=detector.def.detectionRange>0?ScoutDetectionRange075(detector):0;
                if(woodland)range=Mathf.Max(range,4);
                if((detector.position-target.position).sqrMagnitude<=range*range)return true;
            }
            return false;
        }
        // Neutral guardians use their own real vision, not a nonexistent player fog.
        bool Observes075(EntityState observer,EntityState target)
        {
            if(!Observes(observer,target))return false;
            return observer.owner>=0||!target.stealth||Time<target.revealedUntil||
                observer.def.detectionRange>0&&(observer.position-target.position).sqrMagnitude<=Mathf.Pow(ScoutDetectionRange075(observer),2);
        }
        void RevealHitScout075(EntityState target,float damage)
        {
            if(!target.stealth||damage<=0)return;
            target.revealedUntil=Mathf.Max(target.revealedUntil,Time+6);
            ReviewScoutLegNow075(target);
        }

        void ReviewScoutLegNow075(EntityState actor)
        {
            if(actor.orders.Count>0&&actor.orders.Peek().kind==OrderKind.Scout)actor.orders.Peek().destinationRetryAt=Time;
        }

        readonly struct ScoutThreat075
        {
            public readonly Vector2 point;public readonly float reach;
            public ScoutThreat075(EntityState entity,float reach){point=entity.position;this.reach=reach;}
        }

        static float ScoutDetectionRange075(EntityState detector)=>Mathf.Min(8,detector.def.detectionRange);
        static bool ScoutDetectedHere075(EntityState scout,EntityState detector)
        {
            float range=ScoutDetectionRange075(detector);
            return range>0&&(scout.position-detector.position).sqrMagnitude<=range*range;
        }

        List<EntityState> VisibleScoutOpponents075(EntityState actor)
        {
            var opponents=new List<EntityState>();
            foreach(var enemy in Entities)
                if(enemy.Alive&&enemy.Complete&&enemy.garrisonedIn==0&&(enemy.owner<0||IsPlayerActive(enemy.owner))&&
                    (enemy.def.kind==EntityKind.Unit||enemy.def.kind==EntityKind.Building)&&
                    (HasFirepower(enemy)||enemy.def.detectionRange>0)&&IsHostileTarget(actor.owner,enemy)&&IsVisible(actor.owner,enemy))
                    opponents.Add(enemy);
            return opponents;
        }

        float ScoutWeaponHazard075(EntityState enemy)=>Mathf.Max(8,RangedRange(enemy)+4);

        List<ScoutThreat075> VisibleScoutThreats075(EntityState actor)
        {
            var visible=VisibleScoutOpponents075(actor);
            bool concealed=actor.stealth&&Time>=actor.revealedUntil&&!visible.Exists(enemy=>ScoutDetectedHere075(actor,enemy));
            var threats=new List<ScoutThreat075>();
            foreach(var enemy in visible)
            {
                if(concealed)
                {
                    float range=ScoutDetectionRange075(enemy);
                    if(range>0)threats.Add(new ScoutThreat075(enemy,range+ScoutDetectorMargin075));
                }
                else if(HasFirepower(enemy)&&(!actor.def.waterborne||CanAttackTarget(enemy,actor)))
                {
                    float hazard=actor.def.waterborne?
                        Mathf.Max(8,RangedRange(enemy,actor)+enemy.def.radius+actor.def.radius+2):ScoutWeaponHazard075(enemy);
                    threats.Add(new ScoutThreat075(enemy,hazard));
                }
            }
            return threats;
        }

        internal bool IncaCourierWantsStealth(EntityState scout,UnitOrder scouting)
        {
            if(Time<scout.revealedUntil||Players[scout.owner].LandShipmentReceiverId==scout.id)return false;
            var visible=VisibleScoutOpponents075(scout);
            if(visible.Exists(enemy=>ScoutDetectedHere075(scout,enemy)))return false;
            Vector2 lookahead=scouting.hasResolvedPoint?Vector2.MoveTowards(scout.position,scouting.resolvedPoint,7):scout.position;
            float margin=scout.stealth?5:2;
            foreach(var enemy in visible)
            {
                if(!HasFirepower(enemy))continue;
                float hazard=ScoutWeaponHazard075(enemy)+margin;
                if(DistanceToScoutSegment075(scout.position,lookahead,enemy.position)<hazard*hazard)return true;
            }
            return false;
        }
        static float ScoutClearance075(Vector2 point,List<ScoutThreat075> threats)
        {
            float clearance=float.MaxValue;
            foreach(var threat in threats)clearance=Mathf.Min(clearance,Vector2.Distance(point,threat.point)-threat.reach);
            return clearance;
        }
        static bool ScoutSegmentSafe075(Vector2 from,Vector2 to,List<ScoutThreat075> threats)
        {
            foreach(var threat in threats)
                if(DistanceToScoutSegment075(from,to,threat.point)<threat.reach*threat.reach)return false;
            return true;
        }

        static float DistanceToScoutSegment075(Vector2 from,Vector2 to,Vector2 point)
        {
            Vector2 delta=to-from;
            float length=delta.sqrMagnitude;
            float t=length>0?Mathf.Clamp01(Vector2.Dot(point-from,delta)/length):0;
            return (point-(from+delta*t)).sqrMagnitude;
        }
        bool ScoutRouteSafe075(EntityState actor,Vector2 goal,List<ScoutThreat075> threats)
        {
            var navigation=NavigationFor(actor.def);
            if(!navigation.IsWalkable(goal,actor.def.radius)||ScoutClearance075(actor.position,threats)<0||ScoutClearance075(goal,threats)<0)return false;
            if(navigation.ClearLine(actor.position,goal,actor.def.radius))return ScoutSegmentSafe075(actor.position,goal,threats);
            var path=navigation.FindPath(actor.position,goal,actor.def.radius);
            if(path.Count<2||(path[0]-actor.position).sqrMagnitude>.001f||(path[path.Count-1]-goal).sqrMagnitude>.001f)return false;
            for(int i=1;i<path.Count;i++)if(!ScoutSegmentSafe075(path[i-1],path[i],threats))return false;
            return true;
        }
        bool CurrentScoutRouteSafe075(EntityState actor,UnitOrder order,List<ScoutThreat075> threats)
        {
            if(!ScoutRouteSafe075(actor,order.resolvedPoint,threats))return false;
            Vector2 previous=actor.position;
            for(int i=actor.pathIndex;i<actor.path.Count;i++)
            {if(!ScoutSegmentSafe075(previous,actor.path[i],threats))return false;previous=actor.path[i];}
            return actor.detourUntil<=Time||ScoutRouteSafe075(actor,actor.detour,threats);
        }
        bool TryScoutRetreat075(EntityState actor,List<ScoutThreat075> threats,out Vector2 goal)
        {
            goal=actor.position;float current=ScoutClearance075(actor.position,threats),best=current+.5f;
            // An emergency escape must be a genuinely clear local leg. It may
            // begin inside weapon reach; every threat distance must not shrink.
            var navigation=NavigationFor(actor.def);
            // A short escape leg can fit around a bend where a full land-sized leg hits a bank.
            int firstRing=actor.def.waterborne?0:1;
            for(int ring=firstRing;ring<=2;ring++)for(int direction=0;direction<16;direction++)
            {
                float angle=direction*Mathf.PI/8,distance=ring==0?3.5f:ring*7;
                var point=actor.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*distance;
                if(Fog.At(actor.owner,point)==VisibilityState.Unexplored||!navigation.IsWalkable(point,actor.def.radius)||
                    !navigation.ClearLine(actor.position,point,actor.def.radius))continue;
                bool away=true;foreach(var threat in threats)if(Vector2.Dot(actor.position-threat.point,point-actor.position)<-.001f){away=false;break;}
                float score=ScoutClearance075(point,threats);if(away&&score>best){best=score;goal=point;}
            }
            return (goal-actor.position).sqrMagnitude>.01f;
        }
        readonly struct ScoutReservation075
        {
            public readonly int scout;
            public readonly Vector2 point;
            public readonly float spacing;
            public ScoutReservation075(int scout,Vector2 point,float spacing)
            {this.scout=scout;this.point=point;this.spacing=spacing;}
        }

        List<ScoutReservation075> AlliedScoutReservations075(EntityState actor)
        {
            var targets=new List<ScoutReservation075>();
            foreach(var scout in Entities)
            {
                if(scout.id==actor.id||scout.def.waterborne!=actor.def.waterborne||!AreAllies(actor.owner,scout.owner)||
                    scout.orders.Count==0||!CanScout(scout))continue;
                var leg=scout.orders.Peek();
                if(leg.kind!=OrderKind.Scout||!leg.hasResolvedPoint||leg.scoutRetreat)continue;
                float spacing=Mathf.Clamp((VisionRange(actor)+VisionRange(scout))*.55f,10,24);
                targets.Add(new ScoutReservation075(scout.id,leg.resolvedPoint,spacing));
            }
            return targets;
        }

        static bool ScoutSectorOccupied075(Vector2 point,List<ScoutReservation075> reservations,int before=int.MaxValue)
        {
            foreach(var other in reservations)
                if(other.scout<before&&(other.point-point).sqrMagnitude<other.spacing*other.spacing)return true;
            return false;
        }

        readonly struct ScoutCandidate075
        {
            public readonly Vector2 point;
            public readonly int index;
            public readonly float score;
            public readonly bool reserved;
            public ScoutCandidate075(Vector2 point,int index,float score,bool reserved)
            {this.point=point;this.index=index;this.score=score;this.reserved=reserved;}
        }
        bool TryScoutFrontier075(EntityState actor,UnitOrder order,List<ScoutThreat075> threats,
            List<ScoutReservation075> reservations,bool allowSharedSector,out Vector2 goal)
        {
            goal=actor.position;var candidates=new List<ScoutCandidate075>();int cursor=(int)order.elapsed;
            var navigation=NavigationFor(actor.def);
            // The fog grid identifies the frontier. Visible hazards and
            // allied destinations guide the choice of a reachable sector.
            for(int i=0;i<1024;i++)
            {
                int index=(cursor+i)%1024;var point=new Vector2(2+(index%32)*4,2+(index/32)*4);
                if(Fog.At(actor.owner,point)!=VisibilityState.Unexplored||!navigation.IsWalkable(point,actor.def.radius)||
                    !actor.def.waterborne&&Layout.RequiresTransport&&Layout.LandRegion(actor.position)!=Layout.LandRegion(point))continue;
                bool frontier=false;
                for(int d=0;d<4;d++)
                {var near=point+(d==0?Vector2.right:d==1?Vector2.left:d==2?Vector2.up:Vector2.down)*4;if(Fog.At(actor.owner,near)!=VisibilityState.Unexplored){frontier=true;break;}}
                if(!frontier||ScoutClearance075(point,threats)<0)continue;
                bool reserved=ScoutSectorOccupied075(point,reservations);
                if(!reserved||allowSharedSector)
                    candidates.Add(new ScoutCandidate075(point,index,(point-actor.position).sqrMagnitude+i*.0001f,reserved));
            }
            candidates.Sort((a,b)=>{
                int rank=a.reserved.CompareTo(b.reserved);
                if(rank==0)rank=a.score.CompareTo(b.score);
                return rank!=0?rank:a.index.CompareTo(b.index);
            });
            // Keep part of the path budget for a shared narrow exit if all
            // unclaimed sectors are blocked. Reservations never change danger checks.
            int sharedBudget=candidates.Count>0&&candidates[candidates.Count-1].reserved?8:0;
            int differentBudget=32-sharedBudget;
            foreach(var candidate in candidates)
            {
                if(candidate.reserved)
                {
                    if(sharedBudget==0)break;
                    sharedBudget--;
                }
                else
                {
                    if(differentBudget==0)continue;
                    differentBudget--;
                }
                if(!ScoutRouteSafe075(actor,candidate.point,threats))continue;
                goal=candidate.point;
                order.elapsed=(candidate.index+1)%1024;
                return true;
            }
            if(allowSharedSector)order.elapsed=(cursor+97)%1024;
            return false;
        }
        void SetScoutLeg075(EntityState actor,UnitOrder order,Vector2 goal,bool retreat=false)
        {
            order.resolvedPoint=goal;
            order.hasResolvedPoint=true;
            order.destinationVersion=NavigationFor(actor.def).Version;
            order.scoutRetreat=retreat;
            InvalidateCommandPath(actor);
        }
        private static void ClearScoutLeg075(EntityState actor,UnitOrder order)
        {
            order.hasResolvedPoint=order.scoutRetreat=false;
            actor.path.Clear();
        }
        void TickScoutOrder075(EntityState actor,UnitOrder order,float dt)
        {
            if(!CanScout(actor)){actor.orders.Dequeue();actor.path.Clear();return;}
            actor.attackTarget=0;actor.fireAt=-1;
            if(!order.hasResolvedPoint&&actor.orders.Count>1){actor.orders.Dequeue();actor.path.Clear();actor.status="Queued command ready";return;}
            if(order.hasResolvedPoint&&(actor.position-order.resolvedPoint).sqrMagnitude<=.15f*.15f)
            {
                ClearScoutLeg075(actor,order);
                // A queued command owns the unit after the current scout leg.
                if(actor.orders.Count>1){actor.orders.Dequeue();actor.status="Scout leg complete";return;}
                order.destinationRetryAt=Time;
            }
            if(Time>=order.destinationRetryAt||order.hasResolvedPoint&&order.destinationVersion!=NavigationFor(actor.def).Version)
            {
                order.destinationRetryAt=Time+ScoutReviewSeconds075;var threats=VisibleScoutThreats075(actor);
                if(ScoutClearance075(actor.position,threats)<0)
                {
                    if(TryScoutRetreat075(actor,threats,out var retreat))SetScoutLeg075(actor,order,retreat,retreat:true);
                    else {ClearScoutLeg075(actor,order);actor.status="Scout escape blocked";return;}
                }
                else
                {
                    var reservations=AlliedScoutReservations075(actor);
                    if(!order.hasResolvedPoint||!CurrentScoutRouteSafe075(actor,order,threats))
                    {
                        ClearScoutLeg075(actor,order);
                        if(TryScoutFrontier075(actor,order,threats,reservations,true,out var frontier))SetScoutLeg075(actor,order,frontier);
                        else {actor.status="No safe reachable scout frontier";return;}
                    }
                    else if(actor.orders.Count==1&&!order.scoutRetreat&&
                        ScoutSectorOccupied075(order.resolvedPoint,reservations,actor.id)&&
                        TryScoutFrontier075(actor,order,threats,reservations,false,out var differentSector))
                        SetScoutLeg075(actor,order,differentSector);
                }
            }
            if(!order.hasResolvedPoint){actor.status="Waiting for scout frontier";return;}
            MoveTowardsTarget(actor,order.resolvedPoint,dt,.04f);
            actor.status=order.scoutRetreat?"Scout retreat":"Scouting";
        }
    }
}
