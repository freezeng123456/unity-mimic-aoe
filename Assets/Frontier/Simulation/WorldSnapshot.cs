using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Frontier
{
    [Serializable] public sealed class NavigationSnapshot
    { public int width,height,version; public bool[] blocked,terrain; }
    [Serializable] public sealed class IntPointSnapshot
    { public int id; public Vector2 point; }
    [Serializable] public sealed class IncomeSnapshot
    { public int source,target;public float amount;public string kind; }
    [Serializable] public sealed class PlayerSnapshot
    {
        public PlayerState state;public string[] technologies,sentCards,deck,ageHistory;
        public RewardJob[] rewards;public ShipmentJob[] shipments;public IntPointSnapshot[] enemyMemory;
        public BuildingSighting[] buildingSightings;
        public ResourceSighting[] resourceSightings;
    }
    [Serializable] public sealed class EntitySnapshot
    {
        public string definition;public EntityState state;
        public UnitOrder[] orders;public Vector2[] path;public ProductionJob[] queue;public int[] occupants;
    }
    [Serializable] public sealed class TreasureSnapshot
    { public int entity,definition;public int[] guards; }
    [Serializable] public sealed class SocketSnapshot {public int entity,waypoint;}
    [Serializable] public sealed class LandmarkDiscoverySnapshot {public int[] entities;}
    [Serializable] public sealed class WorldSnapshot
    {
        public const int CurrentSchema=6;
        public int schema=CurrentSchema,seed,maxAge,winner,nextId,caravanWaypoint,caravanDirection,tradeRouteTier;
        public int nextFormationGroup;
        public string rulesHash,mapId;public float time,fogAt,nextEvacuation;public bool paused;
        public PlayerSnapshot[] players;public EntitySnapshot[] entities;
        public BattleSample[] battleHistory=Array.Empty<BattleSample>();
        public SimEvent[] events;public ProjectileState[] projectiles;public Vector3[] terrainObstacles;
        public BurningArrowState[] burningArrows=Array.Empty<BurningArrowState>();
        public NavigationSnapshot landNavigation,waterNavigation;public int[] visibility;
        public SocketSnapshot[] sockets;public TreasureSnapshot[] treasures;
        public Vector2 caravanPosition;public int[] discoveries0,discoveries1,pendingEvacuations,fineRecoveryQueue;
        public IncomeSnapshot[] incomes;
        public NeutralAllianceState[] neutralAllies;public MapObjectiveState mapObjective;
        public int[] teams;
        public LandmarkDiscoverySnapshot[] discoveries;
        public bool hasScenarioDocument;
        public string scenarioHash="";
        public ScenarioDocument scenarioDocument;
        public ScenarioRuntimeState scenarioState;
        public bool sharedTeamResources;
    }
    public static class SnapshotCodec
    {
        public static string Hash(string text)
        {using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();}
        public static string RulesHash(RuleCatalog rules)=>Hash(JsonUtility.ToJson(rules));
        internal static bool MatchesEarlierAdditiveRules(RuleCatalog rules,string hash,out bool beforeFishTraps,out bool beforeFieldWorks,out bool beforePalisades)
        {
            beforeFishTraps=beforeFieldWorks=beforePalisades=false;
            var previous=Clone(rules);
            if(World.RemoveCivicOrders(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveDevelopmentRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveRegionalShipmentRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveHausaBritishRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveMoroccanRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveHausaHomeRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveBerberRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveAkanRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveFulaniRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveYorubaRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSonghaiRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveHausaExpansionRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveGriotRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveUniversityDistrictRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSomaliEconomyRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveColonialAllianceRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveMonasteryBuilderRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveAfricanShipmentRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveMercenaryShipmentRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveMercenaryContractorRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveAfricanRecruitmentRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveRegionalContractRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveContractRecruitmentRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveMexicanCoastalRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveEarlyFederalFleetRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveAmericanSteamFleetRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasSteamerRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasNavyRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasEconomyRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasFortificationRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasMarinesRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasFrontlineRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasCommandRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasStatehoodRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveCaliforniaUtilityWagonRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveCapitolIntelligenceRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveCaliforniaStatehoodRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveBearFlagRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveCaliforniaRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveTexasRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveGalleassRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSharedGalleonRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemovePortugueseGalleonRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemovePortugueseOrdenancaRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSpanishPapalGuardRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSpanishCrossbowRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSpanishReconquistaRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSpanishTrastamaraRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveSpanishUnctionRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemovePortugueseCommerceRules(previous)&&hash==RulesHash(previous))return true;
            if(World.RemoveDutchBankingRules(previous)&&hash==RulesHash(previous))return true;
            var addedRevolutions=Array.FindAll(previous.revolutions,route=>route.id is World.PolishHungarianUprising or World.PolishAmericanVolunteers);
            if(addedRevolutions.Length>0)
            {
                var routes=new HashSet<string>();
                var cards=new HashSet<string>();
                foreach(var route in addedRevolutions)
                {
                    routes.Add(route.id);
                    cards.UnionWith(route.cards);
                }
                previous.revolutions=Array.FindAll(previous.revolutions,route=>!routes.Contains(route.id));
                previous.entities=Array.FindAll(previous.entities,entity=>!routes.Contains(entity.requiredRevolution));
                previous.cards=Array.FindAll(previous.cards,card=>!cards.Contains(card.id));
                previous.techs=Array.FindAll(previous.techs,tech=>tech.id is not (World.PolishBorderDrill or World.PolishContinentalDrill));
                if(hash==RulesHash(previous))return true;
            }
            if(rules.Tech(World.PalisadeMasonry)!=null)
            {
                previous.techs=Array.FindAll(previous.techs,tech=>tech.id!=World.PalisadeMasonry);
                if(hash==RulesHash(previous))return true;
            }
            if(rules.Entity(World.PalisadeWall)!=null)
            {
                previous.entities=Array.FindAll(previous.entities,entity=>!World.IsPalisade(entity.id));
                beforePalisades=true;
                if(hash==RulesHash(previous))return true;
            }
            if(rules.Entity(World.FieldWorksWagon)!=null)
            {
                previous.entities=Array.FindAll(previous.entities,entity=>entity.id!=World.FieldWorksWagon);
                beforeFieldWorks=true;
                if(hash==RulesHash(previous))return true;
            }
            if(rules.Entity(World.FishTrap)==null)return false;
            previous.entities=Array.FindAll(previous.entities,entity=>entity.id!=World.FishTrap);
            beforeFishTraps=hash==RulesHash(previous);
            return beforeFishTraps;
        }
        public static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        public static bool Finite(Vector2 value)=>Finite(value.x)&&Finite(value.y);
        public static bool Finite(Cost value)=>Finite(value.food)&&Finite(value.wood)&&Finite(value.coin);
        public static IntPointSnapshot[] Points(Dictionary<int,Vector2> values)
        {
            var result=new List<IntPointSnapshot>();foreach(var item in values)result.Add(new IntPointSnapshot{id=item.Key,point=item.Value});
            result.Sort((a,b)=>a.id.CompareTo(b.id));return result.ToArray();
        }
        public static T Clone<T>(T value)=>JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
    }
    public partial class World
    {
        public WorldSnapshot CaptureState(bool includeEvents=true)
        {
            var snapshot=new WorldSnapshot{rulesHash=SnapshotCodec.RulesHash(Rules),seed=Seed,maxAge=MaxAge,mapId=MapId,
                hasScenarioDocument=HasScenario,scenarioHash=ScenarioHash,scenarioDocument=HasScenario?scenarioDocument:null,scenarioState=ScenarioState,
                winner=Winner,time=Time,paused=Paused,nextId=nextId,nextFormationGroup=nextFormationGroup,fogAt=fogAt,nextEvacuation=nextEvacuation,sharedTeamResources=SharedTeamResources,
                battleHistory=battleHistory.ToArray(),players=new PlayerSnapshot[Players.Length],entities=new EntitySnapshot[Entities.Count],events=includeEvents?Events.ToArray():Array.Empty<SimEvent>(),
                projectiles=Projectiles.ToArray(),terrainObstacles=TerrainObstacles.ToArray(),landNavigation=Navigation.CaptureState(),
                waterNavigation=WaterNavigation.CaptureState(),visibility=Fog.CaptureState(),caravanPosition=CaravanPosition,
                caravanWaypoint=caravanWaypoint,caravanDirection=caravanDirection,tradeRouteTier=TradeRouteTier,neutralAllies=CaptureNeutralAllies(),mapObjective=CaptureMapObjective()};
            if(burningArrows.Count>0)snapshot.burningArrows=burningArrows.FindAll(fire=>CanBurnBuilding(fire.owner,Get(fire.target))).ToArray();
            for(int i=0;i<Players.Length;i++)
            {
                var p=Players[i];snapshot.players[i]=new PlayerSnapshot{state=p.WithDetachedResources(),technologies=new List<string>(p.technologies).ToArray(),sentCards=new List<string>(p.sentCards).ToArray(),
                    deck=p.deck.ToArray(),ageHistory=p.ageHistory.ToArray(),rewards=p.rewards.ToArray(),shipments=p.shipments.ToArray(),
                    enemyMemory=SnapshotCodec.Points(p.enemyMemory),buildingSightings=CaptureBuildingSightings(p),
                    resourceSightings=CaptureResourceSightings(p)};
            }
            for(int i=0;i<Entities.Count;i++)
            {
                var e=Entities[i];snapshot.entities[i]=new EntitySnapshot{definition=e.def.id,state=e,orders=e.orders.ToArray(),path=e.path.ToArray(),queue=e.queue.ToArray(),occupants=e.occupants.ToArray()};
            }
            var sockets=new List<SocketSnapshot>();foreach(var s in TradeSockets)sockets.Add(new SocketSnapshot{entity=s.entity,waypoint=s.waypoint});snapshot.sockets=sockets.ToArray();
            var treasures=new List<TreasureSnapshot>();foreach(var t in Treasures)treasures.Add(new TreasureSnapshot{entity=t.entity,definition=Array.IndexOf(Rules.landmarks.treasures,t.definition),guards=t.guards.ToArray()});snapshot.treasures=treasures.ToArray();
            snapshot.discoveries0=Sorted(discoveredLandmarks[0]);snapshot.discoveries1=Sorted(discoveredLandmarks[1]);
            snapshot.teams=new int[Players.Length];snapshot.discoveries=new LandmarkDiscoverySnapshot[Players.Length];
            for(int i=0;i<Players.Length;i++){snapshot.teams[i]=Players[i].team;snapshot.discoveries[i]=new LandmarkDiscoverySnapshot{entities=Sorted(discoveredLandmarks[i])};}
            var evacuations=new List<int>();foreach(var e in pendingEvacuations)evacuations.Add(e.id);snapshot.pendingEvacuations=evacuations.ToArray();
            var recovery=new List<int>();foreach(var request in pendingFineRecoveryQueue)
                if(pendingFineRecoveries.TryGetValue(request.unit.id,out var current)&&ReferenceEquals(current,request)&&
                    ReferenceEquals(request.order,request.unit.orders.Count>0?request.unit.orders.Peek():null))recovery.Add(request.unit.id);
            snapshot.fineRecoveryQueue=recovery.ToArray();
            var incomes=new List<IncomeSnapshot>();foreach(var pair in gatherLog)
            {gatherLogTarget.TryGetValue(pair.Key,out int target);incomeKinds.TryGetValue(pair.Key,out string kind);incomes.Add(new IncomeSnapshot{source=pair.Key,target=target,amount=pair.Value,kind=kind});}
            incomes.Sort((a,b)=>a.source.CompareTo(b.source));snapshot.incomes=incomes.ToArray();
            // The returned snapshot owns its data; later ticks cannot mutate a pending save.
            return SnapshotCodec.Clone(snapshot);
        }
        private static string[] Sorted(HashSet<string> set){var list=new List<string>(set);list.Sort(StringComparer.Ordinal);return list.ToArray();}
        private static int[] Sorted(HashSet<int> set){var list=new List<int>(set);list.Sort();return list.ToArray();}
        public static World Restore(RuleCatalog rules,WorldSnapshot source)
        {
            ValidateSnapshot(rules,source);return RestoreOwned(rules,SnapshotCodec.Clone(source));
        }
        // Replay history already owns plain DTO copies. Clone only the eventless
        // state projection; repeated JSON serialization of the ledger would make
        // otherwise sparse seeks grow with the entire match history.
        internal static World RestoreReplay(RuleCatalog rules,WorldSnapshot projection,SimEvent[] ownedEvents)
        {
            ValidateSnapshot(rules,projection);
            if(projection.events.Length!=0||ownedEvents==null)throw new ArgumentException("Invalid replay projection");
            var s=SnapshotCodec.Clone(projection);s.events=ownedEvents;return RestoreOwned(rules,s);
        }
        static World RestoreOwned(RuleCatalog rules,WorldSnapshot s)
        {
            if(s.schema==2)
            {
                for(int i=0;i<2;i++)s.players[i].state.eliminated=s.players[i].state.resigned||s.winner>=0&&s.mapObjective.mode=="elimination"&&i!=s.winner;
                s.mapObjective.enemyPlayer=s.mapObjective.enemyProgress>0?1-s.mapObjective.player:-1;
            }
            var civilizations=new string[s.players.Length];var teams=new int[s.players.Length];
            for(int i=0;i<s.players.Length;i++){civilizations[i]=s.players[i].state.civilization;teams[i]=s.schema==2?i:s.teams[i];s.players[i].state.team=teams[i];}
            var world=s.hasScenarioDocument?new World(rules,s.scenarioDocument,civilizations,teams,s.maxAge):new World(rules,s.seed,civilizations,teams,s.maxAge,s.mapId);
            world.Entities.Clear();world.byId.Clear();world.Events.Clear();world.Projectiles.Clear();world.TradeSockets.Clear();world.Treasures.Clear();
            world.TerrainObstacles.Clear();world.TerrainObstacles.AddRange(s.terrainObstacles);
            for(int i=0;i<s.players.Length;i++)
            {
                var saved=s.players[i];var p=saved.state;
                p.technologies.UnionWith(saved.technologies);p.sentCards.UnionWith(saved.sentCards);p.deck.AddRange(saved.deck);p.ageHistory.AddRange(saved.ageHistory);
                p.rewards.AddRange(saved.rewards);p.shipments.AddRange(saved.shipments);foreach(var item in saved.enemyMemory)p.enemyMemory.Add(item.id,item.point);world.Players[i]=p;
                RestoreBuildingSightings(p,saved.buildingSightings);
                RestoreResourceSightings(p,saved.resourceSightings);
            }
            if(s.sharedTeamResources)world.LinkTeamTreasuries(false);
            foreach(var saved in s.entities)
            {
                var e=saved.state;e.def=rules.Entity(saved.definition);e.orders.Clear();foreach(var order in saved.orders)e.orders.Enqueue(order);
                e.path.AddRange(saved.path);e.queue.AddRange(saved.queue);e.occupants.AddRange(saved.occupants);world.Entities.Add(e);world.byId.Add(e.id,e);
            }
            world.Navigation.RestoreState(s.landNavigation);world.WaterNavigation.RestoreState(s.waterNavigation);world.Fog.RestoreState(s.visibility);
            world.Time=s.time;world.Paused=s.paused;world.Winner=s.winner;world.nextId=s.nextId;world.fogAt=s.fogAt;
            world.nextFormationGroup=s.nextFormationGroup;
            if(s.battleHistory!=null)world.battleHistory.AddRange(s.battleHistory);
            world.Events.AddRange(s.events);world.Projectiles.AddRange(s.projectiles);
            world.burningArrows.AddRange(s.burningArrows??Array.Empty<BurningArrowState>());
            foreach(var item in s.sockets)world.TradeSockets.Add(new TradeSocketState{entity=item.entity,waypoint=item.waypoint});
            foreach(var item in s.treasures)
            {var treasure=new TreasureState{entity=item.entity,definition=rules.landmarks.treasures[item.definition]};treasure.guards.AddRange(item.guards);world.Treasures.Add(treasure);}
            world.CaravanPosition=s.caravanPosition;world.caravanWaypoint=s.caravanWaypoint;world.caravanDirection=s.caravanDirection;world.TradeRouteTier=s.tradeRouteTier;
            for(int i=0;i<s.players.Length;i++)
            {world.discoveredLandmarks[i].Clear();world.discoveredLandmarks[i].UnionWith(s.schema==2?(i==0?s.discoveries0:s.discoveries1):s.discoveries[i].entities);}
            world.pendingEvacuations.Clear();foreach(int id in s.pendingEvacuations)world.pendingEvacuations.Add(world.Get(id));world.nextEvacuation=s.nextEvacuation;
            foreach(int id in s.fineRecoveryQueue)
            {var e=world.Get(id);var request=new FineRecoveryRequest{unit=e,order=e.orders.Count>0?e.orders.Peek():null};world.pendingFineRecoveries.Add(id,request);world.pendingFineRecoveryQueue.Enqueue(request);}
            foreach(var item in s.incomes){world.gatherLog[item.source]=item.amount;world.gatherLogTarget[item.source]=item.target;world.incomeKinds[item.source]=item.kind;}
            world.RestoreNeutralAllies(s.neutralAllies);world.RestoreMapObjective(s.mapObjective);world.RestoreCeasefire();
            if(world.HasScenario)world.RestoreScenarioState(s.scenarioState);
            if(rules.Entity(TexasGeneral)!=null&&Array.Exists(world.Players,p=>world.HasTexasRevolt(p.id))&&
                s.rulesHash!=SnapshotCodec.RulesHash(rules))
                foreach(var p in world.Players)if(world.HasTexasRevolt(p.id))world.ConvertTexasGeneral(p.id,false);
            world.InvalidateUniversityLinks();world.RebuildSpatial();return world;
        }
        public static void ValidateSnapshot(RuleCatalog rules,WorldSnapshot s)
        {
            static void Require(bool valid,string message){if(!valid)throw new ArgumentException("Invalid saved match: "+message);}
            Require(rules!=null&&s!=null,"missing state");Require(s.schema==2||s.schema==3||s.schema==5||s.schema==WorldSnapshot.CurrentSchema,"unsupported schema");
            var orderOwners=new HashSet<int>();
            var developmentOwners=new HashSet<int>();
            bool ValidDevelopment(int player,string id)
            {
                if(player<0||player>=s.players.Length||!developmentOwners.Add(player))return false;
                var state=s.players[player].state;
                return state.age>=3&&rules.Tech(id)?.civilization==state.civilization;
            }
            bool currentRules=s.rulesHash==SnapshotCodec.RulesHash(rules);
            bool beforeFishTraps=false,beforeFieldWorks=false,beforePalisades=false;
            Require(currentRules||SnapshotCodec.MatchesEarlierAdditiveRules(rules,s.rulesHash,out beforeFishTraps,out beforeFieldWorks,out beforePalisades),"rules changed; this save needs its original game version");
            Require((s.hasScenarioDocument?s.schema>=5&&s.mapId==MapTopology.Scenario:MapTopology.IsValid(s.mapId))&&s.maxAge>=1&&s.maxAge<=rules.ages.Length,"map or age cap");
            if(s.hasScenarioDocument)
            {
                Require(ScenarioCodec.Validate(s.scenarioDocument,rules)==""&&s.scenarioHash==ScenarioCodec.ContentHash(s.scenarioDocument)&&s.seed==s.scenarioDocument.seed,"scenario document identity");
            }
            else Require(string.IsNullOrEmpty(s.scenarioHash)&&(s.scenarioDocument==null||string.IsNullOrEmpty(s.scenarioDocument.id))&&(s.scenarioState==null||string.IsNullOrEmpty(s.scenarioState.documentHash)),"unexpected scenario identity");
            Require(SnapshotCodec.Finite(s.time)&&s.time>=0&&SnapshotCodec.Finite(s.fogAt)&&SnapshotCodec.Finite(s.nextEvacuation),"clock");
            Require(s.nextFormationGroup>=0,"formation group sequence");
            int count=s.players?.Length??0;
            Require(count>=2&&count<=4&&(s.schema!=2||count==2)&&s.winner>=-2&&s.winner<count&&s.entities!=null&&s.entities.Length<100000,"players or entities");
            Require(ValidBattleHistory(s,count),"battle history");
            MapLayout savedLayout=s.hasScenarioDocument?ScenarioCompiler.Compile(s.scenarioDocument,rules,count):MapLayout.Create(s.mapId,s.seed,count);
            int[] teams=s.schema==2?new[]{0,1}:s.teams;
            Require(teams!=null&&teams.Length==count,"team roster");var factions=new HashSet<int>();
            for(int i=0;i<count;i++){Require(teams[i]>=0&&teams[i]<=3,"team identity");factions.Add(teams[i]);}
            Require(factions.Count>=2,"at least two factions");
            bool expedition=s.mapObjective?.mode==ExpeditionRushMode;
            if(s.mapObjective?.mode==GrandMobilizationMode)
                Require(!s.hasScenarioDocument&&s.maxAge>=3&&Array.TrueForAll(s.players,
                    entry=>entry?.state!=null&&entry.state.age>=3),"mobilization opening");
            if(expedition)Require(!beforeFieldWorks&&!s.hasScenarioDocument&&s.schema==WorldSnapshot.CurrentSchema&&
                rules.Entity(FieldWorksWagon)!=null,"Expedition Rush requires a supported standard map");
            bool independence=s.mapObjective?.mode==IndependenceMode;
            if(independence)Require(!s.hasScenarioDocument&&s.schema==WorldSnapshot.CurrentSchema,"Independence requires a standard map");
            var ids=new HashSet<int>();int max=0;
            var formationGroups=new Dictionary<int,(int player,bool water,OrderKind kind)>();
            var warDogs=new int[count];var settlerWagons=new int[count];var daimyos=new int[count];var brahmins=new int[count];
            var committedSheep=new int[count];
            var committedCattle=new int[count];
            var committedGoats=new int[count];
            var mosqueSlots=new int[count];
            var arsenalSlots=new int[count];
            var britishFrigates=new int[count];
            var committedLlamas=new int[count];
            var committedRafts=new int[count];
            int[] LivestockCommitments(string id)=>id switch
            {
                Sheep=>committedSheep,
                IncaLlama=>committedLlamas,
                FulaniGoat=>committedGoats,
                _=>committedCattle
            };
            var pendingAgeWonders=new bool[count];var completedWonderAges=new int[count];var usedUniqueWonders=new int[count];
            bool activeCeasefire=false;
            var consulates=new int[count];var completedConsulates=new bool[count];var consulatePopulation=new int[count];
            var incaHouses=new int[count];var incaFestivals=new bool[count];
            var contractHouses=new int[count];var embassies=new int[count];var savedContracts=DrawPublicContracts(s.seed,s.mapId);
            var incaTambos=new int[count];var incaCouriers=new int[count];
            var bannerPopulation=new int[count];
            var russianBatchPopulation=new int[count];
            var influencePaidPopulation=new int[count];
            var monasteryClaims=new HashSet<int>();
            var tribalMarketplaceClaims=new HashSet<int>();
            var pendingConsulateResearch=new HashSet<(int,string)>();
            var pendingBritishChurchResearch=new HashSet<(int,string)>();
            var pendingYorubaResearch=new HashSet<(int,string)>();
            var pendingFulaniResearch=new HashSet<(int,string)>();
            var pendingAkanResearch=new HashSet<(int,string)>();
            var pendingBerberResearch=new HashSet<(int,string)>();
            var pendingHausaHomeResearch=new HashSet<(int,string)>();
            var berberNomads=new int[count];
            var berberSaltSlots=new int[count];
            var pendingSpanishInfantryResearch=new HashSet<(int,string)>();
            var pendingPortugueseInfantryResearch=new HashSet<(int,string)>();
            var pendingOttomanPalaceResearch=new HashSet<(int,string)>();
            var pendingTownLevies=new HashSet<(int,string)>();
            var italianContracts=new HashSet<int>();
            var dojos=new int[count];
            var stateCapitols=new int[count];
            var restoredMeiji=new bool[count];var imperialMeiji=new bool[count];var hasBritishRangers=new bool[count];
            var restoringMeiji=new bool[count];var researchingImperialMeiji=new bool[count];
            var roadCharterTeams=new HashSet<int>();
            var spanishAgeOrders=new bool[count];
            var spanishMissions=new bool[count];
            var spanishRiders=new int[count];
            for(int i=0;i<count;i++)
            {
                var p=s.players[i];Require(p?.state!=null&&p.state.id==i&&rules.Civ(p.state.civilization)!=null,"civilization");
                Require(ValidTradition(s,p.state),"civilization action state");
                Require(p.state.apprenticesWaiting==0||p.state.civilization==Italian&&p.state.apprenticesWaiting>0&&
                    p.technologies!=null&&p.state.apprenticesWaiting<=p.technologies.Length,"Italian apprentices");
                Require(ValidBuildingSightings(rules,s,i,teams),"enemy building sightings");
                Require(ValidResourceSightings(rules,s,p),"resource sightings");
                Require(s.schema==2||p.state.team==teams[i],"player team mismatch");
                Require(p.state.routeWatchUntil>=0&&p.state.routeWatchUntil<=s.time+35.01f,"route watch");
                Require(p.state.rangePelts>=0&&p.state.rangePelts<=60&&(p.state.rangePelts==0||s.mapId==MapTopology.BisonRange),"range pelts");
                Require(p.state.bridgeWatchUntil==0||(s.mapId==MapTopology.ThreeBridges&&p.state.bridgeWatchUntil>0&&
                    p.state.bridgeWatchUntil<=s.time+18.01f),"bridge watch");
                Require(p.state.expeditionFind==ExpeditionFind.None||(!s.hasScenarioDocument&&p.state.treasuresClaimed>0&&
                    p.state.expeditionFind==RegionalFind(s.mapId,s.seed)),"expedition prize");
                Require(s.schema==2||!p.state.resigned||p.state.eliminated,"resigned player state");
                Require(p.state.age>=1&&p.state.age<=s.maxAge&&SnapshotCodec.Finite(p.state.resources)&&SnapshotCodec.Finite(p.state.xp),"player economy");
                if(s.sharedTeamResources)
                    for(int ally=0;ally<i;ally++)
                        if(teams[ally]==teams[i])
                            Require(p.state.resources.Equals(s.players[ally].state.resources),"team resource balances disagree");
                Require(SnapshotCodec.Finite(p.state.influence)&&p.state.influence>=0&&p.state.influence<=InfluenceLimit&&
                    (UsesInfluence(p.state.civilization)||p.state.influence==0),"Influence balance");
                float levyReadyAt=p.state.texasLevyReadyAt;
                Require(SnapshotCodec.Finite(levyReadyAt)&&levyReadyAt>=0&&levyReadyAt<=s.time+TexasLevyCooldown+.01f&&
                    (levyReadyAt==0||p.state.revolutionId==TexasRevolt&&Array.IndexOf(p.technologies,TexasLevy)>=0),"Texas levy cooldown");
                var diplomacy=p.state;
                bool activeRelation=!string.IsNullOrEmpty(diplomacy.consulateRelation);
                bool pendingRelation=!string.IsNullOrEmpty(diplomacy.consulatePendingRelation);
                float relationTime=diplomacy.consulateRelationReadyAt;
                Require(SnapshotCodec.Finite(diplomacy.export)&&diplomacy.export>=0&&
                    (UsesExport(diplomacy.civilization)||diplomacy.export==0&&!activeRelation&&!pendingRelation)&&
                    (!activeRelation||diplomacy.age>=2&&PermitsRelation(diplomacy.civilization,diplomacy.consulateRelation))&&
                    SnapshotCodec.Finite(relationTime)&&(pendingRelation?
                        diplomacy.age>=2&&PermitsRelation(diplomacy.civilization,diplomacy.consulatePendingRelation)&&
                        diplomacy.consulatePendingRelation!=diplomacy.consulateRelation&&relationTime>=ConsulateNegotiationSeconds&&
                        (diplomacy.eliminated||relationTime>s.time)&&relationTime<=s.time+ConsulateNegotiationSeconds+.01f:
                        relationTime==0),"Consulate economy or negotiation");
                float spyglass=p.state.spyglassReadyAt;
                Require(SnapshotCodec.Finite(spyglass)&&spyglass>=0&&spyglass<=s.time+SpyglassCooldown+.01f&&
                    (spyglass==0?p.state.spyglassPoint==Vector2.zero:p.state.civilization==Portuguese&&spyglass>=SpyglassCooldown&&
                    SpyglassMapPoint(p.state.spyglassPoint)),"spyglass cooldown or target");
                Require(ValidCoastalSurvey(p,p.state.gulfSurveyUntil,s.time,GulfSurveySeconds,GulfOfMexico)&&
                    ValidCoastalSurvey(p,p.state.michoacanSurveyUntil,s.time,MichoacanSurveySeconds,MichoacanCollege),
                    "Mexican coastal surveys");
                if(Array.IndexOf(p.technologies,MichoacanCollegeTech)>=0)
                    Require(PoliticalCardDelivered(p,MichoacanCollege)&&Array.IndexOf(p.technologies,MichoacanState)>=0,
                        "Michoacán College authorization");
                float informers=p.state.informersReadyAt;
                Require(SnapshotCodec.Finite(informers)&&informers>=0&&informers<=s.time+InformersCooldown+.01f&&
                    (informers==0||p.state.civilization==Japanese&&p.state.age>=2&&informers>=InformersCooldown),"Informers cooldown");
                Require(rules.market!=null&&rules.market.Valid&&p.state.marketFoodPressure>=rules.market.minPrice-rules.market.basePrice&&
                    p.state.marketFoodPressure<=rules.market.maxPrice-rules.market.basePrice&&p.state.marketWoodPressure>=rules.market.minPrice-rules.market.basePrice&&
                    p.state.marketWoodPressure<=rules.market.maxPrice-rules.market.basePrice&&SnapshotCodec.Finite(p.state.marketIncome)&&
                    SnapshotCodec.Finite(p.state.marketSold)&&SnapshotCodec.Finite(p.state.marketBought),"market economy");
                Require(p.technologies!=null&&p.sentCards!=null&&p.deck!=null&&p.ageHistory!=null&&p.rewards!=null&&p.shipments!=null&&p.enemyMemory!=null,"player collections");
                if(Array.IndexOf(p.technologies,PortugueseFeitorias)>=0)
                    Require(!independence&&diplomacy.civilization==Portuguese&&rules.Tech(PortugueseFeitorias)!=null,"Feitoria income authorization");
                if(p.state.spanishReconquistaLosses!=0||Array.IndexOf(p.technologies,SpanishReconquista)>=0)
                    Require(!independence&&p.state.civilization==Spanish&&rules.Tech(SpanishReconquista)!=null&&
                        p.state.spanishReconquistaLosses>=0&&p.state.spanishReconquistaLosses<=ReconquistaShipmentLimit*ReconquistaLossesPerRider&&
                        p.state.spanishReconquistaLosses<=p.state.losses,"Spanish Reconquista credit");
                bool trastamara=Array.IndexOf(p.technologies,SpanishTrastamara)>=0;
                if(trastamara||p.state.spanishAgeArrivals!=0||p.state.spanishTrastamaraRedeemed)
                    Require(!independence&&p.state.civilization==Spanish&&p.state.age>=2&&rules.Tech(SpanishTrastamara)!=null&&
                        p.state.spanishAgeArrivals>=0&&p.state.spanishAgeArrivals<=SpanishTrastamaraLimit&&
                        p.state.spanishAgeArrivals<=p.state.shipsSent&&(!p.state.spanishTrastamaraRedeemed||
                            trastamara&&p.state.age>=3&&p.state.spanishAgeArrivals==0),"Spanish age advancement state");
                if(Array.IndexOf(p.technologies,SpanishUnction)>=0)
                    Require(!independence&&diplomacy.civilization==Spanish&&rules.Tech(SpanishUnction)!=null,"Spanish Unction authorization");
                if(Array.IndexOf(p.technologies,PortugueseRoadCharter)>=0)
                {
                    Require(!independence&&diplomacy.civilization==Portuguese&&diplomacy.age>=2&&
                        rules.Tech(PortugueseRoadCharter)!=null,"Portuguese road charter authorization");
                    roadCharterTeams.Add(teams[i]);
                }
                restoredMeiji[i]=Array.IndexOf(p.technologies,MeijiRestorationTechnology)>=0;
                imperialMeiji[i]=Array.IndexOf(p.technologies,MeijiImperialTechnology)>=0;
                hasBritishRangers[i]=Array.IndexOf(p.technologies,BritishRangersTechnology)>=0;
                if(hasBritishRangers[i])
                    Require(diplomacy.civilization=="coast"&&diplomacy.age>=4&&Array.IndexOf(p.technologies,VeteranLongbow)>=0&&
                        Array.IndexOf(p.technologies,GuardLongbow)>=0,"Guard Rangers unlock");
                if(Array.IndexOf(p.technologies,GloriousRevolutionTechnology)>=0)
                    Require(!independence&&diplomacy.civilization=="coast"&&diplomacy.age>=2,"British church charter");
                if(Array.IndexOf(p.technologies,IncaCourierNetwork)>=0)
                    Require(diplomacy.civilization==Inca&&diplomacy.age>=2,"Inca courier network");
                foreach(var id in p.technologies)
                    if(IsBritishChurchResearch(id))
                    {
                        var reform=rules.Tech(id);
                        Require(reform!=null&&diplomacy.civilization=="coast"&&diplomacy.age>=reform.age&&
                            Array.IndexOf(p.technologies,reform.requires)>=0,"British church reform prerequisites");
                        if(id==QueensRangersTechnology)Require(Array.IndexOf(p.technologies,VeteranLongbow)>=0,"Veteran Rangers unlock");
                    }
                foreach(var order in ConsulateResearchOrders)if(Array.IndexOf(p.technologies,order.id)>=0)
                    Require(diplomacy.civilization==Japanese&&diplomacy.age>=order.age,"Consulate research recipient");
                Require((!restoredMeiji[i]||diplomacy.civilization==Japanese&&diplomacy.age>=4&&!activeRelation&&!pendingRelation&&MeijiRosterValid(rules))&&
                    (!imperialMeiji[i]||restoredMeiji[i]&&diplomacy.age>=5),"Meiji restoration or imperial phase");
                if(independence)Require(p.state.xp==0&&p.state.xpLevels==0&&p.state.shipmentTokens==0&&p.state.shipsSent==0&&
                    p.sentCards.Length==0&&p.shipments.Length==0&&p.state.politicalPhase==PoliticalPhase.Empire,
                    "Independence has no Home City or revolution activity");
                foreach(string id in p.technologies)
                {
                    Require(rules.Tech(id)!=null,"unknown technology");
                    Require(ValidMercenaryAdvancement(rules,p.state.civilization,p.state.age,id),"mercenary contractor technology");
                }
                foreach(string id in p.deck)Require(rules.Card(id)!=null,"unknown card");
                var pendingMercenaryContracts=new Dictionary<string,int>();
                foreach(var shipment in p.shipments)
                {
                    var card=rules.Card(shipment?.card);
                    Require(card!=null&&SnapshotCodec.Finite(shipment.elapsed)&&ValidShipmentQuote(p.state,card,shipment),"shipment and cargo quote");
                    int baseInfluence=BaseShipmentInfluence(card.id);
                    Require(MatchesLoyalInfluenceReceipt(shipment.paidInfluence,baseInfluence,
                        Array.IndexOf(p.technologies,LoyalWarriors)>=0),"shipment Influence payment");
                    Require(!shipment.hausaCattle||p.state.civilization==Hausa&&rules.Card(ShipLoyalWarriors)!=null,
                        "Hausa shipment livestock");
                    if(shipment.arganGoat)
                        Require(!independence&&ValidMoroccanResearch(rules,p,ArganTreePlanting)&&
                            Array.IndexOf(p.technologies,ArganTreePlanting)>=0,"Argan goat shipment receipt");
                    if(shipment.kanoBuilder)
                        Require(!independence&&ValidHausaHomeResearch(rules,p,KanoChronicle)&&
                            Array.IndexOf(p.technologies,KanoChronicle)>=0,"Kano Chronicle shipment receipt");
                    if(shipment.berberaFishingBoat)
                        Require(!independence&&ValidSomaliResearchOwner(rules,p,BerberaSeaport,savedLayout.HasWater)&&
                            Array.IndexOf(p.technologies,BerberaSeaport)>=0,"Berbera fishing boat shipment receipt");
                    if(IsAfricanShipmentCard(card.id))Require(shipment.hausaCattle==(p.state.civilization==Hausa),"African shipment livestock receipt");
                    if(IsMercenaryShipmentCard(card.id)||IsAfricanShipmentCard(card.id))
                    {
                        pendingMercenaryContracts.TryGetValue(card.id,out int pending);
                        pendingMercenaryContracts[card.id]=++pending;
                        int allowed=card.repeatable?p.state.shipsSent:
                            JapaneseDoubleShipment(p.state.civilization,card)&&Array.IndexOf(p.sentCards,card.id+SecondShipmentSuffix)>=0?2:1;
                        Require(DeckLibrary.CardAllowed(rules,p.state.civilization,card)&&p.state.age>=card.age&&
                            Array.IndexOf(p.deck,card.id)>=0&&Array.IndexOf(p.sentCards,card.id)>=0&&
                            shipment.elapsed>=0&&pending<=allowed,"mercenary shipment receipt");
                    }
                    if(PairedFleetSteamer(card.id)!=null)
                    {
                        bool route=card.id==TexasDualFleetCard
                            ?p.state.revolutionId==TexasRevolt&&p.state.politicalPhase!=PoliticalPhase.Empire
                            :p.state.civilization==UnitedStates&&p.state.politicalPhase==PoliticalPhase.Empire&&
                                Array.IndexOf(p.deck,card.id)>=0;
                        Require(!independence&&route&&p.state.age>=card.age&&Array.IndexOf(p.sentCards,card.id)>=0&&
                            shipment.elapsed>=0&&Array.FindAll(p.shipments,job=>job?.card==card.id).Length==1,"Paired fleet shipment");
                    }
                    if(card.id==FederalSloopsCard)
                        Require(DeckLibrary.CardAllowed(rules,p.state.civilization,card)&&p.state.age>=card.age&&
                            Array.IndexOf(p.deck,card.id)>=0&&Array.IndexOf(p.sentCards,card.id)>=0&&shipment.elapsed>=0&&
                            Array.FindAll(p.shipments,job=>job?.card==card.id).Length==1,"Federal Sloops shipment");
                    if(IsEdibleLivestock(card.unit))
                    {
                        Require(DeckLibrary.CardAllowed(rules,p.state.civilization,card)&&p.state.age>=card.age&&
                            shipment.elapsed>=0,"livestock shipment");
                        LivestockCommitments(card.unit)[i]+=card.count;
                    }
                    if(card.unit==IncaRaft)
                    {
                        Require(DeckLibrary.CardAllowed(rules,p.state.civilization,card)&&p.state.age>=card.age&&
                            shipment.elapsed>=0,"Inca raft shipment");
                        committedRafts[i]+=card.count;
                    }
                }
                if(Array.IndexOf(p.technologies,LoyalWarriors)>=0)
                    Require(p.state.age>=3&&DeckLibrary.CardAllowed(rules,p.state.civilization,rules.Card(ShipLoyalWarriors))&&
                        PoliticalCardDelivered(p,ShipLoyalWarriors),"loyal warriors delivery");
                if(Array.IndexOf(p.technologies,MercenaryLoyalty)>=0)
                    Require(p.state.age>=3&&DeckLibrary.CardAllowed(rules,p.state.civilization,rules.Card(ShipMercenaryLoyalty))&&
                        PoliticalCardDelivered(p,ShipMercenaryLoyalty),"mercenary loyalty delivery");
                if(Array.IndexOf(p.technologies,MississippiSteamers)>=0)
                    Require(!independence&&p.state.civilization==UnitedStates&&p.state.age>=3&&
                        PoliticalCardDelivered(p,MississippiSteamersCard), "Mississippi Steamers charter");
                if(Array.IndexOf(p.technologies,GobarauMinaret)>=0)
                    Require(p.state.civilization==Hausa&&rules.Card(GobarauMinaretCard)!=null&&
                        PoliticalCardDelivered(p,GobarauMinaretCard),"Gobarau Minaret delivery");
                if(Array.IndexOf(p.technologies,MassinaMadrasahs)>=0)
                    Require(p.state.civilization==Hausa&&p.state.age>=3&&rules.Card(MassinaMadrasahsCard)!=null&&
                        PoliticalCardDelivered(p,MassinaMadrasahsCard),"Massina Madrasahs delivery");
                if(Array.IndexOf(p.technologies,TimbuktuUniversity)>=0)
                    Require(p.state.civilization==Hausa&&p.state.age>=2&&rules.Card(TimbuktuUniversityCard)!=null&&
                        PoliticalCardDelivered(p,TimbuktuUniversityCard),"University of Timbuktu delivery");
                Require(ValidSonghaiHistory(rules,p),"Songhai history or alliance");
                bool hausaBakwai=Array.IndexOf(p.technologies,HausaBakwai)>=0;
                bool banzaBakwai=Array.IndexOf(p.technologies,BanzaBakwai)>=0;
                if(hausaBakwai||banzaBakwai)
                    Require(p.state.civilization==Hausa&&p.state.age>=2&&rules.Tech(HausaBakwai)!=null&&
                        (!banzaBakwai||hausaBakwai&&rules.Tech(BanzaBakwai)!=null),"Hausa expansion technologies");
                Require(ValidPapalGuardTechnologies(p),"Spanish Papal Guard technology prerequisites");
                Require(ValidPortugueseOrdenancaPlayer(rules,p),"Portuguese Ordenança prerequisites");
                ValidateOttomanPalacePlayer(rules,p,s.time,Require);
                var churchRewards=new HashSet<string>();
                var coastalRewards=new HashSet<(string,int)>();
                var contractorRewards=new HashSet<string>();
                int colonialCharters=0,kingdomRewards=0,kanoRewards=0,emirRewards=0;
                var allianceTokenRewards=new HashSet<string>();
                var allianceBuilderRewards=new HashSet<(string unit,string source)>();
                var berberaRewards=new HashSet<string>();
                foreach(var technology in p.technologies)
                {
                    Require(!IsCivicOrder(technology),"orders cannot be permanent technologies");
                    if(DevelopmentResearch(technology))Require(ValidDevelopment(p.state.id,technology),"development path ownership");
                    if(technology==FulaniCharter||FulaniResearch(technology))
                        Require(rules.Tech(technology)!=null&&ValidFulaniOwner(p),"Fulani technology ownership");
                    if(YorubaAllianceTech(technology)||YorubaResearch(technology))
                        Require(ValidYorubaTechnology(rules,p,technology),"Yoruba technology ownership");
                    if(IsColonialCharter(technology))
                        Require(rules.Tech(technology)?.civilization==diplomacy.civilization&&diplomacy.age>=2&&++colonialCharters==1,
                            "African colonial alliance charter");
                    if(BerberResearch(technology))
                        Require(ValidBerberOwner(p)&&rules.Tech(technology)!=null,"Berber technology ownership");
                    if(technology==HausaHomeCharter)
                        Require(rules.Tech(technology)!=null&&diplomacy.civilization==Hausa&&diplomacy.age>=3&&
                            Array.IndexOf(p.technologies,HausaCharter)<0,"Hausa homeland alliance");
                    if(technology==HausaMoroccanAlliance)
                        Require(diplomacy.civilization==Hausa&&diplomacy.age>=3&&Array.IndexOf(p.technologies,MoroccanCharter)<0,
                            "Moroccan alliance charter");
                    if(technology==HausaBritishCharter||BritishHausaResearch(technology))
                        Require(ValidHausaBritishOwner(p),"Hausa British alliance technology");
                    if(MoroccanResearch(technology))
                        Require(ValidMoroccanResearch(rules,p,technology),"Moroccan research ownership");
                    if(HausaHomeResearch(technology))
                        Require(ValidHausaHomeResearch(rules,p,technology),"Hausa homeland technology");
                    if(AkanResearch(technology))
                        Require(ValidAkanOwner(p)&&rules.Tech(technology)!=null,"Akan technology ownership");
                    if(IsColonialResearch(technology))
                        Require(rules.Tech(technology) is TechDef research&&research.civilization==diplomacy.civilization&&
                            Array.IndexOf(p.technologies,research.requires)>=0,"African alliance research");
                    if(SomaliEconomyResearch(technology))
                        Require((technology!=BerberaSeaport||!independence)&&ValidSomaliResearchOwner(rules,p,technology,savedLayout.HasWater),
                            "Somali economy research");
                }
                int monasteryRewards=0,fulaniRewards=0,arganRewards=0,bookRewards=0,britishCannons=0,britishArmies=0;
                foreach(var reward in p.rewards)
                {
                    if(!string.IsNullOrEmpty(reward?.technology))
                        Require(IsPalaceResearch(reward.technology)||reward.technology is BerberaSeaport or BanzaBakwai or HausaAkanAlliance or AkanGoldEconomy or KanoChronicle or BayajiddaEpic or ArganTreePlanting or ArmaGarrisons or HausaBritishCharter or BritishArmyResearch||
                            AllianceInfluenceReward(reward.technology)>0,"technology reward type");
                    if(reward?.technology==KanoChronicle)
                        Require(++kanoRewards==1&&ValidHausaHomeReward(rules,p,reward)&&reward.unit==HausaBuilder&&
                            reward.count>0&&reward.count<=p.state.shipsSent-p.shipments.Length,"Kano builder reward");
                    if(reward?.technology==BayajiddaEpic)
                        Require(++emirRewards==1&&ValidHausaHomeReward(rules,p,reward)&&reward.unit=="explorer"&&reward.count==1,
                            "Bayajidda Emir reward");
                    if(reward?.technology==BanzaBakwai)
                        Require(banzaBakwai&&rules.Entity(KingdomBuilder)!=null&&++kingdomRewards==1&&
                            reward.unit==KingdomBuilder&&reward.count==BanzaBuilderCount&&
                            reward.crates.Equals(new Cost())&&string.IsNullOrEmpty(reward.shipmentSource)&&
                            reward.shipmentSender==0,
                            "Banza Bakwai builder reward");
                    if(reward?.technology==HausaBritishCharter||reward?.unit==HausaHeavyCannon)
                        Require(ValidHausaBritishOwner(p)&&++britishCannons==1&&reward.technology==HausaBritishCharter&&
                            reward.unit==HausaHeavyCannon&&reward.count==1&&ValidAllianceLandReward(reward),"British age cannon reward");
                    if(reward?.technology==BritishArmyResearch||reward?.unit is HausaRedcoat or HausaImperialRocket)
                        Require(ValidHausaBritishOwner(p)&&++britishArmies==1&&Array.IndexOf(p.technologies,BritishArmyResearch)>=0&&
                            reward.technology==BritishArmyResearch&&reward.unit==HausaRedcoat&&reward.count==BritishArmyInfantry&&
                            ValidAllianceLandReward(reward),"British army reward");
                    if(reward?.unit==HausaArsenalWagon)
                    {
                        Require(ValidHausaBritishOwner(p)&&string.IsNullOrEmpty(reward.technology)&&
                            ValidAllianceLandReward(reward),"Arsenal Wagon age reward");
                        arsenalSlots[i]++;
                    }
                    if(reward?.unit==MoroccanBooks)
                        Require(rules.Entity(MoroccanBooks)!=null&&!independence&&++bookRewards==1&&ValidMoroccanOwner(p)&&
                            reward.count<=diplomacy.age&&BooksForAge(reward.count)!=null&&
                            (reward.count==2)==(Array.IndexOf(p.technologies,MoroccanCharter)>=0)&&
                            string.IsNullOrEmpty(reward.technology)&&ValidAllianceLandReward(reward),"Moroccan experience book reward");
                    if(reward?.unit==MoroccanMosqueWagon)
                    {
                        Require(ValidMoroccanOwner(p)&&string.IsNullOrEmpty(reward.technology)&&
                            ValidAllianceLandReward(reward),"Mosque Wagon age reward");
                        mosqueSlots[i]++;
                    }
                    if(reward?.technology==ArmaGarrisons||reward?.unit==MoroccanTowerBuilder)
                        Require(ValidMoroccanResearch(rules,p,ArmaGarrisons)&&Array.IndexOf(p.technologies,ArmaGarrisons)>=0&&
                            reward.unit==MoroccanTowerBuilder&&reward.technology==ArmaGarrisons&&ValidAllianceLandReward(reward),
                            "Arma builder reward");
                    if(reward?.technology==ArganTreePlanting)
                        Require(rules.Entity(FulaniGoat)!=null&&!independence&&++arganRewards==1&&
                            ValidMoroccanResearch(rules,p,ArganTreePlanting)&&Array.IndexOf(p.technologies,ArganTreePlanting)>=0&&
                            reward.unit==FulaniGoat&&reward.count>0&&reward.count<=p.state.shipsSent-p.shipments.Length&&ValidAllianceLandReward(reward),
                            "Argan goat reward");
                    if(reward?.unit==FulaniGoat&&reward.technology!=ArganTreePlanting)
                    {
                        Require(rules.Entity(FulaniGoat)!=null&&ValidFulaniReward(p,reward)&&++fulaniRewards==1&&
                            string.IsNullOrEmpty(reward.technology)&&string.IsNullOrEmpty(reward.shipmentSource)&&
                            reward.crates.Equals(new Cost()),"Fulani herd reward");
                    }
                    if(reward?.unit==KingdomBuilder)Require(reward.technology==BanzaBakwai,"Kingdom Builder reward source");
                    if(reward?.technology==BerberaSeaport)
                        Require(!independence&&savedLayout.HasWater&&Array.IndexOf(p.technologies,BerberaSeaport)>=0&&
                            berberaRewards.Add(reward.unit)&&reward.crates.Equals(new Cost())&&string.IsNullOrEmpty(reward.shipmentSource)&&
                            (reward.unit==DockWagon&&reward.count==1||reward.unit=="fishing_boat"&&reward.count>0&&
                                reward.count<=p.state.shipsSent-p.shipments.Length),"Berbera port reward");
                    if(AllianceInfluenceReward(reward?.technology)>0)
                        Require(Array.IndexOf(p.technologies,reward.technology)>=0&&
                            (!YorubaAllianceTech(reward.technology)||reward.technology==
                                (Array.IndexOf(p.technologies,YorubaImperialCharter)>=0?YorubaImperialCharter:YorubaCharter))&&
                            allianceTokenRewards.Add(reward.technology)&&
                            string.IsNullOrEmpty(reward.unit)&&reward.count==0&&reward.crates.Equals(new Cost()),"African alliance tokens");
                    if(reward?.technology is HausaAkanAlliance or AkanGoldEconomy||reward?.unit==AkanProspector)
                        Require(ValidAkanBuilderReward(rules,p,reward),"Akan builder reward source");
                    if(IsAllianceBuilder(reward?.unit)&&reward.unit!=KingdomBuilder)
                        Require(rules.Entity(reward.unit)!=null&&CanReceiveAllianceBuilder(reward.unit,diplomacy.civilization,p.technologies)&&
                            allianceBuilderRewards.Add((reward.unit,reward.technology??""))&&(reward.technology==KanoChronicle||reward.count==1)&&
                            reward.crates.Equals(new Cost()),"African alliance builder reward");
                    if(IsAllianceBuilder(reward?.unit)&&reward.unit!=KingdomBuilder&&!string.IsNullOrEmpty(reward.technology))
                        Require(reward.technology is HausaAkanAlliance or AkanGoldEconomy or KanoChronicle or ArmaGarrisons,"African alliance builder technology");
                    if(reward?.unit==MountainMonasteryBuilder)
                        Require(rules.Entity(MountainMonasteryBuilder)!=null&&diplomacy.civilization==Ethiopian&&
                            ++monasteryRewards<diplomacy.age&&reward.count==1&&string.IsNullOrEmpty(reward.technology)&&
                            reward.crates.Equals(new Cost()),"Mountain Monastery Builder age reward");
                    if(!string.IsNullOrEmpty(reward?.shipmentSource))
                        Require(ValidMexicanCoastalReward(s,i,reward)&&coastalRewards.Add((reward.shipmentSource,reward.shipmentSender)),"Mexican coastal delivery");
                    if(reward?.unit==FieldWorksWagon)
                        Require(expedition&&diplomacy.age>=2&&reward.count==1&&
                            string.IsNullOrEmpty(reward.technology)&&reward.crates.Equals(new Cost()),"Field Works Wagon age reward");
                    if(reward?.unit==IncaCourier)
                    {
                        Require(diplomacy.civilization==Inca&&diplomacy.age>=2&&reward.count==1&&
                            string.IsNullOrEmpty(reward.technology)&&reward.crates.Equals(new Cost()),"Inca age courier reward");
                        incaCouriers[i]++;
                    }
                    if(reward?.unit==BritishRanger||reward?.unit==BlackWatchHighlander)
                    {
                        string reform=ChurchRewardTechnology(reward);
                        Require(reform!=null&&Array.IndexOf(p.technologies,reform)>=0&&
                            (reward.unit!=BlackWatchHighlander||reward.count==BlackWatchCount)&&
                            reward.crates.Equals(new Cost())&&churchRewards.Add(reform),"British church reinforcement reward");
                    }
                    if(reward?.unit is RoyalHorseman or MountedRifleman)
                    {
                        string technology=reward.unit==RoyalHorseman?ImperialMercenaryContract:FortressMercenaryContract(p.state.civilization);
                        Require(Array.IndexOf(p.technologies,technology)>=0&&contractorRewards.Add(reward.unit)&&
                            Array.Exists(rules.ageChoices,choice=>choice.civilization==p.state.civilization&&choice.tech==technology&&
                                choice.unit==reward.unit&&choice.count==reward.count)&&
                            string.IsNullOrEmpty(reward.technology)&&reward.crates.Equals(new Cost()),"mercenary contractor age reward");
                    }
                    if(reward?.unit!=Daimyo)continue;
                    Require(p.state.civilization==Japanese&&p.state.age>=3&&Array.IndexOf(p.technologies,"japanese_shogunate_blessing")>=0&&
                        reward.count==1&&reward.crates.Equals(new Cost())&&daimyos[i]==0,"Daimyo wonder reward");
                    daimyos[i]++;
                }
            }
            Require(s.tradeRouteTier>=0&&s.tradeRouteTier<=2&&
                (s.tradeRouteTier==0||s.schema==WorldSnapshot.CurrentSchema&&
                    (s.maxAge>=TradeRouteUpgradeFor(s.tradeRouteTier).age||roadCharterTeams.Count>0)),"trade route tier");
            EntityState upgradingTradePost=null;
            Dictionary<int,EntitySnapshot> lakotaPlazas=null;
            var livingLakotaPlazas=new HashSet<int>();
            var livingIncaPlazas=new HashSet<int>();
            foreach(var saved in s.entities)
            {
                var e=saved?.state;Require(e!=null&&e.id>0&&ids.Add(e.id)&&e.owner>=-1&&e.owner<count&&rules.Entity(saved.definition)!=null,"entity identity");max=Math.Max(max,e.id);
                Require(SnapshotCodec.Finite(e.position)&&SnapshotCodec.Finite(e.hp)&&SnapshotCodec.Finite(e.construction)&&SnapshotCodec.Finite(e.remaining),"entity values");
                var definition=rules.Entity(saved.definition);
                Require(e.fireDiscipline==FireDiscipline.Automatic||e.owner>=0&&UsesFireDiscipline(definition)&&
                    (uint)e.fireDiscipline<=(uint)FireDiscipline.Silent,"fire discipline");
                Require(e.herdRunUntil==0||(!s.hasScenarioDocument&&e.owner<0&&definition.id is "deer" or LakotaBison&&
                    e.herdRunUntil>0&&e.herdRunUntil<=s.time+1.66f&&SnapshotCodec.Finite(e.facing)&&e.facing.sqrMagnitude<=1.01f),"herd flight");
                bool gate=IsPalisadeGate(definition.id);
                Require(!e.palisadeBreached||e.dead&&e.Complete&&e.owner>=0&&IsPalisade(definition.id),"breached palisade");
                if(IsPalisade(definition.id))
                {
                    Require(!beforePalisades&&e.owner>=0&&PalisadeAligned(definition,e.position)&&SpyglassMapPoint(e.position),"palisade identity");
                    if(gate&&!e.Complete)
                        Require(e.paidConstruction.wood>=PalisadeGateCost.wood&&(!e.Alive||e.palisadeGatePolicy==PalisadeGatePolicy.Automatic),
                            "gate foundation");
                    if(e.Alive)
                    {
                        Require(s.landNavigation?.blocked?.Length==16384&&s.waterNavigation?.blocked?.Length==16384,"palisade navigation");
                        foreach(var cell in RectangleCells(e.position,Vector2.right,definition.width,definition.depth))
                        {
                            Require(SpyglassMapPoint(cell)&&!savedLayout.IsWater(cell),"palisade cell");
                            int index=(int)cell.x+(int)cell.y*128;
                            bool blocked=!GateClearsPublicRoute(e);
                            Require(s.landNavigation.blocked[index]==blocked&&s.waterNavigation.blocked[index]==blocked,"palisade obstacle");
                        }
                    }
                }
                Require(e.palisadeGatePolicy==PalisadeGatePolicy.Manual||gate&&e.Alive&&
                    (e.palisadeGatePolicy==PalisadeGatePolicy.Automatic||e.palisadeGatePolicy==PalisadeGatePolicy.Locked&&e.Complete),"gate policy");
                Require(!e.palisadeGateOpen||gate&&e.Alive&&e.Complete&&
                    e.palisadeGatePolicy!=PalisadeGatePolicy.Locked,"open gate identity");
                if(definition.id==FieldWorksWagon)
                    Require(expedition&&e.owner>=0&&e.Complete,"Field Works Wagon identity");
                if(definition.id==FishTrap)
                    Require(!beforeFishTraps&&e.owner>=0&&savedLayout.IsWater(e.position),"fish trap location or rule catalog");
                Require(SnapshotCodec.Finite(e.ravineSprintReadyAt)&&e.ravineSprintReadyAt>=0&&e.ravineSprintReadyAt<=s.time+RavineSprintCooldown+.001f&&
                    (e.ravineSprintReadyAt==0||definition.id==IncaRavineRunner&&e.owner>=0&&e.Alive),"Ravine Runner sprint");
                Require(ValidGalleassCooldown(e.galleassRamReadyAt,s.time)&&ValidGalleassCooldown(e.galleassRoundelReadyAt,s.time)&&
                    (e.galleassRamReadyAt==0&&e.galleassRoundelReadyAt==0||definition.id==Galleass&&e.Alive&&e.Complete&&
                        e.owner>=0&&s.players[e.owner].state.civilization==Italian&&s.players[e.owner].state.age>=2),
                    "Galleass ability cooldown");
                Require(SnapshotCodec.Finite(e.ironcladBombardReadyAt)&&e.ironcladBombardReadyAt>=0&&
                    e.ironcladBombardReadyAt<=s.time+IroncladBombardCooldown+.001f&&
                    (e.ironcladBombardReadyAt==0||IsIronclad(definition.id)&&e.Alive&&e.Complete&&e.owner>=0),"Ironclad bombardment cooldown");
                Require(SnapshotCodec.Finite(e.sloopBroadsideReadyAt)&&e.sloopBroadsideReadyAt>=0&&
                    e.sloopBroadsideReadyAt<=s.time+SloopBroadsideCooldown+.001f&&
                    (e.sloopBroadsideReadyAt==0||definition.id==FederalSloop&&e.Alive&&e.Complete&&e.owner>=0&&
                        HasFederalSloops(s.players[e.owner].state.civilization)), "Sloop broadside cooldown");
                Require(SnapshotCodec.Finite(e.fullSteamReadyAt)&&e.fullSteamReadyAt>=0&&
                    e.fullSteamReadyAt<=s.time+FullSteamCooldown+.001f&&
                    (e.fullSteamReadyAt==0||IsSteamer(definition.id)&&e.Alive&&e.Complete&&e.owner>=0&&
                        ValidTrainingTransportOwner(s.players[e.owner],definition.id)), "Steamer ability cooldown");
                Require(SnapshotCodec.Finite(e.ridgeJavelinReadyAt)&&e.ridgeJavelinReadyAt>=0&&e.ridgeJavelinReadyAt<=s.time+RidgeJavelinCooldown+.001f&&
                    (e.ridgeJavelinReadyAt==0||definition.id==IncaRunner&&e.owner>=0&&e.Alive&&
                        s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=2),"Trail Warden javelin cooldown");
                Require(SnapshotCodec.Finite(e.explorerRecoverAt)&&e.explorerRecoverAt>=0&&
                    e.explorerRecoverAt<=s.time+ExplorerRecoveryDelay+.001f&&
                    (e.explorerRecoverAt==0||!s.hasScenarioDocument&&e.ExplorerDowned&&e.hp==0&&e.Complete&&e.owner>=0&&
                        RecoverableExplorer(definition.id,s.players[e.owner].state)&&e.garrisonedIn==0&&
                        saved.orders?.Length==0&&saved.path?.Length==0),"downed explorer");
                Require(SnapshotCodec.Finite(e.cordBindUntil)&&e.cordBindUntil>=0&&e.cordBindUntil<=s.time+CordBindDuration+.001f&&
                    (e.cordBindUntil==0||e.Alive&&IsCordBindTarget(definition)),"weighted cord bind");
                Require(SnapshotCodec.Finite(e.meleeSnareUntil)&&e.meleeSnareUntil>=0&&e.meleeSnareUntil<=s.time+MeleeSnareSeconds+.001f&&
                    (e.meleeSnareUntil==0||e.Alive&&e.owner>=0&&CanBeMeleeSnared(definition)),"melee snare");
                Require(SnapshotCodec.Finite(e.griotIntimidatedUntil)&&e.griotIntimidatedUntil>=0&&
                    e.griotIntimidatedUntil<=s.time+GriotIntimidationSeconds+.001f&&
                    (e.griotIntimidatedUntil==0||rules.Entity(Griot)!=null&&e.Alive&&e.owner>=0&&
                        definition.kind==EntityKind.Unit&&!definition.waterborne),"Griot intimidation");
                Require(e.hillsideWound.pulses==0||e.Alive&&e.Complete&&e.garrisonedIn==0&&IsHillsideWoundTarget(definition),
                    "hillside arrow target");
                if(e.Alive&&definition.id==IncaCourier)
                {
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=2,"Inca Road Courier");
                    incaCouriers[e.owner]++;
                }
                if(e.Alive&&definition.id==IncaTambo&&!s.hasScenarioDocument)
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=2&&
                        ++incaTambos[e.owner]<=IncaTamboLimit,"Inca Tambo ownership or limit");
                Require(!e.fulaniLongShot||definition.id==FulaniArcher&&e.owner>=0&&
                    Array.IndexOf(s.players[e.owner].technologies,FulaniMigrations)>=0,"Fulani long shot");
                if(IsEdibleLivestock(definition.id))
                {
                    Require(e.remaining>=0&&e.remaining<=LivestockMatureFood(definition.id)&&
                        (e.garrisonedIn==0||definition.id==IncaLlama&&!e.livestockHarvesting)&&
                        (!e.livestockHarvesting||e.owner>=0&&saved.orders?.Length==0),"livestock husbandry state");
                    if(e.Alive&&e.owner>=0)
                    {
                        Require(definition.id!=FulaniGoat||s.hasScenarioDocument||ValidFulaniOwner(s.players[e.owner])||
                            ValidMoroccanResearch(rules,s.players[e.owner],ArganTreePlanting)&&
                            Array.IndexOf(s.players[e.owner].technologies,ArganTreePlanting)>=0,"Fulani goat ownership");
                        LivestockCommitments(definition.id)[e.owner]++;
                    }
                }
                else Require(!e.livestockHarvesting,"livestock harvest identity");
                if(!s.hasScenarioDocument&&e.Alive&&definition.id==IncaRaft)
                {
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Inca&&savedLayout.HasWater,"Inca raft roster");
                    committedRafts[e.owner]++;
                }
                Require(e.nizamStance==NizamStance.Volley||definition.id==NizamFusilier&&
                    e.nizamStance is NizamStance.Stagger or NizamStance.Defend,"Nizam stance");
                if(!s.hasScenarioDocument&&e.Alive&&definition.id==NizamFusilier)
                    Require(e.owner>=0&&s.players[e.owner].state.civilization=="ottoman"&&s.players[e.owner].state.age>=3,"Nizam recipient");
                int chineseWonder=ChineseWonderBit(definition.id);
                int indianWonder=IndianWonderBit(definition.id);
                if(!s.hasScenarioDocument&&e.Alive&&definition.id==Brahmin)
                {
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Indian,"Brahmin ownership");
                    brahmins[e.owner]++;
                }
                if(!s.hasScenarioDocument&&e.Alive&&IsModernMeijiUnit(definition.id))
                    Require(e.owner>=0&&restoredMeiji[e.owner],"modern Japanese troop before restoration");
                if(!s.hasScenarioDocument&&e.Alive&&e.owner>=0&&restoredMeiji[e.owner]&&MeijiReplacements.ContainsKey(definition.id))
                    Require(false,"traditional Japanese troop after restoration");
                if(!s.hasScenarioDocument&&e.Alive&&definition.id==BritishRanger)
                    Require(e.owner>=0&&CanHaveBritishRangers(s.players[e.owner].technologies),"Ranger before reform");
                if(!s.hasScenarioDocument&&e.Alive&&definition.id==BlackWatchHighlander)
                    Require(e.owner>=0&&s.players[e.owner].state.civilization=="coast"&&
                        Array.IndexOf(s.players[e.owner].technologies,BlackWatchTechnology)>=0,"Black Watch before reform");
                if(!s.hasScenarioDocument&&e.Alive&&ContractBuildingLimit(definition.id)>0)
                    Require(e.owner>=0&&s.players[e.owner].state.age>=definition.age&&
                        (definition.id==NativeEmbassy?++embassies[e.owner]<=ContractBuildingLimit(definition.id):
                            ContractHouseFor(s.players[e.owner].state.civilization)==definition.id&&
                            ++contractHouses[e.owner]<=ContractBuildingLimit(definition.id)),"contract house ownership or limit");
                if(!s.hasScenarioDocument&&e.Alive&&e.owner>=0&&hasBritishRangers[e.owner])
                    Require(definition.id!="longbow","Longbowman after Rangers shipment");
                if(definition.id==Consulate&&e.Alive)
                {
                    if(!s.hasScenarioDocument)
                        Require(e.owner>=0&&UsesExport(s.players[e.owner].state.civilization)&&s.players[e.owner].state.age>=2&&
                            ++consulates[e.owner]<=1,"Consulate ownership or limit");
                    if(e.owner>=0&&e.Complete)completedConsulates[e.owner]=true;
                }
                if(definition.id==IncaHouse)
                {
                    if(e.Alive&&!s.hasScenarioDocument)
                        Require(e.owner>=0&&s.players[e.owner].state.civilization==Inca&&++incaHouses[e.owner]<=IncaHouseLimit,
                            "Terrace House ownership or limit");
                    Require(e.tradeMode==ResourceKind.None||
                        e.Complete&&e.owner>=0&&s.players[e.owner].state.civilization==Inca&&
                        (e.tradeMode==ResourceKind.Food||e.tradeMode==ResourceKind.Wood&&
                            Array.IndexOf(s.players[e.owner].technologies,IncaTimberWorkshops)>=0),"Terrace House supply");
                }
                if(e.ageWonderAge!=0||!string.IsNullOrEmpty(e.ageWonderChoice))
                {
                    int age=e.ageWonderAge;
                    Require(e.owner>=0&&IsAgeWonder(definition.id)&&definition.kind==EntityKind.Building&&
                        age>=2&&age<=s.maxAge&&e.construction>=0&&e.construction<=1,"age wonder identity");
                    var owner=s.players[e.owner].state;
                    var choice=FindConfiguredAgeChoice(rules,owner.civilization,age,e.ageWonderChoice);
                    var ageRule=rules.Age(age);
                    Require(WonderCivilization(owner.civilization)&&owner.civilization==definition.civilization&&
                        age<=owner.age+1&&choice?.wonder==definition.id&&
                        ageRule!=null&&e.paidConstruction.Equals(ageRule.cost),"age wonder route or payment");
                    int uniqueWonder=chineseWonder|indianWonder;
                    if(uniqueWonder!=0&&(e.Complete||e.Alive))
                    {
                        Require((usedUniqueWonders[e.owner]&uniqueWonder)==0,
                            chineseWonder!=0?"duplicate Chinese age wonder":"duplicate Indian age wonder");
                        usedUniqueWonders[e.owner]|=uniqueWonder;
                    }
                    if(e.Complete)
                    {
                        int ageBit=1<<age;
                        Require(age<=owner.age&&(completedWonderAges[e.owner]&ageBit)==0,"completed age wonder era");
                        completedWonderAges[e.owner]|=ageBit;
                    }
                    else if(e.Alive)
                    {
                        Require(age==owner.age+1&&!pendingAgeWonders[e.owner]&&owner.politicalPhase==PoliticalPhase.Empire,"pending age wonder era");
                        pendingAgeWonders[e.owner]=true;
                    }
                }
                else Require(s.hasScenarioDocument||!IsAgeWonder(definition.id)||!e.Alive||e.Complete,"unpaid age wonder foundation");
                if(chineseWonder!=0)
                {
                    float maximumDelay=definition.id switch
                    {
                        PorcelainTower=>1,ConfucianAcademy=>ConfucianCrowSeconds,TempleOfHeaven=>TempleTranscendenceSeconds,_=>0
                    };
                    bool validMode=definition.id==PorcelainTower?e.tradeMode>=ResourceKind.None&&e.tradeMode<=ResourceKind.Coin:e.tradeMode==ResourceKind.None;
                    bool inactive=e.nextEconomyLog==0&&e.tradeMode==ResourceKind.None;
                    Require(validMode&&SnapshotCodec.Finite(e.nextEconomyLog)&&e.nextEconomyLog>=0&&
                        (maximumDelay>0||e.nextEconomyLog==0)&&e.nextEconomyLog<=s.time+maximumDelay+.01f&&
                        (inactive||e.Complete&&e.owner>=0&&s.players[e.owner].state.civilization==Chinese),"Chinese wonder mode or clock");
                }
                if(definition.id==Torp)Require(SnapshotCodec.Finite(e.nextEconomyLog)&&e.nextEconomyLog>=0&&
                    e.nextEconomyLog<=s.time+1.01f,"Torp payment clock");
                Require((!e.hausaUniversityXp||definition.id==HausaUniversity&&e.owner>=0&&e.Complete&&s.players[e.owner].state.civilization==Hausa)&&
                    SnapshotCodec.Finite(e.hausaCattleAge)&&e.hausaCattleAge>=0&&e.hausaCattleAge<=HausaMatureAge&&e.hausaCattleAge<=s.time+.02f&&
                    (e.hausaCattleAge==0||definition.id==HausaZebu&&e.owner>=0&&s.players[e.owner].state.civilization==Hausa),
                    "Hausa University mode or Zebu maturity");
                if(definition.id==MountainMonastery)
                {
                    var mine=Array.Find(s.entities,m=>m?.state!=null&&m.state.id==e.monasteryMine);
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Ethiopian&&e.monasteryMode is >=0 and <=2&&
                        (s.hasScenarioDocument&&e.monasteryMine==0&&e.monasteryMode==0||
                        mine?.definition=="mine"&&mine.state.owner==-1&&(mine.state.position-e.position).sqrMagnitude<.01f&&
                        (!e.Alive||monasteryClaims.Add(e.monasteryMine))),"Mountain Monastery mine binding or output");
                }
                else if(definition.id==LakotaTribalMarketplace)
                {
                    var mine=Array.Find(s.entities,m=>m?.state!=null&&m.state.id==e.monasteryMine);
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Lakota&&e.monasteryMode==0&&
                        (s.hasScenarioDocument&&e.monasteryMine==0||
                        mine?.definition=="mine"&&mine.state.owner==-1&&
                        AdjacentTribalMarketplaceMine(definition,e.position,rules.Entity("mine"),mine.state.position)&&
                        s.terrainObstacles!=null&&DryResourceConnection(savedLayout,s.terrainObstacles,e.position,mine.state.position)&&
                        (!e.Alive||tribalMarketplaceClaims.Add(e.monasteryMine))),"Tribal Marketplace mine binding");
                }
                else Require(e.monasteryMine==0&&e.monasteryMode==0,"Unexpected mine worksite state");
                if(IsShrine(definition.id))
                    Require(SnapshotCodec.Finite(e.nextEconomyLog)&&e.nextEconomyLog>=0&&e.nextEconomyLog<=s.time+1.01f&&
                        e.tradeMode>=ResourceKind.None&&e.tradeMode<=ResourceKind.Coin,"Shrine payment clock or mode");
                if(definition.id==SacredCow)
                    Require(SnapshotCodec.Finite(e.nextEconomyLog)&&e.nextEconomyLog>=0&&e.nextEconomyLog<1,"Sacred Cow grazing clock");
                if(definition.id==TowerOfVictory)
                    Require(SnapshotCodec.Finite(e.nextEconomyLog)&&e.nextEconomyLog>=0&&e.nextEconomyLog<=s.time+InspirationCooldown+.01f&&
                        (e.nextEconomyLog==0||e.Complete&&e.owner>=0&&s.players[e.owner].state.civilization==Indian),"Tower of Victory inspiration clock");
                if(definition.id==TajMahal)
                {
                    Require(SnapshotCodec.Finite(e.nextEconomyLog)&&e.nextEconomyLog>=0&&e.nextEconomyLog<=s.time+CeasefireCooldown+.01f&&
                        (e.nextEconomyLog==0||e.nextEconomyLog>=CeasefireCooldown&&e.Complete&&e.owner>=0&&
                            s.players[e.owner].state.civilization==Indian),"Taj Mahal ceasefire clock");
                    if(CeasefireExpiry(e.nextEconomyLog)>s.time)
                    {
                        Require(!activeCeasefire,"overlapping ceasefires");
                        activeCeasefire=true;
                    }
                }
                if(!s.hasScenarioDocument&&definition.id==WarDog&&e.Alive)
                {
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Spanish,"War Dog ownership");
                    warDogs[e.owner]++;
                }
                if(!s.hasScenarioDocument&&definition.id==SettlerWagon&&e.Alive)
                {
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==German,"Settler Wagon ownership");
                    settlerWagons[e.owner]++;
                }
                if(!s.hasScenarioDocument&&definition.id==Daimyo&&e.Alive)
                {
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Japanese&&s.players[e.owner].state.age>=3,"Daimyo ownership");
                    daimyos[e.owner]++;
                }
                if(independence&&definition.id=="trade_post")
                    Require(e.tradeMode>=ResourceKind.None&&e.tradeMode<=ResourceKind.Coin&&(s.tradeRouteTier>0||e.tradeMode==ResourceKind.None),"Independence trade delivery");
                Require(ValidTraditionEntity(s,e,definition.id),"civilization cargo or mine");
                if(definition.id=="trade_post"&&e.tradeMode==ResourceKind.Influence)
                    Require(e.owner>=0&&AllowsTradeInfluence(rules,s.players[e.owner].state.civilization,s.tradeRouteTier,independence),
                        "African trade route Influence delivery");
                Require(e.berberNearbyNomads>=0&&e.berberNearbyNomads<=BerberGroupLimit&&
                    (definition.id==BerberNomad||e.berberNearbyNomads==0),"Berber Nomad group size");
                if(e.Alive&&!s.hasScenarioDocument&&definition.id is BerberNomad or BerberSaltCamel or BerberSaltMine)
                {
                    Require(e.owner>=0&&ValidBerberOwner(s.players[e.owner]),"Berber unit or salt mine ownership");
                    if(definition.id==BerberNomad)berberNomads[e.owner]++;
                    else berberSaltSlots[e.owner]++;
                    if(definition.id==BerberSaltMine)Require(e.Complete&&e.remaining>0&&e.remaining<=definition.amount,"Berber Salt Mine deposit");
                }
                if(e.prospectedMine)
                    Require(definition.id=="mine"&&e.owner==-1&&e.Complete&&e.remaining>=0&&e.remaining<=ProspectedGold,
                        "prospected gold seam");
                if(!s.hasScenarioDocument&&definition.id==TexasMarine&&e.Alive)
                    Require(e.owner>=0&&s.players[e.owner].state.revolutionId==TexasRevolt&&
                        Array.IndexOf(s.players[e.owner].technologies,TexasMarinesPermit)>=0,"Texian Marine ownership");
                if(StateCapitolAsset(definition.id)&&e.Alive)
                    Require(e.owner>=0&&HasRevolutionStatehood(s.players[e.owner])&&
                        (definition.id!=CaliforniaCapitol||++stateCapitols[e.owner]<=1),"State Capitol asset ownership and limit");
                if(definition.id==TexasHaciendaWagon&&e.Alive&&!s.hasScenarioDocument)
                    Require(e.owner>=0&&s.players[e.owner].state.revolutionId==TexasRevolt&&
                        (Array.IndexOf(s.players[e.owner].sentCards,TexasHaciendaWagonsCard)>=0||
                         PoliticalCardDelivered(s.players[e.owner],TexasFortifiedHaciendasCard)),"Texas Hacienda Wagon ownership");
                if(definition.id==Dojo&&e.Alive&&!s.hasScenarioDocument)
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Japanese&&s.players[e.owner].state.age>=3&&
                        ++dojos[e.owner]<=DojoLimit&&(e.Complete||e.wagonFoundation),"Dojo ownership, foundation or limit");
                if(definition.id is IncaRidgeworksTrain or IncaRidgeCitadel&&e.Alive&&!s.hasScenarioDocument)
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=3,"Ridgeworks ownership");
                if(definition.id==MountainMonasteryBuilder&&e.Alive&&!s.hasScenarioDocument)
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Ethiopian&&s.players[e.owner].state.age>=2,"Monastery Builder ownership");
                if(YorubaUnit(definition.id)&&e.Alive&&!s.hasScenarioDocument)
                    Require(e.owner>=0&&ValidYorubaTechnology(rules,s.players[e.owner],YorubaCharter)&&
                        Array.IndexOf(s.players[e.owner].technologies,YorubaCharter)>=0,"Yoruba warrior ownership");
                if(e.Alive&&!s.hasScenarioDocument&&BritishHausaAsset(definition.id))
                {
                    Require(e.owner>=0&&ValidHausaBritishOwner(s.players[e.owner]),"Hausa British alliance asset ownership");
                    if(definition.id is HausaArsenal or HausaArsenalWagon)arsenalSlots[e.owner]++;
                    if(definition.id==HausaArsenal)Require(e.Complete||e.wagonFoundation,"Arsenal Wagon foundation");
                    if(definition.id==HausaBritishFrigate)britishFrigates[e.owner]++;
                    if(definition.id is HausaRedcoat or HausaImperialRocket)
                        Require(Array.IndexOf(s.players[e.owner].technologies,BritishArmyResearch)>=0,"British Army unit ownership");
                }
                if(e.Alive&&!s.hasScenarioDocument&&MoroccanAsset(definition.id))
                {
                    Require(e.owner>=0&&ValidMoroccanOwner(s.players[e.owner]),"Moroccan alliance asset ownership");
                    if(definition.id is HausaMosque or MoroccanMosqueWagon)mosqueSlots[e.owner]++;
                    if(definition.id==HausaMosque)Require(e.Complete||e.wagonFoundation,"Mosque Wagon foundation");
                    if(definition.id==MoroccanMarksman)
                        Require(Array.IndexOf(s.players[e.owner].technologies,ArmaGarrisons)>=0,"Arma Marksman ownership");
                }
                if(e.Alive&&!s.hasScenarioDocument&&definition.id==MoroccanBooks)
                    Require(!independence&&e.owner>=0&&ValidMoroccanOwner(s.players[e.owner])&&e.remaining>0&&e.remaining<=500,
                        "Moroccan experience book state");
                if(IsAllianceBuilder(definition.id)&&e.Alive&&!s.hasScenarioDocument)
                    Require(e.owner>=0&&(definition.id is not (KingdomBuilder or SonghaiCampBuilder)||s.players[e.owner].state.age>=2)&&
                        CanReceiveAllianceBuilder(definition.id,s.players[e.owner].state.civilization,s.players[e.owner].technologies),
                        "African alliance builder ownership");
                Require(!e.wagonFoundation||e.Alive&&!e.Complete&&e.owner>=0&&e.paidConstruction.Equals(new Cost())&&
                    (definition.id=="dock"&&rules.Entity(DockWagon)!=null||
                     ValidAllianceFoundation(rules,definition.id,s.players[e.owner])||
                     definition.id==MountainMonastery&&rules.Entity(MountainMonasteryBuilder)!=null&&s.players[e.owner].state.civilization==Ethiopian||
                     definition.id=="town"&&s.players[e.owner].state.civilization==Portuguese||
                     definition.id==Dojo&&s.players[e.owner].state.civilization==Japanese&&s.players[e.owner].state.age>=3||
                     definition.id==IncaRidgeCitadel&&s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=3||
                     definition.id==Sheepfold&&DeckLibrary.EntityAllowed(rules,s.players[e.owner].state.civilization,PastureWagon)||
                     (definition.id is CaliforniaCapitol or "town" or MexicanHacienda ||
                         definition.id=="tower"&&rules.Entity(CaliforniaOutpostWagon)!=null ||
                         definition.id=="trade_post"&&rules.Entity(CaliforniaTradingPostWagon)!=null&&
                             Array.Exists(s.entities,site=>site.definition=="trade_socket"&&
                                 site.state.position==e.position&&Array.Exists(s.sockets,socket=>socket.entity==site.state.id)))&&
                         HasRevolutionStatehood(s.players[e.owner])||
                     definition.id=="bank"&&s.players[e.owner].state.civilization=="river"&&s.players[e.owner].state.age>=2&&rules.Entity(BankWagon)!=null||
                     expedition&&IsFieldWorksProject(rules,s.players[e.owner].state.civilization,definition.id)&&
                        s.players[e.owner].state.age>=FieldWorksAge(rules,s.players[e.owner].state.civilization,definition)),
                    "wagon foundation");
                Require(SnapshotCodec.Finite(e.stealthReadyAt)&&e.stealthReadyAt>=0&&SnapshotCodec.Finite(e.revealedUntil)&&e.revealedUntil>=0,"stealth timers");
                Require(!e.stealth||(definition.canStealth&&definition.scout&&definition.kind==EntityKind.Unit&&!definition.waterborne&&e.owner>=0&&e.Alive&&e.Complete&&e.garrisonedIn==0),"stealth capability or actor state");
                Require(SnapshotCodec.Finite(e.healingBlockedUntil)&&e.healingBlockedUntil>=0&&e.healingBlockedUntil<=s.time+HealingCombatDelay076+.01f&&SnapshotCodec.Finite(e.healingReviewAt)&&e.healingReviewAt>=0&&e.healingReviewAt<=s.time+HealingReviewDelay076+.01f,"healing timers");
                Require(e.healingTarget>=0,"healing target identity");
                Require(definition.healer||!e.autoHeal&&e.healingTarget==0&&e.healingReviewAt==0,"healing capability");
                Require(!definition.healer||definition.kind==EntityKind.Unit&&!definition.waterborne&&definition.healRate>0&&definition.healRange>0,"healer definition");
                if(e.work.kind==WorkKind.Heal)
                    Require(definition.healer&&e.work.target>0&&SnapshotCodec.Finite(e.work.time)&&e.work.time>=0&&
                        (Mathf.Abs(e.work.time-s.time)>.0001f||e.healingTarget==e.work.target),"healing work activity");
                Require(SnapshotCodec.Finite(e.incaConvertReadyAt)&&e.incaConvertReadyAt>=0&&
                    e.incaConvertReadyAt<=s.time+IncaConvertCooldown+.01f&&
                    (definition.id==IncaPriestess||e.incaConvertReadyAt==0&&e.work.kind!=WorkKind.Convert),"Inca conversion state");
                if(definition.id==IncaPriestess)
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=2&&
                        (e.work.kind!=WorkKind.Convert||e.work.target>0&&e.work.target<s.nextId&&SnapshotCodec.Finite(e.work.time)&&
                            e.work.time>=0&&e.work.time<=s.time),"Court Priestess identity or rite");
                ValidatePolishSite(s,e,definition.id,Require);
                Require(SnapshotCodec.Finite(e.factoryElapsed)&&e.factoryElapsed>=0,"factory progress");
                Require(ValidTexasFortMuster(e,definition.id,e.owner>=0?s.players[e.owner]:null),"Texas Fort muster");
                if(saved.definition=="factory")
                    Require(e.factoryMode is "food" or "wood" or "coin"||e.factoryMode=="artillery"&&
                        (e.owner<0||Array.IndexOf(s.players[e.owner].technologies,TexasRobberBaronsPermit)<0),"factory mode");
                // Clearing a completed/working path deliberately retains its old
                // cursor; it is reset when a new path is assigned. This is a legal
                // boundary state and must be preserved by an exact checkpoint.
                Require(saved.orders!=null&&saved.path!=null&&saved.queue!=null&&saved.occupants!=null&&e.pathIndex>=0&&(saved.path.Length==0||e.pathIndex<=saved.path.Length),"entity collections");
                if(definition.id==LakotaCommunityPlaza)
                {
                    Require(ValidLakotaCeremonyClock(s,e,independence)&&(!e.Alive||livingLakotaPlazas.Add(e.owner)),"Community Plaza mode, clock or limit");
                    lakotaPlazas??=new Dictionary<int,EntitySnapshot>();
                    lakotaPlazas.Add(e.id,saved);
                }
                else Require(e.lakotaCeremony==LakotaCeremonyMode.Idle&&e.lakotaGiftXp==0,"Unexpected Community Plaza state");
                if(definition.id==IncaPlaza)
                {
                    Require(e.owner>=0&&s.players[e.owner].state.civilization==Inca&&
                        IncaCeremonyAge(e.incaCeremony)<=s.players[e.owner].state.age&&
                        (!e.Alive||livingIncaPlazas.Add(e.owner))&&
                        (e.Complete||e.incaCeremony==IncaCeremonyMode.Rest&&e.incaMusterWork==0&&e.incaHealerWork==0&&e.incaStoneOathWork==0&&saved.occupants.Length==0)&&
                        SnapshotCodec.Finite(e.incaMusterWork)&&e.incaMusterWork>=0&&e.incaMusterWork<=IncaMusterWork,
                        "Inca Assembly Court state");
                    Require(SnapshotCodec.Finite(e.incaHealerWork)&&e.incaHealerWork>=0&&e.incaHealerWork<=IncaHealerWork,
                        "Inca healer rite progress");
                    Require(SnapshotCodec.Finite(e.incaStoneOathWork)&&e.incaStoneOathWork>=0&&e.incaStoneOathWork<=IncaStoneOathWork,
                        "Inca Stone Oath progress");
                }
                else Require(e.incaCeremony==IncaCeremonyMode.Rest&&e.incaMusterWork==0&&e.incaHealerWork==0&&e.incaStoneOathWork==0,"unexpected Inca ceremony state");
                int patrolCount=0,patrolOrigins=0;
                foreach(var order in saved.orders)
                {
                    Require(order!=null&&Enum.IsDefined(typeof(OrderKind),order.kind)&&SnapshotCodec.Finite(order.point)&&SnapshotCodec.Finite(order.elapsed)&&(!order.hasResolvedPoint||SnapshotCodec.Finite(order.resolvedPoint)),"order");
                    if(order.formationGroup!=0)
                    {
                        Require(order.formationGroup>0&&order.formationGroup<s.nextFormationGroup&&definition.kind==EntityKind.Unit&&
                            e.owner>=0&&(order.kind is OrderKind.Move or OrderKind.AttackMove),"formation travel order");
                        var group=(player:e.owner,water:definition.waterborne,kind:order.kind);
                        if(formationGroups.TryGetValue(order.formationGroup,out var previous))
                            Require(group.player==previous.player&&group.water==previous.water&&
                                (group.water||group.kind==previous.kind),"formation travel group");
                        else formationGroups.Add(order.formationGroup,group);
                    }
                    Require(order.bridgeTransitIndex>=0&&order.bridgeTransitIndex<=savedLayout.Bridges.Length&&
                        (order.bridgeTransitIndex==0?order.bridgeTransitDirection==0:order.bridgeTransitDirection==1||order.bridgeTransitDirection==-1),"bridge transit identity");
                    if(order.bridgeTransitIndex>0)
                        Require(definition.kind==EntityKind.Unit&&!definition.waterborne&&e.garrisonedIn==0&&ReferenceEquals(order,saved.orders[0])&&
                            order.kind!=OrderKind.Stop&&order.kind!=OrderKind.Hold&&savedLayout.Bridges[order.bridgeTransitIndex-1].Approach(e.position),"bridge transit actor or position");
                    if(order.kind==OrderKind.GalleassRam)ValidateGalleassRam(s,rules,saved,order,Require);
                    if(order.kind==OrderKind.DeployTown)Require(definition.id==CoveredWagon&&e.owner>=0&&
                        s.players[e.owner].state.civilization==Portuguese&&order.target==0,"covered wagon deployment");
                    if(order.kind==OrderKind.DeployDojo)Require(definition.id==DojoRickshaw&&e.owner>=0&&
                        s.players[e.owner].state.civilization==Japanese&&s.players[e.owner].state.age>=3&&order.target==0,
                        "Dojo Rickshaw deployment");
                    if(order.kind==OrderKind.DeployPasture)Require(definition.id==PastureWagon&&e.owner>=0&&
                        DeckLibrary.EntityAllowed(rules,s.players[e.owner].state.civilization,PastureWagon)&&order.target==0,
                        "Pasture Wagon deployment");
                    if(order.kind==OrderKind.DeployDock)
                        Require(definition.id==DockWagon&&e.Alive&&e.Complete&&e.owner>=0&&e.garrisonedIn==0&&
                            order.target==0&&SpyglassMapPoint(order.point),"Dock Wagon deployment");
                    if(order.kind==OrderKind.DeployMonastery)
                        Require(definition.id==MountainMonasteryBuilder&&e.Alive&&e.Complete&&e.owner>=0&&e.garrisonedIn==0&&
                            s.players[e.owner].state.civilization==Ethiopian&&order.target==0&&SpyglassMapPoint(order.point)&&
                            ReferenceEquals(order,saved.orders[0]),"Mountain Monastery Builder deployment");
                    if(order.kind==OrderKind.DeployAlliance)
                        Require(e.Alive&&e.Complete&&e.owner>=0&&e.garrisonedIn==0&&
                            AllianceOrderProject(definition.id,order.target) is string project&&SpyglassMapPoint(order.point)&&
                            (definition.id!=HausaBuilder||HausaBuilderMayPlace(s.players[e.owner].technologies,project))&&
                            CanReceiveAllianceBuilder(definition.id,s.players[e.owner].state.civilization,s.players[e.owner].technologies)&&
                            ReferenceEquals(order,saved.orders[0]),"African alliance builder deployment");
                    if(order.kind==OrderKind.DeployBank)Require(definition.id==BankWagon&&e.Alive&&e.Complete&&e.garrisonedIn==0&&e.owner>=0&&
                        s.players[e.owner].state.civilization=="river"&&s.players[e.owner].state.age>=2&&order.target==0&&SpyglassMapPoint(order.point),
                        "Bank Wagon deployment");
                    if(order.kind==OrderKind.DeployCaliforniaWagon)
                    {
                        Require(CaliforniaWagonProject(definition.id)!=null&&e.Alive&&e.Complete&&e.owner>=0&&e.garrisonedIn==0&&
                            order.target==0&&SpyglassMapPoint(order.point)&&
                            (definition.id==CaliforniaProspector?s.players[e.owner].state.revolutionId==CaliforniaRevolt&&
                                s.players[e.owner].state.politicalPhase==PoliticalPhase.CivilianRebuilt:
                                definition.id==TexasHaciendaWagon?s.players[e.owner].state.revolutionId==TexasRevolt:
                                HasRevolutionStatehood(s.players[e.owner])),"Construction wagon deployment");
                    }
                    if(IsPatrolOrder(order.kind))
                    {
                        Require(e.owner>=0&&e.garrisonedIn==0&&e.Complete&&PatrolUnitDefinition(definition)&&
                            order.target==0&&SpyglassMapPoint(order.point),"patrol waypoint");
                        Require(ReferenceEquals(order,saved.orders[patrolCount]),"patrol orders must form a queue prefix");
                        patrolCount++;
                        if(order.kind==OrderKind.PatrolOrigin)patrolOrigins++;
                    }
                    if(IsFieldWorksOrder(order.kind))
                    {
                        Require(expedition&&definition.id==FieldWorksWagon&&e.Alive&&e.Complete&&e.owner>=0&&
                            SpyglassMapPoint(order.point),"Field Works Wagon deployment");
                        var owner=s.players[e.owner].state;
                        string project=FieldWorksProject(owner.civilization,order.kind,order.target);
                        Require(project!=null&&IsFieldWorksProject(rules,owner.civilization,project)&&
                            owner.age>=FieldWorksAge(rules,owner.civilization,rules.Entity(project)),"Field Works Wagon project or age");
                    }
                    if(order.kind==OrderKind.DeployRidgeCitadel)Require(definition.id==IncaRidgeworksTrain&&e.Alive&&
                        e.owner>=0&&s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=3&&
                        order.target==0&&SpyglassMapPoint(order.point),"Ridgeworks deployment");
                    if(order.kind==OrderKind.Heal)Require(definition.healer&&e.owner>=0&&order.target>0,"healing order capability");
                    if(order.kind==OrderKind.Inspire)
                    {
                        var inspiration=Array.Find(s.entities,site=>site?.state?.id==order.target);
                        Require(definition.id==Griot&&e.owner>=0&&e.garrisonedIn==0&&
                            inspiration?.state.owner==e.owner&&rules.Entity(inspiration.definition)?.kind==EntityKind.Building,
                            "Griot inspiration order");
                    }
                    if(order.kind==OrderKind.Convert)Require(definition.id==IncaPriestess&&e.Alive&&e.Complete&&e.garrisonedIn==0&&
                        order.target>0&&order.target<s.nextId&&order.target!=e.id&&order.elapsed>=0&&order.elapsed<=6.6f,
                        "Inca conversion order");
                    if(order.kind==OrderKind.SurveyResource)
                        Require(definition.kind==EntityKind.Unit&&e.owner>=0&&order.target>0&&order.target<s.nextId&&
                            SpyglassMapPoint(order.point)&&(definition.waterborne?definition.fishingBoat:(definition.tags&Tags.Villager)!=0),
                            "resource survey order");
                    if(definition.id==RegentDefinition)Require(order.kind!=OrderKind.Garrison,"Regent cannot garrison a building");
                    Require(!order.scoutRetreat||order.kind==OrderKind.Scout&&order.hasResolvedPoint,"scout retreat destination");
                    if(order.kind==OrderKind.Scout)
                        Require(ScoutUnitDefinition(definition)&&order.target==0&&order.elapsed>=0&&order.elapsed<=1024&&order.elapsed==Mathf.Floor(order.elapsed),"scouting order capability or cursor");
                }
                Require(patrolCount==0||patrolCount>=2&&patrolCount<=MaxPatrolWaypoints&&patrolOrigins==1,"patrol route");

                if(e.Alive&&definition.id is (SpanishRecruitmentMission or SpanishConquistador))
                {
                    Require(!independence&&e.owner>=0&&s.players[e.owner].state.civilization==Spanish&&
                        s.players[e.owner].state.age>=2&&Array.IndexOf(s.players[e.owner].technologies,SpanishReconquista)>=0,
                        "Spanish Reconquista entity access");
                    if(definition.id==SpanishRecruitmentMission)
                    {
                        Require(!spanishMissions[e.owner],"Spanish Recruitment Mission limit");
                        spanishMissions[e.owner]=true;
                    }
                    else spanishRiders[e.owner]++;
                }
                bool clanOfferingQueued=false;
                foreach(var job in saved.queue)
                {
                    Require(job!=null&&SnapshotCodec.Finite(job.elapsed)&&job.elapsed>=0&&SnapshotCodec.Finite(job.duration)&&job.duration>=0&&SnapshotCodec.Finite(job.paid)&&job.count>0,"production");
                    if(IsCivicOrder(job.item))
                    {
                        var order=rules.Tech(job.item);
                        Require(job.kind=="Research"&&order!=null&&e.Alive&&e.Complete&&e.owner>=0&&
                            definition.id==order.building&&orderOwners.Add(e.owner),"civic order producer");
                        var owner=s.players[e.owner];var path=DevelopmentFor(owner.state.civilization);
                        Require(path!=null&&owner.state.civilization==order.civilization&&owner.state.age>=order.age&&
                            Array.IndexOf(owner.technologies,order.requires)>=0&&job.paid.Equals(order.cost)&&
                            job.duration==order.time&&job.elapsed<=job.duration,"civic order receipt");
                        int standard=path.leadCount+path.escortCount;
                        Require(order.requires==path.economy?job.count==1&&job.population==0:
                            (job.count==standard||owner.state.age>=5&&job.count==standard+1)&&
                            job.population==CompanyPopulation(rules,path,job.count,owner.technologies)&&
                            job.population<=owner.state.reservedPopulation,"civic order strength");
                    }
                    if(DevelopmentResearch(job.item))
                        Require(job.kind=="Research"&&definition.id=="town"&&e.Complete&&e.Alive&&job.count==1&&
                            ValidDevelopment(e.owner,job.item),"development path queue");
                    if(job.item==IncaTerraceFestival)
                    {
                        var festival=rules.Tech(IncaTerraceFestival);
                        Require(job.kind=="Research"&&festival!=null&&e.Alive&&e.Complete&&e.owner>=0&&definition.id==IncaHouse&&
                            !incaFestivals[e.owner],"Terrace Festival producer");
                        var festivalOwner=s.players[e.owner];
                        var worker=rules.Entity(rules.Civ(Inca).workerUnit);
                        Require(festivalOwner.state.civilization==Inca&&festivalOwner.state.age>=festival.age&&
                            Array.IndexOf(festivalOwner.technologies,IncaTerraceFestival)<0&&job.count==IncaFestivalSettlers&&
                            job.population==worker.population*IncaFestivalSettlers&&job.population<=festivalOwner.state.reservedPopulation&&
                            job.paid.Equals(festival.cost)&&job.duration==festival.time&&job.elapsed<=job.duration,"Terrace Festival receipt");
                        incaFestivals[e.owner]=true;
                    }
                    string producerCivilization=e.owner>=0?s.players[e.owner].state.civilization:null;
                    var quote=InfluenceQuote(rules,producerCivilization,job.item);
                    if(quote.Cost==0)Require(job.paidInfluence==0,"Unexpected Influence receipt");
                    else
                    {
                        Require(ValidInfluenceOrder(rules,e.owner>=0?s.players[e.owner]:null,e,definition,job,quote),"Influence production receipt");
                        if(SomaliEconomyResearch(job.item))
                            Require((job.item!=BerberaSeaport||!independence)&&
                                ValidSomaliResearchOwner(rules,s.players[e.owner],job.item,savedLayout.HasWater),"Somali economy research receipt");
                        if(BerberResearch(job.item))
                            Require(Array.IndexOf(s.players[e.owner].technologies,job.item)<0&&pendingBerberResearch.Add((e.owner,job.item)),
                                "Berber research receipt");
                        if(job.item==BerberNomad)berberNomads[e.owner]+=job.count;
                        if(HausaHomeResearch(job.item))
                            Require(Array.IndexOf(s.players[e.owner].technologies,job.item)<0&&
                                pendingHausaHomeResearch.Add((e.owner,job.item)),"Hausa homeland research receipt");
                        if(AkanResearch(job.item))
                            Require(Array.IndexOf(s.players[e.owner].technologies,job.item)<0&&pendingAkanResearch.Add((e.owner,job.item)),
                                "Akan research receipt");
                        if(FulaniResearch(job.item))
                            Require(Array.IndexOf(s.players[e.owner].technologies,job.item)<0&&
                                pendingFulaniResearch.Add((e.owner,job.item)),"Fulani research receipt");
                        if(YorubaResearch(job.item))
                            Require(Array.IndexOf(s.players[e.owner].technologies,job.item)<0&&
                                pendingYorubaResearch.Add((e.owner,job.item)),"Yoruba research receipt");
                        if(IsHausaExpansionResearch(job.item)||job.item is TimbuktuChronicle or MansaMusaEpic)
                            Require(Array.IndexOf(s.players[e.owner].technologies,job.item)<0,"Hausa research receipt");
                        influencePaidPopulation[e.owner]+=job.population;
                    }
                    if(job.item==BerberSaltCamel)
                    {
                        var camel=rules.Entity(BerberSaltCamel);
                        Require(e.owner>=0&&camel!=null&&e.Alive&&e.Complete&&job.kind=="Train"&&
                            MinimumTrainingAge(rules,s.players[e.owner].state.civilization,s.players[e.owner].technologies,camel,definition.id)<=s.players[e.owner].state.age&&
                            job.count==1&&job.population==0&&job.paid.Equals(camel.cost)&&job.duration==camel.time,
                            "Berber Salt Camel training receipt");
                        berberSaltSlots[e.owner]++;
                    }
                    bool known=false;
                    if(job.kind=="Train"||job.kind=="Gift")known=rules.Entity(job.item)?.kind==EntityKind.Unit;
                    else if(job.kind=="Research")known=rules.Tech(job.item)!=null;
                    else if(job.kind=="Manufacture")known=Array.Exists(rules.manufactureRecipes,r=>r.id==job.item);
                    else if(job.kind=="Age")known=int.TryParse(job.item,out int age)&&age>=2&&age<=s.maxAge&&rules.Age(age)!=null;
                    else if(job.kind==RegionalRevoltJob)known=RegionalRevolt(rules,job.item)!=null;
                    else if(job.kind==DanishRequisitionJob)known=job.item is DanishTimberOrder or DanishGrainOrder;
                    else if(job.kind=="Revolution")known=Array.Exists(rules.revolutions??Array.Empty<RevolutionDef>(),r=>r.id==job.item);
                    else if(job.kind==ConsulateContingentJob)
                    {
                        var offer=GetConsulateOffer(job.item);
                        var recruit=offer==null?null:rules.Entity(offer.unit);
                        Require(definition.id==Consulate&&e.Alive&&e.Complete&&e.owner>=0&&
                            recruit!=null&&PermitsContingent(s.players[e.owner].state.civilization,recruit.id)&&
                            s.players[e.owner].state.age>=offer.age&&job.count==offer.count&&
                            job.population==recruit.population*offer.count&&job.duration==offer.seconds&&
                            job.elapsed<=job.duration&&job.paid.Equals(new Cost())&&saved.queue.Length<=ConsulateQueueLimit&&
                            (offer.id!=MeijiGatling||restoredMeiji[e.owner]),
                            "Consulate contingent queue");
                        consulatePopulation[e.owner]+=job.population;known=true;
                    }
                    else if(job.kind==ConsulateResearchJob)
                    {
                        var order=GetConsulateResearchOrder(job.item);
                        Require(order!=null&&rules.Tech(job.item)!=null&&definition.id==Consulate&&
                            e.Alive&&e.Complete&&e.owner>=0&&s.players[e.owner].state.civilization==Japanese&&
                            s.players[e.owner].state.age>=order.age&&!restoredMeiji[e.owner]&&
                            Array.IndexOf(s.players[e.owner].technologies,order.id)<0&&pendingConsulateResearch.Add((e.owner,order.id))&&
                            job.duration==order.seconds&&job.elapsed<job.duration&&job.count==1&&job.population==0&&
                            job.paid.Equals(new Cost())&&saved.queue.Length<=ConsulateQueueLimit,"Consulate research receipt");
                        known=true;
                    }
                    else if(job.kind==ClanOfferingJob)
                    {
                        Require(!clanOfferingQueued&&definition.id==JapaneseCastle&&e.Alive&&e.Complete&&e.owner>=0&&
                            s.players[e.owner].state.civilization==Japanese&&Array.IndexOf(s.players[e.owner].technologies,ClanOfferings)>=0&&
                            job.item=="samurai"&&job.count==1&&job.population==0&&job.duration==0&&job.elapsed==0&&job.paid.Equals(new Cost()),
                            "Castle Clan Offering receipt");
                        clanOfferingQueued=true;known=true;
                    }
                    else if(job.kind==MeijiRestorationJob||job.kind==MeijiImperialJob)
                    {
                        bool restoring=job.kind==MeijiRestorationJob;
                        Require(definition.id==Consulate&&e.Alive&&e.Complete&&e.owner>=0&&
                            s.players[e.owner].state.civilization==Japanese&&saved.queue.Length<=ConsulateQueueLimit&&
                            job.item==(restoring?MeijiRestorationTechnology:MeijiImperialTechnology)&&rules.Tech(job.item)!=null&&
                            job.duration==(restoring?MeijiRestorationSeconds:MeijiImperialSeconds)&&job.elapsed<job.duration&&
                            job.paid.Equals(new Cost())&&job.count==1&&job.population==0,"Meiji research receipt");
                        var state=s.players[e.owner].state;
                        if(restoring)
                        {
                            Require(state.age>=4&&!restoredMeiji[e.owner]&&!restoringMeiji[e.owner]&&
                                state.consulateRelation==IsolationConsulate&&string.IsNullOrEmpty(state.consulatePendingRelation)&&
                                saved.queue[saved.queue.Length-1]==job&&MeijiRosterValid(rules),"pending Meiji restoration");
                            restoringMeiji[e.owner]=true;
                        }
                        else
                        {
                            Require(state.age>=5&&restoredMeiji[e.owner]&&!imperialMeiji[e.owner]&&!researchingImperialMeiji[e.owner],
                                "pending Imperial Meiji Army");
                            researchingImperialMeiji[e.owner]=true;
                        }
                        known=true;
                    }
                    else if(job.kind==TorpGardenJob)
                    {
                        Require(definition.id==Torp&&e.Alive&&e.Complete&&e.owner>=0&&
                            s.players[e.owner].state.civilization==Swedish&&job.item=="berry"&&saved.queue.Length==1&&
                            job.elapsed==0&&job.duration==0&&job.paid.Equals(new Cost())&&job.count==1&&job.population==0,
                            "Torp garden queue");
                        known=true;
                    }
                    else if(job.kind==DojoDrillJobKind)
                    {
                        var drill=GetDojoDrill(job.item);
                        Require(definition.id==Dojo&&e.Alive&&e.Complete&&e.owner>=0&&saved.queue.Length==1&&
                            s.players[e.owner].state.civilization==Japanese&&s.players[e.owner].state.age>=3&&
                            drill!=null&&rules.Entity(drill.unit)?.civilization==Japanese&&job.count==drill.count&&
                            job.duration==drill.seconds&&job.elapsed<=job.duration&&job.population==0&&
                            job.paid.Equals(new Cost())&&(job.choice==""||job.choice==DojoDrillPaused),"Dojo formation");
                        known=true;
                    }
                    else if(job.kind==BannerArmyJob||job.kind==SummerPalaceArmyJob)
                    {
                        var banner=GetBannerArmy(job.item);
                        int population=BannerPopulation(rules,banner);
                        bool automatic=job.kind==SummerPalaceArmyJob;
                        Require(banner!=null&&population>0&&e.Alive&&e.Complete&&e.owner>=0&&
                            s.players[e.owner].state.civilization==Chinese&&s.players[e.owner].state.age>=banner.age&&
                            job.elapsed<=job.duration&&job.count==1,"Banner Army production receipt");
                        Require(automatic?
                            definition.id==SummerPalace&&saved.queue.Length==1&&job.duration==banner.palaceSeconds&&
                            job.population==0&&job.paid.Equals(new Cost())&&(job.choice==""||job.choice==PalaceBannerPaused):
                            definition.id==banner.producer&&saved.queue.Length<=6&&job.duration==banner.seconds&&
                            job.population==population&&job.paid.Equals(banner.cost)&&job.choice=="",
                            "Banner Army production terms");
                        if(!automatic)bannerPopulation[e.owner]+=population;
                        known=true;
                    }
                    else if(job.kind==TradeUpgradeJob)
                    {
                        var upgrade=TradeRouteUpgradeFor(s.tradeRouteTier+1);
                        bool chartered=job.choice==PortugueseRoadCharter;
                        Require(s.schema==WorldSnapshot.CurrentSchema&&upgradingTradePost==null&&upgrade.tier!=0&&job.item==upgrade.name&&e.owner>=0&&
                            e.Alive&&e.Complete&&definition.id=="trade_post"&&!s.players[e.owner].state.eliminated&&
                            job.duration==upgrade.seconds&&job.elapsed<job.duration&&job.count==1&&job.population==0&&
                            (chartered?roadCharterTeams.Contains(teams[e.owner])&&job.paid.Equals(new Cost()):
                                string.IsNullOrEmpty(job.choice)&&s.players[e.owner].state.age>=upgrade.age&&job.paid.Equals(upgrade.cost)),
                            "trade route upgrade queue");
                        upgradingTradePost=e;known=true;
                    }
                    else if(job.kind==ItalianContractJob)
                    {
                        var contract=GetItalianContract(job.item);
                        Require(contract!=null&&definition.id==ItalianLoggia&&e.owner>=0&&e.Alive&&e.Complete&&
                            s.players[e.owner].state.civilization==Italian&&s.players[e.owner].state.age>=2&&
                            !s.players[e.owner].state.eliminated&&job.duration==contract.Seconds&&job.elapsed<=job.duration&&
                            job.paid.Equals(contract.Cost)&&job.count==1&&job.population==0&&job.choice==""&&
                            italianContracts.Add(e.owner),"Italian trade contract terms");
                        known=true;
                    }
                    Require(known,"unknown production kind or item");
                    if(definition.id==Dojo)Require(job.kind==DojoDrillJobKind,"Dojo trains only automatic formations");
                    if(definition.id==SummerPalace)Require(job.kind==SummerPalaceArmyJob,"Summer Palace trains only automatic banners");
                    if(IsBannerProducer(definition.id))Require(job.kind!="Train","Use a Banner Army instead of individual training");
                    if(job.kind=="Research")Require(!IsMeijiResearch(job.item)&&GetConsulateResearchOrder(job.item)==null,
                        "Export research must be commissioned at a Consulate");
                    if(job.kind=="Research"&&(PapalCrossbowResearch(job.item)||e.owner>=0&&
                        SpanishTercioResearch(rules,s.players[e.owner].state.civilization,job.item)))
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id=="barracks"&&
                            ValidSpanishInfantryResearchReceipt(rules.Tech(job.item),s.players[e.owner],job)&&
                            pendingSpanishInfantryResearch.Add((e.owner,job.item)),"Spanish infantry research receipt");
                    if(job.kind=="Research"&&job.item==EmbassyArmsTrade)
                    {
                        var tech=rules.Tech(EmbassyArmsTrade);
                        Require(e.owner>=0&&e.Complete&&e.Alive&&definition.id==NativeEmbassy&&
                            HasTribalEmbassy(s.players[e.owner].state.civilization)&&s.players[e.owner].state.age>=tech.age&&
                            job.paid.Equals(tech.cost)&&job.duration==tech.time&&job.population==0,"embassy arms trade receipt");
                    }
                    if(job.kind=="Research"&&PortugueseInfantryResearch(job.item))
                    {
                        var reform=rules.Tech(job.item);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id==reform.building&&
                            ValidPortugueseInfantryResearchReceipt(reform,s.players[e.owner],job)&&
                            pendingPortugueseInfantryResearch.Add((e.owner,job.item)),"Portuguese infantry research receipt");
                    }
                    if(job.kind=="Train"&&job.item is PortugueseCrossbowman or PortugueseOrdinanceRifleman)
                    {
                        var recruit=rules.Entity(job.item);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&(definition.id==recruit.producer||definition.id==PortugueseGalleon)&&
                            s.players[e.owner].state.civilization==Portuguese&&s.players[e.owner].state.age>=recruit.age&&
                            (job.item!=PortugueseOrdinanceRifleman||Array.IndexOf(s.players[e.owner].technologies,PortugueseOrdenanca)>=0)&&
                            job.count<=recruit.batch&&job.population==job.count&&job.paidInfluence==0&&
                            job.paid.Equals(recruit.cost*job.count)&&job.duration==recruit.time,"Portuguese infantry training receipt");
                    }
                    if(job.kind=="Research"&&IsBritishChurchResearch(job.item))
                    {
                        var reform=rules.Tech(job.item);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id=="church"&&
                            s.players[e.owner].state.civilization=="coast"&&s.players[e.owner].state.age>=reform.age&&
                            Array.IndexOf(s.players[e.owner].technologies,reform.requires)>=0&&
                            Array.IndexOf(s.players[e.owner].technologies,reform.id)<0&&job.count==1&&job.population==0&&
                            job.paid.Equals(reform.cost)&&job.duration==reform.time&&job.elapsed<job.duration&&
                            pendingBritishChurchResearch.Add((e.owner,reform.id)),"British church research receipt");
                    }
                    if(job.kind=="Research"&&rules.Tech(job.item)?.levyCount>0)
                        Require(e.owner>=0&&e.Alive&&e.Complete&&
                            (job.item==TexasLevy?TexasLevyProducer(definition.id):
                             job.item==SonghaiRaid?SonghaiRaidProducer(definition.id):definition.id=="town")&&
                            ValidTownLevyReceipt(rules,s.players[e.owner],job,s.time)&&pendingTownLevies.Add((e.owner,job.item)),
                            "Town levy receipt");
                    if(job.kind=="Research"&&IsPalaceResearch(job.item))
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id=="mosque"&&
                            ValidPalaceResearchReceipt(rules,s.players[e.owner],job)&&pendingOttomanPalaceResearch.Add((e.owner,job.item)),
                            "Ottoman palace research receipt");
                    if(job.kind=="Train"&&job.item==NizamFusilier)
                    {
                        var recruit=rules.Entity(NizamFusilier);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id is "barracks" or Galleon&&
                            s.players[e.owner].state.civilization=="ottoman"&&s.players[e.owner].state.age>=recruit.age&&
                            Array.IndexOf(s.players[e.owner].technologies,NewOrderInfantryTechnology)>=0&&
                            job.count<=recruit.batch&&job.population==job.count&&ValidOttomanTrainingPayment(recruit,job,s.players[e.owner].technologies),
                            "Nizam training receipt");
                    }
                    if(job.kind=="Train"&&job.item is "janissary" or "azap" or Humbaraci)
                    {
                        var recruit=rules.Entity(job.item);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&(definition.id==recruit.producer||definition.id==Galleon)&&
                            s.players[e.owner].state.civilization=="ottoman"&&s.players[e.owner].state.age>=recruit.age&&
                            job.count<=recruit.batch&&job.population==job.count*recruit.population&&
                            ValidOttomanTrainingPayment(recruit,job,s.players[e.owner].technologies),"Ottoman training receipt");
                    }
                    if(job.kind=="Train"&&job.item==BritishRanger)
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id is "barracks" or Galleon&&
                            (hasBritishRangers[e.owner]||Array.IndexOf(s.players[e.owner].technologies,QueensRangersTechnology)>=0)&&
                            job.count<=rules.Entity(BritishRanger).batch&&job.population==job.count&&
                            job.paid.Equals(rules.Entity(BritishRanger).cost*job.count),"Ranger training receipt");
                    if(job.kind!=ConsulateContingentJob&&(job.item==MeijiGatling||job.item?.StartsWith("consulate_",StringComparison.Ordinal)==true))
                        Require(GetConsulateOffer(job.item)==null,"uncommissioned Consulate contingent");
                    if(job.kind=="Train"&&IsModernMeijiUnit(job.item))
                    {
                        var recruit=rules.Entity(job.item);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&restoredMeiji[e.owner]&&
                            s.players[e.owner].state.age>=MinimumTrainingAge(rules,Japanese,s.players[e.owner].technologies,recruit,definition.id,independence)&&
                            job.count<=TrainingBatchLimit(recruit,Array.IndexOf(s.players[e.owner].technologies,BushidoPrinciples)>=0)&&
                            job.population==job.count*recruit.population&&job.paid.Equals(recruit.cost*job.count)&&
                            job.duration==recruit.time&&job.elapsed<=job.duration,"modern Japanese troop training receipt");
                    }
                    if(independence)
                    {
                        Require(job.kind!="Revolution","Independence revolution queue");
                        if(job.kind=="Research"&&IndependenceResearch.TryGetValue(job.item,out var conversion))
                        {
                            var technology=rules.Tech(job.item);
                            Require(e.owner>=0&&e.Complete&&definition.id==conversion.building&&job.paid.Equals(conversion.cost)&&
                                job.duration==technology.time&&job.elapsed<=job.duration&&
                                s.players[e.owner].state.age>=technology.age&&s.players[e.owner].state.civilization==technology.civilization,
                                "Independence research queue");
                        }
                    }
                    if(job.kind=="Train"&&IsContractTroop(job.item))
                    {
                        var contract=rules.Entity(job.item);
                        Require(e.owner>=0&&e.Alive&&e.Complete,"contract training owner");
                        var owner=s.players[e.owner];
                        Cost basePrice=quote.Cost>0?new Cost():contract.cost;
                        bool payment=job.paid.Equals(basePrice*job.count)||IsAfricanIrregular(job.item)&&
                            Array.IndexOf(owner.technologies,LoyalWarriors)>=0&&job.paid.Equals(LoyalIrregularCost(basePrice)*job.count);
                        Require(IsContractTrainingOffer(rules,producerCivilization,owner.technologies,job.item,definition.id,s.mapId,savedContracts)&&
                            owner.state.age>=MinimumTrainingAge(rules,producerCivilization,owner.technologies,contract,definition.id,independence)&&
                            job.count<=contract.batch&&
                            payment&&job.population==contract.population*job.count&&
                            job.duration==contract.time&&job.elapsed<=job.duration,"contract training receipt");
                    }
                    if(job.kind=="Train"&&e.owner>=0)
                    {
                        if(job.item==HausaArsenalWagon)arsenalSlots[e.owner]+=job.count;
                        if(job.item==HausaBritishFrigate)britishFrigates[e.owner]+=job.count;
                        if(job.item is HausaRedcoat or HausaImperialRocket)Require(false,"British Army ships these units");
                    }
                    if(job.kind=="Train"&&job.item==MoroccanMosqueWagon&&e.owner>=0)mosqueSlots[e.owner]+=job.count;
                    if(job.kind=="Train"&&job.item is MoroccanImam or MoroccanMarksman)
                    {
                        var unit=rules.Entity(job.item);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&ValidMoroccanOwner(s.players[e.owner])&&
                            definition.id==unit.producer&&job.count<=unit.batch&&job.paid.Equals(unit.cost*job.count)&&
                            job.population==unit.population*job.count&&job.duration==unit.time&&job.elapsed<=job.duration&&
                            (job.item!=MoroccanMarksman||Array.IndexOf(s.players[e.owner].technologies,ArmaGarrisons)>=0),
                            "Moroccan alliance training receipt");
                    }
                    if(job.kind=="Train"&&job.item==PolishPig)
                        Require(saved.definition==PolishFolwark&&e.folwarkCharter==FolwarkCharter.Pasture,"Pasture training");
                    if(job.kind=="Train"&&IsEdibleLivestock(job.item))
                    {
                        Require(e.owner>=0&&e.Alive&&e.Complete&&(definition.id==LivestockProducer(job.item)||job.item==BeefCattle&&definition.id==MexicanHacienda&&
                                s.players[e.owner].state.revolutionId==CaliforniaRevolt&&
                                ValidCaliforniaTrainingPayment(rules.Entity(job.item),job))&&
                            DeckLibrary.EntityAllowed(rules,s.players[e.owner].state.civilization,job.item)&&
                            s.players[e.owner].state.age>=rules.Entity(job.item).age,"livestock training");
                        if(job.item==FulaniGoat)
                            Require(ValidFulaniOwner(s.players[e.owner])&&job.count==1&&job.population==0&&
                                job.paid.Equals(rules.Entity(FulaniGoat).cost)&&job.duration==rules.Entity(FulaniGoat).time,
                                "Fulani goat training receipt");
                        LivestockCommitments(job.item)[e.owner]+=job.count;
                    }
                    if(job.kind=="Train"&&job.item==IncaRaft)
                    {
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id=="dock"&&
                            s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=2&&
                            savedLayout.HasWater,"Inca raft dock queue");
                        committedRafts[e.owner]+=job.count;
                    }
                    if(job.kind=="Train"&&job.item is PolishBorderHorse or PolishFrontierArcher)
                        Require(saved.definition==PolishFolwark&&e.folwarkCharter==FolwarkCharter.Remount,"Remount training");
                    if(job.kind==RegionalRevoltJob)ValidateRegionalRevoltJob(rules,s,saved,job,Require);
                    if(job.kind==DanishRequisitionJob)ValidateDanishRequisition(s,saved,job,Require);
                    Require(job.spanishAgeQuote==0||job.kind=="Age"&&job.spanishAgeQuote>0&&job.spanishAgeQuote<=SpanishTrastamaraLimit,
                        "Spanish age advancement receipt type");
                    Require(job.capitolEnemyUnitQuote==0||job.kind=="Research"&&IsCapitolIntelligence(job.item)&&
                        job.capitolEnemyUnitQuote>0&&job.capitolEnemyUnitQuote<s.nextId,"State Capitol enemy unit quote");
                    if(job.kind=="Age")
                    {
                        int targetAge=int.Parse(job.item);
                        string civilization=e.owner>=0?s.players[e.owner].state.civilization:null;
                        Require(!WonderCivilization(civilization),"Wonder age advancement requires a wonder foundation");
                        var choices=rules.ageChoices??Array.Empty<AgeChoiceDef>();
                        bool timingSensitive=Array.Exists(choices,c=>c!=null&&c.queueSeconds>0&&
                            (c.id==job.choice||c.age==targetAge&&c.civilization==civilization));
                        bool requiresConfiguredRoute=UsesInfluence(civilization)||civilization is UnitedStates or Mexico or Denmark;
                        if(civilization==Spanish)
                        {
                            Require(e.Alive&&e.Complete&&!spanishAgeOrders[e.owner],"Spanish age advancement producer or duplicate order");
                            spanishAgeOrders[e.owner]=true;
                        }
                        if(timingSensitive||requiresConfiguredRoute||civilization==Spanish||job.spanishAgeQuote>0||IsMercenaryContractAgeChoice(job.choice))
                        {
                            var ageDefinition=rules.Age(targetAge);
                            var choice=FindConfiguredAgeChoice(rules,civilization,targetAge,job.choice);
                            Require(e.owner>=0&&definition.id=="town"&&ageDefinition!=null&&targetAge<=s.maxAge&&
                                targetAge==s.players[e.owner].state.age+1&&
                                (choice!=null||!requiresConfiguredRoute&&(job.choice=="economic"||job.choice=="military")),"age route identity");
                            var owner=s.players[e.owner];
                            Require(!AlreadyChosenAlliance(owner.technologies,choice),"African alliance reused by a later age");
                            if(job.spanishAgeQuote>0)
                                Require(civilization==Spanish&&owner.state.age>=2&&!owner.state.spanishTrastamaraRedeemed&&
                                    owner.state.politicalPhase==PoliticalPhase.Empire&&job.spanishAgeQuote<=owner.state.spanishAgeArrivals&&
                                    Array.IndexOf(owner.technologies,SpanishTrastamara)>=0,"Spanish age advancement receipt authorization");
                            var expected=SpanishTrastamaraCost(AgeCommitmentCost(rules,owner.state,targetAge),job.spanishAgeQuote);
                            Require(job.duration==SpanishTrastamaraSeconds(AgeAdvanceSeconds(ageDefinition,choice),job.spanishAgeQuote)&&
                                job.elapsed<=job.duration&&job.paid.Equals(expected),
                                "age route payment or duration");
                        }
                    }
                    if(job.kind=="Train"&&job.item==SpanishConquistador)
                    {
                        Require(e.Alive&&e.Complete&&e.owner>=0&&definition.id==SpanishRecruitmentMission&&
                            job.population==rules.Entity(SpanishConquistador).population*job.count,"Spanish Reconquista production access");
                        spanishRiders[e.owner]+=job.count;
                    }
                    if(job.kind=="Train"&&CaliforniaCapitolTrainable(job.item))
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id==CaliforniaCapitol&&
                            ValidCapitolTraining(s.players[e.owner],rules.Entity(job.item),job),"California wagon production");
                    if(job.kind=="Research"&&(job.item is CaliforniaTrail or MountainGoldRush || IsCapitolIntelligence(job.item)||TexasLeadershipResearch(job.item)))
                    {
                        var technology=rules.Tech(job.item);
                        var paid=IsCapitolIntelligence(job.item)?CapitolIntelligenceCost(job.item,job.capitolEnemyUnitQuote):technology.cost;
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id==CaliforniaCapitol&&
                            s.players[e.owner].state.age>=technology.age&&HasRevolutionStatehood(s.players[e.owner])&&
                            StateCapitolResearchFitsRevolt(job.item,s.players[e.owner].state.revolutionId)&&
                            (job.item!=TexasBrigadier||Array.IndexOf(s.players[e.owner].technologies,TexasCadets)>=0)&&
                            Array.IndexOf(s.players[e.owner].technologies,job.item)<0&&job.count==1&&job.population==0&&
                            job.paidInfluence==0&&job.paid.Equals(paid)&&job.duration==technology.time&&
                            job.elapsed<=job.duration,"State Capitol research");
                    }
                    if(job.kind=="Research"&&TexasNavyResearch(job.item))
                        Require(e.owner>=0&&e.Alive&&e.Complete&&ValidTexasNavyResearch(s.players[e.owner],rules.Tech(job.item),definition.id,job),"Texas Navy research receipt");
                    if(job.kind=="Research"&&IsTexasArmyResearch(job.item))
                        Require(e.owner>=0&&e.Alive&&e.Complete&&ValidTexasArmyResearch(rules.Tech(job.item),s.players[e.owner],definition.id,job),"Texas infantry research receipt");
                    if(job.kind=="Train"&&job.item=="villager"&&definition.id==MexicanHacienda)
                        Require(e.owner>=0&&e.Alive&&e.Complete&&s.players[e.owner].state.revolutionId==CaliforniaRevolt&&
                            ValidCaliforniaTrainingPayment(rules.Entity(job.item),job),"California Hacienda settler receipt");
                    if(job.kind=="Train"&&TexasInfantry(job.item))
                        Require(e.owner>=0&&e.Alive&&e.Complete&&ValidTexasTraining(rules,s.players[e.owner],definition.id,job),"Texas infantry receipt");
                    if(job.kind=="Train"&&(definition.id==IndependenceFort||job.item=="spahi"||job.item==SettlerWagon||Array.Exists(rules.productionCharters??Array.Empty<ProductionCharterDef>(),
                        charter=>charter!=null&&charter.unit==job.item&&charter.producer==definition.id)))
                    {
                        Require(e.owner>=0,"charter production owner");
                        var owner=s.players[e.owner];
                        Require(owner.state.age>=MinimumTrainingAge(rules,owner.state.civilization,owner.technologies,rules.Entity(job.item),definition.id,independence),
                            "charter production access");
                    }
                    if(job.kind=="Train"&&job.item==SettlerWagon)
                    {
                        var wagonDefinition=rules.Entity(SettlerWagon);
                        Require(e.Alive&&e.Complete&&definition.id=="farm"&&s.players[e.owner].state.civilization==German&&
                            job.count<=wagonDefinition.batch&&job.population==job.count*wagonDefinition.population&&
                            job.paid.Equals(wagonDefinition.cost*job.count)&&job.duration==wagonDefinition.time&&job.elapsed<=job.duration,
                            "Settler Wagon training receipt");
                        if(!s.hasScenarioDocument)settlerWagons[e.owner]+=job.count;
                    }
                    bool shipRecruitment=IsTrainingTransport(definition.id);
                    if(shipRecruitment||job.kind=="Train"&&IsTrainingTransport(job.item))
                    {
                        Require(e.owner>=0&&e.Alive&&e.Complete&&job.kind=="Train","Training transport production owner and job");
                        var owner=s.players[e.owner];
                        var recruit=rules.Entity(job.item);
                        Require(recruit!=null&&
                            ValidTrainingTransportOwner(owner,shipRecruitment?definition.id:job.item)&&
                            (shipRecruitment?saved.orders.Length==0&&e.fireAt<0:definition.id=="dock")&&
                            ValidTrainingTransportReceipt(rules,owner,definition.id,recruit,job,independence),
                            "Training transport receipt");
                    }
                    if(!shipRecruitment&&(definition.kind==EntityKind.Unit||job.kind=="Train"&&job.item==WarDog))
                    {
                        var recruit=rules.Entity(job.item);
                        bool japaneseMobileProducer=definition.id==Daimyo||definition.id==Atakebune;
                        Require(e.Alive&&e.Complete&&e.owner>=0&&job.kind=="Train"&&CanTrainFromMobileProducer(definition,recruit,s.players[e.owner].state.civilization)&&
                            s.players[e.owner].state.civilization==recruit.civilization&&
                            (japaneseMobileProducer?job.count<=TrainingBatchLimit(recruit,Array.IndexOf(s.players[e.owner].technologies,BushidoPrinciples)>=0):job.count==1)&&
                            job.population==job.count*recruit.population,
                            "mobile producer queue");
                        if(japaneseMobileProducer)
                        {
                            var owner=s.players[e.owner];
                            Require(owner.state.age>=MinimumTrainingAge(rules,owner.state.civilization,owner.technologies,recruit,definition.id,independence)&&
                                job.paid.Equals(recruit.cost*job.count)&&job.duration==recruit.time&&job.elapsed<=job.duration,
                                "Japanese mobile training receipt");
                        }
                        if(job.item==WarDog)
                        {
                            Require(job.paid.Equals(recruit.cost)&&job.duration==recruit.time&&job.elapsed<=job.duration,"War Dog training receipt");
                            if(!s.hasScenarioDocument)warDogs[e.owner]++;
                        }
                    }
                    if(job.kind=="Train"&&job.item==Daimyo)
                    {
                        var recruit=rules.Entity(Daimyo);
                        Require(e.Alive&&e.Complete&&e.owner>=0&&definition.id==recruit.producer&&
                            s.players[e.owner].state.civilization==Japanese&&s.players[e.owner].state.age>=recruit.age&&
                            job.count==1&&job.population==recruit.population&&job.paid.Equals(recruit.cost)&&
                            job.duration==recruit.time&&job.elapsed<=job.duration,"Shogunate Daimyo training receipt");
                        if(!s.hasScenarioDocument)daimyos[e.owner]++;
                    }
                    if(job.kind=="Train"&&(job.item==Brahmin||IsIndianWarElephant(job.item)))
                    {
                        var recruit=rules.Entity(job.item);
                        Require(e.Alive&&e.Complete&&e.owner>=0&&s.players[e.owner].state.civilization==Indian&&
                            recruit!=null&&definition.id==recruit.producer&&s.players[e.owner].state.age>=recruit.age&&
                            job.count==1&&job.population==recruit.population&&job.paid.Equals(recruit.cost)&&
                            job.duration==recruit.time&&job.elapsed<=job.duration,"Indian elephant training receipt");
                        if(!s.hasScenarioDocument&&job.item==Brahmin)brahmins[e.owner]++;
                    }
                    if(job.kind=="Train"&&(IsRussianInfantry(job.item)||
                        job.item=="villager"&&e.owner>=0&&s.players[e.owner].state.civilization==Russian))
                    {
                        var unit=rules.Entity(job.item);
                        int batchCount=FixedTrainingBatch(Russian,job.item);
                        Cost cost=job.item=="villager"?RussianSettlerCost:unit.cost;
                        Require(e.Alive&&e.Complete&&e.owner>=0&&s.players[e.owner].state.civilization==Russian&&
                            (definition.id==unit.producer||definition.id==Galleon)&&s.players[e.owner].state.age>=UnitAge(rules,Russian,unit)&&
                            job.count==batchCount&&job.population==unit.population*batchCount&&job.paid.Equals(cost*batchCount)&&
                            job.duration==TrainingDuration(Russian,unit)&&job.elapsed<=job.duration,"Russian training batch receipt");
                        russianBatchPopulation[e.owner]+=job.population;
                    }
                    if(job.kind=="Train"&&(job.item=="envoy"||job.item=="native_scout"))
                    {
                        var unit=rules.Entity(job.item);
                        Require(e.owner>=0&&definition.id==unit.producer&&s.players[e.owner].state.civilization==unit.civilization&&job.count==1&&job.population==unit.population,"scout production queue");
                    }
                    if(job.kind=="Train"&&job.item==IncaCourier)
                    {
                        var courier=rules.Entity(IncaCourier);
                        Require(e.owner>=0&&e.Alive&&e.Complete&&definition.id is "town" or IncaTambo&&
                            s.players[e.owner].state.civilization==Inca&&s.players[e.owner].state.age>=2&&
                            job.count==1&&job.population==courier.population&&job.paid.Equals(courier.cost)&&
                            job.duration==courier.time&&job.elapsed<=job.duration,"Inca Road Courier production");
                        incaCouriers[e.owner]++;
                    }
                }
            }
            if(!s.hasScenarioDocument)
                for(int player=0;player<count;player++)
                    Require(arsenalSlots[player]<=1&&britishFrigates[player]<=1,"British Arsenal or Frigate limit");
            if(!s.hasScenarioDocument)foreach(int slots in mosqueSlots)Require(slots<=1,"Mosque and Wagon limit");
            if(!s.hasScenarioDocument&&rules.Entity(BerberNomad) is EntityDef nomad)
                for(int player=0;player<count;player++)
                    Require(berberNomads[player]<=nomad.trainingLimit&&berberSaltSlots[player]<=1,"Berber Nomad or Salt Mine limit");
            var dog=rules.Entity(WarDog);
            if(dog!=null&&!s.hasScenarioDocument)foreach(int dogs in warDogs)Require(dogs<=dog.trainingLimit,"War Dog training limit");
            var wagon=rules.Entity(SettlerWagon);
            if(wagon!=null&&!s.hasScenarioDocument)
                foreach(int wagons in settlerWagons)Require(wagons<=wagon.trainingLimit,"Settler Wagon training limit");
            var commander=rules.Entity(Daimyo);
            if(commander!=null&&!s.hasScenarioDocument)
                foreach(int countForPlayer in daimyos)Require(countForPlayer<=commander.trainingLimit,"Daimyo training limit");
            if(!s.hasScenarioDocument)foreach(int countForPlayer in brahmins)Require(countForPlayer<=1,"Brahmin training limit");
            if(!s.hasScenarioDocument)
                for(int player=0;player<count;player++)
                {
                    int limit=rules.Entity(IncaRaft)?.trainingLimit??0;
                    if(Array.IndexOf(s.players[player].technologies,IncaReedWeave)>=0)limit+=IncaReedWeaveExtraRafts;
                    Require(committedRafts[player]<=limit,"Inca raft fleet limit");
                }
            if(!s.hasScenarioDocument)
                foreach(string animal in new[]{Sheep,BeefCattle,IncaLlama,FulaniGoat})
                {
                    int limit=rules.Entity(animal)?.trainingLimit??int.MaxValue;
                    var committed=LivestockCommitments(animal);
                    for(int player=0;player<count;player++)
                        Require(committed[player]<=(animal==BeefCattle&&s.players[player].state.revolutionId==CaliforniaRevolt?
                            CaliforniaCattleLimit:limit),"livestock herd commitments");
                }
            Require(s.nextId>max&&s.nextId<int.MaxValue,"next entity id");
            ValidateHealingSnapshot076(rules,s);
            ValidateTransportSnapshot(rules,s);
            ValidateLakotaCeremonyRoster(s,rules,lakotaPlazas);
            ValidateNeutralAlliesSnapshot(rules,s.neutralAllies,s.entities,s.players,s.mapId,s.sockets,s.hasScenarioDocument?s.scenarioDocument:null,s.hasScenarioDocument?s.scenarioState:null);
            foreach(var settlement in s.neutralAllies)
                Require(settlement.supportReadyAt>=0&&settlement.supportReadyAt<=s.time+SettlementRecovery+.01f,"settlement support");
            ValidateRevolutionSnapshot(rules,s);
            ValidateBearFlagSnapshot(s);
            ValidateTexasCommandSnapshot(rules,s,savedLayout,Require);
            ValidateLandShipmentReceivers(s);
            for(int i=0;i<count;i++)
            {
                var p=s.players[i].state;
                Require(incaCouriers[i]<=IncaCourierLimit(p.age),"Inca Road Courier commitments");
                if(spanishRiders[i]>0)Require(spanishRiders[i]<=rules.Entity(SpanishConquistador).trainingLimit,"Spanish Reconquista unit limit");
                Require(!p.intensiveExport||completedConsulates[i]&&p.civilization is Chinese or Indian,"intensive export contract");
                Require((completedConsulates[i]||string.IsNullOrEmpty(p.consulateRelation)&&string.IsNullOrEmpty(p.consulatePendingRelation))&&
                    (consulatePopulation[i]==0||consulatePopulation[i]<=p.reservedPopulation),"Consulate site or reserved housing");
                Require(bannerPopulation[i]==0||bannerPopulation[i]<=p.reservedPopulation,"Banner Army reserved housing");
                Require(russianBatchPopulation[i]<=p.reservedPopulation,"Russian training batch reserved housing");
                Require(influencePaidPopulation[i]<=p.reservedPopulation,"Influence production reserved housing");
            }
            if(s.hasScenarioDocument)
            {
                ScenarioRuntime.Validate(s.scenarioDocument,s.scenarioHash,s.scenarioState,Array.ConvertAll(s.entities,e=>e.state),s.winner,s.time,
                    Array.ConvertAll(s.entities,e=>e.definition),Array.ConvertAll(s.players,p=>rules.Civ(p.state.civilization).workerUnit),
                    rules,Array.ConvertAll(s.players,p=>p.state),s.maxAge,restoredMeiji);
                foreach(var nav in new[]{s.landNavigation,s.waterNavigation})Require(nav!=null&&nav.width==128&&nav.height==128&&nav.terrain?.Length==16384,"scenario navigation");
                for(int y=0;y<128;y++)for(int x=0;x<128;x++)
                {
                    var p=new Vector2(x,y);int index=x+y*128;
                    Require(s.landNavigation.terrain[index]==(savedLayout.IsWater(p)&&!savedLayout.IsBridge(p)||savedLayout.IsBridgeSideBarrierCell(p)||savedLayout.IsTerrainBlocked(p)),"scenario land terrain mismatch");
                    Require(s.waterNavigation.terrain[index]==!savedLayout.IsWater(p),"scenario water terrain mismatch");
                }
            }
            var objective=s.mapObjective;
            if(s.schema==2&&objective!=null){objective=SnapshotCodec.Clone(objective);objective.enemyPlayer=objective.enemyProgress>0?1-objective.player:-1;}
            ValidateMapObjectiveSnapshot(rules,objective,s.entities,s.mapId,s.winner,s.seed,teams,savedLayout);
            if(TryCommerceLeagueRule(objective.mode,out var league))
            {
                Require(!s.hasScenarioDocument&&s.schema==WorldSnapshot.CurrentSchema&&s.maxAge>=2&&!activeCeasefire&&
                    objective.elapsed==Mathf.Min(s.time,league.Deadline),"Commerce League map, age cap or clock");
                if(objective.player>=0)
                {
                    var contender=s.players[objective.player].state;
                    Require(!contender.eliminated&&!contender.resigned,"Commerce League standing");
                }
                if(objective.reason==CommerceScoreResult)Require(CommerceScoreWinnerValid(s,league),"Commerce League score winner");
                Require(CommerceMilestonesMatchProduction(s),"Commerce League milestone production");
            }
            bool treaty=IsTreatyMode(objective.mode);
            bool regicide=objective.mode==RegicideMode;
            if(treaty)Require(!s.hasScenarioDocument&&objective.elapsed==Mathf.Min(s.time,TreatyDuration(objective.mode)),"treaty clock or map");
            Require(!activeCeasefire||!treaty||s.time>=TreatyDuration(objective.mode),"ceasefire during the opening treaty");
            if(regicide)
            {
                Require(!s.hasScenarioDocument&&s.schema==WorldSnapshot.CurrentSchema,"Regicide requires a standard map");
                var regents=new EntitySnapshot[count];
                foreach(var saved in s.entities)if(saved.definition==RegentDefinition)
                {
                    var regent=saved.state;
                    Require(regent.owner>=0&&regents[regent.owner]==null&&regent.Complete&&
                        (regent.dead?regent.hp==0:regent.hp>0),"Regent identity");
                    if(regent.garrisonedIn!=0)
                    {
                        var ship=Array.Find(s.entities,entity=>entity.state.id==regent.garrisonedIn);
                        Require(ship!=null&&rules.Entity(ship.definition).transportShip,"Regent carrier");
                    }
                    regents[regent.owner]=saved;
                }
                for(int player=0;player<count;player++)
                {
                    var state=s.players[player].state;
                    Require(regents[player]!=null&&(state.resigned||regents[player].state.Alive==!state.eliminated),"Regent survival and player status");
                }
            }
            if(objective.mode==TradeMonopolyMode)
            {
                Require(!s.hasScenarioDocument&&s.maxAge>=TradeMonopolyAge&&!savedLayout.RequiresTransport&&
                    s.sockets?.Length>=2&&s.sockets.Length==(MapTopology.HasPairedBanks(s.mapId)?savedLayout.NeutralSites.Length:rules.landmarks?.sockets?.Length),"trade monopoly map eligibility");
                var sites=new HashSet<Vector2>();
                foreach(var socket in s.sockets)
                {
                    var site=socket==null?null:Array.Find(s.entities,e=>e.state.id==socket.entity);
                    Require(site?.definition=="trade_socket"&&site.state.owner==-1&&!site.state.dead&&
                        sites.Add(site.state.position),"trade monopoly site identity");
                }
            }
            Require(s.events!=null&&s.projectiles!=null&&s.terrainObstacles!=null&&s.visibility?.Length==count*16384&&s.sockets!=null&&s.treasures!=null&&s.incomes!=null,"world collections");
            Require(s.discoveries0!=null&&s.discoveries1!=null&&s.pendingEvacuations!=null&&s.fineRecoveryQueue!=null,"world queues");
            if(s.schema!=2)
            {
                Require(s.discoveries!=null&&s.discoveries.Length==count,"landmark discovery roster");
                for(int player=0;player<count;player++)
                {
                    Require(s.discoveries[player]?.entities!=null,"landmark discoveries");var seen=new HashSet<int>();
                    foreach(int id in s.discoveries[player].entities)Require(ids.Contains(id)&&seen.Add(id),"landmark discovery identity");
                    if(!regicide&&s.players[player].state.eliminated&&!s.players[player].state.resigned)
                        Require(!Array.Exists(s.entities,e=>e.state.Alive&&e.state.owner==player&&rules.Entity(e.definition).kind!=EntityKind.Resource&&!IsEdibleLivestock(e.definition)),"eliminated player has actors");
                }
                var surviving=new HashSet<int>();for(int i=0;i<count;i++)if(!s.players[i].state.eliminated&&!s.players[i].state.resigned)surviving.Add(teams[i]);
                bool scenarioResult=s.hasScenarioDocument&&s.scenarioState.scenarioVictory;
                bool elimination=s.mapObjective.mode=="elimination"||treaty||regicide||independence;
                if(s.winner==-2&&elimination&&!scenarioResult)Require(surviving.Count==0,"draw still has a surviving faction");
                if(s.winner>=0)
                {
                    Require(!s.players[s.winner].state.eliminated&&!s.players[s.winner].state.resigned,"winner is inactive");
                    if(elimination&&!scenarioResult)Require(surviving.Count==1&&surviving.Contains(teams[s.winner]),"elimination winner factions");
                }
                if(s.winner==-1&&(!s.hasScenarioDocument||s.scenarioDocument.enableElimination))Require(surviving.Count>=2,"active match has fewer than two factions");
                for(int player=0;player<count;player++)for(int other=0;other<player;other++)if(teams[player]==teams[other])
                    for(int cell=0;cell<16384;cell++)Require(s.visibility[player*16384+cell]==s.visibility[other*16384+cell],"allied visibility mismatch");
            }
            foreach(int value in s.visibility)Require(value>=0&&value<=2,"visibility cell");
            foreach(var projectile in s.projectiles)
            {
                Require(projectile!=null&&projectile.owner>=-1&&projectile.owner<count&&(ids.Contains(projectile.target)||projectile.galleassRoundel&&projectile.target==0)&&ids.Contains(projectile.source)&&SnapshotCodec.Finite(projectile.hitAt)&&SnapshotCodec.Finite(projectile.damage)&&projectile.damage>=0,"projectile state");
                if(projectile.napoleonCaseShot)
                    Require(projectile.kind==DamageKind.Siege&&projectile.baseKind==DamageKind.Siege&&
                        SnapshotCodec.Finite(projectile.baseDamage)&&projectile.baseDamage>=0&&projectile.splash==TexasNapoleonCaseSplash&&
                        projectile.siegeDamage==0&&!projectile.galleassRoundel&&!projectile.ridgeJavelin&&
                        Array.Exists(s.entities,e=>e.state.id==projectile.source&&e.definition==TexasNapoleonGun),"Napoleon Gun case shot");
                if(projectile.ironcladBombard)ValidateIroncladBombardment(s,projectile,Require);
                if(projectile.ridgeJavelin)ValidateRidgeJavelin(s,projectile,Require);
                if(projectile.galleassRoundel)
                {
                    Require(!activeCeasefire,"Galleass roundel during ceasefire");
                    ValidateGalleassRoundel(s,projectile,Require);
                }
            }
            ValidateSiegeArcherySnapshot(rules,s,teams,Require);
            ValidateHillsideWounds(s,teams,activeCeasefire,treaty&&objective.status=="active"&&s.time<TreatyDuration(objective.mode),Require);
            if(activeCeasefire)
            {
                var owners=new Dictionary<int,int>();
                foreach(var saved in s.entities)owners.Add(saved.state.id,saved.state.owner);
                bool IsRival(int player,int id)=>player>=0&&owners.TryGetValue(id,out int other)&&other>=0&&teams[player]!=teams[other];
                foreach(var projectile in s.projectiles)
                    Require(!IsRival(projectile.owner,projectile.target),"rival projectile during ceasefire");
                foreach(var fire in s.burningArrows??Array.Empty<BurningArrowState>())
                    Require(!IsRival(fire.owner,fire.target),"rival burning arrow during ceasefire");
                foreach(var saved in s.entities)
                    Require(!saved.state.Alive||saved.state.fireAt<0||!IsRival(saved.state.owner,saved.state.attackTarget),"rival windup during ceasefire");
            }
            foreach(var ev in s.events)Require(ev!=null&&ev.player>=-2&&ev.player<count&&(ev.visibilityMask&~((1<<count)-1))==0&&SnapshotCodec.Finite(ev.time)&&SnapshotCodec.Finite(ev.position),"event roster");
            foreach(var saved in s.entities){var e=saved.state;Require(e.garrisonedIn==0||ids.Contains(e.garrisonedIn),"garrison reference");foreach(int id in saved.occupants)Require(ids.Contains(id),"occupant reference");}
            foreach(int id in s.pendingEvacuations)Require(ids.Contains(id),"evacuation reference");
            var recoveryIds=new HashSet<int>();foreach(int id in s.fineRecoveryQueue)Require(ids.Contains(id)&&recoveryIds.Add(id),"recovery queue");
            foreach(var t in s.treasures)Require(t!=null&&ids.Contains(t.entity)&&t.definition>=0&&t.definition<(rules.landmarks?.treasures?.Length??0)&&t.guards!=null,"treasure");
            int routeLength=TradeRouteFor(rules,savedLayout).Length;
            foreach(var socket in s.sockets)Require(socket!=null&&ids.Contains(socket.entity)&&socket.waypoint>=0&&socket.waypoint<routeLength,"trade socket");
            Require(SnapshotCodec.Finite(s.caravanPosition)&&(s.caravanDirection==1||s.caravanDirection==-1),"caravan");
            Require(routeLength<2||s.caravanWaypoint>=0&&s.caravanWaypoint<routeLength,"caravan waypoint");
            if(s.tradeRouteTier>0||upgradingTradePost!=null)
                Require(routeLength>=2&&s.sockets.Length>0&&rules.landmarks.caravanSpeed>0,"active trade route");
            if(upgradingTradePost!=null)
                Require(Array.Exists(s.sockets,socket=>Array.Exists(s.entities,
                    entity=>entity.state.id==socket.entity&&(entity.state.position-upgradingTradePost.position).sqrMagnitude<.01f)),
                    "trade route upgrade socket");
        }
    }
}
