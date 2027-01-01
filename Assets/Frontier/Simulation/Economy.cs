using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        private readonly Dictionary<int,float> gatherLog=new Dictionary<int,float>();
        private readonly Dictionary<int,int> gatherLogTarget=new Dictionary<int,int>();
        private readonly Dictionary<int,string> incomeKinds=new Dictionary<int,string>();
        private readonly Dictionary<int,(int normal,int yoruk)> builders=new Dictionary<int,(int,int)>();
        private readonly List<int> buildWorkers=new List<int>();
        private PlayerState P(int id)=>id>=0&&id<Players.Length?Players[id]:null;
        private static Cost Sub(Cost a,Cost b)=>new Cost(a.food-b.food,a.wood-b.wood,a.coin-b.coin);
        internal static Cost ResourceCost(ResourceKind k,float amount)=>k==ResourceKind.Food?new Cost(amount,0,0):
            k==ResourceKind.Wood?new Cost(0,amount,0):k==ResourceKind.Influence?new Cost():new Cost(0,0,amount);
        public void InitializeEconomy()
        {
            foreach(var p in Players)
            {
                p.resources=HasScenario?scenarioDocument.starts[p.id].initialResources:Rules.Civ(p.civilization).startingResources;p.populationCap=p.civilization==Lakota?Rules.populationLimit:0;
                if(HasScenario)p.age=scenarioDocument.starts[p.id].age;
                p.deck.AddRange(DeckLibrary.Preset(Rules,p.civilization,"economy"));
                p.ageHistory.Add(HasScenario?"Age "+p.age+" @ 0s (authored scenario)":"I @ 0s");Emit("StartingResources",p.id,0,(HasScenario?"Authored scenario opening: ":"Configured opening: ")+p.resources);
                InitializeIndianForestry(p);
            }
        }
        public bool CanAfford(int player,Cost cost)
        {
            var p=P(player);return p!=null&&IsPlayerActive(player)&&cost.food>=0&&cost.wood>=0&&cost.coin>=0&&p.resources.food+.001f>=cost.food&&p.resources.wood+.001f>=cost.wood&&p.resources.coin+.001f>=cost.coin&&TeamAgeBudgetAllows(player,cost);
        }
        public Cost UnitCost(int player,EntityDef d)
        {
            if(CaliforniaCapitolTrainable(d.id))
                return CaliforniaWagonCost(d,P(player)?.technologies.Contains(CaliforniaTrail)==true);
            string civilization=P(player)?.civilization;
            if(africanRecruitment&&UsesInfluence(civilization)&&IsPublicMercenary(d.id))return new Cost();
            var cost=EntityCost(player,d);
            if(IsAfricanIrregular(d.id)&&HasLoyalWarriors(player))return LoyalIrregularCost(cost);
            if(civilization!="ottoman")return cost;
            var technologies=Players[player].technologies;
            return OttomanTrainingCost(d,cost,technologies.Contains(AcemiOglanTechnology),technologies.Contains("guard_humbaraci"));
        }
        public string ValidateDeck(int player,IList<string> deck)
        {
            return DeckLibrary.Validate(Rules,Players[player].civilization,deck);
        }
        public bool CanOpenConstruction(EntityState actor)=>
            actor!=null&&(actor.Worker||actor.def.constructs?.Length>0&&
                (string.IsNullOrEmpty(actor.def.constructionRequires)||
                    P(actor.owner)?.technologies.Contains(actor.def.constructionRequires)==true));
        public bool CanConstruct(EntityState actor,string buildingId)
        {
            if(CaliforniaWagonProject(actor?.def.id)!=null)return CaliforniaWagonCanDeploy(actor,buildingId);
            if(actor?.def.id is AkanProspector or BerberSaltCamel)
                return AllianceBuilderCanPlace(actor.def.id,buildingId)&&actor.Alive&&actor.Complete&&actor.garrisonedIn==0&&
                    IsPlayerActive(actor.owner)&&P(actor.owner) is PlayerState owner&&
                    CanReceiveAllianceBuilder(actor.def.id,owner.civilization,owner.technologies);
            return !IsAgeWonder(buildingId)&&CanConstructDefinition(actor,Rules.Entity(buildingId));
        }
        public bool CanConstruct(EntityState actor,EntityState foundation)
        {
            if(foundation==null||CaliforniaWagonProject(actor?.def.id)!=null||IsAllianceBuilder(actor?.def.id)||
                foundation.def.id==Dojo||actor?.def.id is PastureWagon or IncaRidgeworksTrain or FieldWorksWagon or BankWagon or DockWagon or MountainMonasteryBuilder)return false;
            if(IsPalisadeGate(foundation.def.id))
                return foundation.Alive&&!foundation.Complete&&foundation.owner==actor?.owner&&
                    foundation.palisadeGatePolicy==PalisadeGatePolicy.Automatic&&
                    CanConstructDefinition(actor,Rules.Entity(PalisadeWallForGate(foundation.def.id)));
            if(!IsAgeWonder(foundation.def.id))return CanConstructDefinition(actor,foundation.def);
            return foundation.Alive&&!foundation.Complete&&foundation.ageWonderAge>0&&actor?.owner==foundation.owner&&
                CanConstructWonder(actor,foundation.def);
        }
        private bool CanConstructDefinition(EntityState actor,EntityDef building)
        {
            return actor!=null&&actor.Alive&&actor.Complete&&actor.garrisonedIn==0&&actor.def.kind==EntityKind.Unit&&
                P(actor.owner)!=null&&IsPlayerActive(actor.owner)&&EntityAvailable(actor.owner,actor.def)&&building!=null&&building.id is not (CaliforniaStandard or TexasInspiringFlag)&&
                building.kind==EntityKind.Building&&!IsPalisadeGate(building.id)&&(building.id!="factory"||IndependenceActive)&&
                (building.id!=Dojo||actor.def.id==DojoRickshaw)&&EntityAvailable(actor.owner,building)&&
                (actor.def.id!=HausaBuilder||HausaBuilderMayPlace(P(actor.owner).technologies,building.id))&&
                (IsSteamer(actor.def.id)?building.id=="dock"&&IsWater(actor.position)&&!IsTrainingTransportRecruiting(actor):
                 building.id==FishTrap?actor.def.id!=FederalSloop&&actor.def.fishingBoat&&actor.def.waterborne&&IsWater(actor.position):
                    !actor.def.waterborne&&CanOpenConstruction(actor)&&(actor.def.id==FieldWorksWagon?IsFieldWorksBuilding(actor.owner,building.id):
                        actor.Worker||Array.IndexOf(actor.def.constructs??Array.Empty<string>(),building.id)>=0));
        }
        public string CanBuild(int player,string id,Vector2 point)=>CanBuild(player,id,point,false);

        internal string CanBuild(int player,string id,Vector2 point,bool costCovered,bool ageWonder=false,bool fieldWorks=false,bool earlyDock=false)
        {
            var p=P(player);var d=Rules.Entity(id);
            if(p==null||d==null||d.kind!=EntityKind.Building&&
                !(costCovered&&(id=="mine"&&(CanProspectAkanGold(p)||HasCaliforniaRevolt(player)&&p.politicalPhase==PoliticalPhase.CivilianRebuilt)||
                    id==BerberSaltMine&&HasBerberAlliance(player))))
                return "Unknown building";
            if(IsPalisadeGate(id))return "Convert a completed palisade into a gate";
            if(BeaconBlocksFoundation(d,point))return "The signal beacon's capture ground is reserved";
            if(!ageWonder&&IsAgeWonder(id))return "Choose this wonder from the town center's age routes";
            if(id==HausaArsenal)
            {
                if(!costCovered)return "Deploy an Arsenal Wagon to construct an Arsenal";
                if(UnitCountIncludingProduction(player,HausaArsenal)>0)return "Arsenal limit reached (1)";
            }
            if(id==HausaMosque)
            {
                if(!costCovered)return "Deploy a Mosque Wagon to construct a Mosque";
                if(UnitCountIncludingProduction(player,HausaMosque)>0)return "Mosque limit reached (1)";
            }
            if(id==Dojo&&!costCovered)return "Place a Dojo with a delivered Dojo Rickshaw";
            if(id=="trade_post"&&IsTradeMonopolyClaimant(player))return "Your team cannot build trade posts during its monopoly countdown";
            if(!EntityAvailable(player,d))return "Unavailable to this civilization";
            if(id==LakotaCommunityPlaza&&Entities.Exists(site=>site.owner==player&&site.Alive&&site.def.id==LakotaCommunityPlaza))
                return "Community Plaza limit reached";
            if(id==IncaPlaza&&Entities.Exists(site=>site.owner==player&&site.Alive&&site.def.id==IncaPlaza))
                return "Assembly Court limit reached";
            if(id==IncaHouse&&UnitCountIncludingProduction(player,IncaHouse)>=IncaHouseLimit)
                return "Terrace House limit reached ("+IncaHouseLimit+")";
            string militaryLimit=IncaMilitaryBuildingLimitReason(player,id);if(militaryLimit!="")return militaryLimit;
            if(id==SpanishRecruitmentMission&&UnitCountIncludingProduction(player,id)>0)return "Recruitment Mission limit reached";
            if(id==NativeEmbassy&&!MayFoundNativeEmbassy(player))return "Secure a settlement alliance before building a Native Embassy";
            string civicLimit=HausaCivicBuildingLimitReason(player,id);
            if(civicLimit!="")return civicLimit;
            string contractLimit=ContractHouseLimitReason(player,id);
            if(contractLimit!="")return contractLimit;
            if(!ageWonder&&!fieldWorks&&!(earlyDock&&id=="dock")&&p.age<UnitAge(player,d))return "Requires age "+UnitAge(player,d);
            var industry=IndustrialBuildingReason(player,id);if(industry!="")return industry;
            if(TreatyActive&&id!="dock"&&!(CommerceLeagueActive&&id=="trade_post")&&!TreatyAllowsFoundation(player,d,point))return "Treaty: build within your team's starting territory";
            if(!costCovered&&!CanAfford(player,EntityCost(player,d)))return "Need "+EntityCost(player,d);
            if(id=="trade_post"&&(SocketAt(point)==null||TradingPostAt(SocketAt(point).id)!=null))return "Place on an empty trade route site";
            var monasteryMine=id==MountainMonastery?VisibleMonasteryMine(player,point,.1f):null;
            if(id==MountainMonastery&&(monasteryMine==null||MonasteryAtMine(monasteryMine.id)!=null))
                return "Place on a visible, unclaimed coin mine";
            if(id==LakotaTribalMarketplace&&VisibleTribalMarketplaceMine(player,d,point)==null)
                return "Place beside a visible coin mine without a Tribal Marketplace";
            if(Fog.At(player,point)!=VisibilityState.Visible)return "Build inside current vision";
            if(id==PolishSejm&&Entities.Exists(e=>e.Alive&&e.owner==player&&e.def.id==PolishSejm))return "Sejm limit reached";
            if(id==DanishCustomsHouse&&Entities.Exists(e=>e.Alive&&e.owner==player&&e.def.id==DanishCustomsHouse))return "Customs House limit reached";
            if(id==MexicanHacienda&&UnitCountIncludingProduction(player,id)>=MexicanHaciendaLimit(player))return "Hacienda limit reached";
            if(id==CaliforniaCapitol&&UnitCountIncludingProduction(player,id)>0)return "State Capitol limit reached";
            if(id==IncaTambo)
            {
                var roadReason=IncaTamboPlacementReason(player,point);
                if(roadReason!="")return roadReason;
            }
            if(id==HaudRelay&&RelayLonghouse(player,point)==null)
                return "Place within 14 m of a completed Longhouse on the same bank";
            if(id==FishTrap)
            {
                var water=FishTrapFoundationReason(player,d,point);if(water!="")return water;
            }
            else if(IsPalisadeWall(id))
            {
                string reason=PalisadeFoundationReason(player,d,point);if(reason!="")return reason;
            }
            else if(id=="dock")
            {
                var shore=DockPlacementReason(point);if(shore!="")return shore;
                var footprint=DockFootprintReason(point);if(footprint!="")return footprint;
            }
            else
            {
                var foundation=LandFoundationReason(d,point);if(foundation!="")return foundation;
            }
            if(HasScenario&&id!=FishTrap&&(id=="dock"?Layout.FoundationHeightRange(point,d.width,d.depth,Layout.WaterDirection(point)):Layout.FoundationHeightRange(point,d.width,d.depth))>(id=="dock"?.5f:.25f))return "Building requires a level foundation";
            var footprintCells=new List<Vector2>(BuildingFootprintCells(d,point));int banks=0;
            foreach(var e in Entities)
            {
                if(!e.Alive||e.garrisonedIn!=0||e==monasteryMine)continue;
                if(e.def.id=="trade_socket"&&id=="trade_post"&&(e.position-point).sqrMagnitude<.01f)continue;
                if(e.owner==player&&e.def.id=="bank")banks++;
                if(id==Consulate&&e.owner==player&&e.def.id==Consulate)return "Consulate limit reached";
                if(id==Torp&&e.owner==player&&e.def.id==Torp&&(e.position-point).sqrMagnitude<TorpSeparation*TorpSeparation)
                    return "Leave at least "+TorpSeparation+" between your Torps";
                if(e.def.kind==EntityKind.Building)
                {
                    float gap=IsPalisade(id)&&IsPalisade(e.def.id)?0:1;
                    if(BuildingFootprintsOverlap(d,point,e.def,e.position,gap))return "Too close to another building";
                }
                else if(FootprintTouchesActor(d,point,footprintCells,e.def,e.position))return "Footprint occupied by units or resources";
            }
            if(id=="bank"&&banks>=CountingHouseLimit(player))return "Counting house limit reached";
            return "";
        }
        private string LandFoundationReason(EntityDef definition,Vector2 point)
        {
            if(BridgeFootprintOverlaps(point,definition.width,definition.depth))return "Keep bridge decks and approaches clear";
            if(!Navigation.IsAreaFree(point,definition.width+1,definition.depth+1))return "Blocked footprint or map boundary";
            if(Layout.HasLandRelief&&Layout.FoundationHeightRange(point,definition.width,definition.depth)>.25f)return "Building requires a level foundation";
            return "";
        }

        private bool FootprintTouchesActor(EntityDef building,Vector2 center,List<Vector2> cells,EntityDef actor,Vector2 position)
        {
            if(BuildingFootprintContains(building,center,position,actor.radius))return true;
            // A foundation must also clear the cells occupied by its footprint.
            foreach(var cell in cells)
            {
                var distance=new Vector2(Mathf.Max(0,Mathf.Abs(position.x-cell.x)-.5f),Mathf.Max(0,Mathf.Abs(position.y-cell.y)-.5f));
                if(distance.sqrMagnitude<actor.radius*actor.radius+.00001f)return true;
            }
            return false;
        }

        internal const string NeedMoreHousing="Need more housing";
        public string ProductionReason(int player,EntityState b,string item,bool research=false,int count=1)
        {
            if(P(player)==null||!IsPlayerActive(player)||b==null||!b.Alive||b.owner!=player||!b.Complete||b.garrisonedIn!=0)return "Select your completed, available producer";
            if(b.def.id==SummerPalace)return "Choose an automatic Summer Palace formation";
            if(!research&&GetBannerArmy(item)!=null)return BannerArmyReason(player,b,item);
            if(!research&&IsBannerProducer(b.def.id))return "Recruit a complete Banner Army";
            bool mobileProducer=b.def.kind==EntityKind.Unit&&!research&&CanTrainFromMobileProducer(b.def,Rules.Entity(item),P(player).civilization);
            if(b.def.kind!=EntityKind.Building&&!mobileProducer)return "Select a completed production building";
            var p=P(player);
            if(!research&&b.def.id=="factory")return "Use factory artillery mode";
            if(b.queue.Count>=6)return "Production queue full";
            if(research)
            {
                var t=Rules.Tech(item);if(t==null)return "Unknown technology";
                if(IndependenceActive&&t.id is ArganTreePlanting or MoroccanMercantilism)return "Requires Home City shipments";
                if(t.id==BerberaSeaport&&(!Layout.HasWater||IndependenceActive))return "Requires a water map with Home City shipments";
                if(t.id==EmbassyArmsTrade&&!HasTribalEmbassy(p.civilization))return "Requires a native civilization";
                string building=ResearchBuilding(t);
                bool texasLevy=t.id==TexasLevy;
                bool songhaiRaid=t.id==SonghaiRaid;
                if(building!=b.def.id&&!(texasLevy&&TexasLevyProducer(b.def.id))&&!(songhaiRaid&&SonghaiRaidProducer(b.def.id)))
                    return string.IsNullOrEmpty(building)?"This technology is not available for research":"Requires "+building;
                if(!ResearchFitsRevolution(player,t))return TexasLeadershipResearch(t.id)||TexasNavyResearch(t.id)?"Requires the Texas government":"Requires the California government";
                if(t.id==FactoryMassProduction&&HasTexasRobberBarons(player))return "This factory produces resources only";
                if(t.id==CivilianRebuildingTechnology&&HasTexasRevolt(player))return "Send the Settlement Charter from the Home City";
                if(t.id==CivilianRebuildingTechnology&&HasCaliforniaRevolt(player))return "Send California Gold Rush from the Home City";
                if(t.requiresRevolution&&p.politicalPhase!=PoliticalPhase.Revolutionary)
                    return "Requires completed revolution; civilian rebuilding is once-only";
                if(t.requiresRevolution&&RevolutionRetainsSettlers(player))return "Settler sources are already open";
                if(p.age<t.age)return "Requires age "+t.age;
                if(!string.IsNullOrEmpty(t.civilization)&&t.civilization!=p.civilization)return "Civilization requirement";
                if(DevelopmentResearch(item)&&(DevelopmentExcluded(player,t)||TechnologyQueued(player,OtherPath(t))))
                    return "Other development path completed or queued";
                if(t.units!=null&&t.units.Length>0&&!Array.Exists(t.units,id=>EntityAvailable(player,ModernizedOutputDefinition(player,Rules.Entity(id)))))return "No available units use this technology";
                if(PapalCrossbowResearch(t.id)&&!HasSpanishPapalGuard(player))return "Requires The Papal Guard";
                if((!texasLevy&&!songhaiRaid&&p.technologies.Contains(item))||TechnologyQueued(player,item))return "Already completed or queued";
                string prerequisite=ResearchPrerequisite(player,t);
                if(!string.IsNullOrEmpty(prerequisite)&&!p.technologies.Contains(prerequisite))
                    return "Requires "+(SonghaiResearch(t.id)||YorubaResearch(t.id)||FulaniResearch(t.id)||HausaHomeResearch(t.id)||MoroccanResearch(t.id)||BritishHausaResearch(t.id)||IsHausaExpansionResearch(t.id)||IsColonialResearch(t.id)||IsBritishChurchResearch(t.id)||IsPalaceResearch(t.id)||t.id==IncendiaryGrenadesTechnology||PortugueseInfantryResearch(t.id)||SharedCapitolResearch(t.id)?
                        ResearchName(player,Rules.Tech(prerequisite))??prerequisite:prerequisite);
                string influenceReason=InfluenceOrderReason(player,b,item,true,1);if(influenceReason!="")return influenceReason;
                if(IsCivicOrder(item))
                {
                    string orderReason=CivicOrderReason(player,t);if(orderReason!="")return orderReason;
                }
                if(t.levyCount>0)
                {
                    string levyReason=TownLevyReason(player,t);if(levyReason!="")return levyReason;
                }
                if(t.id==IncaTerraceFestival)
                {
                    string festivalReason=IncaFestivalReason(player);if(festivalReason!="")return festivalReason;
                }
                var cost=ResearchCost(t,player);
                if(!CanAfford(player,cost))return "Need "+cost;
            }
            else
            {
                var d=Rules.Entity(item);if(d==null||d.kind!=EntityKind.Unit)return "Unknown unit";
                if((d.id is PolishBorderHorse or PolishFrontierArcher)&&b.folwarkCharter!=FolwarkCharter.Remount)return "Requires Remount charter";
                if(d.id==PolishPig&&b.folwarkCharter!=FolwarkCharter.Pasture)return "Requires Pasture charter";
                if(d.id==Daimyo&&HasMeijiRestoration(player))return "Meiji Restoration closes Daimyo retraining";
                if(d.id==Galleon&&p.civilization==Mexico&&b.def.id=="dock")return "Request Captured Galleons from the Home City";
                if(IsContractTroop(d.id)&&b.def.id==NativeEmbassy&&ContractHouseFor(p.civilization)==NativeEmbassy&&
                    !p.technologies.Contains(EmbassyArmsTrade))return "Requires the Arms Trade charter";
                int trainingAge=MinimumTrainingAge(player,d,b.def.id);
                if(trainingAge==int.MaxValue)return IsContractTroop(d.id)?"Not on this building's contract roster":
                    string.IsNullOrEmpty(d.producer)?"This unit cannot be trained here":"Requires "+d.producer;
                if(p.age<trainingAge)return "Requires age "+trainingAge;
                if(!EntityAvailable(player,d))return "Civilization requirement";
                if((d.tags&Tags.Villager)!=0&&!CaliforniaHaciendaSettler(player,b.def.id,item)&&WorkerSourcesClosed(player))return "Settler training closed during revolution; rebuild civilian government";
                if(d.waterborne&&!Layout.HasWater)return "River vessels require a water map";
                if((d.tags&Tags.Villager)!=0&&!CaliforniaHaciendaSettler(player,b.def.id,item)&&AutoRecruitSeconds(player)>0)return "Settlers are recruited automatically by town centers";
                if(d.id==HausaArsenalWagon&&p.rewards.Exists(reward=>reward.unit==HausaArsenalWagon))
                    return "An Arsenal Wagon is already on the way";
                if(d.id==MoroccanMosqueWagon&&p.rewards.Exists(reward=>reward.unit==MoroccanMosqueWagon))
                    return "A Mosque Wagon is already on the way";
                if(d.id==Daimyo&&DaimyoRewardPending(p))return "A Daimyo is already on the way from the Shogunate";
                int fixedCount=TrainingBatchSize(player,d.id);
                if(fixedCount>1&&count!=1&&count!=fixedCount)return "Train in groups of "+fixedCount;
                count=TrainingCountForRequest(player,d,count);
                if(UnitLimitReason(player,d,count)!="")return UnitLimitReason(player,d,count);
                string influenceReason=InfluenceOrderReason(player,b,d.id,false,count);if(influenceReason!="")return influenceReason;
                if(!CanAfford(player,UnitCost(player,d)*count))return "Need "+(UnitCost(player,d)*count);
                if(p.usedPopulation+p.reservedPopulation+PopulationCost(player,d)*count>Mathf.Min(p.populationCap,Rules.populationLimit))return NeedMoreHousing;
                if(IsTrainingTransport(b.def.id))return TrainingTransportRecruitmentReason(b,d,count);
            }
            return "";
        }
        private bool TechnologyQueued(int player,string id)
        {
            foreach(var e in Entities)if(e.Alive&&e.owner==player)foreach(var j in e.queue)if(j.kind=="Research"&&j.item==id)return true;
            foreach(var s in Players[player].shipments)if(Rules.Card(s.card)?.tech==id)return true;
            return false;
        }
        public CommandResult HandleEconomicCommand(GameCommand c)
        {
            var p=P(c.player);if(p==null)return CommandResult.Fail("Invalid player");
            if(TryHandleIndustrialCommand(c,out var industrialResult))return industrialResult;
            if(c.kind==CommandKind.Build&&ExpeditionRushActive&&IsFieldWorksBuilding(c.player,c.item))
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var wagon=Get(actor);
                    if(wagon?.def.id==FieldWorksWagon&&wagon.owner==c.player)
                        return BeginWagonDeployment(c,wagon,c.item,c.item=="market"?OrderKind.DeployFieldMarket:
                            c.item==FieldWorksDefense(c.player)?OrderKind.DeployFieldDefense:OrderKind.DeployFieldWorks);
                }
            if(c.kind==CommandKind.Build&&IsMexicanIndustrialRevolt(p.revolutionId))
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var wagon=Get(actor);
                    if(wagon?.owner==c.player&&CaliforniaWagonCanDeploy(wagon,c.item))
                        return BeginWagonDeployment(c,wagon,c.item,OrderKind.DeployCaliforniaWagon);
                }
            if(c.kind==CommandKind.Build&&c.item==Dojo)return BeginDojoDeployment(c);
            if(c.kind==CommandKind.Build)
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var builder=Get(actor);
                    if(builder?.owner==c.player&&AllianceBuilderCanPlace(builder.def.id,c.item))
                        return BeginWagonDeployment(c,builder,c.item,OrderKind.DeployAlliance);
                }
            if(c.kind==CommandKind.Build&&c.item==MountainMonastery)
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var builder=Get(actor);
                    if(builder?.def.id==MountainMonasteryBuilder&&builder.owner==c.player&&CanConstruct(builder,MountainMonastery))
                        return BeginWagonDeployment(c,builder,MountainMonastery,OrderKind.DeployMonastery);
                }
            if(c.kind==CommandKind.Build&&c.item=="dock")
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var wagon=Get(actor);
                    if(wagon?.def.id==DockWagon&&wagon.owner==c.player&&CanConstruct(wagon,"dock"))
                        return BeginWagonDeployment(c,wagon,"dock",OrderKind.DeployDock);
                }
            if(c.kind==CommandKind.Build&&c.item=="bank")
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var wagon=Get(actor);
                    if(wagon?.def.id==BankWagon&&wagon.owner==c.player&&CanConstruct(wagon,"bank"))
                        return BeginWagonDeployment(c,wagon,"bank",OrderKind.DeployBank);
                }
            if(c.kind==CommandKind.Build&&c.item==Sheepfold)
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var wagon=Get(actor);
                    if(wagon?.def.id==PastureWagon&&wagon.owner==c.player&&CanConstruct(wagon,Sheepfold))
                        return BeginWagonDeployment(c,wagon,Sheepfold,OrderKind.DeployPasture);
                }
            if(c.kind==CommandKind.Build&&c.item=="town")
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var wagon=Get(actor);
                    if(wagon?.def.id==CoveredWagon&&CanConstruct(wagon,"town")&&wagon.owner==c.player)
                        return BeginWagonDeployment(c,wagon,"town",OrderKind.DeployTown);
                }
            if(c.kind==CommandKind.Build&&c.item==IncaRidgeCitadel)
                foreach(int actor in c.actors??Array.Empty<int>())
                {
                    var train=Get(actor);
                    if(train?.def.id==IncaRidgeworksTrain&&train.owner==c.player&&CanConstruct(train,IncaRidgeCitadel))
                        return BeginWagonDeployment(c,train,IncaRidgeCitadel,OrderKind.DeployRidgeCitadel);
                }
            var b=c.actors!=null&&c.actors.Length>0?Get(c.actors[0]):null;
            if(c.kind==CommandKind.Revolution)return StartRevolution(c,b);
            if(c.kind==CommandKind.RegionalRevolt)return StartRegionalRevolt(c,b);
            if(c.kind==CommandKind.DanishRequisition)return QueueDanishRequisition(c,b);
            if(c.kind==CommandKind.FolwarkCharter)return SetFolwarkCharter(c,b);
            if(c.kind==CommandKind.ProcessPolishPig)return ProcessPolishPig(c,b);
            if(c.kind==CommandKind.ToggleRecruitment)
            {
                var recruit=AutoRecruitUnit(c.player);
                if(b==null||!b.Alive||b.owner!=c.player||!b.Complete||b.def.id!="town"||recruit==null)return CommandResult.Fail("Select your completed automatic recruiting town center");
                b.autoRecruitPaused=!b.autoRecruitPaused;
                Emit("AutoRecruitmentToggled",c.player,b.id,b.autoRecruitPaused?"Paused":"Recruiting");
                string group=recruit.revolutionary?"volunteers":"settlers";
                return CommandResult.Ok("Automatic "+group+(b.autoRecruitPaused?" paused":" resumed"));
            }
            if(c.kind==CommandKind.Build)
            {
                c.point=BuildPoint(c.player,c.item,c.point);
                var reason=CanBuild(c.player,c.item,c.point);if(reason!="")return CommandResult.Fail(reason);
                var workers=new List<EntityState>();foreach(int id in c.actors??Array.Empty<int>()){var w=Get(id);if(w!=null&&w.owner==c.player&&CanConstruct(w,c.item)&&!workers.Contains(w))workers.Add(w);}
                if(workers.Count==0)return CommandResult.Fail("Select an eligible constructor");
                var d=Rules.Entity(c.item);
                if(c.item==FishTrap)
                {
                    workers.RemoveAll(boat=>!CanReachFishTrapFoundation(boat,d,c.point));
                    if(workers.Count==0)return CommandResult.Fail("No selected fishing vessel can reach that site");
                }
                if(c.item=="dock")
                {
                    workers.RemoveAll(ship=>IsSteamer(ship.def.id)&&!CanReachSteamerDockSite(ship,d,c.point));
                    if(workers.Count==0)return CommandResult.Fail("No selected Steamer can reach the quay from the water");
                }
                var cost=EntityCost(c.player,d);Pay(c.player,cost,workers[0].id,"Foundation "+d.name);
                var placed=Spawn(c.item,c.player,c.point,false);placed.paidConstruction=cost;ApplyPrefab(placed);
                if(c.item==MountainMonastery)
                    LinkMountainMonastery(placed,VisibleMonasteryMine(c.player,c.point,.1f));
                if(c.item==LakotaTribalMarketplace)
                {
                    var mine=VisibleTribalMarketplaceMine(c.player,d,c.point);
                    // Both mine worksite types store the original resource ID.
                    placed.monasteryMine=mine.id;
                    Emit("TribalMarketplaceLinked",c.player,placed.id,"Tribal Marketplace links to coin mine",mine.remaining,mine.id);
                }
                foreach(var w in workers){if(!c.append){w.orders.Clear();w.path.Clear();w.fireAt=-1;}w.orders.Enqueue(new UnitOrder(OrderKind.Build,c.point,placed.id));}
                return CommandResult.Ok("Construction started: "+d.name);
            }
            if(c.kind==CommandKind.Demolish)
            {
                if(b==null||!b.Alive||b.owner!=c.player||b.def.kind!=EntityKind.Building||!b.Complete)return CommandResult.Fail("Select your completed building");
                Remove(b);return CommandResult.Ok("Building demolished without refund");
            }
            if(c.kind==CommandKind.CancelBuilding)
            {
                if(b==null||!b.Alive||b.owner!=c.player||b.def.kind!=EntityKind.Building)return CommandResult.Fail("Select your building");
                if(b.Complete)return CommandResult.Fail("Only unfinished construction can be refunded");
                if(b.wagonFoundation&&(b.def.id is IncaRidgeCitadel or "bank" or MountainMonastery||ExpeditionRushActive&&IsFieldWorksBuilding(b.owner,b.def.id)))
                {Remove(b);return CommandResult.Ok(b.def.name+" construction cancelled");}
                Refund(c.player,b.paidConstruction*Rules.constructionRefund,b.id,"Construction cancellation");Remove(b);return CommandResult.Ok("Construction cancelled; 75% refunded");
            }
            if(c.kind==CommandKind.CancelQueue)
            {
                if(b==null||!b.Alive||b.owner!=c.player||c.index<0||c.index>=b.queue.Count)return CommandResult.Fail("No such queue entry");
                var j=b.queue[c.index];if(j.kind==TorpGardenJob)return CommandResult.Fail("Torp gardens are planted automatically");
                if(j.kind==DojoDrillJobKind)return CommandResult.Fail("Pause or change the automatic Dojo formation");
                if(j.kind==SummerPalaceArmyJob)return CommandResult.Fail("Pause or change the automatic Summer Palace formation");
                if(j.kind==ConsulateContingentJob||j.kind==ConsulateResearchJob||j.kind==MeijiRestorationJob||j.kind==MeijiImperialJob)
                    return CommandResult.Fail("Commissioned Consulate orders cannot be cancelled");
                if(j.kind==ClanOfferingJob)return CommandResult.Fail("Clan Offerings muster automatically");
                b.queue.RemoveAt(c.index);p.reservedPopulation=Mathf.Max(0,p.reservedPopulation-j.population);Refund(c.player,j.paid,b.id,"Cancelled "+j.item);
                if(j.paidInfluence>0)
                    ChangePaidInfluence(c.player,b.id,j.item,j.paidInfluence,"Refunded");
                if(j.kind=="Revolution")Emit("RevolutionCancelled",c.player,b.id,j.item);
                return CommandResult.Ok("Unfinished order refunded");
            }
            if(c.kind==CommandKind.Train||c.kind==CommandKind.Research)
            {
                if(c.kind==CommandKind.Train&&GetBannerArmy(c.item) is BannerArmyDef banner)return QueueBannerArmy(c,b,banner);
                bool research=c.kind==CommandKind.Research;string reason=ProductionReason(c.player,b,c.item,research,c.count);if(reason!="")return CommandResult.Fail(reason);
                if(research)
                {
                    var t=Rules.Tech(c.item);
                    bool capitolIntelligence=IsCapitolIntelligence(t.id);
                    int enemyUnitQuote=capitolIntelligence?CapitolEnemyUnitCount(c.player):0;
                    var cost=capitolIntelligence?CapitolIntelligenceCost(t.id,enemyUnitQuote):ResearchCost(t,c.player);
                    float influence=PayInfluence(c.player,b.id,t.id);
                    Pay(c.player,cost,b.id,t.name);
                    bool festival=t.id==IncaTerraceFestival;
                    int count=festival?IncaFestivalSettlers:Mathf.Max(1,t.levyCount);
                    int population=festival?PopulationCost(c.player,WorkerDefinition(c.player))*count:
                        t.levyCount>0?PopulationCost(c.player,TownLevyUnit(c.player,t.id))*count:0;
                    if(IsCivicOrder(t.id))CivicReceipt(c.player,t,out count,out population);
                    p.reservedPopulation+=population;
                    b.queue.Add(new ProductionJob{item=t.id,kind="Research",paid=cost,paidInfluence=influence,duration=ResearchSeconds(t,c.player),
                        count=count,population=population,capitolEnemyUnitQuote=enemyUnitQuote});
                    if(festival)Emit("IncaFestivalQueued",c.player,b.id,t.name,count);
                }
                else
                {
                    var d=Rules.Entity(c.item);int count=TrainingCountForRequest(c.player,d,c.count);Cost cost=UnitCost(c.player,d)*count;int pop=PopulationCost(c.player,d)*count;
                    float influence=PayInfluence(c.player,b.id,d.id,count);
                    Pay(c.player,cost,b.id,d.name+" ×"+count);p.reservedPopulation+=pop;
                    var job=new ProductionJob{item=d.id,kind="Train",paid=cost,paidInfluence=influence,duration=TrainingDuration(c.player,d),count=count,population=pop};
                    int contract=b.def.id==ItalianLoggia?b.queue.FindIndex(order=>order.kind==ItalianContractJob):-1;
                    if(contract>=0)b.queue.Insert(contract,job);else b.queue.Add(job);
                    if(IsTrainingTransport(b.def.id))
                    {
                        b.fireAt=-1;b.attackTarget=0;InvalidateCommandPath(b);
                        b.status=TrainingTransportAnchored(b);
                    }
                    Emit("ProductionQueued",c.player,b.id,d.id+" ×"+count,count);
                }
                return CommandResult.Ok("Added to production queue");
            }
            if(c.kind==CommandKind.AdvanceAge)
            {
                if(UsesWonderAges(c.player))return StartAgeWonder(c,b);
                string ageReason=AgeReason(c.player,b);if(ageReason!="")return CommandResult.Fail(ageReason);
                var choice=ResolveAgeChoice(c.player,p.age+1,c.choice);
                if(choice==null)return CommandResult.Fail("Choose a valid civilization age route");
                if(AlreadyChosenAlliance(p.technologies,choice))return CommandResult.Fail("This alliance was already chosen");
                var a=Rules.Age(p.age+1);
                int quote=SpanishTrastamaraQuote(c.player,a.age);
                var paid=AgeCommitmentCost(c.player,a.age);
                Pay(c.player,paid,b.id,(MexicanRevolt(c.player)!=null?"Reunify at age ":"Advance to age ")+a.age);
                var advancement=new ProductionJob{item=a.age.ToString(),kind="Age",paid=paid,choice=c.choice,
                    duration=SpanishTrastamaraSeconds(AgeAdvanceSeconds(a,choice),quote),spanishAgeQuote=quote};
                b.queue.Add(advancement);
                if(quote>0)Emit("SpanishTrastamaraCommitted",c.player,b.id,"House of Trastámara used for the queued age",quote,a.age);
                return CommandResult.Ok("Age advancement queued");
            }
            if(c.kind==CommandKind.Ship)
            {
                string reason=ShipmentReason(c.player,c.item);if(reason!="")return CommandResult.Fail(reason);
                var card=Rules.Card(c.item);
                var price=ShipmentPrice(c.player,card);
                if(!price.Equals(default(Cost)))Pay(c.player,price,0,"Shipment "+card.name+" ("+card.id+")");
                int influence=ShipmentInfluencePrice(c.player,card.id);
                if(influence>0)ChangePaidInfluence(c.player,0,card.id,-influence,"Paid");
                string shipmentName=ShipmentName(c.player,card);
                int quote=card.id==MichoacanFishermen?MichoacanBoatCount(c.player):
                    card.musterCap>0||card.folwarkBonusCap>0||card.id is SpanishReconquistaCard or TexasSettlementCard?ShipmentCargoCount(c.player,card):0;
                p.shipmentTokens--;p.shipsSent++;RecordShipment(p,card);
                p.shipments.Add(new ShipmentJob{card=card.id,quotedUnits=quote,paidInfluence=influence,
                    hausaCattle=HausaShipmentCattle(c.player),berberaFishingBoat=BerberaFishingBonus(c.player),
                    kanoBuilder=HausaShipmentBuilder(c.player),arganGoat=HausaArganShipments(c.player)});
                Emit("ShipmentSent",c.player,0,shipmentName,quote);
                return CommandResult.Ok("Shipment requested: "+shipmentName);
            }
            return CommandResult.Fail("Unsupported command");
        }
        public string ShipmentReason(int player,string id)
        {
            var p=P(player);if(p==null)return "Invalid player";
            if(IndependenceActive)return "Home City shipments are disabled in Independence";
                var card=Rules.Card(id);
                var regional=MexicanRevolt(player);
                bool active=p.politicalPhase==PoliticalPhase.Empire
                    ?(regional==null?p.deck.Contains(id)||FederalCardUnlocked(p,card,p.technologies):Array.IndexOf(regional.cards,id)>=0)
                    :Array.IndexOf(RevolutionDefinition(player)?.cards??Array.Empty<string>(),id)>=0;
                if(card==null||!active)return "Card not in this active deck";
                if(IsShipmentBlockaded(player))return BlockadeShipmentReason;
                if(ValidateDeck(player,p.deck)!="")return ("Invalid deck");
                var shippedUnit=Rules.Entity(card.unit);
                if(shippedUnit?.id==Daimyo&&HasMeijiRestoration(player))return "Meiji Restoration closes Daimyo recruitment";
                if(id!=TexasSettlementCard&&shippedUnit!=null&&(shippedUnit.tags&Tags.Villager)!=0&&!shippedUnit.waterborne&&WorkerSourcesClosed(player))return "New settler shipments closed during revolution; accepted shipments still arrive";
                if(card.age>p.age)return ("Card requires age "+card.age);
                if(card.teamTech&&AlliedShipmentQueued(player,card))return "An ally is already sending this technology";
                if(id==SpanishTrastamaraCard&&p.age>=MaxAge)return "Maximum era reached";
                if(id==TexasGonzalesCard&&TexasGunCargoCount(player)==0)return "Need a completed Town Center or Fort";
                if(id is TexasNavyCard or MississippiSteamersCard or GulfOfMexico or MichoacanFishermen&&!Layout.HasWater)return "This naval charter requires a water map";
                if(ShipmentUsesRemaining(player,card)==0)return ("Already sent this match");
                if(id==PortugueseRoadCharterCard&&(HasPortugueseRoadCharter(player)||PortugueseRoadCharterPending(player)))
                    return "Your team already has a road charter active or in transit";
                if(p.shipmentTokens<=0)return ("Earn XP for a shipment opportunity");
                if(!string.IsNullOrEmpty(card.tech)&&(p.technologies.Contains(card.tech)||TechnologyQueued(player,card.tech)))return ("This technology is already active or pending");
            if(IsEdibleLivestock(shippedUnit?.id)||shippedUnit?.id is IncaRaft or FederalSloop||IsIronclad(shippedUnit?.id)||IsTrainingTransport(shippedUnit?.id))
            {
                string reason=UnitLimitReason(player,shippedUnit,ShipmentCargoCount(player,card));
                if(reason!="")return reason;
                var second=AdditionalNavalCargo(card);
                if(second!=null&&(reason=UnitLimitReason(player,second,1))!="")return reason;
            }
            if(Rules.Entity(card.unit)?.waterborne==true)
            {if(!Layout.HasWater)return "Naval shipment needs water";if(FindNavalReceiver(player)==null)return "Build a completed harbor for this shipment";}
            string industrialReason=IndustrialShipmentReason(player,card);
            if(industrialReason!="")return industrialReason;
            string haciendaReason=TexasHaciendaShipmentReason(player,card);
            if(haciendaReason!="")return haciendaReason;
            int influence=ShipmentInfluencePrice(player,card.id);
            if(influence>0&&!(p.influence>=influence))return "Need "+influence+" Influence for this shipment";
            var price=ShipmentPrice(player,card);
            if(price.food<0||price.wood<0||price.coin<0)return "Invalid shipment cost";
            if(price.food>0&&!(p.resources.food>=price.food)||price.wood>0&&!(p.resources.wood>=price.wood)||
                price.coin>0&&!(p.resources.coin>=price.coin))
                return "Need "+(price.food==0&&price.wood==0?price.coin+" coin":price.ToString())+" for this shipment";
            return "";
        }
        private void AddBuilder(EntityState building,bool yorukTownBuilder=false)
        {
            builders.TryGetValue(building.id,out var crew);
            if(yorukTownBuilder)crew.yoruk++;
            else crew.normal++;
            builders[building.id]=crew;
        }
        public void TickEconomy(float dt)
        {
            builders.Clear();buildWorkers.Clear();int originalCount=Entities.Count;
            for(int i=0;i<originalCount;i++)
            {
                var e=Entities[i];if(!e.Alive||e.owner>=0&&!IsPlayerActive(e.owner))continue;
                if(e.def.healthDecay>0)TickLevyHealth(e,dt);
                if(e.garrisonedIn!=0)continue;
                if(e.def.id==BlackWatchHighlander)RegenerateBlackWatch(e,dt);
                if((e.Worker||e.def.id is Abun or FulaniArcher||e.def.repairArtillery||e.def.fishingBoat||e.def.revolutionary||e.def.constructs!=null&&e.def.constructs.Length>0)&&e.orders.Count>0)
                {
                    var o=e.orders.Peek();var target=Get(o.target);
                    if(o.kind==OrderKind.Gather&&(e.Worker||e.def.id is Abun or FulaniArcher||e.def.fishingBoat||e.def.revolutionary))Gather(e,o,dt);
                    else if(o.kind==OrderKind.Manufacture&&e.Worker)
                    {
                        if(target==null||!target.Alive||!target.Complete){e.orders.Dequeue();e.status="Workshop lost";continue;}
                        if(EdgeDistance(e,target)<=1.5f){e.status=target.queue.Count>0?"Manufacturing":"Workshop awaiting orders";if(dt>0&&target.queue.Count>0)e.work=new WorkActivity{kind=WorkKind.Manufacture,target=target.id,time=Time};}
                    }
                    else if(o.kind==OrderKind.Build&&(e.Worker||e.def.fishingBoat||e.def.constructs!=null&&e.def.constructs.Length>0)||o.kind==OrderKind.Repair&&(e.Worker||e.def.repairArtillery))
                    {
                        if(target==null||!target.Alive||target.garrisonedIn!=0||target.owner!=e.owner){e.orders.Dequeue();e.status="Target lost";continue;}
                        if(EdgeDistance(e,target)>1.5f||RepositioningForWork(e,target,o.kind))continue;
                        if(o.kind==OrderKind.Build)
                        {
                            if(target.Complete||!CanConstruct(e,target))
                            {
                                e.orders.Dequeue();e.status="Idle";
                                if(target.def.id==FishTrap&&target.Complete&&e.orders.Count==0&&CanGather(e,target))
                                    e.orders.Enqueue(new UnitOrder(OrderKind.Gather,target.position,target.id));
                                continue;
                            }
                            AddBuilder(target,e.def.id==Yoruk&&target.def.id=="town");
                            e.status="Constructing";buildWorkers.Add(e.id);
                            if(dt>0)e.work=new WorkActivity{kind=WorkKind.Build,target=target.id,time=Time};
                        }
                        else Repair(e,target,dt);
                    }
                }
                if(e.wagonFoundation&&!e.Complete)
                {
                    AddBuilder(e);
                    // The pack carries prepared masonry for two additional crews' worth of work.
                    if(e.def.id==IncaRidgeCitadel){AddBuilder(e);AddBuilder(e);}
                }
                if(e.Complete&&e.def.id=="workshop")AssignWorksTeams(e);
                TickAutoRecruitment(e,dt);
                if(e.Complete&&e.owner>=0&&e.def.id==Consulate)TickConsulateRelation(e);
                if(e.Complete&&e.owner>=0&&e.def.id==HausaMosque)AwardXp(e.owner,.8f*dt,e.id,"Mosque study",quiet:true);
                if(e.Complete&&e.owner>=0&&e.def.id==AsianMonastery)AwardXp(e.owner,.7f*dt,e.id,"Monastery study",quiet:true);
                if(e.Complete&&e.owner>=0&&e.def.id==ItalianLoggia)TickItalianTradeContract(e,dt);
                if(e.Complete&&e.queue.Count>0)TickProduction(e,dt);
                else if(e.Complete&&e.def.id==IndependenceFort&&!string.IsNullOrEmpty(e.texasMusterUnit))
                    TickTexasFortMuster(e,dt);
                if(e.Complete&&e.owner>=0&&e.def.id==MexicanHacienda)TickMexicanHacienda(e,dt);
                if(e.Complete&&e.def.id==CaliforniaStandard)TickBearFlag(e);
                if(e.Complete&&e.def.id==TexasInspiringFlag)TickTexasFlag(e);
                if(e.Complete&&e.def.id==IncaHouse)TickIncaHouse(e,dt);
                if(e.Complete&&e.def.id==PolishSejm)
                {
                    float income=SejmPolicyRate(e.owner)*dt;
                    if(income>0)Credit(e.owner,SejmResource(e),income,e.id,e.id,"SejmPolicyIncome");
                }
                if(e.Complete&&e.def.id=="bank")
                    SettleBankIncome(e,CountingHouseRate(e.owner)*dt);
                if(e.def.id=="town")TickFeitoriaIncome(e,dt);
                if(e.Complete&&e.def.id==Torp&&e.owner>=0)TickTorpIncome(e,dt);
                if(e.Complete&&IsShrine(e.def.id)&&e.owner>=0)TickShrineIncome(e,dt);
                if(e.def.id==SacredCow)TickSacredCow(e,dt);
                if(e.def.id==PolishPig)TickPolishPig(e,dt);
                if(e.def.id is HausaUniversity or HausaZebu or FulaniGoat)TickHausaSite(e,dt);
                if(e.def.id==LakotaCommunityPlaza)TickLakotaCeremony(e,dt);
                if(e.def.id==IncaPlaza)TickIncaCeremony(e,dt);
                if(e.Complete&&(e.def.id==PorcelainTower||e.def.id==ConfucianAcademy)&&IsPlayerActive(e.owner))
                    TickChineseWonder(e,dt);
            }
            // Worker-built factories start production after the construction tick.
            if(IndependenceActive)TickIndustrialEconomy(dt);
            foreach(var pair in builders)
            {
                var b=Get(pair.Key);if(b==null||!b.Alive||b.Complete)continue;
                int normal=IndependenceActive?pair.Value.normal:Mathf.Min(8,pair.Value.normal);
                int yoruks=IndependenceActive?pair.Value.yoruk:Mathf.Min(8-normal,pair.Value.yoruk);
                float crewRate=normal+.5f*yoruks;
                float leadRate=normal>0?1:.5f;
                float speed=.5f*(crewRate+leadRate);
                if(b.wagonFoundation&&b.def.id=="trade_post")speed+=2;
                if(b.wagonFoundation&&b.def.id=="dock")speed*=2;
                if(b.wagonFoundation&&b.def.id==MountainMonastery)speed+=MonasteryBuilderSpeed-1;
                if(b.wagonFoundation&&b.def.id==HausaArsenal)speed*=3;
                speed*=CivilizationFactor(b.owner,t=>t.buildSpeed);
                if(ActiveConsulateRelation(b.owner)==MissionGermany)speed*=1.15f;
                if(IsPalisade(b.def.id)&&P(b.owner)?.technologies.Contains(MoroccanCityWalls)==true)speed/=1.8f;
                speed*=GobarauRate(b,constructing:true)*GriotBuildingRate(b);
                if(SupportedByBearFlag(b)||SupportedByTexasFlag(b))speed*=1.5f;
                float delta=dt*speed/Mathf.Max(1,b.def.time);
                b.construction=Mathf.Min(1,b.construction+delta);b.hp=Mathf.Min(MaxHp(b),b.hp+delta*MaxHp(b)*.95f);
                if(b.Complete)
                {
                    b.wagonFoundation=false;
                    UniversityDistrictBuildingCompleted(b);
                    InvalidateCanals(b);
                    if(IsPalisadeGate(b.def.id)&&b.palisadeGatePolicy==PalisadeGatePolicy.Automatic)Navigation.InvalidateRoutes();
                    if(IsIncaRoadBuilding(b))InvalidateIncaRoads();
                    RecomputePopulationCap(b.owner);AwardBuildingBounty(b);Emit("BuildingComplete",b.owner,b.id,b.def.name+" ready");
                    GrantMagyarTowerReserve(b);
                    if(b.ageWonderAge>0)CompleteAgeWonder(b);
                    if(b.def.id=="house"&&CivilianWorkersEnabled(b.owner)&&Rules.Civ(Players[b.owner].civilization).houseVillager)b.queue.Add(new ProductionJob{kind="Gift",item=WorkerDefinition(b.owner).id,count=1,duration=0});
                    if(b.def.id==Torp)b.queue.Add(new ProductionJob{kind=TorpGardenJob,item="berry",count=1});
                }
            }
            if(!IndependenceActive)TickIndustrialEconomy(dt);
            foreach(var p in Players)if(IsPlayerActive(p.id)&&HasMeijiRestoration(p.id))p.export+=MeijiExportPerSecond*dt;
            foreach(var p in Players)if(IsPlayerActive(p.id)&&p.shipments.Count>0)
                TickPoliticalShipments(p,dt);
            foreach(var p in Players)if(IsPlayerActive(p.id)&&p.rewards.Count>0)TickPoliticalRewards(p);
        }
        private void Gather(EntityState worker,UnitOrder order,float dt)
        {
            var r=Get(order.target);
            if(worker.def.id==Californio&&r?.def.id==MexicanHacienda){WorkCaliforniaHacienda(worker,r,dt);return;}
            if(r==null||!r.Alive||(r.remaining<=0&&!Sustainable(r)))
            {
                FlushGather(worker.id);worker.orders.Dequeue();worker.status="Resource depleted";
                EntityState next=null;float best=18*18;
                foreach(var candidate in Entities)if(candidate.def.resource==(r?.def.resource??ResourceKind.None)&&GatherableResource(worker.owner,candidate)&&CanGather(worker,candidate))
                {float dist=(candidate.position-worker.position).sqrMagnitude;if(dist<best){best=dist;next=candidate;}}
                if(worker.orders.Count==0&&next!=null)worker.orders.Enqueue(new UnitOrder(OrderKind.Gather,next.position,next.id));return;
            }
            if(!GatheringDomainAllowed(worker,r)){FlushGather(worker.id);worker.orders.Dequeue();worker.status="Resource unavailable";return;}
            if(!r.Complete){worker.status="Waiting for completion";return;}
            var workplace=MiningWorkplace(r,worker.owner);
            if(EdgeDistance(worker,workplace)>1.5f||RepositioningForWork(worker,workplace,OrderKind.Gather))return;
            if(workplace.def.id==LakotaTribalMarketplace)
            {
                if(!TribalMarketplaceHasRoom(workplace,worker,r.id))
                {worker.status="Waiting for a Tribal Marketplace work position";return;}
            }
            else if(r.def.id==HumpbackWhale)
            {
                if(!HasWhaleWorkSlot(worker,r))
                {worker.status="Waiting for a whale fishing position";return;}
            }
            else
            {
                float radius=workplace==r?3.2f:Mathf.Max(workplace.def.width,workplace.def.depth)*.71f+2;
                int atPoint=0;
                foreach(var e in Nearby(r.position,radius))
                    if((e.Worker||e.def.id is Abun or FulaniArcher||e.def.fishingBoat||e.def.revolutionary)&&e.orders.Count>0&&
                        e.orders.Peek().kind==OrderKind.Gather&&e.orders.Peek().target==r.id&&e.id<worker.id&&
                        (r.def.id!="mine"||P(e.owner)?.civilization!=Lakota))atPoint++;
                if(atPoint>=8){worker.status="Waiting for a work position";return;}
            }
            float amount=GatherRate(worker,r)*dt;if(!Sustainable(r))amount=Mathf.Min(r.remaining,amount);
            if(amount<=0)return;
            if(r.remaining==r.def.amount&&IsHuntableHerd(r))DriveHerd(worker,r);
            bool livestock=IsEdibleLivestock(r.def.id);
            if(livestock)BeginLivestockHarvest(r);
            if(!Sustainable(r))r.remaining=Mathf.Max(0,r.remaining-amount);
            if(r.def.resource==ResourceKind.Experience)
            {
                AwardXp(worker.owner,amount,r.id,"Studying alliance books",quiet:true);
                worker.status="Studying experience books";
            }
            else
            {
                float influence=r.def.resource==ResourceKind.Influence?amount:amount*MonasteryInfluenceShare(workplace);
                if(influence>0)ChangeInfluence(worker.owner,influence);
                if(amount>influence)
                {
                    Credit(worker.owner,r.def.resource,amount-influence,worker.id,r.id,"Gather");
                    RecordForestHarvest(worker,r,amount-influence);
                    RecordGrainHarvest(worker,r,amount-influence);
                    if(MapId==MapTopology.BisonRange&&IsHuntableHerd(r))
                        Players[worker.owner].rangePelts=Mathf.Min(60,Players[worker.owner].rangePelts+amount*.2f);
                    if(r.def.id=="mine")RecordSonghaiMining(worker.owner,amount-influence);
                }
                AwardXp(worker.owner,amount*.1f,worker.id,"Gathering");
                worker.status=influence>0?(amount==influence?"Gathering Influence":"Gathering Coin and Influence"):"Gathering "+r.def.resource;
                CreditConsulateExport(worker,r,amount);
            }
            worker.work=new WorkActivity{kind=WorkKind.Gather,target=r.id,resource=r.def.resource,time=Time};
            if(!Sustainable(r)&&r.remaining<=.0001f){FlushGather(worker.id);Emit("ResourceDepleted",worker.owner,r.id,r.def.name+" exhausted");RemoveEntity(r,-1,livestock);}
        }
        private void Credit(int player,ResourceKind resource,float amount,int source,int target,string kind)
            => Credit(player,ResourceCost(resource,amount),amount,source,target,kind);

        private void Credit(int player,Cost delta,float amount,int source,int target,string kind)
        {
            var p=P(player);p.resources+=delta;if(kind=="Gather")p.gathered+=delta;else p.passiveIncome+=delta;
            if(gatherLogTarget.TryGetValue(source,out int previous)&&
                (previous!=target||incomeKinds.TryGetValue(source,out var oldKind)&&oldKind!=kind))FlushGather(source);
            incomeKinds[source]=kind;
            gatherLogTarget[source]=target;gatherLog.TryGetValue(source,out float current);gatherLog[source]=current+amount;
            var e=Get(source);if(e!=null&&Time>=e.nextEconomyLog){e.nextEconomyLog=Time+1;FlushGather(source);}
        }
        private void FlushGather(int source)
        {
            if(!gatherLog.TryGetValue(source,out float amount)||amount<=0)return;
            var e=Get(source);gatherLogTarget.TryGetValue(source,out int target);
            string kind=incomeKinds.TryGetValue(source,out string incomeKind)?incomeKind:"Gather";
            string resource=kind switch
            {
                "BankIncome" or "CustomsDuty" or "BankAdvance" or "RaidProceeds" or "InsurancePaid"=>"Coin",
                "HaciendaIncome" or "TerraceFoodIncome"=>"Food",
                "HaciendaCrateIncome"=>e?.def.resource.ToString()??"Food",
                "Gather" when Get(target)?.def.id==MexicanHacienda=>"Food",
                "IncaTimberIncome" or "TerraceWoodIncome" or "ColonialTimber"=>"Wood",
                "FeitoriaIncome"=>"Food, wood and coin",
                "FactoryIncome"=>e?.factoryMode??"Unknown",
                "SejmPolicyIncome"=>SejmResource(e).ToString(),
                _=>Get(target)?.def.resource.ToString()??"Coin"
            };
            Emit(kind,e?.owner??-1,source,resource,amount,target);
            gatherLog[source]=0;
        }
        public void FlushEconomyLog()
        {
            // A cold checkpoint reconstructs the income buckets by source ID.
            // Explicit report flushes use the same order regardless of when a
            // worker first started gathering in the live session.
            var sources=new List<int>(gatherLog.Keys);sources.Sort();foreach(int id in sources)FlushGather(id);
        }
        private void Repair(EntityState worker,EntityState target,float dt)
        {
            if(!target.Complete||target.hp>=MaxHp(target)-.01f){worker.orders.Dequeue();worker.status="Idle";return;}
            float heal=Mathf.Min(18*dt,MaxHp(target)-target.hp);var repairValue=target.def.repairCost;
            if(repairValue.food<=0&&repairValue.wood<=0&&repairValue.coin<=0)repairValue=EntityCost(worker.owner,target.def);
            Cost cost=repairValue*(heal/MaxHp(target)*.5f);
            if(!CanAfford(worker.owner,cost)){worker.status="Repair needs resources";return;}
            float hpBefore=target.hp;
            var payment=Pay(worker.owner,cost,worker.id,"Repair "+target.id,target.id);
            target.hp+=heal;worker.status="Repairing";
            if(heal>0)worker.work=new WorkActivity{kind=WorkKind.Repair,target=target.id,time=Time};
            payment.economy.hasRepair=true;payment.economy.healthTarget=target.id;
            payment.economy.hpBefore=hpBefore;payment.economy.hpAfter=target.hp;
        }
        private void TickProduction(EntityState b,float dt)
        {
            var j=b.queue[0];
            if(j.kind==ItalianContractJob)return;
            if(j.kind==DojoDrillJobKind){TickDojoDrill(b,j,dt);return;}
            if(j.kind==BannerArmyJob||j.kind==SummerPalaceArmyJob){TickBannerArmy(b,j,dt);return;}
            if(j.kind==TorpGardenJob)
            {
                if(TryPlantTorpGarden(b)){b.queue.RemoveAt(0);b.status="Ready";}
                else b.status="Waiting for room to plant berries";
                return;
            }
            if(j.kind is "Train" or "Research" or "Age" or TradeUpgradeJob)
                dt*=GobarauRate(b,constructing:false)*GriotBuildingRate(b,j);
            if(b.def.id=="workshop"&&(j.kind=="Train"||j.kind=="Manufacture"))
            {
                if(WorksDispatched(b)){b.status="Construction crews dispatched";return;}
                int artisans=AssignedArtisans(b);if(artisans==0){b.status="Assign settlers to manufacture";return;}
                dt*=(.5f+.5f*artisans)*CivilizationFactor(b.owner,t=>t.manufactureSpeed);
            }
            if(j.kind=="Train")
            {
                var trained=Rules.Entity(j.item);
                if(trained!=null)
                {
                    dt*=TrainingProgressRate(b.owner,trained);
                    if(!trained.civilian&&(trained.tags&(Tags.Infantry|Tags.Cavalry|Tags.Artillery))!=0&&(SupportedByBearFlag(b)||SupportedByTexasFlag(b)))
                        dt*=1.25f;
                }
            }
            j.elapsed=Mathf.Min(j.duration,j.elapsed+dt);if(j.elapsed<j.duration)return;
            if(j.kind==ConsulateContingentJob){DeliverConsulateContingent(b,j);return;}
            if(j.kind==ConsulateResearchJob){CompleteConsulateResearch(b,j);return;}
            if(j.kind==ClanOfferingJob){DeliverClanOffering(b);return;}
            if(j.kind==MeijiRestorationJob||j.kind==MeijiImperialJob){CompleteMeijiResearch(b,j);return;}
            if(j.kind=="Manufacture"){Players[b.owner].prefabCharges+=j.count;b.queue.RemoveAt(0);Emit("ManufactureComplete",b.owner,b.id,j.item,j.count);b.status="Prefabrication kit ready";return;}
            if(j.kind=="Research")
            {
                if(IsCivicOrder(j.item)){DeliverCivicOrder(b,j);return;}
                var technology=Rules.Tech(j.item);
                if(technology.levyCount>0&&!TryDeliverTownLevy(b,j,technology))return;
                if(j.item==IncaTerraceFestival&&!TryDeliverIncaFestival(b,j))return;
                if(j.item==YorubaTwins&&!TryDeliverYorubaTwins(b))return;
                if(j.item==AkanPalmOil&&!TryCompleteAkanPalmOil(b))return;
                InviteApprentice(b,j,technology);
                if(j.item!=SonghaiRaid)ApplyTechnology(b.owner,j.item);
                if(j.item==CivilianRebuildingTechnology)CompleteCivilianRebuilding(b.owner,b.id);
                b.queue.RemoveAt(0);Emit("ResearchComplete",b.owner,b.id,ResearchName(b.owner,technology));
                if(j.item==CaliforniaSpies)RefreshWorldVisibility();
                return;
            }
            if(j.kind==TradeUpgradeJob){CompleteTradeRouteUpgrade(b,j);return;}
            if(j.kind=="Revolution"){CompleteRevolution(b,j);return;}
            if(j.kind==RegionalRevoltJob){CompleteRegionalRevolt(b,j);return;}
            if(j.kind==DanishRequisitionJob){DeliverDanishRequisition(b,j);return;}
            if(j.kind=="Age")
            {
                int age=int.Parse(j.item);b.queue.RemoveAt(0);
                if(j.spanishAgeQuote>0)Players[b.owner].spanishTrastamaraRedeemed=true;
                CompleteAgeAdvancement(b,age,ResolveAgeChoice(b.owner,age,j.choice));return;
            }
            var original=Rules.Entity(j.item);
            var d=TrainingOutputDefinition(b.owner,original,b.def.id);
            if(d==null){b.queue.RemoveAt(0);return;}
            var owner=P(b.owner);
            if(j.kind=="Train"&&(owner.civilization==Inca||TexasInfantry(j.item)||j.item==Californio||CaliforniaHaciendaSettler(b.owner,b.def.id,j.item)||IsContractTroop(j.item)||TrainingBatchSize(b.owner,j.item)>1||j.paidInfluence>0||IsTrainingTransport(b.def.id))&&
                owner.usedPopulation+j.population>Mathf.Min(owner.populationCap,Rules.populationLimit))
            {b.status="Production waiting for housing";return;}
            if(j.kind=="Gift"&&UnitLimitReason(b.owner,d,j.count)!=""){b.status=UnitLimitReason(b.owner,d,j.count);return;}
            if(j.kind=="Gift"&&owner.usedPopulation+owner.reservedPopulation+PopulationCost(b.owner,d)*j.count>Mathf.Min(owner.populationCap,Rules.populationLimit)){b.status="Reward waiting for housing";return;}
            var exit=EmigrationDestination(b,j,d);
            bool clear=exit==b?FindSpawnPositions(b,j.count,d,out var points):
                FindSpawnPositions(exit,j.count,d.radius,out points,null,0,true);
            if(!clear)
            {
                b.status=b.def.id switch
                {
                    Atakebune=>"Move beside a clear shore to land recruits",
                    Fluyt or Galleon or PortugueseGalleon or Galleass=>"Shore blocked; clear the landing or cancel recruitment",
                    _=>"Production exit blocked"
                };
                return;
            }
            b.queue.RemoveAt(0);owner.reservedPopulation=Mathf.Max(0,owner.reservedPopulation-j.population);
            var produced=new List<EntityState>();
            foreach(var point in points)
            {
                var unit=Spawn(d.id,b.owner,point);produced.Add(unit);
                if(j.kind=="Gift"&&b.def.id=="house")Emit("ManorWorkerProduced",b.owner,b.id,d.id,1,unit.id);
                if(j.kind=="Train"){owner.trained++;AwardTrainBounty(b,d);Emit("UnitTrained",b.owner,b.id,d.id,1,unit.id);}
            }
            if(exit!=b)SettleColony(exit,produced.Count);
            if(b.def.id is not (Daimyo or Atakebune)&&!IsTrainingTransport(b.def.id))AssignProducerRally(exit,produced);
            b.status="Ready";
        }
        private void CompleteAgeAdvancement(EntityState site,int age,AgeChoiceDef choice)
        {
            ReunifyMexico(site);
            var p=Players[site.owner];int previousAge=p.age;p.age=age;p.ageHistory.Add(age+" @ "+Time.ToString("0.0")+"s");
            p.spanishAgeArrivals=0;
            PreserveNizamHealthOnAgeUp(p,previousAge);
            GrantToshoguExport(site,age);
            AwardXp(p.id,100,site.id,"Age advancement");Emit("AgeAdvanced",p.id,site.id,"Reached age "+age);
            if(ExpeditionRushActive)GrantExpeditionAgeReward(p,site,previousAge);
            if(p.civilization==Portuguese&&Rules.Entity(CoveredWagon)!=null)
                p.rewards.Add(new RewardJob{unit=CoveredWagon,count=1});
            if(p.civilization==Inca&&Rules.Entity(IncaCourier)!=null)
                p.rewards.Add(new RewardJob{unit=IncaCourier,count=1});
            if(GrantsMonasteryBuilder(p.id))
                p.rewards.Add(new RewardJob{unit=MountainMonasteryBuilder,count=1});
            if(choice==null)return;
            if(!string.IsNullOrEmpty(choice.tech))ApplyTechnology(p.id,choice.tech);
            int bookExperience=MoroccanBookExperience(choice);
            int allianceExperience=bookExperience>0?0:AllianceExperienceReward(choice.tech);
            if(bookExperience>0&&!IndependenceActive)p.rewards.Add(new RewardJob{unit=MoroccanBooks,count=choice.age});
            if(allianceExperience>0)AwardXp(p.id,allianceExperience,site.id,choice.name);
            if(AllianceInfluenceReward(choice.tech)>0)p.rewards.Add(new RewardJob{technology=choice.tech});
            if(AkanEmbassyReward(choice))p.rewards.Add(new RewardJob{unit=EmbassyBuilder,technology=HausaAkanAlliance,count=1});
            if(choice.crates.food+choice.crates.wood+choice.crates.coin>0)p.rewards.Add(new RewardJob{crates=choice.crates});
            if(!string.IsNullOrEmpty(choice.unit)&&AgeChoiceRewardAvailable(p.id,choice,ModernizedOutputDefinition(p.id,Rules.Entity(choice.unit)))&&
                (choice.unit!=Daimyo||UnitCountIncludingProduction(p.id,Daimyo)==0&&!DaimyoRewardPending(p)))
                p.rewards.Add(new RewardJob{unit=choice.unit,count=choice.count});
            if(choice.tech==HausaBritishCharter)
                p.rewards.Add(new RewardJob{unit=HausaHeavyCannon,technology=HausaBritishCharter,count=1});
            Emit("AgeRouteChosen",p.id,site.id,choice.id);
        }
        public bool FindSpawnPositions(EntityState receiver,int count,float radius,out List<Vector2> positions)
            =>FindSpawnPositions(receiver,count,radius,out positions,null,0);
        private bool FindSpawnPositions(EntityState receiver,int count,float radius,out List<Vector2> positions,
            List<Vector2> reserved,float reservedRadius,bool sameDryLand=false)
        {
            positions=new List<Vector2>();
            for(int ring=0;ring<5&&positions.Count<count;ring++)for(int k=0;k<24&&positions.Count<count;k++)
            {
                float angle=k*Mathf.PI*2/24;Vector2 point=receiver.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(Mathf.Max(receiver.def.width,receiver.def.depth)*.5f+2+ring*1.5f);
                if(!Navigation.IsWalkable(point,radius)||sameDryLand&&!DryResourceConnection(receiver.position,point))continue;bool blocked=false;
                // A moving land producer cannot eject its unit across water,
                // a wall or an enclosed obstacle just because an outer ring is free.
                if(receiver.id>0&&receiver.def.kind==EntityKind.Unit&&!Navigation.ClearLine(receiver.position,point,radius))continue;
                foreach(var e in Entities)if(e.Alive&&e.garrisonedIn==0&&e.def.kind!=EntityKind.Building&&(e.position-point).sqrMagnitude<Mathf.Pow(radius+e.def.radius+.15f,2)){blocked=true;break;}
                if(reserved!=null)foreach(var position in reserved)
                    if((position-point).sqrMagnitude<Mathf.Pow(radius+reservedRadius+.15f,2)){blocked=true;break;}
                foreach(var p in positions)if((p-point).sqrMagnitude<Mathf.Pow(radius*2+.3f,2))blocked=true;
                if(!blocked)positions.Add(point);
            }
            return positions.Count==count;
        }
        private EntityState FindReceiver(int player)
        {
            EntityState tower=null,village=null;
            foreach(var e in Entities)
            {
                if(!e.Alive||e.owner!=player||!e.Complete)continue;
                if(e.def.id=="town")return e;
                if(e.def.id=="tower"||e.def.id==Blockhouse||e.def.id==HausaPalace||e.def.id==EthiopianPalace)tower=e;
                if(e.def.id==ChineseVillage&&Players[player].civilization==Chinese)village=e;
            }
            return village??tower;
        }
        private EntityState FindNavalReceiver(int player)
        {foreach(var e in Entities)if(e.Alive&&e.Complete&&e.owner==player&&e.def.id=="dock")return e;return null;}
        private void DeliverReward(PlayerState p,RewardJob reward=null)
        {
            reward??=p.rewards[0];
            if(DeliverCoastalReward(p,reward)||TryDeliverAllianceInfluence(p,reward)||TryDeliverKingdomBuilders(p,reward)||TryDeliverFulaniHerd(p,reward)||TryDeliverKanoBuilders(p,reward)||TryDeliverMoroccanBooks(p,reward)||TryDeliverBritishArmy(p,reward))return;
            var d=RevolutionOutputDefinition(p.id,Rules.Entity(reward.unit));
            int count=reward.count;
            bool palace=IsPalaceResearch(reward.technology);
            var receiver=d?.id is IncaCourier or MountainMonasteryBuilder?Entities.Find(e=>e.owner==p.id&&e.Alive&&e.Complete&&e.def.id=="town"):
                d?.waterborne==true?FindNavalReceiver(p.id):FindReceiver(p.id);
            if(receiver==null){reward.waiting=d?.waterborne==true?"Naval reward needs a completed harbor":
                d?.id==MountainMonasteryBuilder?"Monastery Builder needs a completed Town Center":"Age reward needs a town center or watchtower";return;}
            if(d?.id==BrazilVolunteer&&reward.unit==BrazilVolunteer&&HasBrazilRevolution(p.id))
            {DeliverBrazilReinforcements(p,reward,receiver,d);return;}
            if(d!=null)
            {
                if(reward.technology==NewOrderInfantryTechnology)
                    count=Mathf.Min(count,UnitLimit(p.id,d)-UnitCountIncludingProduction(p.id,d.id));
                string limit=d.id==IncaCourier?IncaCourierLimitReason(p.id,count,reward):
                    UnitLimitReason(p.id,d,palace?Mathf.Max(count,1):count);
                if(limit!=""){reward.waiting=limit;return;}
                if(d.id is not (CoveredWagon or IncaRidgeworksTrain or FieldWorksWagon or MountainMonasteryBuilder)&&
                    !IsAllianceBuilder(d.id)&&p.usedPopulation+p.reservedPopulation+PopulationCost(p.id,d)*count>Mathf.Min(p.populationCap,Rules.populationLimit))
                {reward.waiting=palace?"Mosque reinforcements need housing":"Age reward needs housing";return;}
                if(d.waterborne){receiver=FindNavalReceiver(p.id);if(receiver==null){reward.waiting="Naval reward needs a completed harbor";return;}}
                bool found=d.id is FieldWorksWagon or MountainMonasteryBuilder||IsAllianceBuilder(d.id)
                    ?FindSpawnPositions(receiver,count,d.radius,out var positions,null,0,sameDryLand:true)
                    :FindSpawnPositions(receiver,count,d,out positions);
                if(!found){reward.waiting=palace?"Mosque reinforcements landing blocked":"Age reward arrival blocked";return;}
                foreach(var point in positions)Spawn(d.id,d.id==LakotaBison?-1:p.id,point);
            }
            else if(!SpawnCrates(p.id,receiver.position,reward.crates*ConsulateCrateMultiplier(p.id))){reward.waiting="Age reward crate landing blocked";return;}
            if(palace)
            {
                reward.count-=count;
                if(reward.count==0)p.rewards.Remove(reward);
                else reward.waiting=UnitLimitReason(p.id,d,1);
                Emit("OttomanPalaceReinforcementsArrived",p.id,receiver.id,Rules.Tech(reward.technology).name,count);
                return;
            }
            p.rewards.Remove(reward);
            string churchReform=ChurchRewardTechnology(reward);
            if(d?.id==FieldWorksWagon)Emit("FieldWorksAgeWagonArrived",p.id,receiver.id,"Age advancement delivered a Field Works Wagon",count);
            else if(d?.id==IncaCourier)Emit("IncaAgeCourierArrived",p.id,receiver.id,"Free Road Courier arrived",count);
            else if(d?.id==MountainMonasteryBuilder)Emit("MonasteryBuilderArrived",p.id,receiver.id,d.name,count);
            else if(churchReform!=null)Emit("BritishChurchReinforcementsArrived",p.id,receiver.id,Rules.Tech(churchReform).name,reward.count);
            else Emit("AgeRewardArrived",p.id,receiver.id,d?.id==CoveredWagon?"Portuguese Covered Wagon arrived":
                UsesWonderAges(p.id)?"Wonder reward arrived":"Governor reward arrived");
        }
        private void Deliver(PlayerState p,ShipmentJob shipment,CardDef card)
        {
            var industry=IndustrialShipmentReason(p.id,card,true);if(industry!=""){shipment.waiting=industry;return;}
            var hacienda=TexasHaciendaShipmentReason(p.id,card,true);if(hacienda!=""){shipment.waiting=hacienda;return;}
            int cargoCount=ShipmentCargoCount(p.id,card,shipment);
            var d=(card.id is SpanishReconquistaCard or TexasSettlementCard)&&cargoCount==0?null:ShipmentUnit(p.id,card);
            List<Vector2> unitPositions=null,escortPositions=null,settlerPositions=null,wagonPositions=null;
            var secondShip=AdditionalNavalCargo(card);
            var universityBuilder=card.id==TimbuktuUniversityCard?Rules.Entity(HausaBuilder):null;
            List<Vector2> universityBuilderPositions=null;
            var companies=AdditionalMercenaryCargo(card.id);
            List<(EntityDef unit,List<Vector2> points)> companyLandings=null;
            List<Vector2> pairedPositions=null;
            var wagon=card.paddockWagon?Rules.Entity(PastureWagon):null;
            bool livestock=IsEdibleLivestock(d?.id);
            EntityState receiver;
            bool gonzales=card.id==TexasGonzalesCard;
            if(gonzales)
            {
                if(!FindTexasGunLanding(p.id,d,out receiver,out unitPositions))
                {
                    shipment.waiting=receiver==null?"Need a completed Town Center or Fort":"Clear the exits of the Town Centers and Forts";
                    return;
                }
            }
            else if(livestock)
            {
                if(!FindLivestockShipmentLanding(p.id,cargoCount,d,wagon,out receiver,out unitPositions,out wagonPositions))
                {
                    shipment.waiting=receiver==null?"Need a completed paddock or land shipment receiver":"Need a clear dry landing area for the livestock";
                    return;
                }
            }
            else receiver=d?.waterborne==true?FindNavalReceiver(p.id):SpecialLandShipmentReceiver(p.id)??FindReceiver(p.id);
            if(receiver==null){shipment.waiting=d?.waterborne==true?"Naval shipment needs a completed harbor":"Need a town center or watchtower";return;}
            int escorts=ShipmentEscortCount(p.id,card);
            EntityDef escort=escorts>0?Rules.Entity(Uhlan):null;
            var delhiSettler=DelhiShipmentSettler(p.id,card);
            var escortReceiver=escorts==0?null:d?.waterborne==true?FindReceiver(p.id):receiver;
            if(escorts>0&&(escort==null||escortReceiver==null))
            {shipment.waiting="Uhlan escorts need a town center or watchtower";return;}
            bool gold=p.civilization==Spanish&&(card.tech==SpanishGold||p.technologies.Contains(SpanishGold));
            Cost crates=d==null?card.crates*ConsulateCrateMultiplier(p.id):new Cost();
            if(d!=null)
            {
                var limit=UnitLimitReason(p.id,d,cargoCount,shipment);
                if(limit!=""){shipment.waiting=limit;return;}
            }
            if(secondShip!=null)
            {
                var limit=UnitLimitReason(p.id,secondShip,1,shipment);
                if(limit!=""){shipment.waiting=limit;return;}
            }
            int cargoPopulation=card.id==MichoacanFishermen?0:ShipmentPopulation(p.id,card,shipment);
            if((d!=null||escorts>0||delhiSettler!=null||companies.Count>0)&&(!livestock&&d?.id!=IncaRidgeworksTrain||cargoPopulation>0)&&
                p.usedPopulation+p.reservedPopulation+cargoPopulation>Mathf.Min(p.populationCap,Rules.populationLimit))
            {shipment.waiting="Waiting for population capacity";return;}
            if(secondShip!=null)
            {
                // Reserve both berths before mutating the world. The Ironclad has the larger hull.
                var harbor=Entities.Find(site=>site.Alive&&site.Complete&&site.owner==p.id&&site.def.id=="dock"&&
                    FindSpawnPositions(site,2,d,out pairedPositions));
                if(harbor==null){shipment.waiting="Two clear harbor berths needed";return;}
                receiver=harbor;
            }
            if(d!=null&&unitPositions==null&&pairedPositions==null)
            {
                bool found=d.id==DockWagon||universityBuilder!=null||IsPaidMercenaryShipment(card)&&!d.waterborne||receiver.def.id is HaudRelay or IncaTambo or IncaCourier
                    ?FindSpawnPositions(receiver,cargoCount,d.radius,out unitPositions,null,0,sameDryLand:true)
                    :FindSpawnPositions(receiver,cargoCount,d,out unitPositions);
                if(!found){shipment.waiting="Arrival area blocked";return;}
            }
            var landPositions=d?.waterborne==false&&unitPositions!=null?new List<Vector2>(unitPositions):null;
            float landRadius=d?.radius??0;
            if(universityBuilder!=null)
            {
                string limit=UnitLimitReason(p.id,universityBuilder,1,shipment);
                if(limit!=""){shipment.waiting=limit;return;}
                if(!FindSpawnPositions(receiver,1,universityBuilder.radius,out universityBuilderPositions,landPositions,landRadius,sameDryLand:true))
                {shipment.waiting="Clear room for the University Builder";return;}
                landPositions??=new List<Vector2>();
                landPositions.Add(universityBuilderPositions[0]);landRadius=Mathf.Max(landRadius,universityBuilder.radius);
            }
            if(wagonPositions!=null)
            {
                landPositions.AddRange(wagonPositions);
                landRadius=Mathf.Max(landRadius,wagon.radius);
            }
            if(companies.Count>0)
            {
                companyLandings=new List<(EntityDef,List<Vector2>)>(companies.Count);
                foreach(var (id,count) in companies)
                {
                    var company=Rules.Entity(id);
                    string limit=UnitLimitReason(p.id,company,count,shipment);
                    if(limit!=""){shipment.waiting=limit;return;}
                    if(!FindSpawnPositions(receiver,count,company.radius,out var points,landPositions,landRadius,sameDryLand:true))
                    {shipment.waiting="Clear room for the full mercenary company";return;}
                    companyLandings.Add((company,points));
                    landPositions??=new List<Vector2>();
                    landPositions.AddRange(points);
                    landRadius=Mathf.Max(landRadius,company.radius);
                }
            }
            if(escorts>0)
            {
                if(!FindSpawnPositions(escortReceiver,escorts,escort.radius,out escortPositions,landPositions,landRadius))
                {shipment.waiting="Uhlan escort landing area blocked";return;}
                if(escortReceiver==receiver)
                {
                    landPositions=landPositions==null?new List<Vector2>():new List<Vector2>(landPositions);
                    landPositions.AddRange(escortPositions);landRadius=Mathf.Max(landRadius,escort.radius);
                }
            }
            if(delhiSettler!=null)
            {
                if(!FindSpawnPositions(receiver,1,delhiSettler.radius,out settlerPositions,landPositions,landRadius,sameDryLand:true))
                {shipment.waiting="Delhi settler landing area blocked";return;}
                landPositions=landPositions==null?new List<Vector2>():new List<Vector2>(landPositions);
                landPositions.Add(settlerPositions[0]);
                landRadius=Mathf.Max(landRadius,delhiSettler.radius);
            }
            var fieldWagon=ExpeditionRushActive?Rules.Entity(FieldWorksWagon):null;
            List<Vector2> fieldPositions=null;
            EntityState fieldReceiver=null;
            if(fieldWagon!=null)
            {
                fieldReceiver=d?.waterborne==true?FindReceiver(p.id):receiver;
                if(fieldReceiver==null)
                {shipment.waiting="Field Works Wagon needs a land shipment receiver";return;}
                var reserved=fieldReceiver==receiver?landPositions:escortPositions;
                float reservedRadius=fieldReceiver==receiver?landRadius:escort?.radius??0;
                if(!FindSpawnPositions(fieldReceiver,1,fieldWagon.radius,out fieldPositions,reserved,reservedRadius,sameDryLand:true))
                {shipment.waiting="Field Works Wagon landing area blocked";return;}
                landPositions??=new List<Vector2>();
                if(fieldReceiver!=receiver&&escortPositions!=null)
                {
                    landPositions.AddRange(escortPositions);
                    landRadius=Mathf.Max(landRadius,escort.radius);
                }
                landPositions.Add(fieldPositions[0]);
                landRadius=Mathf.Max(landRadius,fieldWagon.radius);
            }
            var cow=shipment.hausaCattle?Rules.Entity(HausaZebu):null;
            List<Vector2> cowPositions=null;
            EntityState cowReceiver=null;
            if(cow!=null)
            {
                cowReceiver=d?.waterborne==true?FindReceiver(p.id):receiver;
                var reserved=cowReceiver==receiver||cowReceiver==fieldReceiver?landPositions:escortPositions;
                float clearance=reserved==landPositions?landRadius:escort?.radius??0;
                if(cowReceiver==null||!FindSpawnPositions(cowReceiver,1,cow.radius,out cowPositions,reserved,clearance,sameDryLand:true))
                {shipment.waiting="Shipment cattle need a clear land arrival point";return;}
                if(cowReceiver==receiver)
                {
                    landPositions??=new List<Vector2>();
                    landPositions.AddRange(cowPositions);
                    landRadius=Mathf.Max(landRadius,cow.radius);
                }
            }
            var tokens=InfluenceTokenCargo(card.id);
            if(!SpawnCrates(p.id,receiver.position,crates,landPositions,landRadius,gold?SpanishGoldCoin:0,
                tokens.Length>0||receiver.def.id is Daimyo or HaudRelay or IncaTambo or IncaCourier?receiver:null,tokens))
            {shipment.waiting="Crate landing area blocked";return;}
            if(pairedPositions!=null)
            {
                Spawn(d.id,p.id,pairedPositions[0]);
                Spawn(secondShip.id,p.id,pairedPositions[1]);
            }
            if(unitPositions!=null)foreach(var point in unitPositions)
            {
                var unit=Spawn(d.id,d.id==LakotaBison?-1:p.id,point);
                if(d.id==BeefCattle)unit.remaining=260;
            }
            if(companyLandings!=null)
                foreach(var (company,points) in companyLandings)
                    foreach(var point in points)Spawn(company.id,p.id,point);
            if(universityBuilderPositions!=null)
            {
                var builder=Spawn(HausaBuilder,p.id,universityBuilderPositions[0]);
                Emit("TimbuktuUniversityBuilder",p.id,receiver.id,"University Builder arrived",1,builder.id);
            }
            if(wagonPositions!=null)
            {
                var delivered=Spawn(PastureWagon,p.id,wagonPositions[0]);
                Emit("PastureWagonArrived",p.id,receiver.id,"Pasture Wagon arrived",1,delivered.id);
            }
            if(escortPositions!=null)
            {
                foreach(var point in escortPositions)Spawn(escort.id,p.id,point);
                Emit("GermanEscortArrived",p.id,escortReceiver.id,"Uhlan escorts arrived",escorts);
            }
            if(settlerPositions!=null)
            {
                var settler=Spawn(delhiSettler.id,p.id,settlerPositions[0]);
                Emit("DelhiSettlerArrived",p.id,receiver.id,"Delhi settler arrived",1,settler.id);
            }
            if(fieldPositions!=null)
            {
                var delivered=Spawn(FieldWorksWagon,p.id,fieldPositions[0]);
                Emit("FieldWorksShipmentWagonArrived",p.id,fieldReceiver.id,"Shipment delivered a Field Works Wagon",1,delivered.id);
            }
            if(cowPositions!=null)
            {
                var delivered=Spawn(cow.id,p.id,cowPositions[0]);
                Emit("HausaShipmentCattleArrived",p.id,cowReceiver.id,cow.name,1,delivered.id);
            }
            if(!string.IsNullOrEmpty(card.tech))DeliverShipmentTech(p.id,card);
            if(card.id is TexasSettlementCard or CaliforniaGoldRush)CompleteCivilianRebuilding(p.id,receiver.id);
            if(card.id==CaliforniaBearFlagCard)CompleteBearFlagMobilization(p,receiver);
            if(gold)Emit("SpanishGoldDelivered",p.id,receiver.id,"Spanish Gold delivered in a coin crate",SpanishGoldCoin);
            p.shipments.Remove(shipment);
            if(shipment.kanoBuilder)QueueKanoBuilder(p);
            if(shipment.arganGoat)QueueArganGoat(p);
            if(shipment.berberaFishingBoat)QueueBerberaFishingBoat(p);
            CompleteMexicanCoastalShipment(p,card,shipment);
            RecordSpanishAgeDelivery(p);
            int arrived=cargoCount;
            foreach(var (_,count) in companies)arrived+=count;
            if(universityBuilderPositions!=null)arrived+=universityBuilderPositions.Count;
            Emit("ShipmentArrived",p.id,receiver.id,ShipmentName(p.id,card)+" arrived",pairedPositions?.Count??
                (livestock||gonzales||IsIronclad(d?.id)||d?.id==FederalSloop||IsPaidMercenaryShipment(card)||
                    universityBuilderPositions!=null?arrived:shipment.quotedUnits));
            CollectDanishShipmentDuties(p.id,receiver);
        }
        private bool SpawnCrates(int player,Vector2 point,Cost crates,List<Vector2> reserved=null,float reservedRadius=0,float extraCoin=0,
            EntityState deliveryReceiver=null,int[] influenceTokens=null,bool sameLand=false)
        {
            var definitions=new List<string>();var amounts=new List<float>();
            if(crates.food>0){definitions.Add("crate_food");amounts.Add(crates.food);}if(crates.wood>0){definitions.Add("crate_wood");amounts.Add(crates.wood);}if(crates.coin>0){definitions.Add("crate_coin");amounts.Add(crates.coin);}
            if(extraCoin>0){definitions.Add("crate_coin");amounts.Add(extraCoin);}
            if(influenceTokens!=null)
                foreach(int amount in influenceTokens){definitions.Add(InfluenceCrate);amounts.Add(amount);}
            if(definitions.Count==0)return true;
            var receiver=deliveryReceiver??new EntityState{position=point,def=new EntityDef{width=5,depth=5}};
            if(!FindSpawnPositions(receiver,definitions.Count,.5f,out var positions,reserved,reservedRadius,
                sameDryLand:sameLand||influenceTokens?.Length>0||receiver.def.id is HaudRelay or PolishFolwark or IncaTambo or IncaCourier))return false;
            for(int i=0;i<definitions.Count;i++){var crate=Spawn(definitions[i],player,positions[i]);crate.remaining=amounts[i];}return true;
        }
        public void AwardXp(int player,float amount,int entity,string reason,bool quiet=false)
        {
            var p=P(player);if(p==null||amount<=0||IndependenceActive)return;
            if(p.technologies.Contains("japanese_torii_blessing"))amount*=1.25f;
            if(HasMeijiRestoration(player))amount*=MeijiXpRate;
            p.xp+=amount;
            if(!quiet&&reason!="Gathering")Emit("Experience",player,entity,reason,amount);
            float threshold=ShipmentXpThreshold(player);
            while(p.xp+1e-4f>=threshold)
            {
                p.xp-=threshold;p.xpLevels++;p.shipmentTokens++;
                Emit("ShipmentEarned",player,entity,"Shipment opportunity earned");threshold=ShipmentXpThreshold(player);
            }
        }
        private void RecomputePopulationCap(int player)
        {
            var state=Players[player];
            if(state.civilization==Lakota){state.populationCap=Rules.populationLimit;return;}
            int cap=0;
            foreach(var e in Entities)if(e.Alive&&e.owner==player&&e.Complete)cap+=e.def.capacity;
            state.populationCap=Mathf.Min(Rules.populationLimit,cap);
        }
        public void OnEntitySpawned(EntityState e)
        {var p=P(e.owner);if(p==null)return;if(e.def.kind==EntityKind.Unit)p.usedPopulation+=PopulationCost(e.owner,e.def);if(e.Complete)RecomputePopulationCap(e.owner);}
        public void OnEntityRemoved(EntityState e)
        {
            CancelCaravan(e,"Caravan destroyed");FlushGather(e.id);var p=P(e.owner);if(p==null)return;
            if(e.def.id==LakotaCommunityPlaza)FlushLakotaGift(e);
            var shelter=Get(e.garrisonedIn);
            int discount=IncaShelterPopulationDiscount(e,shelter);
            if(shelter!=null&&(IsCeremonyPlaza(shelter.def.id)||IsIncaMilitaryShelter(shelter.def.id)))
            {shelter.occupants.Remove(e.id);e.garrisonedIn=0;}
            if(e.def.id==Consulate)EndConsulateRelations(e);
            if(e.def.kind==EntityKind.Unit)p.usedPopulation=Mathf.Max(0,p.usedPopulation-PopulationCost(e.owner,e.def)+discount);
            foreach(var j in e.queue)
            {p.reservedPopulation=Mathf.Max(0,p.reservedPopulation-j.population);if(j.kind=="Revolution")Emit("RevolutionLost",e.owner,e.id,j.item+"; paid commitment lost with the town center");}
            e.queue.Clear();RecomputePopulationCap(e.owner);
        }
        public void ApplyTechnology(int player,string id)
        {
            var p=P(player);if(p.technologies.Contains(id)||Rules.Tech(id)==null)return;
            var ratios=new Dictionary<int,float>();foreach(var e in Entities)if(e.Alive&&e.owner==player)ratios[e.id]=e.hp/MaxHp(e);
            p.technologies.Add(id);foreach(var e in Entities)if(ratios.TryGetValue(e.id,out float ratio))e.hp=MaxHp(e)*ratio;
            Emit("Technology",player,0,id+" applied once to matching current and future entities");
            if(id==YorubaImperialCharter)ApplyTechnology(player,YorubaCharter);
            if(id==BritishArmyResearch&&HasHausaBritishAlliance(player))
                p.rewards.Add(new RewardJob{unit=HausaRedcoat,technology=BritishArmyResearch,count=BritishArmyInfantry});
            if(id is HausaGunnersQuadrant or HausaRangedCaracole)RefreshWorldVisibility();
            if(id==BerberaSeaport&&BerberaFishingBonus(player))
                p.rewards.Add(new RewardJob{unit=DockWagon,technology=BerberaSeaport,count=1});
            if(id==TexasBurnetPermit){RefreshTexasFlagHealth();RefreshWorldVisibility();}
            if(id==MississippiSteamers)RefreshWorldVisibility();
            if(id is MassinaMadrasahs or MoroccanTownWatch or MoroccanGasLighting)RefreshWorldVisibility();
            if(id==ArmaGarrisons&&HasMoroccanAlliance(player))
                p.rewards.Add(new RewardJob{unit=MoroccanTowerBuilder,technology=id,count=1});
            if(id==MoroccanMercantilism&&HasMoroccanAlliance(player))AwardXp(player,2000,0,"Mercantilism");
            if(id==BanzaBakwai)p.rewards.Add(new RewardJob{unit=KingdomBuilder,technology=id,count=BanzaBuilderCount});
            if(id==AkanGoldEconomy&&CanProspectAkanGold(p))p.rewards.Add(new RewardJob{unit=AkanProspector,technology=id,count=1});
            if(id==BayajiddaEpic&&HasHausaHomeAlliance(p.id))
                p.rewards.Add(new RewardJob{unit="explorer",technology=BayajiddaEpic,count=1});
            if(id is TimbuktuChronicle or MansaMusaEpic)DeliverSonghaiPayout(p,id);
            if(id==TexasMarinesPermit&&HasTexasMarines(player))CompleteTexasMarines(player);
            if(id==TexasRobberBaronsPermit&&HasTexasRobberBarons(player))EnableTexasIndustry(player);
            if(id==BritishRangersTechnology&&HasBritishRangers(player))CompleteBritishRangers(p);
            if(id==PortugueseOrdenanca&&HasPortugueseOrdenanca(player))CompletePortugueseOrdenanca(p);
            if(id==GalleassSopracomito&&p.civilization==Italian)ApplyGalleassSopracomito(player);
            if(p.civilization=="coast"&&IsBritishChurchResearch(id))CompleteBritishChurchReform(p,id);
            if(p.civilization=="ottoman"&&IsPalaceResearch(id))CompleteOttomanPalaceReform(p,id);
        }
        private bool Applies(TechDef t,EntityState e)=>Applies(t,e.def);
        private bool Applies(TechDef t,EntityDef definition)
        {
            if(t.id==BerberKings&&definition.waterborne)return false;
            bool named=TechTargetsUnit(t.units,definition);
            bool tagged=(t.tags&definition.tags)!=0;
            return t.matchTagsOrUnits?tagged||t.units?.Length>0&&named:named&&(t.tags==Tags.None||tagged);
        }
        private float TrainingProgressRate(int player,EntityDef unit)
        {
            float speed=CivilizationFactor(player,t=>Applies(t,unit)?t.trainSpeed:0)*RegionalTrainingRate(player,unit);
            if(unit.healer)speed*=HealerTrainingSpeed076(player,unit);
            return speed*LakotaHarvestTrainingFactor(player,unit)/(OttomanTrainingTimeFactor(player,unit)*PortugueseInfantryTrainingTimeFactor(player,unit));
        }
        public float TrainingSeconds(int player,EntityDef unit,float work)=>
            work/TrainingProgressRate(player,unit);
        public bool UnitBenefitsFromTechnology(EntityState unit,TechDef technology)=>
            technology!=null&&technology.id is not (MercenaryLoyalty or LoyalWarriors)&&(Applies(technology,unit)||
                technology.id==SiegeArcheryTechnology&&unit.def.id=="longbow");
        public float MaxHp(EntityState e)
        {float factor=1+NizamAgeBonus(e)+SpanishTercioBonus(e)+e.berberNearbyNomads*.05f;var p=P(e.owner);if(p!=null)foreach(var id in p.technologies){var t=Rules.Tech(id);if(t!=null&&Applies(t,e))factor+=t.health-MercenaryImperialPenalty(t,e.def);}return e.def.hp*factor*(e.texasFlagHealth?TexasBurnetHealthFactor:1);}
        public int GarrisonFirepowerCount(EntityState building)
        {
            int count=0;
            for(int i=0;i<building.occupants.Count&&count<building.def.garrisonAttackLimit;i++)
            {
                int id=building.occupants[i];var unit=Get(id);
                if(unit!=null&&unit.Alive&&unit.owner==building.owner&&unit.garrisonedIn==building.id&&unit.def.kind==EntityKind.Unit&&
                    (unit.def.tags&building.def.garrisonAttackTags)!=0&&building.occupants.IndexOf(id)==i)count++;
            }
            return count;
        }
        public float Attack(EntityState e)
            =>e.def.id==MexicanHacienda&&!HasTexasFortifiedHaciendas(e.owner)?0:
                WeaponBaseDamage(e,IsMeleeMode(e)&&e.def.meleeDamage>0)*AttackFactor(e);
        float AttackFactor(EntityState e,EntityState target=null,bool includeGarrison=true)
        {
            float factor=1+DoctrineAttackBonus(e,target)+NizamAgeBonus(e)+SpanishTercioBonus(e)+DaimyoAttackBonus(e)+ConsulateAttackBonus(e)+IndianAttackBonus(e)+IncaAllianceAttackBonus(e);
            if(e.Military&&SupportedByBearFlag(e)||(e.Military||e.def.id==TexasGeneral)&&SupportedByTexasFlag(e))factor+=.10f;
            var p=P(e.owner);
            if(p!=null)foreach(var id in p.technologies){var t=Rules.Tech(id);if(t!=null&&Applies(t,e))factor+=t.attack-MercenaryImperialPenalty(t,e.def);}
            if(e.def.id==IncaRidgeCitadel)return factor*IncaCitadelWeaponFactor(e,target);
            return factor*SpanishUnctionAttackFactor(e)*(includeGarrison&&e.def.garrisonAttackLimit>0?GarrisonFirepowerCount(e):1);
        }
        public float Speed(EntityState e)
        {
            float factor=1;var p=P(e.owner);
            if(p!=null)foreach(var id in p.technologies){var t=Rules.Tech(id);if(t!=null&&Applies(t,e))factor+=t.speed;}
            if(ExplorerFind(e,ExpeditionFind.TrailRations))factor+=.12f;
            if(p?.consulateRelation==MissionOttomans&&(e.def.tags&Tags.Cavalry)!=0&&!e.def.waterborne)factor+=.12f;
            float burst=NizamAssaultActive(e)?1:RavineSprintActive(e,Time)?RavineSprintSpeed:0;
            return (e.def.speed*factor+burst+e.berberNearbyNomads*.1f)*(e.stealth&&e.def.canStealth?e.def.stealthSpeedMultiplier:1)*
                CeasefireSpeedFactor(e)*LakotaChiefMovementFactor(e)*IncaRoadSpeedFactor(e)*
                CombatMovementFactor(e)*(FullSteamActive(e,Time)?FullSteamSpeedFactor:1)*GriotMarchRate(e)*BerberGhorfasMovement(e);
        }
        public float GatherRate(EntityState worker,EntityState resource)
        {
            if(worker.def.id==FulaniArcher&&resource.def.id=="tree")
                return HasFulaniMigrations(worker)?.125f:0;
            var player=Players[worker.owner];float factor=1+ExpeditionGatherBonus(player,worker,resource);
            foreach(var id in player.technologies){var t=Rules.Tech(id);if(t!=null&&Applies(t,worker)&&(t.resource==ResourceKind.None||t.resource==resource.def.resource))factor+=t.gather;}
            if(player.technologies.Contains(SomaliCoinage)&&
                (resource.def.id=="mine"&&(worker.Worker||worker.def.id==Abun)||resource.def.id==HumpbackWhale&&worker.def.fishingBoat))
                factor+=.1f;
            if(resource.def.id=="mine"&&worker.Worker&&CanProspectAkanGold(player)&&!player.technologies.Contains(AkanMining))
                factor+=.1f;
            float terrainBonus=resource.def.id=="mine"?Rules.Civ(player.civilization).mineGatherMultiplier:1;
            if(player.civilization==Portuguese&&(resource.def.id is "deer" or Sheep or "berry"))terrainBonus=1.05f;
            if(worker.Worker&&!worker.def.waterborne&&resource.def.resource==ResourceKind.Coin&&player.consulateRelation==DutchConsulate)terrainBonus*=1.1f;
            if(IndependenceActive&&worker.Worker&&!worker.def.waterborne)terrainBonus*=1.1f;
            if(player.intensiveExport&&ExportWork(worker,resource))terrainBonus*=.92f;
            if(player.consulateRelation==MissionFrance&&worker.Worker&&resource.def.id=="tree")terrainBonus*=1.12f;
            if(player.civilization==Indian)terrainBonus*=KarniGatherFactor(worker,resource);
            if(player.civilization==Lakota&&IsPlayerActive(worker.owner))terrainBonus*=LakotaTeepeeGatherFactor(worker,resource);
            if(resource.def.id==AztecChinampa)terrainBonus*=ChinampaTerrainFactor(resource.position,worker.owner)*CanalFactor(resource);
            if(resource.def.id==PolishFolwark)
                terrainBonus*=resource.folwarkCharter switch { FolwarkCharter.Grain=>1.35f,FolwarkCharter.Remount=>.75f,FolwarkCharter.Pasture=>.85f,_=>1f };
            return resource.def.gatherRate*factor*worker.def.gatherMultiplier*terrainBonus*BerberNomadGather(worker,resource)*
                PolishFrontierHarvest(worker.owner,resource)*MassinaGatherRate(worker,resource);
        }
    }
}
