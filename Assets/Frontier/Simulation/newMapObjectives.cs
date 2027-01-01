using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable] public sealed class MapObjectiveDef
    {
        public string id,name,escortUnit="objective_cart";
        public float holdSeconds=90,deadline=600,radius=9,failureSeconds=15;
    }
    [Serializable] public sealed class MapObjectiveState
    {
        public string mode="elimination",status="inactive",reason="";
        public int player,target,escort,waypoint,enemyPlayer=-1;
        public Vector2 center;
        public Vector2[] route=Array.Empty<Vector2>();
        public float elapsed,progress,enemyProgress,nextProgressAt;
        public bool contested,moving;
        public CommerceLedger[] commerceLedgers=Array.Empty<CommerceLedger>();
        public float[] commerceMilestoneTimes=Array.Empty<float>();
    }
    public partial class World
    {
        public const string RegicideMode="regicide";
        public const string RegentDefinition="regent";
        public const string IndependenceMode="independence";
        public MapObjectiveState MapObjective {get;private set;}=new MapObjectiveState();
        public bool IndependenceActive=>MapObjective.mode==IndependenceMode;
        public MapObjectiveDef ObjectiveDefinition(string id)=>ObjectiveDefinition(Rules,id);
        public static MapObjectiveDef ObjectiveDefinition(RuleCatalog rules,string id)
        {
            if(TryCommerceLeagueRule(id,out var league))return new MapObjectiveDef{id=id,name=CommerceLeagueName,
                deadline=league.Minutes*60,holdSeconds=CommerceLeadSeconds};
            if(id==GrandMobilizationMode)return new MapObjectiveDef{id=id,name=GrandMobilizationName};
            if(id==ExpeditionRushMode)return new MapObjectiveDef{id=id,name=ExpeditionRushName};
            if(id==BeaconHoldMode)return new MapObjectiveDef{id=id,name=BeaconHoldName,holdSeconds=BeaconHoldSeconds,radius=BeaconRadius};
            return Array.Find(rules.mapObjectives??Array.Empty<MapObjectiveDef>(),d=>d.id==id);
        }
        private EntityState ObjectiveTown(int player)
        {foreach(var e in Entities)if(e.Alive&&e.owner==player&&e.Complete&&e.def.id=="town")return e;return null;}
        public EntityState Regent(int player)
        {
            if(MapObjective.mode!=RegicideMode||player<0||player>=Players.Length)return null;
            return Entities.Find(entity=>entity.owner==player&&entity.def.id==RegentDefinition);
        }
        private bool TryRegentStarts(out Vector2[] starts)
        {
            starts=new Vector2[Players.Length];
            var unit=Rules.Entity(RegentDefinition);
            if(unit==null||unit.kind!=EntityKind.Unit||unit.waterborne)return false;
            for(int slot=0;slot<starts.Length;slot++)
            {
                var town=ObjectiveTown(slot);
                if(town==null||!FindSpawnPositions(town,1,unit,out var exits))return false;
                starts[slot]=exits[0];
            }
            return true;
        }
        private void CreditIndependenceOpening()
        {
            var supplies=new Cost[Players.Length];
            foreach(var crate in Entities)
            {
                if(!crate.Alive||crate.owner<0||crate.def.id!="crate_food"&&crate.def.id!="crate_wood")continue;
                supplies[crate.owner]+=ResourceCost(crate.def.resource,crate.remaining);
                RemoveEntity(crate,-1,true);
            }
            foreach(var player in Players)
            {
                player.resources+=supplies[player.id];
                Emit("IndependenceSupplies",player.id,0,"Starting crates credited immediately: "+supplies[player.id]);
            }
        }
        private bool ObjectiveLandPath(Vector2 from,Vector2 to,float radius)
        {
            if(!Navigation.IsWalkable(from,radius)||!Navigation.IsWalkable(to,radius))return false;
            var path=Navigation.FindPath(from,to,radius);
            return path.Count>0&&(path[path.Count-1]-to).sqrMagnitude<.01f;
        }
        private bool ObjectiveLandReach(int player,Vector2 center,float radius)
        {
            var town=ObjectiveTown(player);if(town==null||!FindSpawnPositions(town,1,.4f,out var starts))return false;
            // An occupied building centre is deliberately not a destination.
            for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6;Vector2 end=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Mathf.Max(3,radius*.65f);
                if(ObjectiveLandPath(starts[0],end,.4f))return true;
            }
            return false;
        }
        private bool ObjectiveHarborReach(int player,Vector2 harbor,float radius)
        {
            if(ObjectiveLandReach(player,harbor,radius))return true;
            // A disconnected shore is usable only if a player can reach a
            // legal embarking shore and its water channel reaches the harbor.
            var ship=Rules.Entity("gunboat");if(ship==null||!ship.waterborne)return false;float clearance=ship.radius;
            Vector2 goal=WaterNavigation.NearestWalkable(harbor+DockWaterDirection(harbor)*7,clearance);
            if((goal-harbor).sqrMagnitude>radius*radius||!WaterNavigation.IsWalkable(goal,clearance))return false;
            foreach(var bank in Layout.DockSites)foreach(var shore in bank)
            {
                if(DockPlacementReason(shore)!=""||DockFootprintReason(shore)!=""||!ObjectiveLandReach(player,shore,8))continue;
                Vector2 start=WaterNavigation.NearestWalkable(shore+DockWaterDirection(shore)*7,clearance);
                if((start-shore).sqrMagnitude>100||!WaterNavigation.IsWalkable(start,clearance))continue;
                var path=WaterNavigation.FindPath(start,goal,clearance);
                if(path.Count>0&&(path[path.Count-1]-goal).sqrMagnitude<.01f)return true;
            }
            return false;
        }
        private bool TryObjectiveHarbor(MapObjectiveDef definition,out Vector2 point)
        {
            point=Vector2.zero;float best=float.MaxValue;
            foreach(var bank in Layout.DockSites)foreach(var candidate in bank)
            {
                if(DockPlacementReason(candidate)!=""||DockFootprintReason(candidate)!="")continue;
                bool occupied=false;var dock=Rules.Entity("dock");
                foreach(var e in Entities)if(e.Alive&&e.garrisonedIn==0&&BuildingFootprintContains(dock,candidate,e.position,e.def.radius+1)){occupied=true;break;}
                bool reachable=true;for(int player=0;player<Players.Length;player++)if(!ObjectiveHarborReach(player,candidate,definition.radius)){reachable=false;break;}
                if(occupied||!reachable)continue;
                float score=(candidate-new Vector2(64,64)).sqrMagnitude;
                if(score>=best)continue;point=candidate;best=score;
            }
            return best<float.MaxValue;
        }
        private bool TryObjectiveBridge(MapObjectiveDef definition,out Vector2 point)
        {
            point=Vector2.zero;
            foreach(var bridge in Layout.Bridges)
            {
                bool reachable=true;for(int player=0;player<Players.Length;player++)if(!ObjectiveLandReach(player,bridge.Center,definition.radius)){reachable=false;break;}
                if(reachable){point=bridge.Center;return true;}
            }
            return false;
        }
        private bool TryObjectiveEscort(int player,MapObjectiveDef definition,out Vector2 start,out Vector2[] route)
        {
            start=Vector2.zero;route=Array.Empty<Vector2>();var unit=Rules.Entity(definition.escortUnit);var town=ObjectiveTown(player);
            if(unit==null||unit.kind!=EntityKind.Unit||unit.waterborne||town==null||TradeRoute.Length<2||!FindSpawnPositions(town,1,unit,out var exits))return false;
            start=exits[0];var points=new List<Vector2>();bool forward=(start-TradeRoute[0]).sqrMagnitude<=(start-TradeRoute[TradeRoute.Length-1]).sqrMagnitude;Vector2 previous=start;
            for(int step=0;step<TradeRoute.Length;step++)
            {
                Vector2 authored=TradeRoute[forward?step:TradeRoute.Length-1-step];Vector2 next=Navigation.NearestWalkable(authored,unit.radius);
                if((next-authored).sqrMagnitude>16||!ObjectiveLandPath(previous,next,unit.radius))return false;
                if((next-previous).sqrMagnitude>4){points.Add(next);previous=next;}
            }
            if(points.Count<2||Vector2.Distance(start,points[points.Count-1])<20)return false;
            route=points.ToArray();return true;
        }
        public string MapObjectiveAvailability(string id,int player=0)
        {
            if(player<0||player>=Players.Length)return "Invalid objective player";
            if(id=="elimination")return "";
            var definition=ObjectiveDefinition(id);if(definition==null)return "Unknown map objective";
            if(id==BeaconHoldMode)return TryBeaconSite(out _)?"":"No open beacon site with a land route from every start";
            if(TryCommerceLeagueRule(id,out _))return HasScenario?"Commerce League is available on standard maps":MaxAge<2?"Commerce League requires an age cap of II or higher":"";
            if(id==GrandMobilizationMode)return PlanMobilization(out _);
            if(id==ExpeditionRushMode)return ExpeditionOpeningReason();
            if(id==IndependenceMode)return HasScenario?"Independence is available on standard maps":"";
            if(id==RegicideMode)return HasScenario?"Regicide is available on standard maps":TryRegentStarts(out _)?"":"No legal Regent start for each player";
            if(IsTreatyMode(id))
                return HasScenario?"Treaty is available on standard maps":definition.deadline==TreatyDuration(id)?"":"Invalid treaty duration";
            if(id==TradeMonopolyMode)return SnapshotCodec.Finite(definition.holdSeconds)&&definition.holdSeconds>0?TradeMonopolyAvailability():"Invalid monopoly countdown";
            if(!SnapshotCodec.Finite(definition.holdSeconds)||definition.holdSeconds<=0||!SnapshotCodec.Finite(definition.deadline)||definition.deadline<=0||
                !SnapshotCodec.Finite(definition.radius)||definition.radius<=0||!SnapshotCodec.Finite(definition.failureSeconds)||definition.failureSeconds<=0)return "Invalid objective timing or radius";
            if(id=="capture_harbor")return Layout.HasWater&&Rules.Entity("dock")!=null&&TryObjectiveHarbor(definition,out _)?"":"No legal harbor reachable by both players";
            if(id=="defend_bridge")return Layout.Bridges.Length>0&&TryObjectiveBridge(definition,out _)?"":"This map has no bridge reachable by both players";
            if(id=="escort_caravan")return TryObjectiveEscort(player,definition,out _,out _)?"":"This map has no continuous land escort route";
            return "Unknown map objective";
        }
        public CommandResult ConfigureMapObjective(string id,int player=0)
        {
            if(Time!=0||IsMatchEnded||MapObjective.mode!="elimination")return CommandResult.Fail("Choose the objective once before the match starts");
            if(player<0||player>=Players.Length)return CommandResult.Fail("Invalid objective player");
            Vector2 beacon=default;
            if(id==BeaconHoldMode)
            {
                if(!TryBeaconSite(out beacon))return CommandResult.Fail("No open beacon site with a land route from every start");
            }
            else
            {
                string reason=MapObjectiveAvailability(id,player);
                if(reason!="")return CommandResult.Fail(reason);
            }
            if(id=="elimination")return CommandResult.Ok("Elimination victory");
            var definition=ObjectiveDefinition(id);var state=new MapObjectiveState{mode=id,status="active",player=player,nextProgressAt=5};
            if(id==RegicideMode)
            {
                if(!TryRegentStarts(out var starts))return CommandResult.Fail("No legal Regent start for each player");
                state.player=-1;state.nextProgressAt=0;
                for(int slot=0;slot<starts.Length;slot++)Spawn(RegentDefinition,slot,starts[slot]);
                RefreshWorldVisibility();
            }
            else if(id==IndependenceMode)
            {
                if(Array.Exists(Players,playerState=>playerState.xp!=0||playerState.xpLevels!=0||
                    playerState.shipmentTokens!=0||playerState.shipsSent!=0||playerState.shipments.Count!=0||playerState.sentCards.Count!=0||
                    playerState.politicalPhase!=PoliticalPhase.Empire||PoliticalCommitmentQueued(playerState.id)))
                    return CommandResult.Fail("Independence must be chosen before shipments or political commitments");
                state.player=-1;state.nextProgressAt=0;CreditIndependenceOpening();
            }
            else if(TryCommerceLeagueRule(id,out _))
            {
                state.player=-1;state.nextProgressAt=0;
                state.commerceLedgers=Array.ConvertAll(Players,_=>new CommerceLedger());
                state.commerceMilestoneTimes=new float[Players.Length*CommerceResources.Length];
            }
            else if(id==GrandMobilizationMode)
            {
                string reason=PlanMobilization(out var troops);
                if(reason!="")return CommandResult.Fail(reason);
                state.player=-1;state.nextProgressAt=0;
                Mobilize(troops);
            }
            else if(id==ExpeditionRushMode)
            {
                if(!TryFieldWorksStarts(out var starts))return CommandResult.Fail("No clear Expedition Rush opening for each player");
                state.player=-1;state.nextProgressAt=0;
                ApplyExpeditionOpening(starts);
            }
            else if(IsTreatyMode(id)){state.player=-1;state.nextProgressAt=0;}
            else if(id==BeaconHoldMode){state.center=beacon;state.player=-1;state.nextProgressAt=0;}
            else if(id==TradeMonopolyMode)state.player=-1;
            else if(id=="capture_harbor")
            {TryObjectiveHarbor(definition,out state.center);state.target=Spawn("dock",-1,state.center).id;}
            else if(id=="defend_bridge")TryObjectiveBridge(definition,out state.center);
            else
            {
                TryObjectiveEscort(player,definition,out var start,out state.route);
                state.escort=Spawn(definition.escortUnit,player,start).id;state.target=state.escort;state.center=state.route[state.route.Length-1];
            }
            MapObjective=state;PublicObjectiveEvent("MapObjectiveStarted",state.player,definition.name);return CommandResult.Ok(definition.name);
        }
        private void PublicObjectiveEvent(string kind,int player,string message,float amount=0)
        {
            // Objective position/progress is an announced game rule, shared by
            // both players. No enemy entity list or hidden positions is exposed.
            var e=Emit(kind,player,MapObjective.target,message,amount,0,MapObjective.center);e.visibilityMask=(1<<Players.Length)-1;
        }
        private bool ObjectivePresence(int player,Vector2 center,float radius,int except=0,bool militaryOnly=true,bool landOnly=false)
        {
            if(!IsPlayerActive(player))return false;
            foreach(var e in Entities)
                if(e.id!=except&&e.Alive&&e.owner==player&&e.garrisonedIn==0&&e.def.kind==EntityKind.Unit&&
                    (!militaryOnly||e.Military)&&(!landOnly||!e.def.waterborne)&&(e.position-center).sqrMagnitude<=radius*radius)return true;
            return false;
        }
        private bool AlliedObjectivePresence(int player,Vector2 center,float radius,int except=0,bool landOnly=false)
        {
            for(int other=0;other<Players.Length;other++)if(AreAllies(player,other)&&ObjectivePresence(other,center,radius,except,landOnly:landOnly))return true;
            return false;
        }
        private int EnemyObjectivePresence(int player,Vector2 center,float radius,int except,out bool competing,bool landOnly=false)
        {
            int first=-1;competing=false;
            for(int other=0;other<Players.Length;other++)if(AreEnemies(player,other)&&ObjectivePresence(other,center,radius,except,landOnly:landOnly))
            {if(first<0)first=other;else if(!AreAllies(first,other))competing=true;}
            return first;
        }
        private int ObjectiveFailureWinner()
        {
            int first=-1;
            for(int player=0;player<Players.Length;player++)if(IsPlayerActive(player)&&AreEnemies(MapObjective.player,player))
            {if(first<0)first=player;else if(!AreAllies(first,player))return -2;}
            return first<0?-2:first;
        }
        private void FinishMapObjective(int winner,string reason)
        {
            winner=ObjectiveRepresentative(winner);
            MapObjective.status=winner>=0&&AreAllies(winner,MapObjective.player)?"won":"failed";MapObjective.reason=reason;MapObjective.moving=false;
            Winner=winner;PublicObjectiveEvent(MapObjective.status=="won"?"MapObjectiveWon":"MapObjectiveFailed",winner,reason);
            PublicObjectiveEvent("MatchEnded",winner,reason);
        }
        private int ObjectiveRepresentative(int winner)
        {
            if(winner<0||IsPlayerActive(winner))return winner;
            for(int player=0;player<Players.Length;player++)if(IsPlayerActive(player)&&AreAllies(player,winner))return player;
            return -2;
        }
        public void FinalizeMapObjectiveForMatchEnd()
        {
            if(!IsMatchEnded||MapObjective.mode=="elimination")return;
            if(MapObjective.mode==RegicideMode)
            {
                if(MapObjective.status!="active")return;
                MapObjective.status="ended";MapObjective.reason="Regent defeated or player resigned";
                PublicObjectiveEvent("MapObjectiveEnded",Winner,MapObjective.reason);return;
            }
            if(CommerceLeagueActive)
            {
                if(MapObjective.status!="active")return;
                MapObjective.status="ended";MapObjective.reason="Elimination or resignation";
                MapObjective.player=-1;MapObjective.progress=0;
                PublicObjectiveEvent("MapObjectiveEnded",Winner,MapObjective.reason);return;
            }
            if(IndependenceActive||ExpeditionRushActive||MobilizationActive)
            {
                if(MapObjective.status!="active")return;
                MapObjective.status="ended";MapObjective.reason="Elimination or resignation";
                PublicObjectiveEvent("MapObjectiveEnded",Winner,MapObjective.reason);return;
            }
            if(IsTreatyMode(MapObjective.mode))
            {
                if(MapObjective.status=="ended")return;
                MapObjective.status="ended";MapObjective.reason="Elimination or resignation";
                PublicObjectiveEvent("MapObjectiveEnded",Winner,MapObjective.reason);return;
            }
            if(MapObjective.status!="active")return;
            if(MapObjective.mode==TradeMonopolyMode||MapObjective.mode==BeaconHoldMode)
            {
                MapObjective.status="ended";MapObjective.reason="Elimination or resignation";
                PublicObjectiveEvent("MapObjectiveEnded",Winner,MapObjective.reason);return;
            }
            MapObjective.status=IsPlayerWinner(MapObjective.player)?"ended":"failed";MapObjective.reason="Match ended before objective completion";MapObjective.moving=false;
            PublicObjectiveEvent(IsPlayerWinner(MapObjective.player)?"MapObjectiveEnded":"MapObjectiveFailed",Winner,MapObjective.reason);
        }
        public bool TryAiObjectiveDestination(int player,out Vector2 destination)
        {
            destination=Vector2.zero;var state=MapObjective;
            if(player<0||player>=Players.Length||IsMatchEnded||!IsPlayerActive(player)||state.mode=="elimination"||state.status!="active")return false;
            if(IsTreatyMode(state.mode)||state.mode==RegicideMode||IndependenceActive||ExpeditionRushActive||MobilizationActive||CommerceLeagueActive)return false;
            if(state.mode==TradeMonopolyMode)return TryAiTradeMonopolyDestination(player,out destination);
            if(state.mode!="escort_caravan"){destination=state.center;return true;}
            var cart=Get(state.escort);if(cart==null||!cart.Alive)return false;
            if(AreAllies(player,state.player))
            {
                destination=cart.position;
                if(state.waypoint<state.route.Length)destination+=Vector2.ClampMagnitude(state.route[state.waypoint]-cart.position,3);
            }
            else if(IsVisible(player,cart))destination=cart.position;
            else destination=state.route[Mathf.Min(state.waypoint,state.route.Length-1)];
            return true;
        }
        private void TickMapObjectives(float dt)
        {
            var state=MapObjective;if(state.mode=="elimination"||state.mode==RegicideMode||IndependenceActive||ExpeditionRushActive||MobilizationActive||state.status!="active"||IsMatchEnded||IsTreatyMode(state.mode))return;
            if(CommerceLeagueActive){TickCommerceLeague(dt);return;}
            state.elapsed+=dt;
            if(state.mode==BeaconHoldMode){TickBeaconHold(dt);return;}
            var definition=ObjectiveDefinition(state.mode);
            if(state.mode==TradeMonopolyMode){TickTradeMonopoly(definition,dt);return;}
            if(state.mode=="escort_caravan")TickEscortObjective(definition,dt);
            else TickControlObjective(definition,dt);
            if(state.status!="active")return;
            if(state.elapsed+.0001f>=definition.deadline){FinishMapObjective(ObjectiveFailureWinner(),"Objective deadline expired");return;}
            if(state.elapsed+.0001f>=state.nextProgressAt)
            {state.nextProgressAt=state.elapsed+5;PublicObjectiveEvent("MapObjectiveProgress",state.player,state.mode+": "+state.progress.ToString("0.0")+(state.contested?" contested":""),state.progress);}
        }
        private void TickControlObjective(MapObjectiveDef definition,float dt)
        {
            var state=MapObjective;
            if(state.mode=="capture_harbor"&&(Get(state.target)==null||!Get(state.target).Alive))
            {FinishMapObjective(ObjectiveFailureWinner(),"The objective harbor was destroyed");return;}
            bool landOnly=state.mode=="defend_bridge";
            bool friendly=AlliedObjectivePresence(state.player,state.center,definition.radius,landOnly:landOnly);
            int enemy=EnemyObjectivePresence(state.player,state.center,definition.radius,0,out bool competing,landOnly);bool hostile=enemy>=0;
            bool contested=friendly&&hostile||competing;if(state.contested!=contested){state.contested=contested;PublicObjectiveEvent("MapObjectiveContest",state.player,contested?"Objective contested":"Objective uncontested");}
            if(contested)return;
            if(friendly){state.progress=Mathf.Min(definition.holdSeconds,state.progress+dt);state.enemyProgress=0;state.enemyPlayer=-1;}
            else if(hostile){if(state.enemyPlayer<0||!AreAllies(state.enemyPlayer,enemy))state.enemyProgress=0;state.enemyPlayer=enemy;state.enemyProgress+=dt;state.progress=0;}
            else {state.progress=0;state.enemyProgress=0;state.enemyPlayer=-1;}
            float enemyRequired=state.mode=="defend_bridge"?definition.failureSeconds:definition.holdSeconds;
            if(state.progress+.0001f>=definition.holdSeconds||state.enemyProgress+.0001f>=enemyRequired)
            {
                int winner=ObjectiveRepresentative(state.progress+.0001f>=definition.holdSeconds?state.player:state.enemyPlayer);
                if(state.mode=="capture_harbor")
                {var harbor=Get(state.target);harbor.owner=winner;RecomputePopulationCap(winner);PublicObjectiveEvent("MapHarborCaptured",winner,"Harbor captured",definition.holdSeconds);}
                FinishMapObjective(winner,state.mode=="defend_bridge"?(AreAllies(winner,state.player)?"Bridge defended":"Bridge overrun"):"Harbor secured");
            }
        }
        private void TickEscortObjective(MapObjectiveDef definition,float dt)
        {
            var state=MapObjective;var cart=Get(state.escort);
            if(cart==null||!cart.Alive){FinishMapObjective(ObjectiveFailureWinner(),"Escort caravan destroyed");return;}
            bool escorted=AlliedObjectivePresence(state.player,cart.position,definition.radius,cart.id);
            bool threatened=EnemyObjectivePresence(state.player,cart.position,definition.radius,cart.id,out _)>=0;state.contested=threatened;
            if(!escorted||cart.garrisonedIn!=0)
            {
                if(cart.orders.Count>0){cart.orders.Clear();InvalidateCommandPath(cart);cart.hold=false;}
                if(state.moving)PublicObjectiveEvent("MapEscortWaiting",state.player,"Caravan waits for nearby military escort",state.waypoint);
                state.moving=false;return;
            }
            // A nearby escort may occupy the exact route point. Normal movement
            // then chooses a separated destination. Recognise a real arrival
            // within three metres without requiring overlapping bodies;
            // a wall between the cart and checkpoint must still prevent credit.
            while(state.waypoint<state.route.Length&&
                (cart.position-state.route[state.waypoint]).sqrMagnitude<=9&&
                Navigation.ClearLine(cart.position,state.route[state.waypoint],cart.def.radius))
            {
                state.waypoint++;state.progress=state.waypoint;
                PublicObjectiveEvent("MapEscortCheckpoint",state.player,"Escort checkpoint reached",state.waypoint);
            }
            if(state.waypoint>=state.route.Length){FinishMapObjective(state.player,"Caravan delivered along its complete route");return;}
            Vector2 next=state.route[state.waypoint];var order=cart.orders.Count>0?cart.orders.Peek():null;
            if(order==null||order.kind!=OrderKind.Move||(order.point-next).sqrMagnitude>.0001f||cart.orders.Count>1)
            {
                cart.orders.Clear();InvalidateCommandPath(cart);cart.hold=false;cart.orders.Enqueue(new UnitOrder(OrderKind.Move,next));cart.status="Objective escort";
                if(!state.moving)PublicObjectiveEvent("MapEscortMoving",state.player,"Caravan moving with its escort",state.waypoint);
            }
            state.moving=true;
        }
        public MapObjectiveState CaptureMapObjective()=>SnapshotCodec.Clone(MapObjective);
        public void RestoreMapObjective(MapObjectiveState state){MapObjective=SnapshotCodec.Clone(state);}
        public static void ValidateMapObjectiveSnapshot(RuleCatalog rules,MapObjectiveState state,EntitySnapshot[] entities,string mapId,int winner,int seed,int[] teams=null,MapLayout layout=null)
        {
            void Require(bool valid){if(!valid)throw new ArgumentException("Invalid saved map objective");}
            teams??=new[]{0,1};Require(state!=null&&state.route!=null&&winner>=-2&&winner<teams.Length);
            if(TryCommerceLeagueRule(state.mode,out var league)){Require(ValidCommerceObjective(state,teams.Length,winner,league));return;}
            Require((state.commerceLedgers==null||state.commerceLedgers.Length==0)&&
                (state.commerceMilestoneTimes==null||state.commerceMilestoneTimes.Length==0));
            if(state.mode==RegicideMode||state.mode==IndependenceMode||state.mode==ExpeditionRushMode||state.mode==GrandMobilizationMode)
            {
                Require(ObjectiveDefinition(rules,state.mode)!=null&&
                    state.status==(winner==-1?"active":"ended")&&state.player==-1&&state.enemyPlayer==-1&&
                    state.target==0&&state.escort==0&&state.waypoint==0&&state.route.Length==0&&
                    state.center.x==0&&state.center.y==0&&state.elapsed==0&&state.progress==0&&
                    state.enemyProgress==0&&state.nextProgressAt==0&&!state.contested&&!state.moving);
                return;
            }
            if(IsTreatyMode(state.mode)){Require(ValidTreatySnapshot(rules,state,winner));return;}
            if(state.mode==TradeMonopolyMode){Require(ValidTradeMonopolySnapshot(rules,state,winner,teams));return;}
            if(state.mode==BeaconHoldMode){Require(ValidBeaconSnapshot(state,layout??MapLayout.Create(mapId,seed,teams.Length),winner,teams));return;}
            Require(state.player>=0&&state.player<teams.Length);
            Require(state.enemyPlayer>=-1&&state.enemyPlayer<teams.Length&&(state.enemyPlayer<0||teams[state.enemyPlayer]!=teams[state.player]));
            Require(SnapshotCodec.Finite(state.center)&&SnapshotCodec.Finite(state.elapsed)&&state.elapsed>=0&&SnapshotCodec.Finite(state.progress)&&state.progress>=0&&SnapshotCodec.Finite(state.enemyProgress)&&state.enemyProgress>=0&&SnapshotCodec.Finite(state.nextProgressAt)&&state.nextProgressAt>=0);
            foreach(var point in state.route)Require(SnapshotCodec.Finite(point)&&point.x>=0&&point.x<=128&&point.y>=0&&point.y<=128);
            if(state.mode=="elimination"){Require(state.status=="inactive"&&state.target==0&&state.escort==0&&state.route.Length==0);return;}
            var definition=Array.Find(rules.mapObjectives??Array.Empty<MapObjectiveDef>(),d=>d.id==state.mode);
            Require(definition!=null&&(state.status=="active"||state.status=="won"||state.status=="failed"||state.status=="ended"));
            Require(state.status!="active"||winner==-1);
            Require(state.status!="won"||winner>=0&&teams[winner]==teams[state.player]);Require(state.status!="failed"||winner==-2||winner>=0&&teams[winner]!=teams[state.player]);
            Require(state.status!="ended"||winner>=0&&teams[winner]==teams[state.player]);
            if(state.mode=="escort_caravan")
            {Require(state.route.Length>=2&&state.waypoint>=0&&state.waypoint<=state.route.Length&&state.target==state.escort&&state.progress==state.waypoint&&(state.center-state.route[state.route.Length-1]).sqrMagnitude<.0001f);Require(Array.Exists(entities,e=>e.state.id==state.escort&&e.definition==definition.escortUnit&&e.state.owner==state.player));}
            else if(state.mode=="capture_harbor")Require((layout??MapLayout.Create(mapId,seed)).HasWater&&Array.Exists(entities,e=>e.state.id==state.target&&e.definition=="dock"&&(e.state.position-state.center).sqrMagnitude<.0001f)&&state.route.Length==0&&state.escort==0);
            else Require(state.mode=="defend_bridge"&&Array.Exists((layout??MapLayout.Create(mapId,seed)).Bridges,b=>(b.Center-state.center).sqrMagnitude<.0001f)&&state.target==0&&state.route.Length==0&&state.escort==0);
        }
    }
}
