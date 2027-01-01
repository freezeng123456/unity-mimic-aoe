using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public enum AiArmyPhase072 { Muster, March, Defend }
    [Serializable] public sealed class AiArmyPlan072Snapshot
    {
        public int schema=1,initialWaveSize,anchor,stageNavigationVersion=-1,stageSearchCursor;
        public AiArmyPhase072 phase;
        public bool hasStage,tradeRelief;
        public float reviewAt;
        public Vector2 stage,lastHome,destination;
        public int[] wave=Array.Empty<int>(),guards=Array.Empty<int>();
        public AllyTacticSnapshot[] allyTactics=Array.Empty<AllyTacticSnapshot>();
        public AllyStrategy allyStrategy;
        public int siegeBreachTarget;
        public float siegeBreachUntil;
        public int[] siegeBreachParty=Array.Empty<int>();
    }

    // Plans owned cohorts. Every movement, rally and shot still goes through
    // the ordinary command authority and the world's existing navigation.
    public sealed partial class AiArmyPlan072
    {
        readonly World world;readonly int player;readonly AiDifficultyProfile difficulty;
        readonly List<int> wave=new List<int>(),guards=new List<int>();
        AiArmyPhase072 phase;int initialWaveSize,anchor,stageNavigationVersion=-1;
        bool hasStage,tradeRelief;float reviewAt;Vector2 stage,lastHome,destination;int stageSearchCursor;
        const int StagePositions=65,StageCandidates=StagePositions*2,StagePathBudget=6;
        public AiArmyPlan072(World world,int player,AiDifficultyProfile difficulty)
        {this.world=world??throw new ArgumentNullException(nameof(world));this.player=player;this.difficulty=difficulty??throw new ArgumentNullException(nameof(difficulty));}
        private Func<int,bool> transportOwns;
        public void BindTransport(Func<int,bool> owns)=>transportOwns=owns;
        internal bool TransportOwns(int id)=>transportOwns!=null&&transportOwns(id);
        bool HasTransportWave=>wave.Exists(TransportOwns);
        bool HasMarchingStrength=>wave.Count>=Math.Max(3,Math.Min(initialWaveSize,RequiredMuster(world.Players[player].age)*2)/2);
        bool Regicide=>world.MapObjective.mode==World.RegicideMode;
        bool UsesLocalDefense=>!world.HasScenario&&(world.MapObjective.mode=="elimination"||
            world.IndependenceActive||World.IsTreatyMode(world.MapObjective.mode));
        bool ManagesFortressFormations=>UsesLocalDefense&&world.Players[player].age>=3;
        const int OpposingCompanySize=6;
        EntityState OwnRegent=>Regicide?world.Regent(player):null;
        internal static int RequiredMuster(int age)=>age<=2?6:age==3?10:14;
        internal AllyStrategy Strategy { get; set; }
        internal AllyStrategy ActiveStrategy=>world.Players[player].age>=2?Strategy:AllyStrategy.Balanced;
        public AiArmyPhase072 Phase=>phase;
        public Vector2 Destination=>destination;
        public Vector2 RallyPoint=>hasStage?stage:Home;
        public int[] WaveMembers=>wave.ToArray();
        public int[] GuardMembers=>guards.ToArray();
        public Vector2 Home
        {
            get
            {
                EntityState town=null;
                foreach(var e in world.Entities)
                {
                    if(!e.Alive||e.owner!=player||e.garrisonedIn!=0||e.def.waterborne)continue;
                    if(e.def.id=="town"&&(town==null||e.Complete&&!town.Complete||e.Complete==town.Complete&&e.id<town.id))town=e;
                }
                // A Town always owns the home anchor, even under visible fire.
                // Only its absence needs the more expensive rescue safety scan.
                if(town!=null)return town.position;
                EntityState rescue=null;float nearest=float.MaxValue;
                var opening=world.OpeningTownPosition(player);
                foreach(var e in world.Entities)
                {
                    if(!e.Alive||e.owner!=player||e.garrisonedIn!=0||e.def.waterborne)continue;
                    if(!e.Worker&&e.def.id!="factory"&&e.def.id!="farm"&&e.def.id!="estate")continue;
                    bool unsafePoint=false;
                    foreach(var enemy in world.Entities)if(DangerAt(enemy,e.position)){unsafePoint=true;break;}
                    if(unsafePoint)continue;float distance=(e.position-opening).sqrMagnitude;
                    if(distance<nearest){nearest=distance;rescue=e;}
                }
                return rescue?.position??opening;
            }
        }
        // Owned scouts remain outside soldiers/waves below. An observed enemy
        // scout with a real weapon can nevertheless require economic defense.
        bool IsActiveRival(EntityState enemy)=>world.AreEnemies(player,enemy.owner)&&world.IsPlayerActive(enemy.owner);
        bool IsThreat(EntityState enemy)=>enemy.Alive&&IsActiveRival(enemy)&&(enemy.Military||enemy.Scout||enemy.def.healer)&&
            (enemy.def.tags&Tags.Explorer)==0&&(enemy.def.damage>0||enemy.def.meleeDamage>0||enemy.def.siegeDamage>0)&&world.IsVisible(player,enemy);
        bool IsArmedBuilding(EntityState enemy)=>enemy.Alive&&enemy.Complete&&enemy.def.kind==EntityKind.Building&&
            IsActiveRival(enemy)&&(enemy.def.damage>0||enemy.def.siegeDamage>0)&&world.IsVisible(player,enemy);
        bool DangerAt(EntityState enemy,Vector2 point)
        {
            if(world.TreatyActive)return false;
            if(IsArmedBuilding(enemy))return world.BuildingFootprintDistance(enemy.def,enemy.position,point)<world.RangedRange(enemy)+6;
            if(enemy.def.waterborne)return IsThreat(enemy)&&(enemy.position-point).sqrMagnitude<Mathf.Pow(world.RangedRange(enemy)+2,2);
            return IsThreat(enemy)&&(enemy.position-point).sqrMagnitude<Mathf.Pow(Mathf.Max(18,world.RangedRange(enemy)+8),2);
        }
        public bool HasImmediateThreat(List<EntityState> own,List<EntityState> visibleEnemies)
            =>HasImmediateThreat(own,visibleEnemies,out _);

        public bool HasImmediateThreat(List<EntityState> own,List<EntityState> visibleEnemies,out int opposingFormation)
        {
            opposingFormation=0;
            if(world.TreatyActive)return false;
            var threat=ChooseThreat(own,visibleEnemies,out _,out bool coreThreat);
            if(ManagesFortressFormations&&threat!=null&&!threat.def.waterborne)
                opposingFormation=CountLandFormation(threat,visibleEnemies);
            return RequiresRecall(threat,coreThreat,opposingFormation);
        }
        bool RequiresRecall(EntityState threat,bool coreThreat,int opposingFormation)=>threat!=null&&
            (!UsesLocalDefense||!threat.def.waterborne&&(coreThreat||
                phase!=AiArmyPhase072.March&&opposingFormation<OpposingCompanySize));

        int CountLandFormation(EntityState threat,List<EntityState> enemies)
        {
            int count=0;
            foreach(var enemy in enemies)
                if(!enemy.def.waterborne&&(enemy.position-threat.position).sqrMagnitude<=22*22&&IsThreat(enemy))count++;
            return count;
        }
        bool InWeaponRange(EntityState attacker,EntityState target)
        {
            float edge=world.EdgeDistance(attacker,target);
            return edge>=attacker.def.minRange&&edge<=world.WeaponRange(attacker,target)+.1f;
        }
        internal static float RegentThreatReach(World world,EntityState regent,EntityState enemy)
        {
            float weapon=world.WeaponRange(enemy)+.1f;
            if(enemy.def.kind==EntityKind.Building)return weapon;
            float reach=Mathf.Max(14,weapon+6);
            float edge=world.EdgeDistance(regent,enemy);
            if(!world.Layout.HasWater||enemy.def.waterborne||edge<=weapon||edge>=reach)return reach;
            // A shore or bridge detour matters only for an attacker that must close distance.
            var navigation=world.Navigation;
            if(navigation.ClearLine(enemy.position,regent.position,enemy.def.radius))return reach;
            if(world.Layout.LandRegion(enemy.position)!=world.Layout.LandRegion(regent.position))return weapon;
            var path=navigation.FindPath(enemy.position,regent.position,enemy.def.radius);
            if(path.Count<2||(path[path.Count-1]-regent.position).sqrMagnitude>1)return weapon;
            float distance=0;for(int i=1;i<path.Count;i++)distance+=Vector2.Distance(path[i-1],path[i]);
            return distance<=reach+enemy.def.radius+regent.def.radius?reach:weapon;
        }
        bool ThreatensRegent(EntityState regent,EntityState enemy)=>regent?.Alive==true&&regent.garrisonedIn==0&&enemy.Complete&&
            IsActiveRival(enemy)&&world.IsVisible(player,enemy)&&world.CanAttackTarget(enemy,regent)&&
            world.EdgeDistance(regent,enemy)<RegentThreatReach(world,regent,enemy);
        EntityState ChooseThreat(List<EntityState> own,List<EntityState> enemies,out bool protectsRegent,out bool coreThreat,
            Predicate<EntityState> canIntercept=null)
        {
            protectsRegent=false;coreThreat=false;
            EntityState chosen=null;float best=float.MaxValue;
            var regent=OwnRegent;
            if(regent?.Alive==true&&regent.garrisonedIn==0)
            {
                foreach(var enemy in enemies)
                {
                    if(!ThreatensRegent(regent,enemy))continue;
                    float edge=world.EdgeDistance(regent,enemy);
                    if(edge>=best||canIntercept!=null&&!canIntercept(enemy))continue;
                    chosen=enemy;best=edge;
                }
                if(chosen!=null){protectsRegent=true;coreThreat=true;return chosen;}
            }
            Vector2 home=Home;
            foreach(var enemy in enemies)
            {
                bool building=IsArmedBuilding(enemy);if(!building&&!IsThreat(enemy))continue;
                foreach(var asset in own)
                {
                    if(!asset.Alive||asset.owner!=player||asset.garrisonedIn!=0||asset.def.waterborne||
                        !asset.Worker&&asset.def.kind!=EntityKind.Building&&asset.def.id!=World.HausaZebu)continue;
                    float distance=(enemy.position-asset.position).sqrMagnitude;
                    float reach=asset.def.id=="town"?34:Mathf.Max(18,world.RangedRange(enemy)+8);
                    // Static weapons and ships can pressure land only from
                    // their firing envelope. Terrain cannot connect two islands.
                    if(!world.CanAttackTarget(enemy,asset))continue;
                    if(building||enemy.def.waterborne||world.Layout.RequiresTransport&&
                        world.Layout.LandRegion(enemy.position)!=world.Layout.LandRegion(asset.position))
                    {if(!InWeaponRange(enemy,asset))continue;}
                    else if(distance>=reach*reach)continue;
                    bool core=!enemy.def.waterborne&&(asset.def.id=="town"||building&&asset.Worker||
                        asset.def.id!="dock"&&(asset.position-home).sqrMagnitude<=25*25);
                    float score=distance+(asset.def.id=="town"?-300:asset.Worker?-100:0)+(core?0:10000);
                    if((score<best||score==best&&(chosen==null||enemy.id<chosen.id))&&(canIntercept==null||canIntercept(enemy)))
                    {best=score;chosen=enemy;coreThreat=core;}
                }
            }
            return chosen;
        }
        public AiArmyPlan072Snapshot CaptureState()=>new AiArmyPlan072Snapshot
        {phase=phase,initialWaveSize=initialWaveSize,anchor=anchor,hasStage=hasStage,tradeRelief=tradeRelief,stage=stage,lastHome=lastHome,
            destination=destination,stageNavigationVersion=stageNavigationVersion,stageSearchCursor=stageSearchCursor,reviewAt=reviewAt,wave=wave.ToArray(),guards=guards.ToArray(),
            allyTactics=CaptureAllyTactic(),allyStrategy=Strategy,siegeBreachTarget=siegeBreachTarget,
            siegeBreachUntil=siegeBreachUntil,siegeBreachParty=siegeBreachParty.ToArray()};
        public void RestoreState(AiArmyPlan072Snapshot state)
        {
            // Older saves have no cohort plan. They resume a deterministic fresh
            // muster rather than guessing expedition members from hidden targets.
            if(state==null)
            {
                phase=AiArmyPhase072.Muster;initialWaveSize=anchor=stageSearchCursor=0;hasStage=tradeRelief=false;reviewAt=0;
                stage=lastHome=destination=Vector2.zero;stageNavigationVersion=-1;wave.Clear();guards.Clear();allyTactic=null;
                Strategy=AllyStrategy.Balanced;ClearSiegeBreach();return;
            }
            AiSaveValidation.Require(state.schema==1&&Enum.IsDefined(typeof(AiArmyPhase072),state.phase)&&
                state.initialWaveSize>=0&&state.initialWaveSize<=world.Rules.populationLimit&&state.anchor>=0&&state.stageNavigationVersion>=-1&&
                state.stageSearchCursor>=0&&state.stageSearchCursor<StageCandidates&&
                AiSaveValidation.Clock(state.reviewAt)&&state.reviewAt<=world.Time+difficulty.ArmySeconds+MatchSimulation.StepSeconds+.01f&&
                InMap(state.stage)&&InMap(state.lastHome)&&InMap(state.destination)&&
                state.wave!=null&&state.guards!=null&&state.wave.Length+state.guards.Length<=world.Rules.populationLimit,"army plan state");
            var seen=new HashSet<int>();
            foreach(var group in new[]{state.wave,state.guards})foreach(int id in group)
            {
                var e=world.Get(id);AiSaveValidation.Require(id>0&&seen.Add(id)&&e!=null&&e!=OwnRegent&&e.owner==player&&e.Military&&
                    !e.def.waterborne&&(e.def.tags&Tags.Explorer)==0,"army cohort member");
            }
            AiSaveValidation.Require(state.phase!=AiArmyPhase072.March||state.initialWaveSize>=3,"march without a committed wave");
            AiSaveValidation.Require(state.phase!=AiArmyPhase072.Muster||state.wave.Length==0&&state.guards.Length==0&&state.initialWaveSize==0,"muster with committed members");
            AiSaveValidation.Require(!state.tradeRelief||state.phase==AiArmyPhase072.March&&world.MapObjective.mode==World.TradeMonopolyMode,"trade relief without a trade march");
            AiSaveValidation.Require(!state.hasStage||state.stageSearchCursor==0,"selected stage with deferred search");
            AiSaveValidation.Require(Enum.IsDefined(typeof(AllyStrategy),state.allyStrategy)&&
                (state.allyStrategy==AllyStrategy.Balanced||world.SupportsAiDiplomacy),"ally strategy");
            var savedAnchor=world.Get(state.anchor);AiSaveValidation.Require(state.anchor==0||savedAnchor!=null&&savedAnchor.owner==player&&savedAnchor.def.id=="town","army anchor");
            phase=state.phase;initialWaveSize=state.initialWaveSize;anchor=state.anchor;hasStage=state.hasStage;tradeRelief=state.tradeRelief;stage=state.stage;
            lastHome=state.lastHome;destination=state.destination;stageNavigationVersion=state.stageNavigationVersion;stageSearchCursor=state.stageSearchCursor;reviewAt=state.reviewAt;
            wave.Clear();wave.AddRange(state.wave);guards.Clear();guards.AddRange(state.guards);
            Strategy=state.allyStrategy;
            RestoreAllyTactic(state.allyTactics);
            RestoreSiegeBreach(state);
        }
        bool InMap(Vector2 p)=>SnapshotCodec.Finite(p)&&p.x>=0&&p.y>=0&&p.x<=world.Navigation.Width&&p.y<=world.Navigation.Height;
        bool Reachable(Vector2 from,Vector2 to,float radius,ref int budget,out bool deferred)
        {
            deferred=false;
            if(!world.Navigation.IsWalkable(from,radius)||!world.Navigation.IsWalkable(to,radius))return false;
            if(world.Navigation.ClearLine(from,to,radius))return true;
            if(budget==0){deferred=true;return false;}budget--;
            var path=world.Navigation.FindPath(from,to,radius);return path.Count>=2&&(path[path.Count-1]-to).sqrMagnitude<.0001f;
        }
        bool Safe(Vector2 point,List<EntityState> enemies)
        {
            foreach(var e in enemies)if(DangerAt(e,point))return false;
            return true;
        }
        bool SelectStage(List<EntityState> own,List<EntityState> soldiers,List<EntityState> enemies)
        {
            Vector2 home=Home;float radius=.4f;foreach(var e in soldiers)radius=Mathf.Max(radius,e.def.radius);
            var exit=world.Navigation.NearestWalkable(home,radius);
            int pathBudget=StagePathBudget;
            int nextAnchor=0;foreach(var e in own)if(e.Alive&&e.def.id=="town"&&(e.position-home).sqrMagnitude<.01f){nextAnchor=e.id;break;}
            // A committed wave keeps its still-safe, body-clear and reachable
            // rally center when nearby construction only trims the empty-area
            // margin. New/rebuilt musters still require the original5x5 room.
            bool committedMarch=phase==AiArmyPhase072.March&&HasMarchingStrength;
            if(hasStage&&anchor==nextAnchor&&(home-lastHome).sqrMagnitude<1&&Safe(stage,enemies)&&
                (!world.TreatyActive||world.TreatyBuildZoneContains(player,stage))&&
                (committedMarch||world.Navigation.IsAreaFree(stage,5,5))&&Reachable(exit,stage,radius,ref pathBudget,out _))
            {stageSearchCursor=0;stageNavigationVersion=world.Navigation.Version;return true;}
            var desired=home+Vector2.ClampMagnitude(new Vector2(world.Navigation.Width*.5f,world.Navigation.Height*.5f)-home,12);
            // Keep the original25 spacious candidates first. A bounded outer
            // search then reaches around dense ports; compact centers are a
            // final fallback. Actual soldiers must still arrive within the
            // unchanged10-distance/14-route muster checks before any departure.
            // A failed non-linear route cannot consume unbounded queries every
            // review. Persist only the next candidate, never terrain or safety.
            for(int checkedCandidates=0;checkedCandidates<StageCandidates;checkedCandidates++)
            {
                int candidate=(stageSearchCursor+checkedCandidates)%StageCandidates;
                int position=candidate%StagePositions;float span=candidate<StagePositions?7:5;
                int ring=position==0?0:1+(position-1)/8,n=position==0?0:(position-1)%8;
                float angle=n*Mathf.PI/4;var point=desired+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*ring*4;
                point=new Vector2(Mathf.Round(point.x),Mathf.Round(point.y));
                if(world.Fog.At(player,point)!=VisibilityState.Visible||!Safe(point,enemies)||!world.Navigation.IsAreaFree(point,span,span)||
                    world.TreatyActive&&!world.TreatyBuildZoneContains(player,point))continue;
                if(!Reachable(exit,point,radius,ref pathBudget,out bool deferred))
                {
                    if(deferred){stageSearchCursor=candidate;hasStage=false;return false;}
                    continue;
                }
                stage=point;hasStage=true;lastHome=home;anchor=nextAnchor;stageSearchCursor=0;stageNavigationVersion=world.Navigation.Version;return true;
            }
            stageSearchCursor=0;hasStage=false;return false;
        }
        bool AtStage(EntityState e)
        {
            if(!hasStage||(e.position-stage).sqrMagnitude>10*10||!world.Navigation.IsWalkable(e.position,e.def.radius))return false;
            if(world.Navigation.ClearLine(e.position,stage,e.def.radius))return true;
            var path=world.Navigation.FindPath(e.position,stage,e.def.radius);
            if(path.Count<2||(path[path.Count-1]-stage).sqrMagnitude>.0001f)return false;
            float length=0;for(int i=1;i<path.Count;i++)length+=Vector2.Distance(path[i-1],path[i]);
            // A nearby point across a long wall or on the opposite river bank
            // is reachable eventually, but is not an assembled soldier yet.
            return length<=14;
        }
        void ChangePhase(AiArmyPhase072 next,string reason)
        {if(phase==next)return;ClearSiegeBreach();phase=next;if(next!=AiArmyPhase072.March)tradeRelief=false;world.Emit("AIArmyPhase",player,0,reason,wave.Count,0,hasStage?stage:Home);}
        void RallyProducers(List<EntityState> own,Vector2 point)
        {
            foreach(var e in own)if(e.Alive&&e.Complete&&(e.def.id=="barracks"||e.def.id=="stable"||e.def.id=="foundry"||e.def.id==World.JapaneseCastle||
                e.def.id==World.WarAcademy||e.def.id==World.ChineseCastle||e.def.id==World.SummerPalace||e.def.id==World.Blockhouse||
                e.def.id==World.AgraFort||e.def.id==World.Caravanserai||e.def.id==World.CharminarGate||e.def.id==World.HausaPalace||e.def.id==World.EthiopianPalace||e.def.id==World.LakotaWarHut||e.def.id==World.LakotaCorral||
                ManagesFortressFormations&&(e.def.id is World.IncaLodge or World.IncaReserveHall or World.IncaYard or World.IncaRidgeCitadel)||
                e.def.id=="factory"&&e.factoryMode=="artillery")&&
                (e.rallyTarget!=0||(e.rally-point).sqrMagnitude>.01f))Send(new GameCommand{kind=CommandKind.Rally,actors=new[]{e.id},point=point});
        }
        void Dispatch(List<EntityState> group,OrderKind kind,Vector2 point,AiWaterEconomy water,bool holdAtStage=false,bool forceCommand=false,MovementFormation formation=MovementFormation.Automatic)
        {
            var ids=new List<int>();var parked=new List<int>();
            foreach(var e in group)
            {
                if(TransportOwns(e.id))continue;
                if(holdAtStage&&AtStage(e))
                {if(!e.hold)parked.Add(e.id);continue;}
                Vector2 goal=water.LandArmyDestination(e,point);
                // Connected bridge cohorts share one public formation command.
                // Different islands retain the existing transport staging rule.
                if((goal-point).sqrMagnitude>1)
                {
                    if(!forceCommand&&e.orders.Count==0&&(e.position-goal).sqrMagnitude<=4*4)continue;
                    if(forceCommand||e.orders.Count==0||e.orders.Peek().kind!=kind||(e.orders.Peek().point-goal).sqrMagnitude>18*18)
                        Send(new GameCommand{kind=CommandKind.Order,actors=new[]{e.id},order=kind,point=goal});
                    continue;
                }
                if(forceCommand||e.orders.Count==0||e.orders.Peek().kind!=kind||(e.orders.Peek().point-point).sqrMagnitude>18*18)ids.Add(e.id);
            }
            if(ids.Count>0)Send(new GameCommand{kind=CommandKind.Order,actors=ids.ToArray(),order=kind,point=point,formation=formation});
            if(parked.Count>0)Send(new GameCommand{kind=CommandKind.Order,actors=parked.ToArray(),order=OrderKind.Hold,point=stage});
        }
        bool CanPursueTarget(EntityState unit,EntityState target)
        {
            if(!world.CanAttackTarget(unit,target))return false;
            if(InWeaponRange(unit,target))return true;
            if(target.def.waterborne)return false;
            if(!world.Layout.RequiresTransport)return true;
            int shore=world.Layout.LandRegion(unit.position);
            return shore!=0&&world.Layout.LandRegion(target.position)==shore;
        }
        void DispatchTarget(List<EntityState> group,EntityState target,AiWaterEconomy water)
        {
            var attackers=new List<int>();
            var approaching=new List<EntityState>();
            foreach(var unit in group)
            {
                if(!CanPursueTarget(unit,target))
                {approaching.Add(unit);continue;}
                if(unit.orders.Count==0||unit.orders.Peek().kind!=OrderKind.Attack||unit.orders.Peek().target!=target.id)
                    attackers.Add(unit.id);
            }
            if(attackers.Count>0)Send(new GameCommand{kind=CommandKind.Order,actors=attackers.ToArray(),order=OrderKind.Attack,target=target.id});
            if(approaching.Count>0)Dispatch(approaching,OrderKind.AttackMove,target.position,water);
        }

        void HoldCoveredDefense(List<EntityState> own,List<EntityState> defenders,EntityState threat,AiWaterEconomy water,bool safeStage)
        {
            Vector2 home=Home;
            Vector2 away=(home-threat.position).normalized;
            if(away==Vector2.zero)away=Vector2.down;
            Vector2 fromHome=stage-home;
            bool stageCoversHome=safeStage&&fromHome.sqrMagnitude<=18*18&&Vector2.Dot(fromHome,away)>=0;
            Vector2 point=stageCoversHome?stage:world.Navigation.NearestWalkable(home+away*8,.5f);
            RallyProducers(own,point);
            var holding=new List<int>();
            var moving=new List<int>();
            foreach(var unit in defenders)
            {
                var goal=water.LandArmyDestination(unit,point);
                if((unit.position-goal).sqrMagnitude<3*3)
                {
                    if(!unit.hold)holding.Add(unit.id);
                    continue;
                }
                if(unit.orders.Count==1&&unit.orders.Peek().kind==OrderKind.Move&&
                    (unit.orders.Peek().point-goal).sqrMagnitude<3*3)continue;
                if((goal-point).sqrMagnitude<1)moving.Add(unit.id);
                else Send(new GameCommand{kind=CommandKind.Order,actors=new[]{unit.id},order=OrderKind.Move,point=goal});
            }
            if(holding.Count>0)Send(new GameCommand{kind=CommandKind.Order,actors=holding.ToArray(),order=OrderKind.Hold,point=point});
            if(moving.Count>0&&Send(new GameCommand{kind=CommandKind.Order,actors=moving.ToArray(),order=OrderKind.Move,point=point}).accepted)
                world.Emit("AIArmyCover",player,0,"Defenders regroup under home cover",moving.Count,threat.id,point);
        }

        void SendRavineRunnersAfterGuns(List<EntityState> defenders,List<EntityState> enemies)
        {
            if(world.Players[player].civilization!=World.Inca)return;
            var guns=enemies.FindAll(e=>IsActiveRival(e)&&e.def.kind==EntityKind.Unit&&!e.def.waterborne&&
                (e.def.tags&Tags.Artillery)!=0&&world.IsVisible(player,e));
            if(guns.Count==0)return;
            var runners=defenders.FindAll(e=>e.def.id==World.IncaRavineRunner&&e.hp>world.MaxHp(e)*.45f);
            Vector2 home=Home;
            guns.Sort((a,b)=>(a.position-home).sqrMagnitude.CompareTo((b.position-home).sqrMagnitude));
            int assigned=0;
            for(int i=0;i<defenders.Count&&assigned<5;i++)
            {
                var unit=defenders[i];
                if(!runners.Contains(unit))continue;
                var target=guns.Find(gun=>(gun.position-unit.position).sqrMagnitude<=38*38&&CanPursueTarget(unit,gun));
                if(target==null)continue;
                float distance=(target.position-unit.position).sqrMagnitude;
                bool tracking=false;
                foreach(var order in unit.orders)
                    if(order.kind==OrderKind.Attack&&order.target==target.id){tracking=true;break;}
                if(!tracking)
                {
                    int cover=enemies.FindAll(enemy=>enemy.def.kind==EntityKind.Unit&&enemy.Military&&!enemy.def.waterborne&&
                        (enemy.def.tags&Tags.Artillery)==0&&(enemy.position-target.position).sqrMagnitude<=10*10).Count;
                    int available=runners.FindAll(runner=>(runner.position-unit.position).sqrMagnitude<=13*13&&
                        (runner.position-target.position).sqrMagnitude<=38*38&&CanPursueTarget(runner,target)).Count;
                    if(cover>=4&&available<3)
                    {
                        RallyRavineReserve(unit);
                        defenders.RemoveAt(i--);
                        continue;
                    }
                    var actors=new[]{unit.id};
                    bool flanking=TryRavineFlank(unit,target,enemies,out var waypoint);
                    if(flanking)flanking=Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,
                        actors=actors,point=waypoint}).accepted;
                    if(!Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,
                        actors=actors,target=target.id,append=flanking}).accepted)continue;
                    world.Emit("IncaCounterBattery",player,unit.id,flanking?"Runner flanks screened artillery":"Runner targets exposed artillery",
                        flanking?1:0,target.id,flanking?waypoint:target.position);
                }
                if(distance<=21*21&&distance>=3*3&&world.CanSprintRavine(unit,player))
                    Send(new GameCommand{kind=CommandKind.RavineSprint,actors=new[]{unit.id}});
                defenders.RemoveAt(i--);
                assigned++;
            }
        }

        void RallyRavineReserve(EntityState unit)
        {
            Vector2 home=Home;
            Vector2 rival=world.OpeningTownPosition(world.FirstEnemyPlayer(player));
            Vector2 shelter=world.Navigation.NearestWalkable(home+(home-rival).normalized*9,unit.def.radius);
            var order=unit.orders.Count>0?unit.orders.Peek():null;
            if((unit.position-shelter).sqrMagnitude<=3*3)
            {
                if(!unit.hold)Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Hold,actors=new[]{unit.id}});
            }
            else if(order?.kind!=OrderKind.Move||(order.point-shelter).sqrMagnitude>2*2)
                Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Move,actors=new[]{unit.id},point=shelter});
        }

        bool TryRavineFlank(EntityState unit,EntityState gun,List<EntityState> enemies,out Vector2 waypoint)
        {
            waypoint=default;
            Vector2 route=gun.position-unit.position;
            float length=route.magnitude;
            if(length<7)return false;
            Vector2 forward=route/length;
            Vector2 sideways=new Vector2(-forward.y,forward.x);
            var screen=enemies.FindAll(e=>e.Alive&&e.id!=gun.id&&e.def.kind==EntityKind.Unit&&!e.def.waterborne&&
                e.Military&&(e.position-gun.position).sqrMagnitude<=11*11);
            if(!screen.Exists(e=>Vector2.Dot(e.position-unit.position,forward)>1&&
                Vector2.Dot(e.position-gun.position,forward)<-.5f&&Mathf.Abs(Vector2.Dot(e.position-unit.position,sideways))<3.2f))return false;
            float best=float.MaxValue;
            foreach(int side in new[]{-1,1})
            {
                Vector2 point=gun.position-forward*2.6f+sideways*(side*7.6f);
                if(!world.Navigation.IsWalkable(point,unit.def.radius)||
                    !world.Navigation.ClearLine(unit.position,point,unit.def.radius)||
                    !world.Navigation.ClearLine(point,gun.position,unit.def.radius))continue;
                float score=(point-unit.position).magnitude;
                foreach(var enemy in screen)
                {
                    float distance=(point-enemy.position).magnitude;
                    score+=Mathf.Max(0,7-distance)*((enemy.def.tags&(Tags.Cavalry|Tags.HeavyInfantry))!=0?3:1.5f);
                }
                if(score>=best)continue;
                best=score;waypoint=point;
            }
            return best<float.MaxValue;
        }

        public void Review(List<EntityState> own,List<EntityState> landArmy,List<EntityState> visibleEnemies,
            Vector2 rememberedOrOpeningDestination,bool hasKnownTarget,AiSearchPlan search,AiWaterEconomy water,
            AiRevolution071 revolution,AiCivilizationEconomy civilization,AiMedicalSupport076 medical=null)
        {
            if(world.Paused||world.IsMatchEnded||!world.IsPlayerActive(player))return;
            // Recovery admission takes effect even between scheduled strategic
            // reviews, so a save never puts one unit in both cohorts.
            if(medical!=null)
            {
                wave.RemoveAll(medical.IsRecovering);guards.RemoveAll(medical.IsRecovering);
                siegeBreachParty.RemoveAll(id=>!wave.Contains(id));
            }
            if(world.Time<reviewAt)return;
            reviewAt=world.Time+difficulty.ArmySeconds;
            var soldiers=new List<EntityState>();
            var regent=OwnRegent;
            foreach(var e in landArmy)
            {
                if(!e.Alive||e==regent||e.owner!=player||!e.Military||e.def.waterborne||e.garrisonedIn!=0||(e.def.tags&Tags.Explorer)!=0||TransportOwns(e.id))continue;
                if(medical!=null&&medical.IsRecovering(e.id))continue;
                if(revolution.KeepSupplyGuard(e,visibleEnemies)||e.orders.Count>0&&e.orders.Peek().kind==OrderKind.Embark||
                    world.IsEnteringIncaShelter(e))continue;
                if(e.hp<world.MaxHp(e)*.22f&&visibleEnemies.Count>landArmy.Count)
                {if(e.orders.Count==0||e.orders.Peek().kind!=OrderKind.Move)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{e.id},order=OrderKind.Move,point=water.LandArmyDestination(e,Home)});continue;}
                if(civilization.Support(e,landArmy,visibleEnemies))continue;soldiers.Add(e);
            }
            soldiers.Sort((a,b)=>a.id.CompareTo(b.id));var available=new HashSet<int>();foreach(var e in soldiers)available.Add(e.id);
            // Real Embark/aboard ownership survives availability filtering. It is
            // not combat loss and receives no competing land dispatch.
            wave.RemoveAll(id=>!available.Contains(id)&&!TransportOwns(id));guards.RemoveAll(id=>!available.Contains(id));
            siegeBreachParty.RemoveAll(id=>!available.Contains(id));
            search.ObserveStart(soldiers);
            // An observed weapon can invalidate yesterday's assembly point even
            // while the army must defend immediately. Correct production rally
            // before that dispatch, rather than sending new troops to the gun.
            bool stageReady=SelectStage(own,soldiers,visibleEnemies);
            if(world.TreatyActive)
            {
                ClearSiegeBreach();
                FinishAllyTactic("Ally support ended with the treaty");
                if(stageReady)
                {
                    RallyProducers(own,stage);
                    Dispatch(soldiers,OrderKind.Move,stage,water,true);
                }
                return;
            }
            bool sightedGuns=ReviewFireOrders(soldiers,visibleEnemies);
            Predicate<EntityState> canIntercept=(Regicide||world.Layout.RequiresTransport)&&soldiers.Count>0
                ?enemy=>soldiers.Exists(unit=>CanPursueTarget(unit,enemy)):null;
            var threat=ChooseThreat(own,visibleEnemies,out bool protecting,out bool coreThreat,canIntercept);
            int opposingFormation=ManagesFortressFormations&&threat!=null&&!threat.def.waterborne?CountLandFormation(threat,visibleEnemies):0;
            if(RequiresRecall(threat,coreThreat,opposingFormation))
            {
                FinishAllyTactic("The ally squad is falling back to defend home");
                var defenders=canIntercept==null?soldiers:soldiers.FindAll(unit=>CanPursueTarget(unit,threat));
                ChangePhase(AiArmyPhase072.Defend,protecting?"Visible enemy threatens the Regent":"Visible military threatens owned economy");
                if(opposingFormation>=OpposingCompanySize&&opposingFormation>defenders.Count*1.25f+1)
                {
                    HoldCoveredDefense(own,defenders,threat,water,stageReady);
                    return;
                }
                if(stageReady)RallyProducers(own,stage);
                SendRavineRunnersAfterGuns(defenders,visibleEnemies);
                if(world.Layout.RequiresTransport||Regicide&&(threat.def.waterborne||threat.def.id==World.RegentDefinition))
                    DispatchTarget(defenders,threat,water);
                else Dispatch(defenders,OrderKind.AttackMove,threat.position,water);
                return;
            }
            if(ReviewAllyTactic(soldiers,visibleEnemies,water))
            {
                ClearSiegeBreach();
                if(stageReady)RallyProducers(own,stage);
                Dispatch(soldiers,OrderKind.Move,stageReady?stage:Home,water,stageReady);
                return;
            }
            if(phase==AiArmyPhase072.Defend&&HasTransportWave)
            {
                if(stageReady)RallyProducers(own,stage);
                return;
            }
            if(phase==AiArmyPhase072.Defend){wave.Clear();guards.Clear();initialWaveSize=0;ChangePhase(AiArmyPhase072.Muster,"Visible raid cleared; assemble again");}
            if(tradeRelief&&!world.EnemyTradeMonopolyActive(player))
            {wave.Clear();guards.Clear();initialWaveSize=0;ChangePhase(AiArmyPhase072.Muster,"Trade Monopoly threat ended; rejoin the army");}
            if(world.Players[player].civilization==World.Inca&&world.Players[player].age>=3&&threat==null)
            {
                int kept=0;
                for(int i=0;i<soldiers.Count&&kept<3;i++)
                {
                    var unit=soldiers[i];
                    if(unit.def.id!=World.IncaRavineRunner)continue;
                    RallyRavineReserve(unit);
                    soldiers.RemoveAt(i--);wave.Remove(unit.id);guards.Remove(unit.id);kept++;
                }
            }
            if(phase==AiArmyPhase072.March&&!HasTransportWave&&!HasMarchingStrength)
            {wave.Clear();guards.Clear();initialWaveSize=0;ChangePhase(AiArmyPhase072.Muster,"Combat losses require a new cohort");}
            var localDefense=threat==null?null:soldiers.FindAll(unit=>!wave.Contains(unit.id)&&
                (unit.position-threat.position).sqrMagnitude<=18*18&&CanPursueTarget(unit,threat));
            if(localDefense!=null&&opposingFormation>localDefense.Count)
                localDefense.Clear();
            if(localDefense?.Count>0)DispatchTarget(localDefense,threat,water);
            int age=world.Players[player].age;
            var strategy=ActiveStrategy;
            int muster=MusterSize(age);
            if(strategy==AllyStrategy.Rush)muster-=age<=2?2:age==3?3:4;
            // In a mobilized opening the national company can sortie immediately,
            // but a defensive strategy still waits for its full garrison.
            if(world.MobilizationActive&&world.Time<100&&strategy!=AllyStrategy.Turtle)
                muster=Math.Min(muster,strategy==AllyStrategy.Rush?4:6);
            int guardTarget=strategy==AllyStrategy.Turtle?4:2;
            int firstMuster=muster+(strategy==AllyStrategy.Turtle?guardTarget:0);
            if(guards.Count>guardTarget)guards.RemoveRange(guardTarget,guards.Count-guardTarget);
            var reserves=soldiers.FindAll(unit=>localDefense==null||!localDefense.Contains(unit));
            var staged=reserves.FindAll(AtStage);
            int committed=phase==AiArmyPhase072.March?wave.Count:staged.Count;
            if(strategy!=AllyStrategy.Balanced&&phase==AiArmyPhase072.Muster&&staged.Count>=firstMuster)
                committed=muster;
            if(!HasTransportWave&&opposingFormation>=OpposingCompanySize&&opposingFormation>committed*1.25f+1)
            {
                wave.Clear();guards.Clear();initialWaveSize=0;
                ChangePhase(AiArmyPhase072.Muster,"Opposing formation outweighs the committed army");
                HoldCoveredDefense(own,reserves,threat,water,stageReady);
                return;
            }
            if(!stageReady&&phase!=AiArmyPhase072.March)return;
            if(stageReady)RallyProducers(own,stage);
            bool firstMarch=phase==AiArmyPhase072.Muster&&staged.Count>=firstMuster;
            if(phase==AiArmyPhase072.Muster&&!firstMarch&&TryDispatchTradeRelief(staged,visibleEnemies))
            {
                Dispatch(reserves.FindAll(unit=>!wave.Contains(unit.id)),OrderKind.Move,stage,water,true);
                return;
            }
            if(firstMarch)
            {
                wave.Clear();guards.Clear();for(int i=0;i<muster;i++)wave.Add(staged[i].id);
                if(UsesLocalDefense&&world.Players[player].age>=3&&staged.Find(AiArmySiege105.IsSiegeGun) is EntityState gun&&!wave.Contains(gun.id))
                    wave[muster-1]=gun.id;
                foreach(var soldier in staged)if(!wave.Contains(soldier.id))
                {guards.Add(soldier.id);if(guards.Count>=guardTarget)break;}
                initialWaveSize=wave.Count;ChangePhase(AiArmyPhase072.March,"Owned soldiers actually assembled for the first wave");
            }
            if(phase==AiArmyPhase072.Muster)
            {
                KeepBeaconGarrison(reserves,BeaconGuardCount);
                Dispatch(reserves,OrderKind.Move,stage,water,true);
                return;
            }
            var waiting=reserves.FindAll(e=>!wave.Contains(e.id)&&!guards.Contains(e.id));
            if(guards.Count<guardTarget)foreach(var e in waiting.FindAll(AtStage))
            {guards.Add(e.id);if(guards.Count>=guardTarget)break;}
            waiting.RemoveAll(e=>guards.Contains(e.id));var ready=waiting.FindAll(AtStage);
            bool siegeReinforcement=UsesLocalDefense&&ready.Count>=3&&ready.Exists(AiArmySiege105.IsSiegeGun)&&
                !wave.Exists(id=>world.Get(id) is EntityState unit&&AiArmySiege105.IsSiegeGun(unit));
            int reinforcementTarget=ReinforcementSize(strategy);
            if(ready.Count>=reinforcementTarget||siegeReinforcement)
            {
                foreach(var e in ready)wave.Add(e.id);initialWaveSize=Math.Max(initialWaveSize,wave.Count);
                world.Emit("AIArmyReinforcement",player,ready[0].id,"A real assembled reinforcement cohort joins the expedition",ready.Count,0,stage);
            }
            destination=rememberedOrOpeningDestination;
            var marching=soldiers.FindAll(e=>wave.Contains(e.id));
            if(!hasKnownTarget)search.TryDestination(marching,out destination);
            // Base defense has already taken priority. A trade response can
            // depart with its own assembled siege detachment.
            var priorityTarget=Regicide
                ?visibleEnemies.Find(e=>e.def.id==World.RegentDefinition&&IsActiveRival(e)&&world.IsVisible(player,e)&&
                    marching.Exists(unit=>CanPursueTarget(unit,e)))
                :(tradeRelief?TradeReliefPost(marching,visibleEnemies,out _):null)??world.AiTradeMonopolyTarget(player);
            if(priorityTarget!=null)
            {
                ClearSiegeBreach();
                destination=priorityTarget.position;
                DispatchTarget(marching,priorityTarget,water);
            }
            else if(world.TryAiObjectiveDestination(player,out var objective))
            {
                ClearSiegeBreach();
                destination=objective;
                if(world.MapObjective.mode==World.BeaconHoldMode)
                    DispatchBeaconArmy(marching,visibleEnemies,water,objective,firstMarch);
                else Dispatch(marching,OrderKind.AttackMove,destination,water,forceCommand:firstMarch);
            }
            else if(!DispatchSiegeBreach(marching,visibleEnemies,destination))
            {
                if(AiArmySiege105.TryDispatch(world,player,marching,visibleEnemies,Send,out var siegeTarget,destination))
                {
                    RememberSiegeBreach(siegeTarget);
                    destination=siegeTarget.position;
                }
                else
                {
                    ClearSiegeBreach();
                    ScreenExposedWorkers(marching,visibleEnemies);
                    // Do not reset an ongoing attack for a formation change.
                    Dispatch(marching,OrderKind.AttackMove,destination,water,forceCommand:firstMarch,
                        formation:sightedGuns?MovementFormation.Loose:MovementFormation.Automatic);
                }
            }
            if(stageReady)
            {
                var regrouping=reserves.FindAll(e=>!wave.Contains(e.id));
                if(OwnsBeacon)
                {
                    // A new wave must physically relieve the surviving garrison.
                    int posted=marching.FindAll(unit=>unit.hold&&world.CanContestBeacon(unit)&&
                        HealthyBeaconGuard(unit)&&InBeaconCircle(unit,BeaconGuardRadius)).Count;
                    KeepBeaconGarrison(regrouping,BeaconGuardCount-posted);
                }
                Dispatch(regrouping,OrderKind.Move,stage,water,true);
            }
        }
        CommandResult Send(GameCommand c){c.player=player;return world.Issue(c);}
    }
}
