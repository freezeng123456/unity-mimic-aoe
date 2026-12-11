using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // The river economy has no alternate resource ledger or privileged spawns.
    // Infrastructure, recruitment and targeting all go through human commands.
    public sealed partial class AiWaterEconomy
    {
        private readonly World world;
        private readonly int player;
        private readonly AiResourceContinuity072 continuity;
        private readonly AiNavalOperations navalOperations;
        private readonly AiWaterInvestment084 investment;
        private int surveyor;
        private float patrolAt;
        private int[] idleFishingBoats=Array.Empty<int>();
        private float retireFishingAt;
        public AiWaterEconomy(World world,int player,AiResourceContinuity072 continuity=null)
        {this.world=world;this.player=player;this.continuity=continuity??new AiResourceContinuity072(world,player);navalOperations=new AiNavalOperations(world,player,this.continuity);investment=new AiWaterInvestment084(world,player);}
        public void BindBridgeArmy(AiArmyPlan072 army,AiRevolution071 revolution,AiMedicalSupport076 medical)=>navalOperations.BindBridgeArmy(army,revolution,medical);
        public void ValidateBridgeState()=>navalOperations.ValidateBridgeState();
        internal bool UsesTransportHull(int id)=>navalOperations.UsesTransportHull(id);
        public AiWaterEconomySnapshot CaptureState()=>new AiWaterEconomySnapshot{surveyor=surveyor,patrolAt=patrolAt,
            idleFishingBoats=(int[])idleFishingBoats.Clone(),retireFishingAt=retireFishingAt,
            navalOperations=navalOperations.CaptureState(),allyNavalAttacks=CaptureAllyNavalAttack()};
        public void RestoreState(AiWaterEconomySnapshot state)
        {
            // A surveyor may have died since the last decision; the next normal survey validates it.
            AiSaveValidation.Require(state!=null&&state.surveyor>=0&&AiSaveValidation.Clock(state.patrolAt),"water economy state");
            var idle=state.idleFishingBoats??Array.Empty<int>();
            AiSaveValidation.Require(AiSaveValidation.Clock(state.retireFishingAt)&&(idle.Length==0)==(state.retireFishingAt==0),
                "fishing retirement review");
            var prior=new HashSet<int>();
            foreach(int id in idle)AiSaveValidation.Require(id>0&&prior.Add(id),"fishing retirement vessel");
            idleFishingBoats=(int[])idle.Clone();retireFishingAt=state.retireFishingAt;
            surveyor=state.surveyor;patrolAt=state.patrolAt;navalOperations.RestoreState(state.navalOperations);
            RestoreAllyNavalAttack(state.allyNavalAttacks);
        }
        public Vector2 LandArmyDestination(EntityState unit,Vector2 destination)
        {
            if(!world.Layout.RequiresTransport||unit==null||!unit.Alive||unit.def.waterborne||unit.garrisonedIn!=0)return destination;
            int region=world.Layout.LandRegion(unit.position);
            // Terrain is public knowledge. Being on another island never gives
            // this controller an enemy entity or an unseen target position.
            if(region!=0&&!world.IsWater(destination)&&world.Layout.LandRegion(destination)==region)return destination;
            if((unit.def.tags&Tags.Explorer)!=0)
            {
                Vector2 chosen=unit.position;float farthest=-1;
                for(int p=0;p<world.Layout.LandingSites.Length;p++)
                {
                    foreach(var shore in world.Layout.LandingSites[p])Scout(shore);
                    foreach(var shore in world.Layout.DockSites[p])Scout(shore);
                }
                foreach(var shore in world.Layout.IslandLandingSites)Scout(shore);
                if(farthest>=0)return chosen;
                void Scout(Vector2 shore)
                {
                    if(world.Layout.LandRegion(shore)!=region)return;
                    Vector2 point=SafeRegionPoint(unit,shore-world.Layout.WaterDirection(shore)*6,region,0);
                    float distance=(point-unit.position).sqrMagnitude;
                    if(distance>farthest){farthest=distance;chosen=point;}
                }
            }
            Vector2 rally=unit.position;
            for(int p=0;p<world.Players.Length;p++)
            {
                Vector2 town=world.OpeningTownPosition(p);
                if(world.Layout.LandRegion(town)!=region)continue;
                float direction=p==0?1:-1;rally=town+new Vector2(direction*10,direction*10);break;
            }
            // Leave room for the normal army's formation offsets. A bounded
            // local search avoids launching a disconnected full-map path query.
            return SafeRegionPoint(unit,rally,region,3.75f);
        }
        private Vector2 SafeRegionPoint(EntityState unit,Vector2 center,int region,float margin)
        {
            for(int pass=0;pass<(margin>0?2:1);pass++)
            {
                float radius=unit.def.radius+(pass==0?margin:0);
                for(int ring=0;ring<=8;ring++)for(int y=-ring;y<=ring;y++)for(int x=-ring;x<=ring;x++)
                {
                    if(ring>0&&Mathf.Abs(x)!=ring&&Mathf.Abs(y)!=ring)continue;
                    Vector2 point=center+new Vector2(x,y);
                    if(world.Layout.LandRegion(point)==region&&!world.IsWater(point)&&world.Navigation.IsWalkable(point,radius))return point;
                }
            }
            return unit.position;
        }
        public void Tick(List<EntityState> own,List<EntityState> workers,List<EntityState> visibleEnemies,Cost reserve,bool saving,bool underAttack,List<EntityState> economicThreats=null)
        {
            if(!world.Layout.HasWater||world.Paused||world.IsMatchEnded||!world.IsPlayerActive(player))return;
            var safety=economicThreats??visibleEnemies;
            ReviewAllyNavalAttack(visibleEnemies);
            if(!world.TreatyActive)
            {
                var available=allyNavalAttack==null?own:own.FindAll(e=>!IsAssignedToAllyNavalAttack(e.id));
                navalOperations.Tick(available,visibleEnemies,underAttack);
            }
            AssignFishing(own,safety);
            if(!world.TreatyActive)CommandFleet(own,visibleEnemies);
            if(!underAttack&&TryUseDockWagon(own,safety)){ResetFishingRetirement();return;}
            if(world.Players[player].age<2||saving||underAttack){ResetFishingRetirement();return;}
            var plan=investment.Evaluate(own);var dock=world.Get(plan.dockId);
            if(dock==null)
            {
                ResetFishingRetirement();
                if(plan.survey)SurveyAndBuild(workers,safety,plan.dockPoint,plan.buildDock&&CanSpend(plan.cost,reserve));
                return;
            }
            if(!dock.Complete){ResetFishingRetirement();return;}
            if(plan.nextShip==""&&TryInvestInFishTrap(dock,own,safety,reserve)){ResetFishingRetirement();return;}
            if(dock.queue.Count>0){ResetFishingRetirement();return;}
            string next=plan.nextShip;
            bool inca=world.Players[player].civilization==World.Inca;
            var fishing=world.FishingShipDefinition(player);
            if(inca&&next==fishing?.id&&investment.FishingFleetSize()>0&&
                world.UnitCountIncludingProduction(player,World.IncaRaft)==0&&
                world.ProductionReason(player,dock,World.IncaRaft)==""&&
                CanSpend(world.UnitCost(player,world.Rules.Entity(World.IncaRaft)),reserve))
                next=World.IncaRaft;
            if(next==""&&inca&&
                world.UnitCountIncludingProduction(player,World.IncaRaft)>=2&&
                world.ProductionReason(player,dock,World.IncaReedWeave,true)==""&&
                CanSpend(world.ResearchCost(world.Rules.Tech(World.IncaReedWeave),player),reserve))
            {
                ResetFishingRetirement();
                Send(new GameCommand{kind=CommandKind.Research,actors=new[]{dock.id},item=World.IncaReedWeave});
                return;
            }
            if(next==""){ResetFishingRetirement();return;}
            var ship=world.Rules.Entity(next);
            var reason=world.ProductionReason(player,dock,next);
            var cost=world.UnitCost(player,ship);
            if(!CanSpend(cost,reserve)){ResetFishingRetirement();return;}
            if(reason==World.NeedMoreHousing&&plan.fish==null&&!ship.fishingBoat&&world.TeamAgeBudgetAllows(player,cost))
            {
                if(!TryReleaseFishingPopulation(dock,ship,own,safety,reserve))return;
            }
            else
            {
                ResetFishingRetirement();
                if(reason!="")return;
            }
            var gatheringSite=plan.fish??plan.whale;
            if(next==fishing?.id&&gatheringSite!=null)Send(new GameCommand{kind=CommandKind.Rally,actors=new[]{dock.id},target=gatheringSite.id});
            Send(new GameCommand{kind=CommandKind.Train,actors=new[]{dock.id},item=next});
        }

        private void ResetFishingRetirement()
        {
            idleFishingBoats=Array.Empty<int>();
            retireFishingAt=0;
        }

        private bool TryReleaseFishingPopulation(EntityState dock,EntityDef ship,List<EntityState> own,List<EntityState> threats,Cost reserve)
        {
            var p=world.Players[player];
            if(p.populationCap<world.Rules.populationLimit)
            {ResetFishingRetirement();return false;}
            int needed=p.usedPopulation+p.reservedPopulation+world.PopulationCost(player,ship)-world.Rules.populationLimit;
            if(needed<=0){ResetFishingRetirement();return false;}
            var boats=own.FindAll(e=>World.DedicatedFishingBoat(e)&&World.CanDisbandUnit(e,player)&&e.orders.Count==0&&
                !e.hold&&!IsAssignedToAllyNavalAttack(e.id)&&investment.PointSafe(e.position,threats));
            boats.Sort((a,b)=>{
                int health=(a.hp/world.MaxHp(a)).CompareTo(b.hp/world.MaxHp(b));
                return health==0?a.id.CompareTo(b.id):health;
            });
            var release=new List<int>();
            foreach(var boat in boats)
            {
                if(needed<=0)break;
                int seats=world.PopulationCost(player,boat.def);
                if(seats<=0)continue;
                release.Add(boat.id);
                needed-=seats;
            }
            if(needed>0){ResetFishingRetirement();return false;}
            // Give a charted fishery or a working trap project priority over retirement.
            if(own.Exists(e=>e.Alive&&e.def.fishingBoat&&e.orders.Count>0&&
                (e.orders.Peek().kind==OrderKind.SurveyResource||e.orders.Peek().kind==OrderKind.Build&&
                    world.Get(e.orders.Peek().target)?.def.id==World.FishTrap))||
                TrySurveyChartedFish(boats,threats)||TryInvestInFishTrap(dock,own,threats,reserve))
            {ResetFishingRetirement();return false;}
            if(release.Count!=idleFishingBoats.Length||!release.TrueForAll(id=>Array.IndexOf(idleFishingBoats,id)>=0))
            {
                idleFishingBoats=release.ToArray();retireFishingAt=world.Time+45;
                return false;
            }
            if(world.Time<retireFishingAt)return false;
            var result=Send(new GameCommand{kind=CommandKind.Disband,actors=idleFishingBoats});
            ResetFishingRetirement();
            return result.accepted;
        }

        private bool TrySurveyChartedFish(List<EntityState> boats,List<EntityState> threats)
        {
            var sites=new List<ResourceSighting>();
            foreach(var site in world.ResourcesLastSeenBy(player))if(site.definition=="fish")sites.Add(site);
            foreach(var boat in boats)
            {
                sites.Sort((a,b)=>{
                    int distance=(a.position-boat.position).sqrMagnitude.CompareTo((b.position-boat.position).sqrMagnitude);
                    return distance==0?a.id.CompareTo(b.id):distance;
                });
                for(int i=0;i<Math.Min(3,sites.Count);i++)
                {
                    var site=sites[i];
                    if(!investment.WaterRouteSafe(boat,site.position,threats))continue;
                    if(Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},
                        order=OrderKind.SurveyResource,target=site.id}).accepted)return true;
                }
            }
            return false;
        }
        public Cost Forecast(List<EntityState> own,bool saving)
        {
            if(!world.Layout.HasWater||world.Players[player].age<2||saving)return new Cost();
            return investment.Evaluate(own).cost;
        }
        private bool TryUseDockWagon(List<EntityState> own,List<EntityState> threats)
        {
            var wagon=own.Find(e=>e.Alive&&e.Complete&&e.def.id==World.DockWagon&&e.garrisonedIn==0);
            if(wagon==null||own.Exists(e=>e.Alive&&e.def.id=="dock"))return false;
            if(wagon.orders.Count>0&&wagon.orders.Peek().kind==OrderKind.DeployDock)return true;
            var routes=new AiGatherRoutes074(world,player,threats);
            foreach(var site in world.Layout.DockSites[player])
            {
                if(world.DockPlacementReason(site)!=""||!routes.PointSafe(site))continue;
                if(world.Fog.At(player,site)==VisibilityState.Visible)
                {
                    if(world.DockWagonDeploymentReason(player,site,wagon.id)!="")continue;
                    return Send(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item="dock",point=site}).accepted;
                }
                Vector2 survey=world.Navigation.NearestWalkable(site-world.DockWaterDirection(site)*4,wagon.def.radius);
                if(!routes.OrdinaryPathSafe(wagon,survey))continue;
                if(wagon.orders.Count>0&&wagon.orders.Peek().kind==OrderKind.Move&&
                    (wagon.orders.Peek().point-survey).sqrMagnitude<1)return true;
                return Send(new GameCommand{kind=CommandKind.Order,actors=new[]{wagon.id},point=survey,order=OrderKind.Move}).accepted;
            }
            return false;
        }

        private void SurveyAndBuild(List<EntityState> workers,List<EntityState> visible,Vector2 site,bool build)
        {
            // Public terrain is known; occupants and construction authority still
            // require current vision. A settler must physically survey the bank.
            EntityState worker=world.Get(surveyor);
            if(worker==null||!worker.Alive||worker.owner!=player||worker.garrisonedIn!=0||!worker.Worker||worker.def.waterborne)worker=null;
            if(worker!=null&&!AiResourceContinuity072.Safe(world,player,worker.position,visible))
            {
                if(worker.orders.Count==1&&worker.orders.Peek().kind==OrderKind.Move)
                    Send(new GameCommand{kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Stop});
                surveyor=0;return;
            }
            var sites=new[]{site};
            if(worker==null)
            {
                float best=float.MaxValue;
                foreach(var candidate in workers)
                {
                    if(!AiCivilizationEconomy.CanReassign(candidate)||!AiResourceContinuity072.Safe(world,player,candidate.position,visible))continue;
                    float d=(candidate.position-sites[0]).sqrMagnitude;
                    if(d<best){best=d;worker=candidate;}
                }
                if(worker==null)return;surveyor=worker.id;
            }
            foreach(var point in sites)
            {
                if(world.DockPlacementReason(point)!=""||!AiResourceContinuity072.Safe(world,player,point,visible))continue;
                if(world.Fog.At(player,point)!=VisibilityState.Visible)
                {
                    Vector2 survey=world.Navigation.NearestWalkable(point-world.DockWaterDirection(point)*4,worker.def.radius);
                    // A Move command uses the ordinary physical route. Check
                    // that route against current weapons rather than assuming
                    // an alternate safe route would become the commanded one.
                    var path=world.Navigation.FindPath(worker.position,survey,worker.def.radius);
                    bool safe=path.Count>=2&&(path[path.Count-1]-survey).sqrMagnitude<.01f;
                    for(int i=1;i<path.Count&&safe;i++)safe=AiResourceContinuity072.SegmentSafe(world,player,path[i-1],path[i],visible);
                    if(!safe)
                    {
                        if(worker.orders.Count==1&&worker.orders.Peek().kind==OrderKind.Move)
                            Send(new GameCommand{kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Stop});
                        continue;
                    }
                    if(worker.orders.Count==0||worker.orders.Peek().kind==OrderKind.Gather||worker.orders.Peek().kind==OrderKind.Move&&(worker.orders.Peek().point-survey).sqrMagnitude>1)
                        Send(new GameCommand{kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Move,point=survey});
                    return;
                }
                if(!build)return;
                if(world.CanBuild(player,"dock",point)!="")continue;
                if(!AiResourceContinuity072.TryConstructionWorker(world,player,world.Rules.Entity("dock"),point,
                    new List<EntityState>{worker},visible,out _))continue;
                if(Send(new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},item="dock",point=point}).accepted)surveyor=0;
                return;
            }
        }
        private void AssignFishing(List<EntityState> own,List<EntityState> enemies)
        {
            foreach(var boat in own)
            {
                if(!boat.Alive||!boat.def.fishingBoat||IsAssignedToAllyNavalAttack(boat.id)||World.IsSteamer(boat.def.id)||boat.def.id==World.FederalSloop||boat.def.id==World.IncaRaft&&!world.TreatyActive||boat.def.transportShip&&
                    (boat.occupants.Count>0||navalOperations.UsesTransportHull(boat.id)||boat.orders.Count>0&&
                        (boat.orders.Peek().kind==OrderKind.TransportBerth||boat.orders.Peek().kind==OrderKind.Disembark)))continue;
                AssignFishingUnit(boat,own,enemies);
            }
        }

        private bool TryInvestInFishTrap(EntityState dock,List<EntityState> own,List<EntityState> threats,Cost reserve)
        {
            var definition=world.Rules.Entity(World.FishTrap);
            if(definition==null)return false;
            var trap=own.Find(e=>e.Alive&&e.def.id==World.FishTrap);
            if(trap?.Complete==true)return false;
            var boats=own.FindAll(e=>e.Alive&&e.orders.Count==0&&!e.hold&&e.occupants.Count==0&&
                !IsAssignedToAllyNavalAttack(e.id)&&!navalOperations.UsesTransportHull(e.id)&&
                world.CanConstruct(e,World.FishTrap)&&investment.PointSafe(e.position,threats));
            if(boats.Count==0)return false;
            if(trap!=null)
            {
                if(!investment.PointSafe(trap.position,threats))return false;
                foreach(var boat in boats)
                    if(investment.WaterRouteSafe(boat,world.WorkPoint(trap,boat),threats)&&
                        Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Build,actors=new[]{boat.id},target=trap.id}).accepted)
                        return true;
                return false;
            }
            if(!CanSpend(world.EntityCost(player,definition),reserve))return false;
            var facing=world.DockWaterDirection(dock.position);
            if(facing.sqrMagnitude<.5f)return false;
            var bank=new Vector2(-facing.y,facing.x);
            for(int side=-1;side<=1;side+=2)
                for(int along=5;along<=10;along++)
                    for(int outward=4;outward<=8;outward++)
                    {
                        var point=world.BuildPoint(player,World.FishTrap,dock.position+bank*(side*along)+facing*outward);
                        if(world.CanBuild(player,World.FishTrap,point)!=""||!investment.PointSafe(point,threats))continue;
                        var model=new EntityState{def=definition,position=point};
                        foreach(var boat in boats)
                            if(investment.WaterRouteSafe(boat,world.WorkPoint(model,boat),threats)&&
                                Send(new GameCommand{kind=CommandKind.Build,actors=new[]{boat.id},item=World.FishTrap,point=point}).accepted)
                                return true;
                    }
            return false;
        }

        private bool AssignFishingUnit(EntityState boat,List<EntityState> own,List<EntityState> enemies)
        {
            var order=boat.orders.Count>0?boat.orders.Peek():null;
            if(order?.kind==OrderKind.Build&&world.Get(order.target) is EntityState trap&&trap.Alive&&trap.def.id==World.FishTrap)
            {
                if(investment.WaterRouteSafe(boat,world.WorkPoint(trap,boat),enemies))return true;
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.Stop});
            }
            bool gathering=order?.kind==OrderKind.Gather;
            var current=gathering?world.Get(boat.orders.Peek().target):null;
            if(current!=null&&investment.FishingRouteSafe(boat,current,enemies))return true;
            var fish=world.Players[player].resources.coin<150?investment.NearestWhale(boat,enemies):null;
            fish??=investment.NearestFish(boat,enemies,out _,out _);
            fish??=investment.NearestWhale(boat,enemies);
            if(fish!=null)
                return Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.Gather,target=fish.id}).accepted;
            if(!gathering&&!Threatened(boat.position,enemies))return false;
            RetreatFishingBoat(boat,own,enemies);
            return true;
        }

        private bool Threatened(Vector2 point,List<EntityState> enemies)
        {
            foreach(var enemy in enemies)
                if(world.IsVisible(player,enemy)&&enemy.Military&&enemy.def.damage>0&&(enemy.def.waterborne||!world.IsMeleeMode(enemy)&&world.RangedRange(enemy)>2)&&
                    (enemy.position-point).sqrMagnitude<Mathf.Pow(Mathf.Max(8,world.RangedRange(enemy)+4),2))return true;
            return false;
        }

        private void RetreatFishingBoat(EntityState boat,List<EntityState> own,List<EntityState> enemies)
        {
            Vector2 goal=Vector2.zero;float best=float.MaxValue;
            var candidates=new List<Vector2>(world.Layout.PatrolPoints);
            foreach(var dock in own)
                if(dock.Alive&&dock.Complete&&dock.def.id=="dock")
                {
                    var direction=world.DockWaterDirection(dock.position);
                    if(direction!=Vector2.zero)candidates.Add(dock.position+direction*(World.DockQuayLength+boat.def.radius+1.5f));
                }
            foreach(var candidate in candidates)
            {
                if(Threatened(candidate,enemies)||!investment.EscapeWaterRouteSafe(boat,candidate,enemies))continue;
                float distance=(candidate-boat.position).sqrMagnitude;if(distance<best){goal=candidate;best=distance;}
            }
            if(best==float.MaxValue)
            {
                if(boat.orders.Count>0)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.Stop});
                return;
            }
            if(boat.orders.Count==0||boat.orders.Peek().kind!=OrderKind.Move||(boat.orders.Peek().point-goal).sqrMagnitude>1)
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.Move,point=goal});
        }
        private void CommandFleet(List<EntityState> own,List<EntityState> enemies)
        {
            if(world.Time<patrolAt)return;patrolAt=world.Time+5;
            foreach(var boat in own)
            {
                if(!boat.Alive||!boat.def.waterborne||!boat.Military||IsAssignedToAllyNavalAttack(boat.id))continue;
                bool trainingTransport=World.IsTrainingTransport(boat.def.id);
                bool armedTransport=trainingTransport||World.IsIronclad(boat.def.id)||boat.def.id==World.FederalSloop;
                if(boat.def.transportShip&&(!armedTransport||boat.occupants.Count>0||navalOperations.UsesTransportHull(boat.id)||
                    boat.orders.Count>0&&boat.orders.Peek().kind is OrderKind.TransportBerth or OrderKind.Disembark))continue;
                if(World.IsTrainingTransportRecruiting(boat))
                {
                    var head=boat.queue[0];
                    if(head.elapsed>=head.duration&&!world.FindSpawnPositions(boat,head.count,world.Rules.Entity(head.item),out _))
                        Send(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{boat.id},index=0});
                    continue;
                }
                if(World.IsGalleassRamming(boat)||boat.orders.Count>0&&boat.orders.Peek().kind==OrderKind.DockRepair)continue;
                if(boat.hp<world.MaxHp(boat)*.45f&&AiResourceContinuity072.MayRepair(world,player,boat))
                {
                    var repairDock=own.Find(e=>e.Alive&&e.Complete&&e.def.id=="dock"&&!Threatened(e.position,enemies));
                    if(repairDock!=null&&Send(new GameCommand{kind=CommandKind.DockRepair,actors=new[]{boat.id},target=repairDock.id}).accepted)
                    {
                        if(world.CanUseFullSteam(player,boat)&&Threatened(boat.position,enemies))
                            Send(new GameCommand{kind=CommandKind.FullSteam,actors=new[]{boat.id}});
                        continue;
                    }
                }
                if(boat.def.id==World.Galleass&&TryGalleassAbility(boat,enemies))continue;
                if(World.IsIronclad(boat.def.id)&&TryIroncladBombardment(boat,enemies))continue;
                if(boat.def.id==World.FederalSloop&&world.SloopBroadsideReason(player,boat)=="")
                {
                    var victim=enemies.Find(enemy=>world.SloopBroadsideTargetReason(player,boat,enemy)=="");
                    if(victim!=null&&Send(new GameCommand{kind=CommandKind.SloopBroadside,actors=new[]{boat.id},target=victim.id}).accepted)
                        continue;
                }
                if(trainingTransport&&boat.orders.Count==0&&!enemies.Exists(enemy=>enemy.def.damage>0&&
                    world.CanAttackTarget(enemy,boat)&&world.EdgeDistance(enemy,boat)<=world.RangedRange(enemy)+2)&&
                    world.FindSpawnPositions(boat,1,world.Rules.Entity("pike"),out _))continue;
                EntityState target=null;float best=float.MaxValue;
                foreach(var enemy in enemies)
                {
                    if(!world.IsVisible(player,enemy)||enemy.def.kind==EntityKind.Resource)continue;
                    // Only bombard banks in reach of navigable water. Inland
                    // enemies remain the land army's responsibility.
                    Vector2 water=world.NavigationFor(boat).NearestWalkable(enemy.position,boat.def.radius);
                    if(!world.IsWater(water)||Vector2.Distance(water,enemy.position)>world.RangedRange(boat)+enemy.def.radius)continue;
                    float distance=(enemy.position-boat.position).sqrMagnitude;
                    if(distance<best){best=distance;target=enemy;}
                }
                if(target!=null)
                {
                    if(boat.orders.Count==0||boat.orders.Peek().kind!=OrderKind.Attack||boat.orders.Peek().target!=target.id)
                        Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.Attack,target=target.id});
                }
                else if((boat.def.id is World.IncaRaft or World.FederalSloop)&&AssignFishingUnit(boat,own,enemies))continue;
                else if(boat.orders.Count==0)
                {
                    // Follow authored channel points, including branch heads
                    // and river mouths, without projecting patrols onto land.
                    Vector2 patrol=boat.position;float farthest=-1;
                    foreach(var candidate in world.Layout.PatrolPoints)
                    {
                        if(!world.NavigationFor(boat).IsWalkable(candidate,boat.def.radius))continue;
                        float distance=(candidate-boat.position).sqrMagnitude;
                        if(distance>farthest){farthest=distance;patrol=candidate;}
                    }
                    if(farthest>4)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{boat.id},order=OrderKind.AttackMove,point=patrol});
                }
            }
        }
        private bool TryIroncladBombardment(EntityState ship,List<EntityState> enemies)
        {
            if(world.IroncladBombardReason(player,ship)!="")return false;
            EntityState aim=null;
            foreach(var target in enemies)
            {
                if(target.def.id=="dock"||world.IroncladBombardTargetReason(player,ship,target)!="")continue;
                if(aim==null||target.def.hp>aim.def.hp)aim=target;
            }
            return aim!=null&&Send(new GameCommand{kind=CommandKind.IroncladBombardment,
                actors=new[]{ship.id},target=aim.id}).accepted;
        }

        private bool TryGalleassAbility(EntityState ship,List<EntityState> enemies)
        {
            float range=world.GalleassRoundelRange(player);
            int nearbyShips=0;
            EntityState ramTarget=null;
            foreach(var enemy in enemies)
            {
                if(!enemy.Alive||!enemy.def.waterborne||!world.IsVisible(player,enemy))continue;
                if((enemy.position-ship.position).sqrMagnitude<=range*range)nearbyShips++;
                if(enemy.def.damage>0&&world.EdgeDistance(ship,enemy)<=6&&
                    (ramTarget==null||world.EdgeDistance(ship,enemy)<world.EdgeDistance(ship,ramTarget)))
                    ramTarget=enemy;
            }
            if(nearbyShips>=2&&world.GalleassAbilityReason(player,ship,true)==""&&
                Send(new GameCommand{kind=CommandKind.GalleassRoundel,actors=new[]{ship.id}}).accepted)return true;
            return ramTarget!=null&&world.GalleassRamTargetReason(player,ship,ramTarget)==""&&
                Send(new GameCommand{kind=CommandKind.GalleassRam,actors=new[]{ship.id},target=ramTarget.id}).accepted;
        }
        private bool CanSpend(Cost cost,Cost reserve)
        {
            if(!world.CanAfford(player,cost))return false;
            return AiResourceContinuity072.CanSpend(world,player,cost,continuity.EnsureProtectedReserve(reserve));
        }
        private CommandResult Send(GameCommand command)
        {command.player=player;var result=world.Issue(command);if(result.accepted)continuity.InvalidateSourceSurvey();return result;}
    }
}
