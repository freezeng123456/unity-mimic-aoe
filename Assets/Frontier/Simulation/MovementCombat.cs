using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        private void TickMovementCombat(float dt)
        {
            LastNavigationMs=0;BeginFineRecoveryTick();BeginSteeringFrame084(dt);int count=Entities.Count;
            for(int i=0;i<count;i++)
            {
                var e=Entities[i];
                if(e.hillsideWound.pulses>0)TickHillsideWound(e);
                if(!e.Alive||!e.Complete||e.garrisonedIn!=0||e.def.kind==EntityKind.Resource||IsEdibleLivestock(e.def.id)&&(e.owner<0||e.livestockHarvesting)||e.owner>=0&&!IsPlayerActive(e.owner))continue;
                if(IsTrainingTransportRecruiting(e))
                {
                    if(e.queue[0].elapsed<e.queue[0].duration)e.status=TrainingTransportAnchored(e);
                    continue;
                }
                if(e.def.shieldAbility&&Time<e.shieldReadyAt){e.status=e.shielded?"Deploying shield":"Lowering shield";continue;}
                if(e.def.civilian&&e.routeLeg>0){TickCaravan(e,dt);continue;}
                if(Guardian(e)&&Vector2.Distance(e.position,e.origin)>Rules.landmarks.guardLeash)
                {e.attackTarget=0;e.fireAt=-1;e.orders.Clear();MoveTowardsTarget(e,e.origin,dt);continue;}
                if(e.fireAt>=0)
                {
                    if(Time>=e.fireAt){Fire(e);e.fireAt=-1;e.fulaniLongShot=false;}
                    else
                    {
                        // Keep physical contact during a mobile melee windup.
                        // Damage still waits for Fire and its live range checks.
                        var windingTarget=Get(e.attackTarget);
                        if(e.shotMelee&&!e.hold&&(!e.Worker||e.orders.Count>0&&e.orders.Peek().kind==OrderKind.Attack)&&
                            e.def.kind==EntityKind.Unit&&windingTarget!=null&&windingTarget.Alive&&
                            windingTarget.def.kind==EntityKind.Unit&&windingTarget.garrisonedIn==0&&Observes075(e,windingTarget)&&
                            CanAttackTarget(e,windingTarget)&&EdgeDistance(e,windingTarget)>1)
                            MoveTowardsTarget(e,WorkPoint(windingTarget,e),dt,.04f);
                        e.status="Preparing attack";continue;
                    }
                }
                UnitOrder order=e.orders.Count>0?e.orders.Peek():null;
                if(order!=null&&(order.kind==OrderKind.Attack||order.kind==OrderKind.AttackMove||order.kind==OrderKind.Build||order.kind==OrderKind.Claim))BreakStealth075(e);
                if(order!=null&&order.kind==OrderKind.Heal){TickHealApproach076(e,order,dt);continue;}
                if(order?.kind==OrderKind.Inspire){TickGriotInspiration(e,order,dt);continue;}
                if(order!=null&&order.kind==OrderKind.Convert){TickIncaConversion(e,order,dt);continue;}
                if(order!=null&&order.kind==OrderKind.Scout){TickScoutOrder075(e,order,dt);continue;}
                if(order!=null&&order.kind==OrderKind.SurveyResource){TickResourceSurvey(e,order,dt);continue;}
                if(order?.kind==OrderKind.GalleassRam){TickGalleassRam(e,order,dt);continue;}
                if(order!=null&&TickNavalTransportOrder(e,order,dt))continue;
                if(order!=null&&(IsFieldWorksOrder(order.kind)||order.kind is OrderKind.DeployFactory or OrderKind.DeployTown or OrderKind.DeployDojo or OrderKind.DeployPasture or OrderKind.DeployRidgeCitadel or OrderKind.DeployBank or OrderKind.DeployCaliforniaWagon or OrderKind.DeployDock or OrderKind.DeployMonastery or OrderKind.DeployAlliance))
                {TickWagonDeployment(e,order,dt);continue;}
                if(order!=null&&(order.kind==OrderKind.Gather||order.kind==OrderKind.Build||order.kind==OrderKind.Repair||order.kind==OrderKind.Garrison||order.kind==OrderKind.Claim||order.kind==OrderKind.Manufacture))
                {
                    var target=Get(order.target);
                    if(order.kind==OrderKind.Gather&&target?.Alive==true)target=MiningWorkplace(target,e.owner);
                    if(target==null||!target.Alive||target.garrisonedIn!=0){if(order.kind!=OrderKind.Gather){e.orders.Dequeue();e.status="Target lost";}continue;}
                    if(order.kind==OrderKind.Garrison)
                    {
                        if(!CanUseShelter(e,target)){e.orders.Dequeue();e.status="Cannot enter this shelter";continue;}
                        if(EdgeDistance(e,target)>1.5f)
                        {
                            order.elapsed=0;
                            MoveTowardsTarget(e,WorkPoint(target,e),dt);continue;
                        }
                        bool lakota=target.def.id==LakotaCommunityPlaza;
                        bool ceremony=IsCeremonyPlaza(target.def.id);
                        int capacity=lakota?Mathf.Min(LakotaCeremonyCapacity,target.def.garrison):target.def.garrison;
                        if(target.occupants.Count<capacity)
                        {
                            if(!IncaShelterEntryReady(e,target,order,dt))continue;
                            if(ceremony)FlushGather(e.id);
                            BreakStealth075(e);e.garrisonedIn=target.id;e.hillsideWound=default;ClearHealing076(e);ClearPatientHealingLinks076(e);e.orders.Clear();e.path.Clear();
                            target.occupants.Add(e.id);e.status=ceremony?"Participating":"Garrisoned";
                            Players[e.owner].usedPopulation-=IncaShelterPopulationDiscount(e,target);
                            Emit("Garrison",e.owner,e.id,"Entered "+target.def.name,0,target.id);
                        }
                        else {e.status="Garrison full";e.orders.Dequeue();}continue;
                    }
                    if(EdgeDistance(e,target)>1.35f)MoveTowardsTarget(e,WorkPoint(target,e),dt);
                    else if(!TryStepToWorkContact(e,target,order.kind,dt))
                    {
                        e.path.Clear();
                        Vector2 aim=UsesWorkContact(e,target,order.kind)?WorkContactSurface(target,e.position):target.position;
                        if((aim-e.position).sqrMagnitude>.0001f)e.facing=(aim-e.position).normalized;
                    }
                    continue;
                }
                if(order!=null&&order.kind==OrderKind.Move)
                {
                    if(!ResolveMoveDestination(e,order,out var destination)){e.path.Clear();e.status="Destination occupied; waiting";continue;}
                    MoveTowardsTarget(e,destination,dt,formationOrder:order);
                    // Park near the assigned slot so arrival drift cannot close the
                    // passage that formation spacing reserved between parked units.
                    if((e.position-destination).sqrMagnitude<.05f*.05f)
                    {
                        if(CanParkWithoutAllyContact(e)){e.orders.Dequeue();e.path.Clear();e.status="Idle";}
                        else e.status="Moving";
                    }
                    continue;
                }
                EntityState enemy=null;
                if(order!=null&&order.kind==OrderKind.Attack)
                {
                    enemy=Get(order.target);
                    if(enemy?.Alive==true&&CeasefireBlocksAttack(e.owner,enemy))
                    {e.status="Waiting for ceasefire to end";continue;}
                    if(enemy==null||!enemy.Alive||!Observes075(e,enemy)||!CanAttackTarget(e,enemy)){e.orders.Dequeue();e.attackTarget=0;e.status="Target lost";continue;}
                }
                else if(order?.kind==OrderKind.AttackMove||!e.Healer&&e.fireDiscipline!=FireDiscipline.Silent)
                {
                    var remembered=Get(e.attackTarget);
                    if(remembered!=null&&remembered.Alive&&IsHostileTarget(e.owner,remembered)&&Observes075(e,remembered)&&WeaponDistance(e,remembered)<MobileAttackScanRange(e)&&CanStationaryAutoTarget(e,remembered))enemy=remembered;
                    if((enemy==null||e.fireDiscipline is FireDiscipline.Counter or FireDiscipline.ArtilleryFirst)&&Time>=e.scanAt&&HasFirepower(e))
                    {e.scanAt=Time+.55f+(e.id%5)*.025f;enemy=FindEnemy(e);e.attackTarget=enemy?.id??0;}
                }
                if(enemy!=null&&HasFirepower(e))
                {
                    float distance=WeaponDistance(e,enemy);bool melee=UsesMelee(e,enemy,distance);
                    float range=melee?1.4f:RangedRange(e,enemy);
                    float minimum=MinimumWeaponRange(e,enemy,melee);
                    if(distance>=minimum&&distance<=range+.1f)
                    {
                        e.path.Clear();e.facing=(enemy.position-e.position).normalized;
                        if(e.def.deploy&&!e.isDeployed)
                        {
                            if(e.deployUntil<=0)e.deployUntil=Time+2;
                            if(Time<e.deployUntil){e.status="Deploying cannon";continue;}e.isDeployed=true;e.deployUntil=0;
                        }
                        TryAttack(e,enemy,melee);continue;
                    }
                    if(e.def.kind==EntityKind.Unit&&!e.hold&&(!e.Worker||order!=null&&order.kind==OrderKind.Attack))
                    {
                        // An explicit attack may require pursuit; stationary auto-fire
                        // remains braced because ToggleShield sets hold=true.
                        if(e.shielded){e.shielded=false;e.shieldReadyAt=Time+2;e.status="Lowering shield";continue;}
                        Vector2 goal=WorkPoint(enemy,e);
                        if(distance<minimum)goal=e.position+(e.position-enemy.position).normalized*(minimum+2);
                        else if(range>2)goal=enemy.position+(e.position-enemy.position).normalized*(range*.8f+enemy.def.radius);
                        // A moving melee target can otherwise stay just outside reach while
                        // the attacker repeatedly finishes a stale approach point.
                        MoveTowardsTarget(e,goal,dt,(melee||range<=2)&&enemy.def.kind==EntityKind.Unit?.04f:4);continue;
                    }
                }
                if(order!=null&&(order.kind==OrderKind.AttackMove||IsPatrolOrder(order.kind)))
                {
                    if(!ResolveMoveDestination(e,order,out var destination)){e.path.Clear();e.status="Destination occupied; waiting";continue;}
                    MoveTowardsTarget(e,destination,dt,formationOrder:order);
                    if((e.position-destination).sqrMagnitude<1.5f)
                    {
                        if(IsPatrolOrder(order.kind))AdvancePatrol(e,order);
                        else {e.orders.Dequeue();e.path.Clear();}
                    }
                }
                else if(e.orders.Count==0)e.status=e.hold?"Holding":Time<e.attackReadyAt?"Reloading":"Idle";
            }
            
            EndFineRecoveryTick();
            for(int i=Projectiles.Count-1;i>=0;i--)
            {
                var p=Projectiles[i];if(Time<p.hitAt)continue;
                if(p.ironcladBombard)
                {
                    ResolveIroncladBombardment(p);
                    Projectiles.RemoveAt(i);
                    continue;
                }
                if(p.galleassRoundel)
                {
                    ResolveGalleassRoundel(p);
                    Projectiles.RemoveAt(i);
                    continue;
                }
                if(p.ridgeJavelin)
                {
                    ResolveRidgeJavelin(p);
                    Projectiles.RemoveAt(i);
                    continue;
                }
                var target=Get(p.target);
                if(target!=null&&target.Alive&&target.garrisonedIn==0&&IsHostileTarget(p.owner,target)&&(p.owner<0||IsPlayerActive(p.owner)))
                {
                    var impact=target.position;
                    var shooter=Get(p.source);
                    bool cord=p.splash>0&&shooter?.def.id==IncaCordThrower;
                    ApplyDamage(target,p.damage,p.kind,p.owner,p.source);
                    if(shooter?.def.id==Californio&&p.kind==DamageKind.Ranged)ApplyMeleeSnare(shooter,target,true);
                    if(cord)BindMountedUnit(target,p);
                    if(shooter?.def.id==IncaBowman&&p.kind==DamageKind.Ranged)ApplyHillsideWound(target,p);
                    if(p.splash>0)
                    {
                        var victims=new List<EntityState>();
                        foreach(var candidate in Nearby(impact,p.splash))
                            if(candidate.garrisonedIn==0&&candidate.id!=target.id&&(candidate.owner>=0||Guardian(candidate))&&
                                IsHostileTarget(p.owner,candidate)&&candidate.def.kind!=EntityKind.Resource&&
                                (!cord||candidate.def.kind==EntityKind.Unit&&!candidate.def.waterborne))victims.Add(candidate);
                        foreach(var other in victims)
                        {
                            DamageKind splashKind=p.baseKind;
                            float raw=p.baseDamage;if(other.def.kind==EntityKind.Building&&p.siegeDamage>0){raw=p.siegeDamage;splashKind=DamageKind.Siege;}
                            float bonus=p.napoleonCaseShot?TexasNapoleonCaseMultiplier(other.def):
                                shooter==null?1:TargetMultiplier(shooter.def,other.def,false);
                            ApplyDamage(other,raw*bonus*.5f,splashKind,p.owner,p.source);
                            if(cord)BindMountedUnit(other,p);
                        }
                    }
                    if(p.incendiary)IgniteBuilding(p,target);
                    Emit("Impact",p.owner,p.source,p.incendiary?"Incendiary arrow impact":"Projectile impact",p.damage,p.target,impact);
                }
                Projectiles.RemoveAt(i);
            }
            TickBurningArrows();
        }
        // A soft moving neighbor must not become an overlapping hard obstacle.
        // Keep the order active until both bodies can be stationary separately.
        private bool CanParkWithoutAllyContact(EntityState unit)
        {
            foreach(var other in Nearby(unit.position,3.5f))
            {
                if(other.id==unit.id||!other.Alive||!ShareMovementSide(other.owner,unit.owner)||other.garrisonedIn!=0||other.def.kind!=EntityKind.Unit||other.def.waterborne!=unit.def.waterborne)continue;
                float radius=unit.def.radius+other.def.radius;
                if((other.position-unit.position).sqrMagnitude<radius*radius)return false;
            }
            return true;
        }
        public float RangedRange(EntityState actor,EntityState target=null)=>
            ShortRangedRange(actor,target)+(target?.def.kind!=EntityKind.Building&&HasFulaniMigrations(actor)?FulaniLongRangeAddition:0);

        private float ShortRangedRange(EntityState actor,EntityState target=null)
        {
            if(TexasMarineNavalTarget(actor,target))return TexasMarineNavalRange;
            if(TexasHaciendaNavalTarget(actor,target))return TexasHaciendaNavalRange;
            float range=actor.def.id==NizamFusilier&&actor.hold?18:actor.def.range;
            if(target?.def.kind==EntityKind.Building&&actor.def.siegeDamage>0)return SiegeRange(actor);
            if(HasGrenadeLaunchers(actor))range+=2;
            if(actor.def.id==AmericanRifleman&&FederalLine(actor))range+=Tier(Players[actor.owner],2,3,4);
            if(actor.def.damageKind!=DamageKind.Ranged)return range;
            var owner=P(actor.owner);
            if(owner!=null)foreach(var technology in rangedCombatTechnologies)
                if(technology.rangedRange!=0&&owner.technologies.Contains(technology.id)&&Applies(technology,actor))
                    range+=technology.rangedRange;
            return range;
        }
        public float WeaponRange(EntityState actor,EntityState target=null)=>IsMeleeMode(actor)?1.4f:RangedRange(actor,target);

        public float RangedBonusAddition(EntityState actor,Tags targets)
        {
            float addition=0;
            var owner=P(actor.owner);
            if(owner!=null)foreach(var technology in rangedCombatTechnologies)
                if((technology.rangedBonusTargets&targets)!=0&&owner.technologies.Contains(technology.id)&&Applies(technology,actor))
                    addition+=technology.rangedBonusAddition;
            return addition;
        }

        private float MobileAttackScanRange(EntityState actor)
        {
            float range=Mathf.Max(RangedRange(actor),SiegeRange(actor));
            // Shared vision can supply a target beyond the unit's own sight.
            // Only extend the existing scan when a technology extends the weapon.
            float vision=VisionRange(actor);
            return range>actor.def.range?Mathf.Max(vision,range+actor.def.radius+1):vision;
        }

        private bool CanStationaryAutoTarget(EntityState actor,EntityState target)
        {
            if(actor.stealth||GateClearsPublicRoute(target))return false;
            if(!CanAttackTarget(actor,target)||!PatrolTargetInReach(actor,target))return false;
            if(IsPalisade(target.def.id)&&actor.orders.Count>0&&actor.orders.Peek().kind==OrderKind.AttackMove&&
                !PalisadeBlocksSegment(target,actor.position,actor.orders.Peek().point,actor.def.radius,out _))return false;
            if(actor.def.id==RegentDefinition&&actor.orders.Count==0&&EdgeDistance(actor,target)>5)return false;
            // A different channel cannot be chased indefinitely. Auto-fire only
            // chooses a cross-channel target already in effective weapon range.
            if(actor.def.waterborne==target.def.waterborne&&!actor.hold&&actor.def.kind!=EntityKind.Building)return true;
            float distance=WeaponDistance(actor,target);
            bool melee=UsesMelee(actor,target,distance);
            float range=melee?1.4f:RangedRange(actor,target);
            return distance>=MinimumWeaponRange(actor,target,melee)&&distance<=range+.1f;
        }
        private EntityState FindEnemy(EntityState e)
        {
            EntityState result=null;float best=float.MaxValue,bestPriority=0;
            float vision=e.Worker?2:e.hold||e.def.kind==EntityKind.Building?StationaryAttackScanRange(e):MobileAttackScanRange(e);
            foreach(var target in Nearby(e.position,vision))
            {
                if((target.owner<0&&!Guardian(target))||!IsHostileTarget(e.owner,target)||target.def.kind==EntityKind.Resource||!Observes075(e,target))continue;
                if(Guardian(e)&&(target.def.kind!=EntityKind.Unit||Vector2.Distance(target.position,e.origin)>Rules.landmarks.guardLeash))continue;
                if(e.def.id=="mortar"&&target.def.kind!=EntityKind.Building)continue;
                float distance=WeaponDistance(e,target);
                if(Guardian(target)&&distance>4&&(e.orders.Count==0||e.orders.Peek().kind!=OrderKind.AttackMove))continue;
                if(!CanStationaryAutoTarget(e,target))continue;
                float score=distance+(target.def.kind==EntityKind.Building?8:0);
                if(e.def.id==IncaCordThrower&&IsCordBindTarget(target.def)&&distance<=RangedRange(e,target))score-=4;
                float priority=TargetPreference(e,target,distance);
                if(priority>bestPriority||priority==bestPriority&&score<best)
                {best=score;bestPriority=priority;result=target;}
            }
            return result;
        }
        private void MoveTowardsTarget(EntityState e,Vector2 goal,float dt,float retargetDistanceSquared=4,UnitOrder formationOrder=null)
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();MoveCore(e,goal,dt,retargetDistanceSquared,formationOrder);LastNavigationMs+=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency);
        }
        private void MoveCore(EntityState e,Vector2 goal,float dt,float retargetDistanceSquared,UnitOrder formationOrder)
        {
            if(e.def.kind!=EntityKind.Unit||e.shielded||Time<e.shieldReadyAt)return;
            var navigation=NavigationFor(e);e.isDeployed=false;e.deployUntil=0;
            Vector2 requestedGoal=goal;
            PrepareBridgeTraffic(e,requestedGoal,e.path);
            CommitBridgeTransit082(e,requestedGoal);
            if(!e.def.waterborne&&Layout.RequiresTransport)
            {
                int originRegion=Layout.LandRegion(e.position),goalRegion=Layout.LandRegion(navigation.NearestWalkable(goal,e.def.radius));
                // Separate islands require boarding. Ally avoidance cannot turn
                // a disconnected land command into a path across open water.
                if(originRegion>0&&goalRegion>0&&originRegion!=goalRegion)
                {e.path.Clear();e.pathIndex=0;e.status="Transport required";return;}
            }
            if((e.progressGoal-requestedGoal).sqrMagnitude>4){e.progressGoal=requestedGoal;e.progressDistance=float.MaxValue;e.progressAt=Time;e.detourUntil=0;e.recoveryProgressPosition=e.position;e.recoveryProgressAt=Time;}
            if((e.position-e.recoveryProgressPosition).sqrMagnitude>=4){e.recoveryProgressPosition=e.position;e.recoveryProgressAt=Time;}
            bool positionStalled=Time-e.recoveryProgressAt>2;
            if(e.detourUntil>Time&&(e.position-e.detour).sqrMagnitude>1)goal=e.detour;
            else
            {
                e.detourUntil=0;float remaining=(requestedGoal-e.position).magnitude;
                // Measure progress along the planned route. Euclidean distance may grow
                // while a unit correctly approaches a gate around a wall.
                if(e.pathIndex<e.path.Count&&(e.pathGoal-requestedGoal).sqrMagnitude<retargetDistanceSquared)
                {
                    remaining=Vector2.Distance(e.position,e.path[e.pathIndex]);
                    for(int n=e.pathIndex+1;n<e.path.Count;n++)remaining+=Vector2.Distance(e.path[n-1],e.path[n]);
                }
                else {e.progressDistance=float.MaxValue;e.progressAt=Time;}
                if(remaining<e.progressDistance-.2f){e.progressDistance=remaining;e.progressAt=Time;}
                bool routeStalled=Time-e.progressAt>2;
                if(remaining>1.2f&&(routeStalled||positionStalled))
                {
                    if(TryAllyRecovery(e,requestedGoal)){goal=requestedGoal;e.detourUntil=0;}
                    else
                    {
                    if(fineRecoveryDeferred){e.status="Waiting for passage";return;}
                    Vector2 forward=(requestedGoal-e.position).normalized,side=new Vector2(-forward.y,forward.x);float best=float.MaxValue;Vector2 chosen=e.position;
                    foreach(int sign in new[]{-1,1})
                    {
                        Vector2 detourCandidate=navigation.NearestWalkable(e.position+side*(sign*7)+forward*4,e.def.radius);
                        // Recovery is a local maneuver. A point across a wall can
                        // be walkable but would send the actor back through the gate.
                        if(!MovementLineFree(e,e.position,detourCandidate))continue;
                        float score=Vector2.Distance(detourCandidate,requestedGoal);
                        foreach(var other in Nearby(detourCandidate,4))if(other.id!=e.id&&other.def.kind==EntityKind.Unit&&other.def.waterborne==e.def.waterborne)score+=8*Mathf.Max(0,4-Vector2.Distance(detourCandidate,other.position));
                        if(navigation.IsWalkable(detourCandidate,e.def.radius)&&score<best){best=score;chosen=detourCandidate;}
                    }
                    if(best<float.MaxValue){e.detour=chosen;e.detourUntil=Time+6;goal=chosen;e.pathVersion=-1;}
                    }
                    e.progressAt=Time;e.progressDistance=float.MaxValue;e.recoveryProgressPosition=e.position;e.recoveryProgressAt=Time;
                }
            }
            if((e.position-goal).sqrMagnitude<.02f*.02f){e.path.Clear();return;}
            bool routeOccluded=e.pathIndex<e.path.Count&&!MovementLineFree(e,e.position,e.path[e.pathIndex]);
            bool allyRouteOccluded=e.pathAvoidsAllies&&e.pathIndex<e.path.Count&&
                (!AllySegmentFree(e,e.position,e.path[e.pathIndex])||e.pathIndex<e.path.Count-1&&(e.position-e.path[e.pathIndex]).sqrMagnitude<.04f&&!AllySegmentFree(e,e.position,e.path[e.pathIndex+1]));
            if(e.pathVersion!=navigation.Version||(e.pathGoal-goal).sqrMagnitude>retargetDistanceSquared||routeOccluded||allyRouteOccluded||e.pathIndex>=e.path.Count&&Time>=e.pathRetryAt)
            {
                if(!e.pathAvoidsAllies||!TryAllyRecovery(e,goal))
                {
                    if(e.pathAvoidsAllies&&fineRecoveryDeferred){e.status="Waiting for passage";return;}
                    e.path.Clear();e.path.AddRange(FindMovementPath(e,goal));e.pathIndex=e.path.Count>1?1:0;
                    e.pathGoal=goal;e.pathVersion=navigation.Version;e.pathRetryAt=Time+1.2f;e.pathAvoidsAllies=false;
                }
                // A new route has a different remaining length. Comparing it to
                // the earlier straight-line baseline falsely triggers recovery.
                e.progressDistance=float.MaxValue;e.progressAt=Time;
            }
            if(e.pathIndex>=e.path.Count){e.status="Route blocked; retrying";return;}
            Vector2 waypoint=e.path[e.pathIndex],to=waypoint-e.position;
            // Avoidance can move an actor past a corner without touching its exact
            // waypoint. Take the next visible leg instead of orbiting an occupied corner.
            while(e.pathIndex<e.path.Count-1&&MovementLineFree(e,e.position,e.path[e.pathIndex+1])&&(!e.pathAvoidsAllies||AllySegmentFree(e,e.position,e.path[e.pathIndex+1]))){e.pathIndex++;waypoint=e.path[e.pathIndex];to=waypoint-e.position;}
            CommitBridgeTransit082(e,requestedGoal);
            float speed=Speed(e);
            if(goal==requestedGoal)speed=FormationTravelSpeed(e,formationOrder,requestedGoal,speed);
            Vector2 velocity=ChooseSteeringVelocity084(e,to,dt,speed);float maxStep=speed*dt;
            Vector2 move=Vector2.ClampMagnitude(velocity*dt,maxStep),candidate=e.position+move;
            bool walked=false;
            if(MovementLineFree(e,e.position,candidate)&&AllyMovementSegmentFree(e,e.position,candidate)){CommitMovementPosition(e,candidate);walked=true;}
            else
            {
                Vector2 xOnly=e.position+new Vector2(move.x,0),zOnly=e.position+new Vector2(0,move.y);
                if(MovementLineFree(e,e.position,xOnly)&&AllyMovementSegmentFree(e,e.position,xOnly)&&(xOnly-e.position).sqrMagnitude>.0001f){CommitMovementPosition(e,xOnly);walked=true;}
                else if(MovementLineFree(e,e.position,zOnly)&&AllyMovementSegmentFree(e,e.position,zOnly)){CommitMovementPosition(e,zOnly);walked=true;}
            }
            if(walked&&(e.position-e.previousPosition).sqrMagnitude>.0001f){e.facing=(e.position-e.previousPosition).normalized;e.stuckFor=0;e.status="Moving";}
            else
            {
                e.stuckFor+=dt;if(e.stuckFor>1.5f){e.pathVersion=-1;e.pathRetryAt=Time;e.stuckFor=0;}
            }
            CommitBridgeTransit082(e,requestedGoal);
        }
        private void CommitMovementPosition(EntityState unit,Vector2 point)
        {
            int before=Mathf.FloorToInt(unit.position.x/8)+Mathf.FloorToInt(unit.position.y/8)*32;
            int after=Mathf.FloorToInt(point.x/8)+Mathf.FloorToInt(point.y/8)*32;
            if(unit.def.id==PolishLancer)RecordLancerStride(unit,point);
            unit.position=point;
            if(before==after)return;
            // Tick movement is sequential. Later actors must query the current
            // body's bucket after an earlier actor crosses an eight-metre edge.
            if(spatial.TryGetValue(before,out var oldBucket))oldBucket.Remove(unit);
            if(!spatial.TryGetValue(after,out var newBucket))
            {newBucket=new List<EntityState>();spatial[after]=newBucket;}
            // Restore rebuilds buckets in entity order. Keep that same order
            // during movement so cold restoration preserves neighbor scans.
            int insertion=newBucket.FindIndex(other=>other.id>unit.id);
            if(insertion<0)newBucket.Add(unit);else newBucket.Insert(insertion,unit);
        }
        private float StationaryAttackScanRange(EntityState actor)
        {
            float range=actor.def.id switch
            {
                TexasMarine=>TexasMarineNavalRange,
                MexicanHacienda when HasTexasFortifiedHaciendas(actor.owner)=>TexasHaciendaNavalRange,
                _=>Mathf.Max(RangedRange(actor),SiegeRange(actor))
            };
            return range+5;
        }

        private bool HasFirepower(EntityState e)=>e.def.damage>0&&
            (e.def.id!=MexicanHacienda||HasTexasFortifiedHaciendas(e.owner))&&
            (e.def.garrisonAttackLimit<=0||e.def.id==IncaRidgeCitadel||GarrisonFirepowerCount(e)>0);
        private void TryAttack(EntityState e,EntityState target,bool melee)
        {
            if(Time<e.attackReadyAt){e.status="Reloading";return;}
            BreakStealth075(e);
            BlockHealing076(e);
            float windup=WeaponWindup(e,melee);
            e.fulaniLongShot=UsesFulaniLongShot(e,melee,target);
            e.shotMelee=melee;e.attackTarget=target.id;e.fireAt=Time+Mathf.Max(.1f,windup);
            e.attackReadyAt=Time+Mathf.Max(WeaponPeriod(e,melee,target),windup+.1f);e.status="Preparing attack";
            Emit("AttackPrepared",e.owner,e.id,"Attack prepared",0,target.id);
        }
        private void Fire(EntityState e)
        {
            var target=Get(e.attackTarget);if(target==null||!target.Alive||!Observes075(e,target)||target.garrisonedIn!=0||!HasFirepower(e)||!CanAttackTarget(e,target))return;
            bool melee=e.shotMelee&&e.def.meleeDamage>0&&e.def.waterborne==target.def.waterborne;
            bool longShot=!melee&&e.fulaniLongShot;
            float range=melee?1.5f:longShot?RangedRange(e,target):ShortRangedRange(e,target);
            float distance=WeaponDistance(e,target);
            // A target can cross the inner boundary while the weapon is preparing.
            // Abort only this pending shot; the already committed reload stays spent.
            if(distance<(longShot?ShortRangedRange(e,target):MinimumWeaponRange(e,target,melee))){Emit("AttackCancelled",e.owner,e.id,"Target inside minimum range",0,target.id);return;}
            if(distance>range+1)return;
            BlockHealing076(e);
            if(e.def.id is HaudArcher or HaudMarksman)e.revealedUntil=Mathf.Max(Time+6,e.revealedUntil);
            bool navalVolley=TexasMarineNavalTarget(e,target);
            bool caseShot=e.def.id==TexasNapoleonGun&&distance<TexasNapoleonCaseRange;
            bool haciendaVolley=TexasHaciendaNavalTarget(e,target);
            DamageKind kind=navalVolley||haciendaVolley?DamageKind.Siege:melee?DamageKind.Melee:e.def.damageKind;
            float factor=AttackFactor(e,target,includeGarrison:!haciendaVolley);
            float weaponDamage=haciendaVolley?TexasHaciendaNavalDamage:navalVolley?TexasMarineNavalDamage:
                caseShot?TexasNapoleonCaseDamage:longShot?FulaniLongRangeDamage:WeaponBaseDamage(e,melee);
            float damage=weaponDamage*factor;
            float baseDamage=damage;DamageKind baseKind=kind;
            float siege=e.def.siegeDamage*factor*SiegeAttackFactor(e);
            if(target.def.kind==EntityKind.Building&&siege>0){damage=siege;kind=DamageKind.Siege;}
            float multiplier=HitMultiplier(e,target,kind,navalVolley,caseShot);
            damage*=multiplier;
            if(e.def.id==Griot&&!melee)FireGriotIntimidation(e,target,damage);
            else if(kind==DamageKind.Melee&&TexasSaberReady(e,target))
                damage=FireTexasSaber(e,target);
            else if(melee||e.def.projectileSpeed<=0)
            {
                var impact=target.position;
                bool charge=PolishLanceReady(e,target,kind);
                if(charge)damage*=1.4f;
                ApplyDamage(target,damage,kind,e.owner,e.id,contactHit:kind==DamageKind.Melee);
                if(charge)ResolvePolishLance(e,target,impact,damage);
                float area=kind==DamageKind.Melee?MeleeAreaRadius(e):0;
                if(area>0)
                {
                    bool forwardSweep=e.def.id==IncaMaulguard;
                    Vector2 attackDirection=forwardSweep?(impact-e.position).normalized:Vector2.zero;
                    var victims=new List<EntityState>();
                    foreach(var other in Nearby(impact,area))
                        if(other.id!=target.id&&other.garrisonedIn==0&&(other.owner>=0||Guardian(other))&&
                            IsHostileTarget(e.owner,other)&&other.def.kind==EntityKind.Unit&&other.def.waterborne==e.def.waterborne&&
                            (!forwardSweep||Vector2.Dot(attackDirection,(other.position-e.position).normalized)>=.45f))victims.Add(other);
                    foreach(var other in victims)
                    {
                        float bonus=TargetMultiplier(e.def,other.def,true);
                        ApplyDamage(other,baseDamage*bonus*.5f,DamageKind.Melee,e.owner,e.id);
                    }
                    if(victims.Count>0)Emit("MeleeAreaHit",e.owner,e.id,"Nearby enemies struck",victims.Count,target.id,impact);
                }
            }
            else
            {
                bool launched=HasGrenadeLaunchers(e);
                float speed=e.def.projectileSpeed*(launched?1.6f:1);
                float splash=haciendaVolley?2:caseShot?TexasNapoleonCaseSplash:(e.def.id==Humbaraci&&target.def.kind==EntityKind.Building)||
                    (e.def.id==IncaCordThrower&&(target.def.waterborne||target.def.kind==EntityKind.Building))?0:ProjectileSplash(e);
                Projectiles.Add(new ProjectileState{source=e.id,target=target.id,owner=e.owner,start=e.position,end=target.position,
                    firedAt=Time,hitAt=Time+Mathf.Max(.08f,Vector2.Distance(e.position,target.position)/speed),
                    damage=damage,baseDamage=baseDamage,siegeDamage=siege,baseKind=baseKind,splash=splash,kind=kind,
                    launchedGrenade=launched,napoleonCaseShot=caseShot,
                    incendiary=kind==DamageKind.Siege&&target.def.kind==EntityKind.Building&&(HasSiegeArchery(e)||e.def.id==IncaRaft)});
            }
            ObserveTacticShot084(e,target,kind,distance);
            var fired=Emit("Fire",e.owner,e.id,kind.ToString(),damage,target.id);
            fired.hasFireMode=true;fired.fireMelee=baseKind==DamageKind.Melee;e.status="Reloading";
        }
        private float HitMultiplier(EntityState e,EntityState target,DamageKind kind,bool navalVolley,bool caseShot)
        {
            float multiplier=navalVolley?TexasMarineShipBonus:caseShot?TexasNapoleonCaseMultiplier(target.def):
                kind==DamageKind.Melee&&e.def.id==BerberNomad&&P(e.owner)?.technologies.Contains(BerberKings)==true&&
                    (target.def.tags&Tags.Cavalry)!=0?5:TargetMultiplier(e.def,target.def,kind==DamageKind.Melee);
            if(kind==DamageKind.Ranged)
            {
                if(e.def.id==NizamFusilier)multiplier=NizamRangedMultiplier(e,target.def.tags);
                multiplier+=RangedBonusAddition(e,target.def.tags);
            }
            return multiplier;
        }
        private static float TargetMultiplier(EntityDef weapon,EntityDef target,bool melee)
        {
            if(weapon.id==YorubaEsoRider&&melee&&(target.tags&Tags.HeavyInfantry)!=0)return .67f;
            float multiplier=MatchingMultiplier(weapon.bonuses,target.tags);
            if(melee)
                multiplier=Mathf.Max(multiplier,MatchingMultiplier(weapon.meleeBonuses,target.tags));
            else if(target.kind!=EntityKind.Building)
                multiplier=Mathf.Max(multiplier,MatchingMultiplier(weapon.rangedBonuses,target.tags));
            return float.IsNegativeInfinity(multiplier)?1:multiplier;
        }
        private static float MatchingMultiplier(TargetBonus[] bonuses,Tags tags)
        {
            float multiplier=float.NegativeInfinity;
            foreach(var bonus in bonuses)
                if((bonus.tags&tags)!=0)multiplier=Mathf.Max(multiplier,bonus.multiplier);
            return multiplier;
        }

        public void ApplyDamage(EntityState target,float raw,DamageKind kind,int owner,int source=0)
            =>ApplyDamage(target,raw,kind,owner,source,contactHit:false);
        private void ApplyDamage(EntityState target,float raw,DamageKind kind,int owner,int source,bool contactHit)
        {
            if(target==null||!target.Alive||target.garrisonedIn!=0||owner>=0&&(!IsPlayerActive(owner)||!IsHostileTarget(owner,target)))return;
            float resistance=kind==DamageKind.Melee?MeleeResistance(target):kind==DamageKind.Ranged?target.def.rangedResist:target.def.siegeResist;
            if(kind==DamageKind.Ranged&&target.def.id==AmericanRegular&&FederalLine(target))
                resistance+=.01f*Tier(Players[target.owner],10,15,20);
            if(kind==DamageKind.Ranged&&target.shielded&&Time>=target.shieldReadyAt)resistance+=.35f;
            float damage=Mathf.Max(0,raw)*(1-Mathf.Clamp01(resistance));
            if(damage>0)
            {
                BlockHealing076(target);
                if(target.def.id is HaudArcher or HaudMarksman)target.revealedUntil=Mathf.Max(Time+6,target.revealedUntil);
            }
            RevealHitScout075(target,damage);
            ResolveHealthLoss(target,damage,kind.ToString(),owner,source);
            if(!target.Alive||target.garrisonedIn!=0)return;
            if(contactHit&&damage>0)ApplyMeleeSnare(Get(source),target);
            if(target.Worker&&target.orders.Count>0&&target.orders.Peek().kind==OrderKind.Gather)
            {
                EntityState shelter=null;float best=22*22;foreach(var building in Entities)if(building.Alive&&!IsCeremonyPlaza(building.def.id)&&CanUseShelter(target,building)&&building.def.garrison>building.occupants.Count){float distance=(building.position-target.position).sqrMagnitude;if(distance<best){best=distance;shelter=building;}}
                if(shelter!=null){target.orders.Clear();target.path.Clear();target.orders.Enqueue(new UnitOrder(OrderKind.Garrison,shelter.position,shelter.id));}
            }
        }

        private void ResolveHealthLoss(EntityState target,float damage,string reason,int owner,int source)
        {
            Emit("Damage",owner,source,reason,damage,target.id,target.position);
            if(damage<target.hp)target.hp-=damage;
            else if(!TryFieldEvacuation(target,owner)&&!TryDownExplorer(target))
            {
                var rider=Get(source);
                if(rider?.owner==owner)CollectSpoils(rider,target);
                Remove(target,owner);
            }
        }
    }
}
