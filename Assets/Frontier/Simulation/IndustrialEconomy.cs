using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const int FactoryLimit=2, IndependenceFortLimit=2;
        public const string IndependenceFort="fort",FactoryMassProduction="factory_mass_production";
        public static readonly Cost IndependenceFactoryCost=new Cost(0,750,500);
        public const string Portuguese="portuguese",CoveredWagon="covered_wagon";

        public bool ClassicIndustryAvailable(int player)
        {
            var p=P(player);if(p==null)return false;
            return p.civilization=="coast"||p.civilization=="river"||p.civilization=="france"||p.civilization=="ottoman"||
                HasPolishWarsawDirectorate(player)||HasTexasRobberBarons(player)||p.civilization==Portuguese||p.civilization==Spanish||p.civilization==German||p.civilization==Swedish||p.civilization==Russian||UsesInfluence(p.civilization);
        }

        private int LivingIndustry(int player,bool wagons)
        {
            int count=0;foreach(var e in Entities)
                if(e.Alive&&e.owner==player&&(e.def.id=="factory"||wagons&&e.def.id=="factory_wagon"))count++;
            return count;
        }

        // In-flight wagons reserve the same two entitlements as living wagons
        // and foundations. Arrival never bypasses a later occupied limit.
        public string IndustrialShipmentReason(int player,CardDef card,bool arriving=false)
        {
            if(card==null||card.unit!="factory_wagon")return "";
            if(!ClassicIndustryAvailable(player)&&!(card.id==TexasRobberBaronsCard&&HasTexasRevolt(player)))
                return "Factory shipments require industrial access";
            if(card.count!=1)return "Factory shipments must contain one wagon";
            int used=LivingIndustry(player,true);
            foreach(var shipment in Players[player].shipments)
            {
                var pending=Rules.Card(shipment.card);
                if(pending?.unit=="factory_wagon")used+=pending.count;
            }
            // During delivery this shipment is already in the pending list.
            return used+(arriving?0:card.count)>FactoryLimit?"Factory and wagon limit reached":"";
        }

        public string IndustrialBuildingReason(int player,string building)
        {
            if(building==IndependenceFort)
            {
                if(!IsMexicanIndustrialRevolt(P(player)?.revolutionId)&&(!IndependenceActive||!ClassicIndustryAvailable(player)))
                    return "Forts require a Mexican Industrial revolt or a classic civilization in Independence";
                int forts=0;
                foreach(var e in Entities)
                    if(e.Alive&&e.owner==player&&e.def.id==building&&++forts>=IndependenceFortLimit)return "Fort limit reached";
                return "";
            }
            if(building!="factory")return "";
            if(!ClassicIndustryAvailable(player))return "Factories require a classic civilization";
            if(LivingIndustry(player,false)>=FactoryLimit)return "Factory limit reached";
            if(IndependenceActive)return "";
            foreach(var e in Entities)if(e.Alive&&e.owner==player&&e.def.id=="factory_wagon"&&e.garrisonedIn==0)return "";
            return "A delivered factory wagon is required";
        }

        public string IndustrialDeploymentReason(int player,Vector2 point,int wagonId=0)
        {
            return WagonSiteReservationReason(player,point,wagonId,"factory",OrderKind.DeployFactory);
        }

        private string WagonSiteReservationReason(int player,Vector2 point,int wagonId,string building,OrderKind kind)
        {
            var definition=Rules.Entity(building);if(definition==null)return "Unknown "+building;
            foreach(var wagon in Entities)
            {
                if(!wagon.Alive||wagon.owner!=player||wagon.id==wagonId)continue;
                foreach(var order in wagon.orders)
                {
                    if(IsFieldWorksOrder(kind))
                    {
                        string other=FieldWorksProject(P(player).civilization,order.kind,order.target);
                        if(other!=null&&BuildingFootprintsOverlap(definition,point,Rules.Entity(other),order.point,2))
                            return "Another Field Works Wagon is deploying to this site";
                        continue;
                    }
                    if(kind==OrderKind.DeployCaliforniaWagon&&order.kind==kind)
                    {
                        var otherProject=Rules.Entity(CaliforniaWagonProject(wagon.def.id));
                        if(otherProject!=null&&BuildingFootprintsOverlap(definition,point,otherProject,order.point,2))
                            return "Another construction wagon is deploying to this site";
                        continue;
                    }
                    if(kind==OrderKind.DeployAlliance&&order.kind==kind)
                    {
                        var otherProject=Rules.Entity(AllianceOrderProject(wagon.def.id,order.target));
                        if(otherProject!=null&&BuildingFootprintsOverlap(definition,point,otherProject,order.point,2))
                            return "Another alliance builder is deploying to this site";
                        continue;
                    }
                    if(order.kind==kind&&BuildingFootprintsOverlap(definition,point,definition,order.point,2))
                        return building==IncaRidgeCitadel?"Another Ridgeworks Pack Train is deploying to this site":
                            building=="bank"?"Another Bank Wagon is deploying to this site":
                            building=="dock"?"Another Dock Wagon is deploying to this site":
                            building==MountainMonastery?"Another Monastery Builder is deploying to this mine":
                            building==Dojo?"Another Dojo Rickshaw is deploying to this site":
                            "Another "+(building=="factory"?"factory":building==Sheepfold?"pasture":"covered")+" wagon is deploying to this site";
                }
            }
            return "";
        }

        public bool TryHandleIndustrialCommand(GameCommand command,out CommandResult result)
        {
            result=default;
            if(command.kind==CommandKind.FactoryMode)
            {
                if(!ValidFactoryMode(command.item)){result=CommandResult.Fail("Choose food, wood, coin or artillery");return true;}
                if(command.item=="artillery"&&FactoryArtilleryDefinition(command.player)==null)
                {result=CommandResult.Fail("This factory produces resources only");return true;}
                var factories=new List<EntityState>();
                if(command.actors!=null)foreach(int id in command.actors)
                {
                    var factory=Get(id);
                    if(factory!=null&&factory.Alive&&factory.owner==command.player&&factory.Complete&&factory.def.id=="factory"&&!factories.Contains(factory))factories.Add(factory);
                }
                if(factories.Count==0){result=CommandResult.Fail("Select your completed factory");return true;}
                foreach(var factory in factories)
                {
                    if(factory.factoryMode==command.item)continue;
                    // Finish the old resource bucket before its mode label changes.
                    FlushGather(factory.id);
                    factory.factoryMode=command.item;factory.factoryElapsed=0;
                    factory.status="Factory: "+command.item;
                    Emit("FactoryModeChanged",command.player,factory.id,command.item);
                }
                result=CommandResult.Ok("Factory production: "+command.item);return true;
            }
            if(command.kind!=CommandKind.Build||command.item!="factory"||IndependenceActive)return false;
            EntityState wagon=null;
            if(command.actors!=null)foreach(int id in command.actors)
            {
                var selected=Get(id);
                if(selected!=null&&selected.Alive&&selected.owner==command.player&&selected.def.id=="factory_wagon"&&selected.garrisonedIn==0){wagon=selected;break;}
            }
            if(wagon==null){result=CommandResult.Fail("Select a delivered factory wagon");return true;}
            result=BeginWagonDeployment(command,wagon,"factory",OrderKind.DeployFactory);
            return true;
        }

        public string CoveredWagonDeploymentReason(int player,Vector2 point,int wagonId)
        {
            var wagon=Get(wagonId);
            if(wagon==null||wagon.owner!=player||wagon.def.id!=CoveredWagon||P(player)?.civilization!=Portuguese||
                !CanConstruct(wagon,"town")||P(player).age<2)
                return "Select your completed Portuguese covered wagon";
            string reason=CanBuild(player,"town",point,true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,wagonId,"town",OrderKind.DeployTown);
        }

        private CommandResult BeginWagonDeployment(GameCommand command,EntityState wagon,string building,OrderKind kind)
        {
            bool town=kind==OrderKind.DeployTown,dojo=kind==OrderKind.DeployDojo;
            bool pasture=kind==OrderKind.DeployPasture,ridge=kind==OrderKind.DeployRidgeCitadel;
            bool field=IsFieldWorksOrder(kind),bank=kind==OrderKind.DeployBank,california=kind==OrderKind.DeployCaliforniaWagon;
            bool dock=kind==OrderKind.DeployDock,monastery=kind==OrderKind.DeployMonastery;
            bool alliance=kind==OrderKind.DeployAlliance;
            command.point=BuildPoint(command.player,building,command.point);
            string reason=field?FieldWorksDeploymentReason(command.player,command.point,wagon.id,building):
                WagonDeploymentReason(command.player,command.point,wagon.id,kind,building);
            if(reason!="")return CommandResult.Fail(reason);
            var definition=Rules.Entity(building);Vector2 direction=(wagon.position-command.point).normalized;
            if(direction.sqrMagnitude<.5f)direction=Vector2.right;
            float reach=Mathf.Max(definition.width,definition.depth)*.5f+wagon.def.radius+1.5f;
            Vector2 approach=Navigation.NearestWalkable(command.point+direction*reach,wagon.def.radius);
            bool flexibleApproach=ridge||field||bank||california||dock||monastery||alliance;
            if(!flexibleApproach&&(!Navigation.IsWalkable(approach,wagon.def.radius)||
                BuildingFootprintDistance(definition,command.point,approach)<=wagon.def.radius+.25f))
                return CommandResult.Fail(dojo?"No safe Dojo Rickshaw approach":"No safe "+(town?"covered":pasture?"pasture":"factory")+" wagon approach");
            if(!command.append||field||bank||california||dock||monastery||alliance){wagon.orders.Clear();InvalidateCommandPath(wagon);}
            wagon.hold=false;wagon.fireAt=-1;wagon.attackTarget=0;
            int project=kind==OrderKind.DeployFieldWorks?Array.IndexOf(FieldWorksProjects,building)+1:
                alliance?AllianceProjectSelection(wagon.def.id,building):0;
            wagon.orders.Enqueue(new UnitOrder(kind,command.point,project){resolvedPoint=approach,hasResolvedPoint=!flexibleApproach||SafeWagonApproach(wagon,command.point,approach,definition)});
            wagon.status="Moving";
            if(alliance)
            {
                Emit("AllianceBuilderOrdered",command.player,wagon.id,definition.name,0,0,command.point);
                return CommandResult.Ok(wagon.def.name+" moving to the construction site");
            }
            if(monastery)
            {
                Emit("MonasteryBuilderOrdered",command.player,wagon.id,definition.name,0,0,command.point);
                return CommandResult.Ok("Monastery Builder moving to the mine");
            }
            if(california)
            {
                Emit("CaliforniaDeploymentOrdered",command.player,wagon.id,definition.name,0,0,command.point);
                return CommandResult.Ok(wagon.def.name+" moving to the site");
            }
            if(dock)
            {
                Emit("DockWagonDeploymentOrdered",command.player,wagon.id,"Dock Wagon moving to bank",0,0,command.point);
                return CommandResult.Ok("Dock Wagon moving to bank");
            }
            if(bank)
            {
                Emit("BankDeploymentOrdered",command.player,wagon.id,definition.name,0,0,command.point);
                return CommandResult.Ok("Bank Wagon moving to construction site");
            }
            string name=ridge?"Ridge Citadel":dojo?"Dojo":town?"Town center":pasture?"Sheepfold":"Factory";
            if(field)
            {
                Emit("FieldWorksDeploymentOrdered",command.player,wagon.id,definition.name,0,0,command.point);
                return CommandResult.Ok("Field Works Wagon moving to "+definition.name+" site");
            }
            Emit(ridge?"RidgeDeploymentOrdered":dojo?"DojoDeploymentOrdered":town?"TownDeploymentOrdered":pasture?"PastureDeploymentOrdered":"FactoryDeploymentOrdered",command.player,wagon.id,
                "Moving to "+(ridge?name:dojo?"Dojo":town?"town center":pasture?"sheepfold":"factory")+" site",0,0,command.point);
            return CommandResult.Ok((ridge?wagon.def.name:pasture?"Pasture Wagon":name+(dojo?" Rickshaw":" wagon"))+" moving to construction site");
        }

        private string WagonDeploymentReason(int player,Vector2 point,int wagonId,OrderKind kind,string building)
        {
            if(kind==OrderKind.DeployCaliforniaWagon)return CaliforniaWagonDeploymentReason(player,point,wagonId);
            if(kind==OrderKind.DeployBank)return BankWagonDeploymentReason(player,point,wagonId);
            if(kind==OrderKind.DeployDock)return DockWagonDeploymentReason(player,point,wagonId);
            if(kind==OrderKind.DeployMonastery)return MonasteryBuilderDeploymentReason(player,point,wagonId);
            if(kind==OrderKind.DeployAlliance)return AllianceBuilderDeploymentReason(player,point,wagonId,building);
            if(kind==OrderKind.DeployDojo)return DojoRickshawDeploymentReason(player,point,wagonId);
            if(kind==OrderKind.DeployTown)return CoveredWagonDeploymentReason(player,point,wagonId);
            if(kind==OrderKind.DeployPasture)return PastureWagonDeploymentReason(player,point,wagonId);
            if(kind==OrderKind.DeployRidgeCitadel)return RidgeworksDeploymentReason(player,point,wagonId);
            string reason=CanBuild(player,"factory",point);
            return reason!=""?reason:IndustrialDeploymentReason(player,point,wagonId);
        }

        // The wagon navigates to the legal construction ring before it is used.
        private void TickWagonDeployment(EntityState wagon,UnitOrder order,float dt)
        {
            bool town=order.kind==OrderKind.DeployTown,dojo=order.kind==OrderKind.DeployDojo;
            bool pasture=order.kind==OrderKind.DeployPasture,ridge=order.kind==OrderKind.DeployRidgeCitadel;
            bool field=IsFieldWorksOrder(order.kind),bank=order.kind==OrderKind.DeployBank;
            bool california=order.kind==OrderKind.DeployCaliforniaWagon,dock=order.kind==OrderKind.DeployDock;
            bool monastery=order.kind==OrderKind.DeployMonastery;
            bool alliance=order.kind==OrderKind.DeployAlliance;
            string building=alliance?AllianceOrderProject(wagon.def.id,order.target):monastery?MountainMonastery:dock?"dock":california?CaliforniaWagonProject(wagon.def.id):field?FieldWorksProject(P(wagon.owner)?.civilization,order.kind,order.target):bank?"bank":ridge?IncaRidgeCitadel:dojo?Dojo:town?"town":pasture?Sheepfold:"factory";
            string name=monastery?"Mountain Monastery":dock?"Dock":bank?"Bank":ridge?"Ridge Citadel":dojo?"Dojo":town?"Town center":pasture?"Sheepfold":"Factory";
            if(alliance?!CanConstruct(wagon,building):monastery?wagon.def.id!=MountainMonasteryBuilder||!CanConstruct(wagon,building):dock?wagon.def.id!=DockWagon||!CanConstruct(wagon,building):california?!CaliforniaWagonCanDeploy(wagon,building):wagon.def.id!=(field?FieldWorksWagon:bank?BankWagon:ridge?IncaRidgeworksTrain:dojo?DojoRickshaw:town?CoveredWagon:pasture?PastureWagon:"factory_wagon")||
                (field?(!ExpeditionRushActive||!CanConstruct(wagon,building)):ridge?!CanConstruct(wagon,building):dojo?P(wagon.owner)?.civilization!=Japanese:town?P(wagon.owner)?.civilization!=Portuguese:
                    pasture||bank?!CanConstruct(wagon,building):!ClassicIndustryAvailable(wagon.owner)))
            {wagon.orders.Dequeue();return;}
            var definition=Rules.Entity(building);
            if(field||california||alliance)name=definition.name;
            if(!ResolveWagonApproach(wagon,order,definition)){wagon.path.Clear();wagon.status=name+" deployment waiting for a safe approach";return;}
            MoveTowardsTarget(wagon,order.resolvedPoint,dt);
            if(Vector2.Distance(wagon.position,order.resolvedPoint)>.15f){wagon.status="Moving";return;}
            if(Time<order.elapsed)return;
            string reason=field?FieldWorksDeploymentReason(wagon.owner,order.point,wagon.id,building):
                WagonDeploymentReason(wagon.owner,order.point,wagon.id,order.kind,building);
            var mine=monastery?VisibleMonasteryMine(wagon.owner,order.point,.1f):null;
            if(reason!="")
            {
                if(monastery&&Fog.At(wagon.owner,order.point)==VisibilityState.Visible&&(mine==null||MonasteryAtMine(mine.id)!=null))
                {wagon.orders.Dequeue();InvalidateCommandPath(wagon);wagon.status=reason;return;}
                wagon.status=name+" deployment waiting: "+reason;order.elapsed=Time+.5f;return;
            }
            if(california){CompleteCaliforniaWagonDeployment(wagon,building,order.point);return;}
            if(alliance&&wagon.def.id==AkanProspector){CompleteGoldProspecting(wagon,order.point);return;}
            if(alliance&&wagon.def.id==BerberSaltCamel){CompleteBerberSaltMine(wagon,order.point);return;}
            var foundation=Spawn(building,wagon.owner,order.point,false);
            foundation.wagonFoundation=field||town||dojo||pasture||ridge||bank||dock||monastery||alliance;foundation.status=name+" under construction";
            if(monastery)LinkMountainMonastery(foundation,mine);
            if(foundation.wagonFoundation){wagon.orders.Clear();RemoveEntity(wagon,-1,true);}
            else Remove(wagon);
            if(alliance)
            {
                Emit("AllianceFoundationStarted",foundation.owner,foundation.id,name,1,wagon.id,foundation.position);
                return;
            }
            if(monastery)
            {
                Emit("MonasteryBuilderFoundationStarted",foundation.owner,foundation.id,name,1,wagon.id,foundation.position);
                return;
            }
            if(field||bank||dock)
            {
                Emit(dock?"DockWagonFoundationStarted":bank?"BankFoundationStarted":"FieldWorksFoundationStarted",foundation.owner,foundation.id,definition.name,1,wagon.id,foundation.position);
                return;
            }
            Emit(ridge?"RidgeFoundationStarted":dojo?"DojoFoundationStarted":town?"TownFoundationStarted":pasture?"PastureFoundationStarted":"FactoryFoundationStarted",foundation.owner,foundation.id,
                ridge?"Ridgeworks Pack Train deployed":dojo?"Dojo Rickshaw consumed":town?"Covered wagon consumed":pasture?"Pasture Wagon deployed":"Factory wagon consumed",1,wagon.id);
        }

        private void CompleteGoldProspecting(EntityState wagon,Vector2 site)
        {
            int owner=wagon.owner;
            wagon.orders.Clear();
            RemoveEntity(wagon,-1,true);
            var mine=Spawn("mine",-1,site);
            mine.remaining=ProspectedGold;
            mine.prospectedMine=true;
            Emit("GoldMineProspected",owner,mine.id,"Prospector opened a gold seam",ProspectedGold,wagon.id,site);
        }

        private bool SafeWagonApproach(EntityState wagon,Vector2 site,Vector2 point,EntityDef definition)
        {
            if(!Navigation.IsWalkable(point,wagon.def.radius))return false;
            float edge=BuildingFootprintDistance(definition,site,point)-wagon.def.radius;
            if(edge<.15f||edge>1.55f)return false;
            // The future foundation's conservative cells must also leave the
            // wagon's full body outside the wall when it is spawned.
            foreach(var cell in BuildingFootprintCells(definition,site))
            {
                Vector2 distance=new Vector2(Mathf.Max(0,Mathf.Abs(point.x-cell.x)-.5f),Mathf.Max(0,Mathf.Abs(point.y-cell.y)-.5f));
                if(distance.sqrMagnitude<(wagon.def.radius+.05f)*(wagon.def.radius+.05f))return false;
            }
            return true;
        }

        private bool ResolveWagonApproach(EntityState wagon,UnitOrder order,EntityDef definition)
        {
            // Reuse ordinary destination occupancy, including reserved Move
            // endpoints, while constraining candidates to the construction ring.
            GatherDestinationSpaces(wagon,order.point);
            if(order.hasResolvedPoint&&SafeWagonApproach(wagon,order.point,order.resolvedPoint,definition)&&
                DestinationAvailable(wagon,order.resolvedPoint)&&DestinationSpaceFree(wagon,order.resolvedPoint))return true;
            bool revised=order.destinationVersion!=Navigation.Version;
            if(!revised&&Time<order.destinationRetryAt)return false;
            order.destinationVersion=Navigation.Version;order.destinationRetryAt=Time+1.2f;
            if(revised)order.destinationCursor=0;
            float reach=Mathf.Max(definition.width,definition.depth)*.5f+wagon.def.radius+1.5f;
            var candidates=new List<DestinationCandidate>();
            for(int k=0;k<32;k++)
            {
                float angle=k*Mathf.PI*2/32;
                var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float distance=reach;
                if(order.kind is OrderKind.DeployRidgeCitadel or OrderKind.DeployFieldWorks or OrderKind.DeployBank or OrderKind.DeployCaliforniaWagon or OrderKind.DeployDock or OrderKind.DeployMonastery or OrderKind.DeployAlliance)
                {
                    // Use the actual construction perimeter for the new projects,
                    // including the dock's rotated footprint.
                    Vector2 axis=BuildingDirection(definition,order.point);
                    Vector2 across=new Vector2(axis.y,-axis.x);
                    float face=Mathf.Min(definition.width*.5f/Mathf.Max(.001f,Mathf.Abs(Vector2.Dot(direction,axis))),
                        definition.depth*.5f/Mathf.Max(.001f,Mathf.Abs(Vector2.Dot(direction,across))));
                    distance=face+wagon.def.radius+1.17f;
                }
                Vector2 point=order.point+direction*distance;
                if(!SafeWagonApproach(wagon,order.point,point,definition)||!DestinationAvailable(wagon,point)||!DestinationSpaceFree(wagon,point))continue;
                candidates.Add(new DestinationCandidate{point=point,score=(point-wagon.position).sqrMagnitude});
            }
            candidates.Sort(CompareDestinationCandidates);
            for(int probe=0;probe<Mathf.Min(12,candidates.Count);probe++)
            {
                int index=order.destinationCursor%candidates.Count;order.destinationCursor=(index+1)%candidates.Count;
                var candidate=candidates[index].point;
                if(!Navigation.ClearLine(wagon.position,candidate,wagon.def.radius))
                {
                    var route=Navigation.FindPath(wagon.position,candidate,wagon.def.radius);
                    if(route.Count<2||(route[route.Count-1]-candidate).sqrMagnitude>.0001f)continue;
                }
                bool changed=!order.hasResolvedPoint||(order.resolvedPoint-candidate).sqrMagnitude>.0001f;
                order.resolvedPoint=candidate;order.hasResolvedPoint=true;ResetDestinationPath(wagon);
                if(changed)
                {
                    if(order.kind==OrderKind.DeployAlliance)
                    {
                        Emit("AllianceBuilderApproachAdjusted",wagon.owner,wagon.id,definition.name,0,0,candidate);
                        return true;
                    }
                    if(order.kind==OrderKind.DeployMonastery)
                    {
                        Emit("MonasteryBuilderApproachAdjusted",wagon.owner,wagon.id,"Monastery Builder changed construction side",0,0,candidate);
                        return true;
                    }
                    bool town=order.kind==OrderKind.DeployTown,dojo=order.kind==OrderKind.DeployDojo;
                    bool pasture=order.kind==OrderKind.DeployPasture,ridge=order.kind==OrderKind.DeployRidgeCitadel;
                    if(IsFieldWorksOrder(order.kind))
                    {
                        Emit("FieldWorksApproachAdjusted",wagon.owner,wagon.id,"Field Works Wagon changed construction side",0,0,candidate);
                        return true;
                    }
                    Emit(ridge?"RidgeApproachAdjusted":dojo?"DojoApproachAdjusted":town?"TownApproachAdjusted":pasture?"PastureApproachAdjusted":"FactoryApproachAdjusted",wagon.owner,wagon.id,
                        ridge?"Ridgeworks Pack Train changed construction side":dojo?"Dojo Rickshaw changed construction side":town?"Covered wagon changed construction side":pasture?"Pasture wagon changed construction side":"Factory wagon changed construction side",0,0,candidate);
                }
                return true;
            }
            return false;
        }

        public static bool ValidFactoryMode(string mode)=>mode=="food"||mode=="wood"||mode=="coin"||mode=="artillery";
        private static ResourceKind FactoryResource(string mode)=>mode=="food"?ResourceKind.Food:mode=="wood"?ResourceKind.Wood:mode=="coin"?ResourceKind.Coin:ResourceKind.None;

        public EntityDef FactoryArtilleryDefinition(int player)
        {
            if(!ClassicIndustryAvailable(player)||HasTexasRobberBarons(player))return null;
            if(HasPolishWarsawDirectorate(player))return Rules.Entity(PolishArsenalGun);
            string civilization=Players[player].civilization;
            return Rules.Entity(civilization=="coast"?"rocket":civilization=="ottoman"?"great_bombard":"heavy_cannon");
        }

        public float FactoryResourceRate(int player,ResourceKind resource)
        {
            if(!ClassicIndustryAvailable(player)||resource==ResourceKind.None)return 0;
            float factor=1;
            foreach(string id in Players[player].technologies)
            {
                var tech=Rules.Tech(id);
                if(tech!=null&&(tech.resource==ResourceKind.None||tech.resource==resource))factor+=tech.factoryIncome;
            }
            return (Rules.Entity("factory")?.gatherRate??0)*Mathf.Clamp(factor,.1f,4);
        }

        public float FactoryArtillerySeconds(int player)
        {
            var artillery=FactoryArtilleryDefinition(player);
            return artillery==null?0:artillery.time/CivilizationFactor(player,t=>t.factoryArtillerySpeed);
        }

        public void TickIndustrialEconomy(float dt)
        {
            if(dt<=0||float.IsNaN(dt)||float.IsInfinity(dt)||Paused||IsMatchEnded)return;
            int originalCount=Entities.Count;
            for(int i=0;i<originalCount;i++)
            {
                var factory=Entities[i];
                if(!factory.Alive||factory.def.id!="factory"||factory.garrisonedIn!=0||!IsPlayerActive(factory.owner)||!ClassicIndustryAvailable(factory.owner))continue;
                if(!factory.Complete)
                {
                    if(IndependenceActive)continue;
                    float delta=dt*CivilizationFactor(factory.owner,t=>t.buildSpeed)/Mathf.Max(1,factory.def.time);
                    factory.construction=Mathf.Min(1,factory.construction+delta);
                    factory.hp=Mathf.Min(MaxHp(factory),factory.hp+delta*MaxHp(factory)*.95f);
                    factory.status="Factory under construction";
                    if(factory.Complete)
                    {
                        RecomputePopulationCap(factory.owner);AwardXp(factory.owner,factory.def.buildXp,factory.id,"Building completed");
                        Emit("BuildingComplete",factory.owner,factory.id,factory.def.name+" ready");factory.status="Factory: "+factory.factoryMode;
                    }
                    // Completion at this tick's end never earns a full tick of
                    // resources or artillery progress before construction ends.
                    continue;
                }
                if(factory.queue.Count>0){factory.status="Factory research in progress";continue;}
                var resource=FactoryResource(factory.factoryMode);
                if(resource!=ResourceKind.None)
                {
                    Credit(factory.owner,resource,FactoryResourceRate(factory.owner,resource)*dt,factory.id,factory.id,"FactoryIncome");
                    factory.status="Producing "+factory.factoryMode;continue;
                }
                if(factory.factoryMode!="artillery"){factory.status="Choose a factory production mode";continue;}
                var artillery=FactoryArtilleryDefinition(factory.owner);if(artillery==null)continue;
                float duration=Mathf.Max(1,FactoryArtillerySeconds(factory.owner));
                factory.factoryElapsed=Mathf.Min(duration,factory.factoryElapsed+dt);
                if(factory.factoryElapsed<duration){factory.status="Producing "+artillery.name;continue;}
                var owner=Players[factory.owner];
                string limit=UnitLimitReason(factory.owner,artillery,1);
                if(limit!=""){factory.status=limit;continue;}
                if(owner.usedPopulation+owner.reservedPopulation+PopulationCost(factory.owner,artillery)>Mathf.Min(owner.populationCap,Rules.populationLimit))
                {factory.status="Factory artillery waiting for housing";continue;}
                if(!FindSpawnPositions(factory,1,artillery.radius,out var positions))
                {factory.status="Factory artillery exit blocked";continue;}
                var produced=Spawn(artillery.id,factory.owner,positions[0]);
                owner.trained++;AwardXp(factory.owner,artillery.trainXp,factory.id,"Factory artillery produced");
                AssignProducerRally(factory,new List<EntityState>{produced});factory.factoryElapsed=0;
                factory.status="Producing "+artillery.name;
                Emit("FactoryArtilleryProduced",factory.owner,factory.id,artillery.id,1,produced.id);
            }
        }
    }
}
