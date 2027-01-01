using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable] public sealed class NeutralAllyDef
    {
        public string id,name,unit,tech;
        // Optional extra services; legacy definitions and commands retain their defaults.
        public string[] additionalUnits=Array.Empty<string>(),additionalTechs=Array.Empty<string>();
        public string[] maps=Array.Empty<string>();
        public int socketIndex;
        public Cost allianceCost;
        public float allianceSeconds=8,controlRadius=9,lossSeconds=15;
    }
    [Serializable] public sealed class NeutralJobState
    {
        public string kind,item;
        public Cost paid;
        public float elapsed,duration,paidInfluence;
        public int population;
        // Zero keeps the original settlement post as the delivery point.
        public int receiver;
    }
    [Serializable] public sealed class NeutralAllianceState
    {
        public string id;
        public int site,post,owner=-1,claimant=-1;
        public float claimProgress,lossProgress,supportReadyAt;
        public bool contested;
        public List<NeutralJobState> jobs=new List<NeutralJobState>();
    }

    public partial class World
    {
        public readonly List<NeutralAllianceState> NeutralAllies=new List<NeutralAllianceState>();
        public NeutralAllyDef NeutralDefinition(string id)
        {foreach(var d in Rules.neutralAllies??Array.Empty<NeutralAllyDef>())if(d.id==id)return d;return null;}
        public static string[] NeutralOptions(NeutralAllyDef definition,CommandKind kind)
        {
            if(definition==null)return Array.Empty<string>();
            string first=kind==CommandKind.NeutralRecruit?definition.unit:kind==CommandKind.NeutralResearch?definition.tech:null;
            if(string.IsNullOrEmpty(first))return Array.Empty<string>();
            var extra=kind==CommandKind.NeutralRecruit?definition.additionalUnits:definition.additionalTechs;
            var options=new List<string>{first};
            foreach(var id in extra??Array.Empty<string>())if(!string.IsNullOrEmpty(id)&&!options.Contains(id))options.Add(id);
            return options.ToArray();
        }
        public static bool NeutralOffers(NeutralAllyDef definition,CommandKind kind,string item)
        {return Array.Exists(NeutralOptions(definition,kind),id=>id==item);}
        public NeutralAllianceState NeutralAt(int site)
        {foreach(var state in NeutralAllies)if(state.site==site)return state;return null;}

        // Validate optional services for both map-generated and authored-scenario
        // worlds. Legacy null arrays mean no extras; invalid or duplicate IDs are
        // rejected instead of silently hiding buttons or corrupting a paid queue.
        private static void ValidateNeutralServices(RuleCatalog rules)
        {
            var ids=new HashSet<string>();
            foreach(var definition in rules.neutralAllies??Array.Empty<NeutralAllyDef>())
            {
                if(definition==null||string.IsNullOrEmpty(definition.id)||!ids.Add(definition.id))
                    throw new ArgumentException("Invalid neutral service definition");
                var mapIds=new HashSet<string>();
                foreach(string map in definition.maps??Array.Empty<string>())
                    if(!MapTopology.IsValid(map)||!mapIds.Add(map))
                        throw new ArgumentException("Invalid neutral settlement map: "+map);
                var units=new HashSet<string>();var techs=new HashSet<string>();
                bool Unit(string id)
                {
                    if(string.IsNullOrWhiteSpace(id)||!units.Add(id))return false;
                    var unit=rules.Entity(id);return unit!=null&&unit.kind==EntityKind.Unit&&!unit.waterborne;
                }
                bool Tech(string id)=>!string.IsNullOrWhiteSpace(id)&&techs.Add(id)&&rules.Tech(id)!=null;
                if(!Unit(definition.unit)||!Tech(definition.tech))throw new ArgumentException("Invalid neutral default service");
                foreach(string id in definition.additionalUnits??Array.Empty<string>())if(!Unit(id))throw new ArgumentException("Invalid neutral recruit service: "+id);
                foreach(string id in definition.additionalTechs??Array.Empty<string>())if(!Tech(id))throw new ArgumentException("Invalid neutral technology service: "+id);
            }
        }

        private static List<NeutralAllyDef> NeutralSettlementsForMap(RuleCatalog rules,string map)
        {
            var definitions=rules.neutralAllies??Array.Empty<NeutralAllyDef>();
            if(map==MapTopology.SaltBasin)map=MapTopology.Sahel;
            if(map==MapTopology.TwinTrails)map=MapTopology.Highlands;
            var active=new List<NeutralAllyDef>();
            var sockets=new HashSet<int>();
            foreach(var definition in definitions)
            {
                if(definition.maps?.Length>0)continue;
                if(!sockets.Add(definition.socketIndex))throw new ArgumentException("Duplicate default neutral socket");
                active.Add(definition);
            }
            sockets.Clear();
            foreach(var definition in definitions)
            {
                if(definition.maps==null||!Array.Exists(definition.maps,id=>id==map))continue;
                if(!sockets.Add(definition.socketIndex))throw new ArgumentException("Duplicate regional neutral socket");
                int index=active.FindIndex(d=>d.socketIndex==definition.socketIndex);
                if(index<0)active.Add(definition);
                else active[index]=definition;
            }
            return active;
        }

        private void InitializeNeutralAllies()
        {
            ValidateNeutralServices(Rules);
            if(HasScenario){InitializeScenarioNeutralAllies();return;}
            foreach(var definition in NeutralSettlementsForMap(Rules,MapId))
            {
                if(definition.socketIndex<0||definition.socketIndex>=TradeSockets.Count||!SnapshotCodec.Finite(definition.allianceCost)||
                    definition.allianceCost.food<0||definition.allianceCost.wood<0||definition.allianceCost.coin<0||
                    definition.allianceCost.food+definition.allianceCost.wood+definition.allianceCost.coin<=0||
                    !SnapshotCodec.Finite(definition.allianceSeconds)||definition.allianceSeconds<=0||
                    !SnapshotCodec.Finite(definition.lossSeconds)||definition.lossSeconds<=0||
                    !SnapshotCodec.Finite(definition.controlRadius)||definition.controlRadius<=0)
                    throw new ArgumentException("Neutral ally needs a valid alliance cost and trade socket");
                NeutralAllies.Add(new NeutralAllianceState{id=definition.id,site=TradeSockets[definition.socketIndex].entity});
            }
        }

        // Contact is an actual ungarrisoned land unit, never explored fog or a
        // remote UI selection. Hostile military presence can disrupt a treaty.
        private bool NeutralPresence(int player,Vector2 point,float radius,bool militaryOnly=false)
        {
            foreach(var e in Entities)
                if(e.Alive&&e.owner==player&&e.garrisonedIn==0&&e.def.kind==EntityKind.Unit&&!e.def.waterborne&&
                    (!militaryOnly||e.Military)&&(e.position-point).sqrMagnitude<=radius*radius)return true;
            return false;
        }
        public string NeutralCommandReason(int player,int site,CommandKind kind,string item="",int embassy=0)
        {
            if(player<0||player>=Players.Length)return "Invalid player";
            if(IsMatchEnded)return "Match has ended";
            if(!IsPlayerActive(player))return "Player is eliminated or resigned";
            if(Paused)return "Resume the match first";
            var state=NeutralAt(site);var d=state==null?null:NeutralDefinition(state.id);var anchor=Get(site);
            if(d==null||anchor==null||!anchor.Alive)return "Unknown neutral settlement";
            if(embassy!=0)
            {
                if(kind!=CommandKind.NeutralRecruit||!ValidRecruitingEmbassy(player,Get(embassy)))
                    return "Select your completed Native Embassy";
                if(!ActiveEmbassyTreaty(player,state))return "Requires an active settlement alliance";
                if(NeutralAllies.Exists(ally=>ally.jobs.Count>0&&ally.jobs[0].receiver==embassy))
                    return "This embassy already awaits an allied recruit";
            }
            else
            {
                if(!IsVisible(player,anchor))return "Neutral settlement is not currently visible";
                if(!NeutralPresence(player,anchor.position,d.controlRadius))return "Bring a land unit to contact the settlement";
            }
            var post=TradingPostAt(site);
            if(post==null||post.owner!=player||!post.Complete)return "Build your trading post at this settlement";
            if(HostileNeutralPresence(player,anchor.position,d.controlRadius))return "Settlement is contested";
            if(kind==CommandKind.NeutralAlliance)
            {
                if(state.owner>=0||state.claimant>=0)return "Alliance already held or being negotiated";
                if(!CanAfford(player,d.allianceCost))return "Need "+d.allianceCost;
                return "";
            }
            if(state.owner!=player)return "Complete a paid alliance first";
            if(kind==CommandKind.SettlementSupport)return SettlementSupportReason(state,post);
            if(state.jobs.Count>0)return "Settlement service is already in progress";
            if(kind==CommandKind.NeutralRecruit)
            {
                string selected=string.IsNullOrEmpty(item)?d.unit:item;
                if(!NeutralOffers(d,kind,selected))return "This settlement does not offer that unit";
                var unit=Rules.Entity(selected);if(unit==null||unit.kind!=EntityKind.Unit||unit.waterborne)return "Invalid allied unit";
                if(Players[player].age<UnitAge(player,unit))return "Requires age "+UnitAge(player,unit);
                if(!EntityAvailable(player,unit))return "Civilization requirement";
                string limit=UnitLimitReason(player,unit,1);if(limit!="")return limit;
                string payment=SettlementPaymentReason(player,UnitCost(player,unit),recruitment:true);if(payment!="")return payment;
                if(Players[player].usedPopulation+Players[player].reservedPopulation+unit.population>Mathf.Min(Players[player].populationCap,Rules.populationLimit))return "Need more housing";
                return "";
            }
            if(kind==CommandKind.NeutralResearch)
            {
                string selected=string.IsNullOrEmpty(item)?d.tech:item;
                if(!NeutralOffers(d,kind,selected))return "This settlement does not offer that technology";
                var tech=Rules.Tech(selected);if(tech==null)return "Invalid allied technology";
                if(Players[player].age<tech.age)return "Requires age "+tech.age;
                if(tech.units!=null&&tech.units.Length>0&&!Array.Exists(tech.units,id=>EntityAvailable(player,Rules.Entity(id))))return "No available units use this technology";
                if(Players[player].technologies.Contains(tech.id)||TechnologyQueued(player,tech.id))return "Already completed or queued";
                foreach(var other in NeutralAllies)if(other.owner==player)foreach(var job in other.jobs)if(job.kind=="Research"&&job.item==tech.id)return "Already completed or queued";
                if(!string.IsNullOrEmpty(tech.requires)&&!Players[player].technologies.Contains(tech.requires))return "Requires "+tech.requires;
                if(!string.IsNullOrEmpty(tech.civilization)&&tech.civilization!=Players[player].civilization)return "Civilization requirement";
                return SettlementPaymentReason(player,tech.cost);
            }
            return "Unknown neutral service";
        }
        public CommandResult IssueNeutralCommand(GameCommand command)
        {
            if(command==null)return CommandResult.Fail("Missing command");
            if(command.kind!=CommandKind.NeutralAlliance&&command.kind!=CommandKind.NeutralRecruit&&command.kind!=CommandKind.NeutralResearch&&command.kind!=CommandKind.SettlementSupport)return CommandResult.Fail("Unknown neutral service");
            if(command.count!=1)return CommandResult.Fail("Recruit one allied unit at a time");
            int embassy=0;
            if(command.kind==CommandKind.NeutralRecruit&&command.actors?.Length>0)
            {
                if(command.actors.Length!=1||command.actors[0]<=0)return CommandResult.Fail("Select one Native Embassy");
                embassy=command.actors[0];
            }
            string reason=NeutralCommandReason(command.player,command.target,command.kind,command.item,embassy);
            if(reason!="")return CommandResult.Fail(reason);
            var state=NeutralAt(command.target);var d=NeutralDefinition(state.id);var post=TradingPostAt(state.site);int player=command.player;
            if(command.kind==CommandKind.SettlementSupport)return CallSettlementSupport(state,post);
            if(command.kind==CommandKind.NeutralAlliance)
            {
                Pay(player,d.allianceCost,state.site,d.name+" alliance");
                state.claimant=player;state.post=post.id;state.claimProgress=0;state.lossProgress=0;
                Emit("NeutralAllianceStarted",player,state.site,d.id,0,post.id);
            }
            else if(command.kind==CommandKind.NeutralRecruit)
            {
                var unit=Rules.Entity(string.IsNullOrEmpty(command.item)?d.unit:command.item);Cost cost=UnitCost(player,unit);
                var job=new NeutralJobState{kind="Train",item=unit.id,duration=unit.time,population=unit.population,receiver=embassy};
                PayForSettlementService(player,embassy==0?state.site:embassy,state.site,d.name+" recruitment",cost,job);
                Players[player].reservedPopulation+=unit.population;
                state.jobs.Add(job);
                var queued=Emit("NeutralRecruitQueued",player,state.site,unit.id,unit.population);queued.hasPopulation=true;queued.population=PopulationSnapshot.From(Players[player]);
            }
            else
            {
                var tech=Rules.Tech(string.IsNullOrEmpty(command.item)?d.tech:command.item);
                var job=new NeutralJobState{kind="Research",item=tech.id,duration=tech.time};
                PayForSettlementService(player,state.site,state.site,d.name+" research",tech.cost,job);
                state.jobs.Add(job);
                Emit("NeutralResearchQueued",player,state.site,tech.id);
            }
            return CommandResult.Ok("Paid settlement service started");
        }
        string SettlementPaymentReason(int player,Cost ordinary,bool recruitment=false)
        {
            int influence=SettlementInfluenceCost(player,ordinary,recruitment);
            if(influence>0)return Players[player].influence>=influence?"":"Need "+influence+" Influence";
            return CanAfford(player,ordinary)?"":"Need "+ordinary;
        }

        void PayForSettlementService(int player,int receiver,int settlement,string name,Cost ordinary,NeutralJobState job)
        {
            int influence=SettlementInfluenceCost(player,ordinary,job.kind=="Train");
            if(influence>0)
            {
                ChangePaidInfluence(player,receiver,job.item,-influence,"Paid");
                job.paidInfluence=influence;
            }
            else
            {
                Pay(player,ordinary,receiver,name,settlement);
                job.paid=ordinary;
            }
        }

        private void LoseNeutralAlliance(NeutralAllianceState state,string reason)
        {
            int player=state.owner>=0?state.owner:state.claimant;
            if(player>=0)foreach(var job in state.jobs)Players[player].reservedPopulation=Mathf.Max(0,Players[player].reservedPopulation-job.population);
            // The fee bought the interrupted service. Losing its site forfeits
            // unfinished work, as destroying an ordinary producer does.
            state.jobs.Clear();state.owner=-1;state.claimant=-1;state.post=0;state.claimProgress=0;state.lossProgress=0;state.contested=false;
            var lost=Emit("NeutralAllianceLost",player,state.site,reason);
            if(player>=0){lost.hasPopulation=true;lost.population=PopulationSnapshot.From(Players[player]);}
        }
        private void TickNeutralAllies(float dt)
        {
            foreach(var state in NeutralAllies)
            {
                int player=state.owner>=0?state.owner:state.claimant;if(player<0)continue;
                var d=NeutralDefinition(state.id);var anchor=Get(state.site);var post=Get(state.post);
                if(!IsPlayerActive(player)||anchor==null||!anchor.Alive||post==null||!post.Alive||post.owner!=player||!post.Complete)
                {LoseNeutralAlliance(state,"Trading post lost");continue;}
                if(state.jobs.Count>0&&state.jobs[0].receiver!=0&&!ValidRecruitingEmbassy(player,Get(state.jobs[0].receiver)))
                    CancelEmbassyArrival(state,state.jobs[0]);
                bool friendly=NeutralPresence(player,anchor.position,d.controlRadius);
                bool hostile=HostileNeutralPresence(player,anchor.position,d.controlRadius);
                if(state.contested!=hostile){state.contested=hostile;Emit("NeutralContest",player,state.site,hostile?"Hostile troops contest the settlement":"Settlement secure");}
                state.lossProgress=hostile&&!friendly?state.lossProgress+dt:0;
                if(state.lossProgress+.0001f>=d.lossSeconds){LoseNeutralAlliance(state,"Hostile troops broke control");continue;}
                if(hostile)continue;
                if(state.claimant>=0)
                {
                    if(!friendly)continue;
                    state.claimProgress=Mathf.Min(d.allianceSeconds,state.claimProgress+dt);
                    if(state.claimProgress+.0001f<d.allianceSeconds)continue;
                    state.owner=state.claimant;state.claimant=-1;Emit("NeutralAllianceComplete",state.owner,state.site,d.id);
                }
                if(state.jobs.Count==0)continue;
                var job=state.jobs[0];job.elapsed=Mathf.Min(job.duration,job.elapsed+dt);if(job.elapsed+.0001f<job.duration)continue;
                if(job.kind=="Research")
                {ApplyTechnology(player,job.item);state.jobs.RemoveAt(0);Emit("NeutralResearchComplete",player,state.site,job.item);}
                else
                {
                    var unit=Rules.Entity(job.item);
                    if(UnitLimitReason(player,unit,1)!=""||Players[player].usedPopulation+Players[player].reservedPopulation>Mathf.Min(Players[player].populationCap,Rules.populationLimit))continue;
                    var receiver=job.receiver==0?post:Get(job.receiver);
                    if(!FindSpawnPositions(receiver,1,unit,out var positions))continue;
                    state.jobs.RemoveAt(0);Players[player].reservedPopulation=Mathf.Max(0,Players[player].reservedPopulation-job.population);
                    var created=Spawn(unit.id,player,positions[0]);Players[player].trained++;AwardXp(player,unit.trainXp,state.site,"Allied unit recruited");
                    if(job.receiver!=0)AssignProducerRally(receiver,new List<EntityState>{created});
                    Emit("NeutralRecruitComplete",player,state.site,unit.id,1,created.id,created.position);
                }
            }
        }
        public NeutralAllianceState[] CaptureNeutralAllies()
        {var states=new NeutralAllianceState[NeutralAllies.Count];for(int i=0;i<states.Length;i++)states[i]=SnapshotCodec.Clone(NeutralAllies[i]);return states;}
        public void RestoreNeutralAllies(NeutralAllianceState[] states)
        {NeutralAllies.Clear();foreach(var state in states)NeutralAllies.Add(SnapshotCodec.Clone(state));}
        public static void ValidateNeutralAlliesSnapshot(RuleCatalog rules,NeutralAllianceState[] states,EntitySnapshot[] entities,PlayerSnapshot[] players,
            string map,SocketSnapshot[] sockets,ScenarioDocument scenario=null,ScenarioRuntimeState runtime=null)
        {
            void Require(bool valid){if(!valid)throw new ArgumentException("Invalid saved neutral alliances");}
            var defs=scenario==null?NeutralSettlementsForMap(rules,map).ToArray():rules.neutralAllies??Array.Empty<NeutralAllyDef>();
            Require(states!=null&&states.Length==(scenario==null?defs.Length:scenario.neutralBindings.Length));
            var ids=new HashSet<string>();var sites=new HashSet<int>();var receivers=new HashSet<int>();var reserved=new int[players.Length];
            EntitySnapshot Find(int id)=>Array.Find(entities,e=>e.state.id==id);
            foreach(var state in states)
            {
                Require(state!=null);var d=Array.Find(defs,x=>x.id==state.id);
                Require(d!=null&&ids.Add(state.id)&&sites.Add(state.site)&&Find(state.site)?.definition=="trade_socket");
                if(scenario!=null)
                {
                    var declared=Array.Find(scenario.neutralBindings,b=>b.definition==state.id);
                    var socket=declared==null?null:Array.Find(runtime?.bindings??Array.Empty<ScenarioBindingState>(),b=>b.objectId==declared.socketId);
                    Require(socket?.entityIds?.Length==1&&socket.entityIds[0]==state.site);
                }
                else
                    Require(sockets!=null&&d.socketIndex>=0&&d.socketIndex<sockets.Length&&sockets[d.socketIndex]?.entity==state.site);
                Require(state.owner>=-1&&state.owner<players.Length&&state.claimant>=-1&&state.claimant<players.Length&&!(state.owner>=0&&state.claimant>=0));
                Require(SnapshotCodec.Finite(state.claimProgress)&&state.claimProgress>=0&&state.claimProgress<=d.allianceSeconds+.001f&&SnapshotCodec.Finite(state.lossProgress)&&state.lossProgress>=0&&state.lossProgress<=d.lossSeconds+.001f);
                Require(state.jobs!=null&&state.jobs.Count<=1);int player=state.owner>=0?state.owner:state.claimant;
                Require(player<0?state.post==0&&state.jobs.Count==0:Find(state.post)?.definition=="trade_post"&&Find(state.post).state.owner==player&&!players[player].state.eliminated&&!players[player].state.resigned);
                foreach(var job in state.jobs)
                {
                    Require(job!=null&&state.owner>=0&&SnapshotCodec.Finite(job.elapsed)&&job.elapsed>=0&&SnapshotCodec.Finite(job.duration)&&job.duration>=0&&job.elapsed<=job.duration+.001f&&SnapshotCodec.Finite(job.paid)&&job.paid.food>=0&&job.paid.wood>=0&&job.paid.coin>=0);
                    Require(job.kind=="Train"?NeutralOffers(d,CommandKind.NeutralRecruit,job.item)&&rules.Entity(job.item)!=null&&job.population==rules.Entity(job.item).population:job.kind=="Research"&&NeutralOffers(d,CommandKind.NeutralResearch,job.item)&&rules.Tech(job.item)!=null&&job.population==0);
                    Require(SnapshotCodec.Finite(job.paidInfluence)&&job.paidInfluence>=0);
                    if(job.paidInfluence>0)
                    {
                        var cost=job.kind=="Train"?rules.Entity(job.item).cost:rules.Tech(job.item).cost;
                        Require(AfricanRecruitmentEnabled(rules)&&UsesInfluence(players[player].state.civilization)&&
                            job.paid.Equals(new Cost())&&MatchesLoyalInfluenceReceipt(job.paidInfluence,SettlementInfluenceQuote(cost),
                                job.kind=="Train"&&Array.IndexOf(players[player].technologies,LoyalWarriors)>=0));
                    }
                    if(job.receiver!=0)
                    {
                        var embassy=Find(job.receiver);
                        Require(job.kind=="Train"&&embassy?.definition==NativeEmbassy&&
                            embassy.state.owner==player&&embassy.state.Alive&&embassy.state.Complete&&receivers.Add(job.receiver));
                        var unit=rules.Entity(job.item);
                        Require(job.duration==unit.time&&(job.paidInfluence>0||job.paid.Equals(unit.cost))&&players[player].state.age>=unit.age);
                    }
                    reserved[player]+=job.population;
                }
            }
            for(int player=0;player<players.Length;player++)Require(players[player].state.reservedPopulation>=reserved[player]);
        }
    }
}
