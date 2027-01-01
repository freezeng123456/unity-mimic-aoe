using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public readonly RuleCatalog Rules;
        public readonly MapLayout Layout;
        public readonly PlayerState[] Players;
        public readonly List<EntityState> Entities=new List<EntityState>();
        public readonly List<SimEvent> Events=new List<SimEvent>();
        public readonly List<ProjectileState> Projectiles=new List<ProjectileState>();
        public readonly List<Vector3> TerrainObstacles=new List<Vector3>();
        public readonly GridNavigation Navigation;
        public readonly Visibility Fog;
        public readonly int Seed,MaxAge;
        public int Winner=-1;
        public float Time;
        public bool Paused;
        public bool SharedTeamResources {get;private set;}
        public float LastNavigationMs,LastCombatMs,LastEconomyMs;
        private readonly Dictionary<int,EntityState> byId=new Dictionary<int,EntityState>();
        private readonly Dictionary<int,List<EntityState>> spatial=new Dictionary<int,List<EntityState>>();
        private readonly TechDef[] rangedCombatTechnologies;
        private int nextId=1;
        private float fogAt;
        public World(RuleCatalog rules,int seed=314159,string civ0="coast",string civ1="coast",int maxAge=3,string mapId="frontier")
            :this(rules,seed,new[]{civ0,civ1},new[]{0,1},maxAge,mapId){}
        public World(RuleCatalog rules,int seed,string[] civilizations,int[] teams,int maxAge=3,string mapId="frontier")
            :this(rules,seed,civilizations,teams,maxAge,mapId,null){}
        World(RuleCatalog rules,int seed,string[] civilizations,int[] teams,int maxAge,string mapId,ScenarioDocument scenario)
        {
            Rules=rules??throw new ArgumentNullException(nameof(rules));ValidateRoster(rules,civilizations,teams);
            rangedCombatTechnologies=Array.FindAll(rules.techs??Array.Empty<TechDef>(),
                technology=>technology!=null&&(technology.rangedRange!=0||technology.rangedBonusAddition!=0));
            Seed=seed;MaxAge=Mathf.Clamp(maxAge,1,rules.ages.Length);
            Players=new PlayerState[civilizations.Length];
            for(int i=0;i<Players.Length;i++)Players[i]=new PlayerState{id=i,team=teams[i],civilization=civilizations[i]};
            scenarioDocument=scenario==null?null:ScenarioCodec.Clone(scenario);scenarioHash=scenario==null?"":ScenarioCodec.ContentHash(scenarioDocument);
            MapId=mapId??MapTopology.Frontier;if(!HasScenario&&!MapTopology.IsValid(MapId))throw new ArgumentException("Unknown map: "+MapId);
            africanRecruitment=AfricanRecruitmentEnabled(rules);
            UniversityDistrictsEnabled=rules.Card(GobarauMinaretCard)!=null;
            songhaiRulesEnabled=rules.Tech(SonghaiCharter)!=null;
            publicContracts=DrawPublicContracts(Seed,MapId);
            Layout=HasScenario?ScenarioCompiler.Compile(scenarioDocument,rules,Players.Length):MapLayout.Create(MapId,Seed,Players.Length);
            if(HasScenario)foreach(var start in scenarioDocument.starts)if(start.age>MaxAge)throw new ArgumentException("Scenario opening age exceeds the match age limit");
            Navigation=new GridNavigation();WaterNavigation=new GridNavigation();Fog=new Visibility(players:Players.Length,teams:teams,activePlayer:IsPlayerActive,visionRange:VisionRange);
            TradeRoute=(Vector2[])TradeRouteFor(Rules,Layout).Clone();InitializeNavigationTerrain();
            discoveredLandmarks=new HashSet<int>[Players.Length];for(int i=0;i<Players.Length;i++)discoveredLandmarks[i]=new HashSet<int>();
            ReserveOpeningTradeSites();
            InitializeEconomy();InitializeMap();InitializeLandmarks();AddHausaOpeningHerd();AddLakotaOpeningBison();AddIncaOpeningLlamas();openingTradeSites=null;
            InitializeNeutralAllies();InitializeJapanOrchards();AddDanishOpeningCustoms();InitializeOffshoreWhales();RefreshWorldVisibility();RebuildSpatial();
            if(HasScenario)scenarioRuntime=new ScenarioRuntime(this,scenarioDocument,initialScenarioBindings);
            Emit("MatchStarted",-1,0,$"Seed {Seed}; map {MapId}; age cap {MaxAge}; {string.Join(" vs ",civilizations)}; project rules P v0.2");
        }
        public void EnableTeamResources()
        {
            if(SharedTeamResources)return;
            if(Time!=0)throw new InvalidOperationException("Team resources must be set before the match starts");
            LinkTeamTreasuries(true);
        }
        void LinkTeamTreasuries(bool poolOpeningBalances)
        {
            SharedTeamResources=true;
            var treasurers=new PlayerState[4];
            foreach(var player in Players)
            {
                var treasurer=treasurers[player.team];
                if(treasurer==null)
                {
                    treasurers[player.team]=player;
                    continue;
                }
                if(poolOpeningBalances)treasurer.resources+=player.resources;
                player.ShareResourcesWith(treasurer);
            }
        }
        private void InitializeMap()
        {
            if(HasScenario){InitializeScenarioMap();return;}
            if(Layout.Generated||Players.Length>2){InitializeGeneratedMap();return;}
            EntityState Place(string definition,int owner,Vector2 position)=>Spawn(definition,owner,MapLandPosition(definition,position));
            // Mirrored resources, two outcrop walls with a narrow middle passage and wide flanks.
            for(int p=0;p<2;p++)
            {
                Vector2 b=p==0?new Vector2(24,28):new Vector2(104,100);float s=p==0?1:-1;
                Place("town",p,b);
                string worker=OpeningWorkerDefinition(p).id;
                for(int i=0;i<Rules.Civ(Players[p].civilization).startingWorkers;i++)Place(worker,p,b+new Vector2(5+i%3*1.3f,-3+i/3*1.4f)*s);
                Place(OpeningScoutDefinition(p),p,b+new Vector2(7,4)*s);
                Place("berry",-1,b+new Vector2(8,-7)*s);Place("berry",-1,b+new Vector2(11,-7)*s);
                for(int i=0;i<5;i++)Place("deer",-1,b+new Vector2(-8+i*1.8f,9+i%2*1.8f)*s);
                Place("mine",-1,b+new Vector2(-10,-5)*s);
                for(int i=0;i<18;i++)Place("tree",-1,b+new Vector2(-14+i%6*2.2f,-12-i/6*2.2f)*s);
                Place("crate_food",p,b+new Vector2(5,1)*s);Place("crate_wood",p,b+new Vector2(5,3)*s);
                Place("mine",-1,b+new Vector2(22,7)*s);
                for(int i=0;i<9;i++)Place("tree",-1,b+new Vector2(17+i%3*2.1f,19+i/3*2.1f)*s);
                for(int i=0;i<5;i++)Place("deer",-1,b+new Vector2(9+i*2,25)*s);
            }
            if(MapId is MapTopology.Frontier or MapTopology.Winding)
                for(int p=0;p<2;p++)
                {
                    float side=p==0?1:-1;
                    var home=p==0?new Vector2(24,28):new Vector2(104,100);
                    Place(Sheep,-1,home+new Vector2(-8,13)*side);
                    Place(Sheep,-1,home+new Vector2(-5,15)*side);
                    if(MapId==MapTopology.Frontier)Place(BeefCattle,-1,home+new Vector2(-13,16)*side);
                }
            if(MapId==MapTopology.Frontier)for(int y=42;y<=86;y+=4)
            {
                if(y>=58&&y<=70)continue;
                var o=new Vector3(64,y,1.8f);TerrainObstacles.Add(o);Navigation.SetBlocked(new Vector2(o.x,o.y),o.z,true);
            }
            if(TropicalBayContent081.Applies(Layout))
            {
                // Reassign only the existing two central mines/eight trees.
                // Home recipes and both original safe forward groups stay exact.
                for(int bank=0;bank<2;bank++)
                {var mine=TropicalBayContent081.HeadlandMine(bank);Place(mine.Definition,-1,mine.Position);}
                for(int bank=0;bank<2;bank++)for(int i=0;i<TropicalBayContent081.WoodCount;i++)
                {var wood=TropicalBayContent081.HeadlandWood(bank,i);Place(wood.Definition,-1,wood.Position);}
            }
            else
            {
                Place("mine",-1,new Vector2(53,66));Place("mine",-1,new Vector2(75,62));
                for(int i=0;i<8;i++)Place("tree",-1,new Vector2(30+i*2.5f,73));
            }
            if(Layout.HasWater)foreach(var point in Layout.FishPoints)Spawn("fish",-1,point);
        }
        public EntityState Get(int id)=>byId.TryGetValue(id,out var e)?e:null;
        public EntityState Spawn(string definition,int owner,Vector2 position,bool complete=true)
        {
            if(owner< -1||owner>=Players.Length)throw new ArgumentOutOfRangeException(nameof(owner));
            var d=Rules.Entity(definition);if(d==null)throw new ArgumentException("Undefined entity: "+definition);
            var e=new EntityState{id=nextId++,owner=owner,def=d,position=position,previousPosition=position,origin=position,
                autoHeal=d.healer,hp=complete?d.hp:Mathf.Max(1,d.hp*.05f),construction=complete?1:0,remaining=d.amount,rally=position+new Vector2(0,-d.depth*.5f-3)};
            Entities.Add(e);byId[e.id]=e;
            if(d.id==Griot)griots.Add(e);
            if(complete)UniversityDistrictBuildingCompleted(e);
            if(d.kind==EntityKind.Building)SetBuildingObstacle(e,true);
            if(IsIncaRoadBuilding(e))InvalidateIncaRoads();
            InvalidateCanals(e);
            OnEntitySpawned(e);e.texasFlagHealth=StartsWithBurnetHealth(e);
            e.hp=complete?MaxHp(e):Mathf.Max(1,MaxHp(e)*.05f);
            Emit("Spawn",owner,e.id,d.name);
            return e;
        }
        private void SetBuildingObstacle(EntityState e,bool blocked)
        {
            // Both channels consume the same rotated warehouse/quay footprint.
            // Their authored terrain layer remains separate when a dock is removed.
            foreach(var cell in BuildingFootprintCells(e.def,e.position))
            {
                if(e.def.id!=FishTrap)Navigation.SetBlocked(cell,0,blocked);
                WaterNavigation.SetBlocked(cell,0,blocked);
            }
        }
        public void Remove(EntityState e,int killerOwner=-1)=>RemoveEntity(e,killerOwner,false);

        private void RemoveEntity(EntityState e,int killerOwner,bool consumed,bool incapacitated=false)
        {
            if(e==null||!e.Alive)return;bool concealed=e.stealth||InWoodlandCover(e);int observed=0;
            if(concealed)for(int player=0;player<Players.Length;player++)if(CanObserveStealth075(player,e))observed|=1<<player;
            e.stealth=false;e.dead=true;e.wagonFoundation=false;e.hp=0;e.texasFlagHealth=false;ClearHealing076(e);e.autoHeal=false;if(e.Healer)e.orders.Clear();ClearPatientHealingLinks076(e);
            InvalidateUniversityLinks(e);
            e.ravineSprintReadyAt=0;
            e.fullSteamReadyAt=e.sloopBroadsideReadyAt=0;
            e.ridgeJavelinReadyAt=0;
            e.galleassRamReadyAt=e.galleassRoundelReadyAt=e.ironcladBombardReadyAt=0;
            e.texasMusterUnit="";e.texasMusterElapsed=0;
            if(IsGalleassRamming(e))e.orders.Clear();
            if(e.def.id==MountainMonasteryBuilder||IsAllianceBuilder(e.def.id))e.orders.Clear();
            e.cordBindUntil=0;
            e.meleeSnareUntil=0;
            e.griotIntimidatedUntil=0;
            e.hillsideWound=default;
            if(e.owner>=0&&Players[e.owner].LandShipmentReceiverId==e.id)Players[e.owner].LandShipmentReceiverId=0;
            if(e.def.kind==EntityKind.Building&&!GateClearsPublicRoute(e))SetBuildingObstacle(e,false);
            e.palisadeBreached=e.Complete&&AreEnemies(killerOwner,e.owner)&&
                (IsPalisadeWall(e.def.id)||IsPalisadeGate(e.def.id)&&e.palisadeGatePolicy==PalisadeGatePolicy.Automatic);
            e.palisadeGateOpen=false;e.palisadeGatePolicy=PalisadeGatePolicy.Manual;
            if(IsIncaRoadBuilding(e))InvalidateIncaRoads();
            if(e.def.id==NativeEmbassy)ReleaseEmbassyRecruitment(e);
            OnEntityRemoved(e);
            OnTraditionLoss(e,!consumed&&!incapacitated?killerOwner:-1);
            if(e.def.id==TexasInspiringFlag)RefreshTexasFlagHealth();
            if(!consumed&&!incapacitated&&e.owner>=0&&e.def.kind!=EntityKind.Resource)
            {
                Players[e.owner].losses++;
                RecordReconquistaLoss(e,killerOwner);
            }
            if(!incapacitated&&killerOwner>=0&&killerOwner<Players.Length&&IsHostileTarget(killerOwner,e)&&e.def.kind!=EntityKind.Resource)
            {
                if(Guardian(e))Players[killerOwner].guardiansDefeated++;
                else Players[killerOwner].kills++;
                if(!consumed)RecordSonghaiDefeat(killerOwner,e);
                AwardXp(killerOwner,e.def.killXp,e.id,"Combat bounty");
            }
            bool removedTransport=HandleTransportRemoval(e,killerOwner);
            if(e.occupants.Count>0&&!removedTransport)EvacuateDestroyedBuilding(e);
            if(!consumed)
            {
                var death=incapacitated?Emit("ExplorerDowned",e.owner,e.id,e.def.name+" down"):Emit("Death",e.owner,e.id,e.def.name+" lost",0,killerOwner);
                if(concealed)death.visibilityMask&=observed;
                if(!incapacitated&&e.def.kind==EntityKind.Building)MusterTexasAlamo(e,killerOwner);
            }
            OnRegentRemoved(e);
        }
        public bool IsVisible(int player,EntityState e)=>e!=null&&e.Alive&&e.garrisonedIn==0&&Fog.IsVisible(player,e)&&CanObserveStealth075(player,e);
        public SimEvent Emit(string kind,int player,int entity,string message,float amount=0,int target=0,Vector2? position=null)
        {
            var e=Get(entity);Vector2 point=position??e?.position??Vector2.zero;int visible=0;
            for(int observer=0;observer<Players.Length;observer++)if(Fog.At(observer,point)==VisibilityState.Visible&&
                (e==null||CanObserveStealth075(observer,e)))visible|=1<<observer;
            var ev = new SimEvent{time=Time,kind=kind,player=player,entity=entity,target=target,message=message,amount=amount,position=point,facing=Get(entity)?.facing??Vector2.zero,visibilityMask=visible};
            if(RecordsPopulation(kind)&&player>=0&&player<Players.Length)
            {ev.hasPopulation=true;ev.population=PopulationSnapshot.From(Players[player]);}
            Events.Add(ev);return ev;
        }
        public CommandResult Issue(GameCommand c)
        {
            if(c==null||c.player<0||c.player>=Players.Length)return CommandResult.Fail("Invalid player");
            if(!System.Enum.IsDefined(typeof(CommandKind),c.kind)||!SnapshotCodec.Finite(c.point))return CommandResult.Fail("Invalid command or destination");
            if(!FormationOrderValid(c))return CommandResult.Fail("Choose a valid movement formation");
            c.actors??=Array.Empty<int>();
            if(IsMatchEnded)return CommandResult.Fail("Match has ended");
            if(!IsPlayerActive(c.player))return CommandResult.Fail("Player is eliminated or resigned");
            if(Paused)return CommandResult.Fail("Resume before issuing orders");
            if(c.kind==CommandKind.CivilizationAction)return UseTradition(c);
            if(c.kind==CommandKind.ExportPolicy)return SetExportPolicy(c);
            if(c.kind==CommandKind.FireDiscipline)return SetFireDiscipline(c);
            if(c.kind==CommandKind.StartTradeMonopoly)return StartTradeMonopoly(c.player);
            if(c.kind==CommandKind.FundCommerceContract)return FundCommerceContract(c);
            if(c.kind==CommandKind.SendAllyAid)return SendAllyAid(c);
            if(c.kind==CommandKind.RequestAllyAid)return CommandResult.Fail("Aid requests need an AI ally");
            if(c.kind==CommandKind.StartRecurringAllyAid||c.kind==CommandKind.CancelRecurringAllyAid)
                return CommandResult.Fail("Recurring aid needs the match scheduler");
            if(c.kind==CommandKind.RequestAllyTactic)return CommandResult.Fail("Battlefield requests need an AI ally");
            if(c.kind==CommandKind.SetAllyTrainingFocus)return CommandResult.Fail("Army focus needs an AI ally");
            if(c.kind==CommandKind.SetAllyStrategy)return CommandResult.Fail("Ally strategy needs an AI ally");
            if(c.kind==CommandKind.SetTeamAgeBudget)return CommandResult.Fail("Team age budget needs the match scheduler");
            if(c.kind==CommandKind.BuildPalisadeLine)return BuildPalisadeLine(c);
            if(c.kind==CommandKind.ConvertPalisadeGate)return ConvertPalisadeGate(c);
            if(c.kind==CommandKind.TogglePalisadeGate)return TogglePalisadeGate(c);
            if(c.kind==CommandKind.SetPalisadeGatePolicy)return SetPalisadeGatePolicy(c);
            if(c.kind==CommandKind.Resign)return ResignPlayer(c.player);
            if(c.kind==CommandKind.SetShipmentReceiver)return Players[c.player].civilization switch
            {Haudenosaunee=>SetRelayShipmentReceiver(c),Inca=>SetIncaShipmentReceiver(c),_=>SetDaimyoShipmentReceiver(c)};
            if(c.kind==CommandKind.Disband)return DisbandUnits(c);
            if(c.kind==CommandKind.NizamStance)return SetNizamStance(c);
            if(c.kind==CommandKind.NizamAssault)return UseNizamAssault(c);
            if(c.kind==CommandKind.RavineSprint)return SprintRavine(c);
            if(c.kind==CommandKind.RidgeJavelin)return LaunchRidgeJavelin(c);
            if(c.kind==CommandKind.GalleassRam)return BeginGalleassRam(c);
            if(c.kind==CommandKind.GalleassRoundel)return LaunchGalleassRoundel(c);
            if(c.kind==CommandKind.SloopBroadside)return FireSloopBroadside(c);
            if(c.kind==CommandKind.FullSteam)return EngageFullSteam(c);
            if(c.kind==CommandKind.IroncladBombardment)return LaunchIroncladBombardment(c);
            if(c.kind==CommandKind.TexasFortMuster)return SetTexasFortMuster(c);
            if(c.kind==CommandKind.CaliforniaBearFlag)return RaiseBearFlag(c);
            if(c.kind==CommandKind.PlantTexasFlag)return RaiseTexasFlag(c);
            if(c.kind==CommandKind.RansomExplorer)return RansomExplorer(c);
            if(c.kind==CommandKind.ToggleMode)
            {int n=0;foreach(int id in c.actors){var e=Get(id);if(e!=null&&e.Alive&&e.owner==c.player&&e.def.meleeDamage>0&&RangedRange(e)>2&&!NizamAssaultActive(e)){e.forceMelee=!e.forceMelee;n++;}}return n>0?CommandResult.Ok("Combat mode changed"):CommandResult.Fail("No mode-switching units selected");}
            if(c.kind==CommandKind.Spyglass)return UseSpyglass(c);
            if(c.kind==CommandKind.TempleTranscendence)return UseTempleTranscendence(c);
            if(c.kind==CommandKind.IndianInspiration)return UseInspiration(c);
            if(c.kind==CommandKind.IndianCeasefire)return UseCeasefire(c);
            if(c.kind==CommandKind.HausaUniversityMode)return SetHausaUniversityMode(c);
            if(c.kind==CommandKind.HausaSellCattle)return SellHausaCattle(c);
            if(c.kind==CommandKind.LakotaCeremony)return SetLakotaCeremony(c);
            if(c.kind==CommandKind.IncaCeremony)return SetIncaCeremony(c);
            if(c.kind==CommandKind.EthiopianMonasteryMode)return SetEthiopianMonasteryMode(c);
            if(c.kind==CommandKind.Informers)return UseInformers(c);
            if(c.kind==CommandKind.ConsulateRelation||c.kind==CommandKind.ConsulateRecruit)return IssueConsulateCommand(c);
            if(c.kind==CommandKind.TradeMode)return SetTradeMode(c);
            if(c.kind==CommandKind.DojoMode)return SetDojoMode(c);
            if(c.kind==CommandKind.SummerPalaceMode)return SetSummerPalaceMode(c);
            if(c.kind==CommandKind.TradeRoute)return SetCaravanRoute(c);
            if(c.kind==CommandKind.UpgradeTradeRoute)return StartTradeRouteUpgrade(c);
            if(c.kind==CommandKind.Market)return ExchangeAtMarket(c);
            if(c.kind==CommandKind.ItalianTradeContract)return QueueItalianContract(c);
            if(c.kind==CommandKind.Manufacture)return StartManufacture(c);
            if(c.kind==CommandKind.ToggleShield)return ToggleShield(c);
            if(c.kind==CommandKind.ToggleStealth)return ToggleStealth075(c);
            if(c.kind==CommandKind.ToggleAutoHeal)return ToggleAutoHeal076(c);
            if(TryHandleNavalTransportCommand(c,out var navalResult))return navalResult;
            if(c.kind==CommandKind.NeutralAlliance||c.kind==CommandKind.NeutralRecruit||c.kind==CommandKind.NeutralResearch||c.kind==CommandKind.SettlementSupport)return IssueNeutralCommand(c);
            if(c.kind==CommandKind.Order)return IssueOrders(c);
            if(c.kind==CommandKind.Rally)return SetRally(c);
            if(c.kind==CommandKind.Ungarrison)
            {
                int n=0;foreach(int id in c.actors){var e=Get(id);if(e==null||!e.Alive||e.owner!=c.player||e.def.kind!=EntityKind.Building)continue;
                    if(!ReleaseGarrison(e,false))continue;n++;}
                return n>0?CommandResult.Ok():CommandResult.Fail("Garrison exit blocked or no valid building");
            }
            var economic=HandleEconomicCommand(c);
            if(economic.accepted&&c.kind==CommandKind.Build)foreach(int id in c.actors){var actor=Get(id);if(actor!=null&&actor.owner==c.player)BreakStealth075(actor);}
            return economic;
        }
        private CommandResult IssueOrders(GameCommand c)
        {
            if(!System.Enum.IsDefined(typeof(OrderKind),c.order))return CommandResult.Fail("Invalid order");
            if(c.order==OrderKind.Heal)return IssueHealOrders076(c);
            if(c.order==OrderKind.Convert)return IssueIncaConversion(c);
            if(c.order==OrderKind.GalleassRam)return CommandResult.Fail("Use the Galleass ram command");
            if(c.order==OrderKind.PatrolOrigin)return CommandResult.Fail("Use Patrol to set a route");
            bool patrol=c.order==OrderKind.Patrol;
            bool fleetFormation=IsNavalFormation(c.formation);
            if(patrol&&(c.target!=0||!SpyglassMapPoint(c.point)))return CommandResult.Fail("Choose a patrol waypoint on the map");
            bool waterPatrol=patrol&&IsWater(c.point)&&!Layout.IsBridge(c.point);
            if(c.order==OrderKind.Scout&&c.target!=0)return CommandResult.Fail("Scout orders do not target an entity");
            if(c.order==OrderKind.DeployTown)return CommandResult.Fail("Use Build Town Center with a covered wagon");
            if(c.order==OrderKind.DeployDojo)return CommandResult.Fail("Use Build Dojo with a Dojo Rickshaw");
            if(c.order==OrderKind.DeployPasture)return CommandResult.Fail("Use the Pasture Wagon's Sheepfold command");
            if(c.order==OrderKind.DeployBank)return CommandResult.Fail("Use the Bank Wagon's construction command");
            if(c.order==OrderKind.DeployMonastery)return CommandResult.Fail("Use the Mountain Monastery Builder's construction command");
            if(c.order==OrderKind.DeployAlliance)return CommandResult.Fail("Use the alliance builder's construction command");
            if(c.order==OrderKind.DeployCaliforniaWagon)return CommandResult.Fail("Use the wagon's placement command");
            if(IsFieldWorksOrder(c.order))return CommandResult.Fail("Use the Field Works Wagon construction command");
            if(c.order==OrderKind.DeployRidgeCitadel)return CommandResult.Fail("Use Deploy Ridge Citadel with a Ridgeworks Pack Train");
            if(c.order==OrderKind.Embark||c.order==OrderKind.Disembark||c.order==OrderKind.TransportBerth||c.order==OrderKind.DockRepair)return CommandResult.Fail("Use the transport or harbor command");
            var actors=new List<EntityState>();
            var included=new HashSet<int>();
            foreach(int id in c.actors)
            {
                var e=Get(id);
                if(e==null||!e.Alive||e.owner!=c.player||e.def.kind!=EntityKind.Unit||e.garrisonedIn!=0||!included.Add(id))continue;
                if(patrol&&(!CanPatrol(e)||e.def.waterborne!=waterPatrol))continue;
                if(c.formation!=MovementFormation.Automatic&&c.order==OrderKind.AttackMove&&e.def.civilian&&
                    !KeepsEscortCourse(c.formation,e))continue;
                actors.Add(e);
            }
            actors.RemoveAll(e=>IsEdibleLivestock(e.def.id)&&(e.livestockHarvesting||
                c.order is not (OrderKind.Move or OrderKind.Stop)&&(e.def.id!=IncaLlama||c.order!=OrderKind.Garrison)));
            if(actors.Count==0)return CommandResult.Fail(patrol?
                "Choose ground for soldiers or open water for warships":"Select mobile units that can perform this order");
            if(c.order is not (OrderKind.Stop or OrderKind.Hold))
            {
                var first=actors[0];
                actors.RemoveAll(IsTrainingTransportRecruiting);
                if(actors.Count==0)return CommandResult.Fail(TrainingTransportAnchored(first)+"; cancel recruitment to sail");
            }
            if(fleetFormation&&(actors.Count<2||actors.Exists(unit=>!unit.def.waterborne)))
                return CommandResult.Fail("Select at least two ships for this fleet formation");
            ResourceSighting survey=default;
            if(c.order==OrderKind.SurveyResource&&
                (!Players[c.player].resourceSightings.TryGetValue(c.target,out survey)||
                    Fog.At(c.player,survey.position)==VisibilityState.Unexplored))
                return CommandResult.Fail("Choose a previously scouted resource site");
            var target=c.order==OrderKind.SurveyResource?null:Get(c.target);
            bool targeted=c.order is OrderKind.Attack or OrderKind.Gather or OrderKind.Build or OrderKind.Repair or
                OrderKind.Garrison or OrderKind.Claim or OrderKind.Manufacture or OrderKind.Inspire;
            if(targeted&&(target==null||!IsVisible(c.player,target)))return CommandResult.Fail("Target is not currently visible");
            if(c.order==OrderKind.Gather&&target.def.id==MountainMonastery)
            {
                if(MonasteryGatherTarget(c.player,target) is not EntityState mine||!mine.Alive)
                    return CommandResult.Fail("Choose your completed Mountain Monastery over a working mine");
                target=mine;c.target=mine.id;
            }
            if(c.order==OrderKind.Gather&&target.def.id==LakotaTribalMarketplace)
            {
                if(TribalMarketplaceGatherTarget(c.player,target) is not EntityState mine||!mine.Alive)
                    return CommandResult.Fail("Choose your completed Tribal Marketplace beside a working mine");
                target=mine;c.target=mine.id;
            }
            if(c.order==OrderKind.Claim){string reason=TreasureReason(c.player,target);if(reason!="")return CommandResult.Fail(reason);}
            if(c.order==OrderKind.Attack&&TreatyActive&&AreEnemies(c.player,target.owner))
                return CommandResult.Fail("Treaty is active. Rival players cannot be attacked yet.");
            if(c.order==OrderKind.Attack&&CeasefireBlocksAttack(c.player,target))
                return CommandResult.Fail(CeasefireAttackMessage);
            if(c.order==OrderKind.Attack&&(!IsHostileTarget(c.player,target)||target.def.kind==EntityKind.Resource))return CommandResult.Fail("Choose an enemy");
            if((c.order==OrderKind.Build||c.order==OrderKind.Repair||c.order==OrderKind.Garrison)&&target.owner!=c.player)return CommandResult.Fail("Choose your own building");
            if(c.order==OrderKind.Manufacture&&(target.owner!=c.player||target.def.id!="workshop"||!target.Complete||!Rules.Civ(Players[c.player].civilization).manufacturing))return CommandResult.Fail("Choose your completed workshop");
            if(c.order==OrderKind.Gather&&
                !(target.def.resource!=ResourceKind.None&&(target.def.kind==EntityKind.Resource||target.owner==c.player)||
                  target.def.id==MexicanHacienda&&target.Complete&&target.owner==c.player&&CaliforniaHasRanchos(c.player)))
                return CommandResult.Fail("Choose a resource or an available Hacienda");
            if(c.order==OrderKind.Garrison&&(target.def.kind!=EntityKind.Building||target.def.garrison<=0||!target.Complete))return CommandResult.Fail("This building cannot garrison units");
            bool needsSlots=!targeted&&IsWaypointOrder(c.order);
            // Resolve both channels before mutating any order. Mixed selections
            // keep independent spacing and cannot partially accept a failed move.
            var slots=needsSlots?new Vector2[actors.Count]:null;
            var formationGroups=needsSlots&&!patrol&&c.formation!=MovementFormation.Automatic&&nextFormationGroup>0?new int[2]:null;
            string fleetFallback="";
            if(needsSlots)
            {
                for(int domain=0;domain<2;domain++)
                {
                    var indices=new List<int>();float domainSpacing=1.8f;
                    for(int i=0;i<actors.Count;i++)if(actors[i].def.waterborne==(domain==1))
                    {indices.Add(i);domainSpacing=Mathf.Max(domainSpacing,actors[i].def.radius*4+.3f);}
                    if(indices.Count==0)continue;
                    var navigation=domain==1?WaterNavigation:Navigation;
                    if(c.formation!=MovementFormation.Automatic&&indices.Count>1&&
                        TryShapedFormation(c,c.formation,actors,indices,navigation,domainSpacing,slots))
                    {
                        if(formationGroups!=null)formationGroups[domain]=1;
                        continue;
                    }
                    if(fleetFormation)
                    {
                        if(TryShapedFormation(c,MovementFormation.Column,actors,indices,navigation,domainSpacing,slots))
                        {
                            if(formationGroups!=null)formationGroups[domain]=1;
                            fleetFallback=" · Column in narrow water";
                            continue;
                        }
                        fleetFallback=" · Dispersed in narrow water";
                    }
                    var points=navigation.FormationSlots(c.point,indices.Count,domainSpacing);
                    if(points.Count<indices.Count)return CommandResult.Fail("No room for this formation in its movement channel");
                    for(int i=0;i<indices.Count;i++)slots[indices[i]]=points[i];
                }
            }
            if(patrol)
                for(int i=0;i<actors.Count;i++)
                {
                    var unit=actors[i];
                    string reason=PatrolWaypointReason(unit,slots[i],c.append&&unit.orders.Count>0&&IsPatrolOrder(unit.orders.Peek().kind));
                    if(reason!="")return CommandResult.Fail(reason);
                }
            if(formationGroups!=null)
                for(int domain=0;domain<formationGroups.Length;domain++)
                    if(formationGroups[domain]!=0)
                        formationGroups[domain]=nextFormationGroup<int.MaxValue?nextFormationGroup++:0;
            int accepted=0;
            for(int i=0;i<actors.Count;i++)
            {
                var e=actors[i];if(c.order==OrderKind.Claim&&!CanClaimTreasure(e))continue;
                var orderKind=c.order==OrderKind.AttackMove&&KeepsEscortCourse(c.formation,e)?OrderKind.Move:c.order;
                if(c.order==OrderKind.Scout&&!CanScout(e))continue;
                if(c.order==OrderKind.SurveyResource&&!CanSurveyResource(e,survey))continue;
                if(c.order==OrderKind.Gather&&!CanGather(e,target))continue;
                if(c.order==OrderKind.Build&&(!CanConstruct(e,target)||
                    IsSteamer(e.def.id)&&!CanReachSteamerDockSite(e,target.def,target.position)))continue;
                if(c.order==OrderKind.Manufacture&&(!e.Worker||e.def.waterborne))continue;
                if(c.order==OrderKind.Garrison&&!CanUseShelter(e,target))continue;
                if(c.order==OrderKind.Attack&&!CanAttackTarget(e,target))continue;
                if(c.order==OrderKind.Inspire&&!CanGriotInspire(e,target))continue;
                if(c.order==OrderKind.Repair&&!(e.Worker&&target.def.kind==EntityKind.Building||e.def.repairArtillery&&(target.def.tags&Tags.Artillery)!=0))continue;
                if(e.def.civilian&&(orderKind==OrderKind.Attack||orderKind==OrderKind.AttackMove))continue;
                if(patrol||orderKind==OrderKind.Attack||orderKind==OrderKind.AttackMove||c.order==OrderKind.Build||c.order==OrderKind.Claim)BreakStealth075(e);
                CancelCaravan(e,"Manual order");
                if(e.shielded&&c.order!=OrderKind.Hold&&c.order!=OrderKind.Attack){e.shielded=false;e.shieldReadyAt=Time+2;}
                var previous=e.orders.Count>0?e.orders.Peek():null;
                var requested=c.order==OrderKind.SurveyResource?survey.position:targeted?target.position:needsSlots?slots[i]:c.point;
                if(patrol&&c.append&&previous!=null&&IsPatrolOrder(previous.kind))
                {
                    AppendPatrolWaypoint(e,requested);
                    accepted++;
                    continue;
                }
                bool append=c.append&&!patrol&&c.order!=OrderKind.Stop&&c.order!=OrderKind.Hold;
                bool sameTravel=!append&&SameTravelIntent(previous,orderKind,requested,c.target);
                if(!append)
                {
                    ClearHealing076(e);
                    if(c.order==OrderKind.Stop)e.autoHeal=false;
                    bool keepPreparation=sameTravel&&(orderKind==OrderKind.AttackMove||orderKind==OrderKind.Attack&&e.attackTarget==c.target);
                    e.orders.Clear();
                    if(!sameTravel)InvalidateCommandPath(e);
                    if(!keepPreparation){e.fireAt=-1;e.attackTarget=0;}
                }
                if(c.order==OrderKind.Stop||c.order==OrderKind.Hold){e.hold=c.order==OrderKind.Hold;e.status=e.hold?"Holding":"Idle";}
                else
                {
                    e.hold=false;
                    var order=sameTravel?previous:new UnitOrder(orderKind,requested,c.order==OrderKind.Scout?0:c.target);
                    order.formationGroup=formationGroups==null?0:formationGroups[e.def.waterborne?1:0];
                    e.orders.Enqueue(order);
                    if(patrol)e.orders.Enqueue(new UnitOrder(OrderKind.PatrolOrigin,e.position));
                    e.status=orderKind.ToString();
                }
                accepted++;
            }
            if(accepted==0)return CommandResult.Fail("No selected unit can perform that order");
            Emit("Command",c.player,actors[0].id,c.order+" ×"+accepted,accepted,c.target);return CommandResult.Ok(c.order+" order accepted"+fleetFallback);
        }
        private static bool SameTravelIntent(UnitOrder previous,OrderKind kind,Vector2 point,int target)
        {
            if(previous==null||previous.kind!=kind)return false;
            if(kind==OrderKind.Attack||kind==OrderKind.SurveyResource)return previous.target==target;
            return (kind==OrderKind.Move||kind==OrderKind.AttackMove)&&(previous.point-point).sqrMagnitude<.0001f;
        }
        private void InvalidateCommandPath(EntityState unit)
        {
            // A new intention may need a nearby destination. It must not inherit
            // the failed/exhausted-route retry clock or an earlier recovery detour.
            unit.path.Clear();unit.pathIndex=0;unit.pathVersion=-1;unit.pathRetryAt=Time;
            unit.pathAvoidsAllies=false;unit.detourUntil=0;unit.progressDistance=float.MaxValue;unit.progressAt=Time;unit.stuckFor=0;
            unit.recoveryProgressPosition=unit.position;unit.recoveryProgressAt=Time;
        }
        private bool resolvingTick;
        public void Tick(float dt=.1f)
        {
            if(Paused||IsMatchEnded||dt<=0)return;
            float previousTime=Time;
            resolvingTick=true;
            try
            {
                if(Time==0&&battleHistory.Count==0)CaptureBattlePoint(battleHistory);
                Time+=dt;TickTreaty();ExpireCeasefire(previousTime);ExpireTemporaryVision(previousTime);foreach(var e in Entities)e.previousPosition=e.position;TickEvacuations();
                TickDevelopmentIncome(previousTime);
                if((int)previousTime!=(int)Time)
                    foreach(var p in Players)if(p.apprenticesWaiting>0&&IsPlayerActive(p.id))SettleApprentice(p);
                TickTraditions(previousTime);
                TickWildlife(dt);
                RebuildSpatial();RefreshBerberNomadGroups();
                MaintainStealth075();
                var sw=System.Diagnostics.Stopwatch.StartNew();TickMovementCombat(dt);TickAutomaticPalisadeGates();
                LastCombatMs=Mathf.Max(0,(float)sw.Elapsed.TotalMilliseconds-LastNavigationMs);
                TickTransportCargo();
                TickLivestock(dt);
                MaintainStealth075();
                TickHealing076(dt);
                float tradeSpeed=TradeRouteSpeed;
                sw.Restart();TickEconomy(dt);TickLandmarks(dt,tradeSpeed);TickNeutralAllies(dt);TickMapObjectives(dt);scenarioRuntime?.Tick(dt);LastEconomyMs=(float)sw.Elapsed.TotalMilliseconds;
                if(Mathf.FloorToInt(Time*2)!=Mathf.FloorToInt(previousTime*2))TickExplorerRescues();
                RefreshTexasFlagHealth();
                if(Time>=fogAt){fogAt=Time+.4f;RefreshWorldVisibility();}
                else RefreshBuildingSightings();
            }
            finally{resolvingTick=false;}
            if(!IsMatchEnded)EvaluateElimination();
            RecordBattleInterval(previousTime);
        }
        private void RebuildSpatial()
        {
            griots.Clear();
            foreach(var bucket in spatial.Values)bucket.Clear();
            foreach(var e in Entities)if(e.Alive&&e.garrisonedIn==0)
            {
                if(e.def.id==Griot)griots.Add(e);
                int key=Mathf.FloorToInt(e.position.x/8)+Mathf.FloorToInt(e.position.y/8)*32;
                if(!spatial.TryGetValue(key,out var bucket)){bucket=new List<EntityState>();spatial[key]=bucket;}
                bucket.Add(e);
            }
            // Valid saved entity arrays can arrive in a different order. Keep
            // neighbor scans identical to incremental cross-bucket movement.
            foreach(var bucket in spatial.Values)for(int i=1;i<bucket.Count;i++)
                if(bucket[i-1].id>bucket[i].id){bucket.Sort((a,b)=>a.id.CompareTo(b.id));break;}
        }
        public IEnumerable<EntityState> Nearby(Vector2 center,float radius)
        {
            int minX=Mathf.FloorToInt((center.x-radius)/8),maxX=Mathf.FloorToInt((center.x+radius)/8),minY=Mathf.FloorToInt((center.y-radius)/8),maxY=Mathf.FloorToInt((center.y+radius)/8);
            for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++)if(spatial.TryGetValue(x+y*32,out var bucket))foreach(var e in bucket)if(e.Alive&&(e.position-center).sqrMagnitude<=radius*radius)yield return e;
        }
        public Vector2 WorkPoint(EntityState target,EntityState worker)
        {
            var delta=worker.position-target.position;if(delta.sqrMagnitude<.01f)delta=Vector2.right;
            if(target.def.id=="dock"&&IsSteamer(worker.def.id))return SteamerDockBerth(worker,target.position);
            if(IsIncaMilitaryShelter(target.def.id)||IsPalisade(target.def.id))
            {
                Vector2 surface=WorkContactSurface(target,worker.position);
                Vector2 outward=worker.position-surface;
                if(outward.sqrMagnitude<.01f)
                {
                    surface=target.position+Vector2.down*target.def.depth*.5f;
                    outward=Vector2.down;
                }
                return NavigationFor(worker).NearestWalkable(surface+outward.normalized*(worker.def.radius+.78f),worker.def.radius);
            }
            float reach=target.def.kind==EntityKind.Building?Mathf.Max(target.def.width,target.def.depth)*.5f+worker.def.radius+.85f:target.def.radius+worker.def.radius+.45f;
            return NavigationFor(worker).NearestWalkable(target.position+delta.normalized*reach,worker.def.radius);
        }
        public float EdgeDistance(EntityState a,EntityState b)
        {
            if(b.def.id=="dock")return a.Worker&&!a.def.waterborne?DockLandEdgeDistance(a,b):Mathf.Max(0,BuildingFootprintDistance(b.def,b.position,a.position)-a.def.radius);
            if(b.def.kind==EntityKind.Building){Vector2 q=new Vector2(Mathf.Max(0,Mathf.Abs(a.position.x-b.position.x)-b.def.width*.5f),Mathf.Max(0,Mathf.Abs(a.position.y-b.position.y)-b.def.depth*.5f));return Mathf.Max(0,q.magnitude-a.def.radius);}
            return Mathf.Max(0,Vector2.Distance(a.position,b.position)-a.def.radius-b.def.radius);
        }
    }
}
