using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string CivilianRebuildingTechnology="civilian_rebuilding";
        public const string BrazilRevolution="rev_portuguese_brazil";
        public const string BrazilVolunteer="voluntario";
        public const int BrazilVolunteerBatch=9;
        public const float BrazilVolunteerSeconds=146;
        private bool HasBrazilRevolution(int player)=>P(player)?.revolutionId==BrazilRevolution;
        public static bool DedicatedFishingBoat(EntityState unit)=>unit!=null&&unit.def.kind==EntityKind.Unit&&
            unit.def.waterborne&&unit.def.fishingBoat&&!unit.Military&&!unit.def.transportShip&&
            unit.def.damage<=0&&unit.def.meleeDamage<=0&&unit.def.siegeDamage<=0;
        public static bool CanDisbandUnit(EntityState unit,int player)=>unit!=null&&unit.Alive&&unit.owner==player&&
            unit.def.kind==EntityKind.Unit&&unit.def.id!=RegentDefinition&&unit.garrisonedIn==0&&
            (!unit.def.waterborne||DedicatedFishingBoat(unit)&&unit.occupants.Count==0&&unit.queue.Count==0);
        private CommandResult DisbandUnits(GameCommand command)
        {
            int count=0;
            foreach(int id in command.actors)
            {
                var unit=Get(id);
                if(!CanDisbandUnit(unit,command.player))continue;
                Remove(unit);
                Emit("UnitDisbanded",command.player,unit.id,unit.def.waterborne?
                    "Fishing boat retired without refund or combat XP":"Land unit dismissed without refund or combat XP",1);
                count++;
            }
            return count>0?CommandResult.Ok("Disbanded "+count+" units; population released"):
                CommandResult.Fail("Select your available land units or dedicated fishing boats");
        }
        public RevolutionDef RevolutionDefinition(int player,string choice=null)
        {
            var p=P(player);
            return p==null?null:FindRevolution(Rules,p.civilization,choice??p.revolutionId);
        }
        static RevolutionDef FindRevolution(RuleCatalog rules,string civilization,string id)=>
            Array.Find(rules.revolutions??Array.Empty<RevolutionDef>(),r=>r!=null&&r.civilization==civilization&&
                (string.IsNullOrEmpty(id)||r.id==id));
        public static int RevolutionAge(RevolutionDef rule)=>rule?.age>0?rule.age:4;
        public bool RevolutionAgeAllowed(int player,RevolutionDef rule)=>
            rule!=null&&P(player)?.age==RevolutionAge(rule)&&MaxAge>RevolutionAge(rule);
        public bool RevolutionRetainsSettlers(int player)=>RevolutionDefinition(player)?.retainSettlers==true;
        private bool PoliticalCommitmentQueued(int player)
        {
            if(UsesWonderAges(player)&&PendingAgeWonder(player)!=null)return true;
            foreach(var e in Entities)if(e.Alive&&e.owner==player)foreach(var job in e.queue)
                if(job.kind is "Age" or "Revolution" or RegionalRevoltJob)return true;
            return false;
        }
        public bool WorkerSourcesClosed(int player)
        {
            if(P(player)==null)return true;
            if(P(player).politicalPhase==PoliticalPhase.Revolutionary)return !RevolutionRetainsSettlers(player);
            foreach(var e in Entities)if(e.Alive&&e.owner==player)foreach(var job in e.queue)
                if(job.kind=="Revolution"&&RevolutionDefinition(player,job.item)?.retainSettlers!=true)return true;
            return false;
        }
        public bool CivilianWorkersEnabled(int player)=>P(player)!=null&&
            (P(player).politicalPhase!=PoliticalPhase.Revolutionary||RevolutionRetainsSettlers(player));
        public List<string> ActiveShipmentCards(int player)
        {
            var p=P(player);if(p==null||IndependenceActive)return new List<string>();
            if(p.politicalPhase!=PoliticalPhase.Empire)return new List<string>(RevolutionDefinition(player)?.cards??Array.Empty<string>());
            var regional=MexicanRevolt(player);if(regional!=null)return new List<string>(regional.cards);
            var cards=new List<string>(p.deck);
            AppendFederalCards(p,cards);
            return cards;
        }
        public string RevolutionReason(int player,EntityState town,RevolutionDef requested=null)
        {
            var p=P(player);if(p==null||!IsPlayerActive(player))return "Player is inactive";
            if(IndependenceActive)return "Independence uses the regular five ages without revolutions";
            if(IsMatchEnded)return "Match has ended";if(Paused)return "Resume before issuing orders";
            if(town==null||!town.Alive||town.owner!=player||town.def.id!="town"||!town.Complete)return "Select a completed town center";
            var rule=requested??RevolutionDefinition(player);
            if(rule==null||rule.civilization!=p.civilization)return "This civilization follows its existing age routes";
            if(p.politicalPhase!=PoliticalPhase.Empire)return "Revolution is a once-only commitment";
            if(IsMexicanIndustrialRevolt(rule.id)&&!string.IsNullOrEmpty(p.regionalRevolt))return "Reunify before declaring "+rule.name;
            if(!RevolutionAgeAllowed(player,rule))
                return RevolutionAge(rule)==3?"Revolution requires age III and an open age IV":"Revolution requires age IV in a five-age match";
            var soldier=Rules.Entity(rule.unit);
            if(soldier==null||soldier.waterborne||soldier.kind!=EntityKind.Unit||
                (rule.retainSettlers?soldier.requiredRevolution!=rule.id:!soldier.revolutionary))return "Revolution force is undefined";
            if(!rule.retainSettlers)
                foreach(var e in Entities)if(e.Alive&&e.owner==player&&e.Worker&&!e.def.waterborne&&
                    (e.def.population!=soldier.population||e.def.radius!=soldier.radius))return "Revolution must preserve settler population and physical clearance";
            if(town.queue.Count>=6)return "Production queue full";
            if(PoliticalCommitmentQueued(player))return "Age advancement or revolution already queued";
            return CanAfford(player,rule.cost)?"":"Need "+rule.cost;
        }
        private CommandResult StartRevolution(GameCommand command,EntityState town)
        {
            if(P(command.player)?.civilization==Poland&&string.IsNullOrEmpty(command.choice))
                return CommandResult.Fail("Choose a Polish revolution route");
            var rule=RevolutionDefinition(command.player,command.choice);
            if(rule==null)return CommandResult.Fail("Unknown revolution choice");
            string reason=RevolutionReason(command.player,town,rule);if(reason!="")return CommandResult.Fail(reason);
            Pay(command.player,rule.cost,town.id,rule.name);
            town.queue.Add(new ProductionJob{kind="Revolution",item=rule.id,paid=rule.cost,duration=rule.time});
            Emit("RevolutionQueued",command.player,town.id,rule.id);
            return CommandResult.Ok(rule.retainSettlers?rule.name+" queued":
                "Revolution queued; new settler training is closed until cancellation or civilian rebuilding");
        }
        public EntityDef RevolutionOutputDefinition(int player,EntityDef original)
        {
            // Already paid training, age rewards, manor gifts and shipments retain
            // their count and reservation. Their arrival uses the current phase.
            if(original!=null&&(original.tags&Tags.Villager)!=0&&!original.waterborne&&P(player)?.politicalPhase==PoliticalPhase.Revolutionary&&
                !RevolutionRetainsSettlers(player))
                return Rules.Entity(RevolutionDefinition(player).unit);
            return ModernizedOutputDefinition(player,original);
        }
        private void CompleteRevolution(EntityState town,ProductionJob job)
        {
            var p=P(town.owner);var rule=RevolutionDefinition(town.owner,job.item);
            if(p.politicalPhase!=PoliticalPhase.Empire||!RevolutionAgeAllowed(town.owner,rule))
                throw new InvalidOperationException("Invalid revolution completion");
            var soldier=Rules.Entity(rule.unit);p.politicalPhase=PoliticalPhase.Revolutionary;p.revolutionId=rule.id;p.revolutionAt=Time;
            if(rule.id==TexasRevolt)ConvertTexasGeneral(p.id,true);
            int converted=rule.retainSettlers?0:ConvertLandSettlers(p.id,soldier);
            int reinforcements=rule.id==BrazilRevolution?converted:rule.initialCount;
            if(reinforcements>0)p.rewards.Add(new RewardJob{unit=rule.unit,count=reinforcements});
            if(rule.id==PolishHungarianUprising)
                foreach(var building in Entities)
                    if(building.Alive&&building.Complete&&building.owner==p.id)GrantMagyarTowerReserve(building);
            town.queue.RemoveAt(0);
            p.ageHistory.Add(rule.name+" @ "+Time.ToString("0.0")+"s (age "+(p.age==3?"III":"IV")+")");
            Emit("RevolutionCompleted",p.id,town.id,rule.id,converted);
        }
        private int ConvertLandSettlers(int player,EntityDef soldier)
        {
            int converted=0;
            foreach(var unit in Entities)
            {
                if(!unit.Alive||unit.owner!=player||!unit.Worker||unit.def.waterborne)continue;
                float ratio=Mathf.Clamp01(unit.hp/MaxHp(unit));
                FlushGather(unit.id);unit.orders.Clear();InvalidateCommandPath(unit);pendingFineRecoveries.Remove(unit.id);
                unit.work=default;unit.fireAt=-1;unit.attackTarget=0;unit.hold=false;unit.forceMelee=false;unit.shielded=false;
                // The catalogue contract keeps population and physical radius
                // equal, so cargo, shelter and groups keep their existing IDs.
                unit.def=soldier;unit.hp=MaxHp(unit)*ratio;unit.status="Revolutionary";converted++;
                Emit("WorkerConverted",player,unit.id,soldier.id,1);
            }
            return converted;
        }
        private void CompleteCivilianRebuilding(int player,int town)
        {
            var p=P(player);if(p.politicalPhase!=PoliticalPhase.Revolutionary)throw new InvalidOperationException("Civilian rebuilding requires a revolution");
            p.politicalPhase=PoliticalPhase.CivilianRebuilt;p.civilianRebuiltAt=Time;
            Emit("CivilianRebuilt",player,town,"Settler sources restored; revolutionary soldiers and age IV commitment retained");
        }
        public bool RevolutionaryCanCollect(EntityState unit,EntityState resource)
            =>unit!=null&&unit.Alive&&unit.def.revolutionary&&resource!=null&&resource.Alive&&resource.owner==unit.owner&&
              (resource.def.id=="crate_food"||resource.def.id=="crate_wood"||resource.def.id=="crate_coin");

        private void DeliverBrazilReinforcements(PlayerState player,RewardJob reward,EntityState receiver,EntityDef volunteer)
        {
            int capacity=Mathf.Min(player.populationCap,Rules.populationLimit)-player.usedPopulation-player.reservedPopulation;
            int count=Mathf.Min(reward.count,capacity/volunteer.population);
            if(count<=0){reward.waiting="Brazilian reinforcements need housing";return;}
            // The reinforcement entitlement can be larger than the currently
            // clear space at a town. Deliver what fits and retain the rest.
            FindSpawnPositions(receiver,count,volunteer,out var positions);
            if(positions.Count==0){reward.waiting="Brazilian reinforcement landing blocked";return;}
            foreach(var point in positions)Spawn(volunteer.id,player.id,point);
            reward.count-=positions.Count;
            if(reward.count==0)player.rewards.Remove(reward);
            else reward.waiting="Remaining Brazilian reinforcements await room";
            Emit("BrazilReinforcementsArrived",player.id,receiver.id,volunteer.id,positions.Count);
        }

        private void TickPoliticalShipments(PlayerState player,float dt)
        {
            if(IsShipmentBlockaded(player.id))return;
            dt*=ShipmentTravelRate(player.id);
            var head=player.shipments[0];var card=Rules.Card(head.card);
            head.elapsed=Mathf.Min(card.travel,head.elapsed+dt);if(head.elapsed>=card.travel)Deliver(player,head,card);
            // A paid army arrival retains its place and still requires population
            // and an exit. During revolution, pure supplies behind that blocked
            // arrival may travel; otherwise full housing could prevent the very
            // crates needed to recover civilian construction. No token is refunded
            // and no resource is credited until its physical crate is collected.
            if(player.politicalPhase==PoliticalPhase.Empire||!player.shipments.Contains(head)||string.IsNullOrEmpty(card.unit)||
                head.elapsed<card.travel||string.IsNullOrEmpty(head.waiting))return;
            ShipmentJob supply=null;CardDef supplyCard=null;
            for(int i=1;i<player.shipments.Count;i++)
            {
                var candidate=Rules.Card(player.shipments[i].card);
                if(!string.IsNullOrEmpty(candidate.unit)||!string.IsNullOrEmpty(candidate.tech)||candidate.crates.food+candidate.crates.wood+candidate.crates.coin<=0)continue;
                supply=player.shipments[i];supplyCard=candidate;break;
            }
            if(supply==null)return;
            supply.elapsed=Mathf.Min(supplyCard.travel,supply.elapsed+dt);if(supply.elapsed>=supplyCard.travel)Deliver(player,supply,supplyCard);
        }
        private void TickPoliticalRewards(PlayerState player)
        {
            var head=player.rewards[0];DeliverReward(player,head);
            if((head.shipmentSource==MichoacanFishermen||head.technology==BerberaSeaport)&&
                player.rewards.Count>1&&ReferenceEquals(player.rewards[0],head))
            {DeliverReward(player,player.rewards[1]);return;}
            if(head.technology==NewOrderInfantryTechnology&&player.rewards.Count>1&&ReferenceEquals(player.rewards[0],head))
            {DeliverReward(player,player.rewards[1]);return;}
            if(UsesInfluence(player.civilization)&&player.rewards.Count>1&&ReferenceEquals(player.rewards[0],head))
            {
                bool BuilderOrTokens(RewardJob reward)=>reward.unit is MountainMonasteryBuilder or FulaniGoat or MoroccanBooks||
                    IsAllianceBuilder(reward.unit)||AllianceInfluenceReward(reward.technology)>0||
                    reward.technology is BerberaSeaport or HausaBritishCharter or BritishArmyResearch;
                var next=player.rewards[1];
                if(BuilderOrTokens(head)||BuilderOrTokens(next))DeliverReward(player,next);
            }
            if(player.politicalPhase==PoliticalPhase.Empire||!player.rewards.Contains(head)||string.IsNullOrEmpty(head.unit)||string.IsNullOrEmpty(head.waiting))return;
            RewardJob supply=null;
            for(int i=1;i<player.rewards.Count;i++)if(string.IsNullOrEmpty(player.rewards[i].unit)&&
                player.rewards[i].crates.food+player.rewards[i].crates.wood+player.rewards[i].crates.coin>0){supply=player.rewards[i];break;}
            if(supply!=null)DeliverReward(player,supply);
        }

        private static void ValidateRevolutionSnapshot(RuleCatalog rules,WorldSnapshot snapshot)
        {
            void Require(bool valid,string message){if(!valid)throw new ArgumentException("Invalid saved match: revolution "+message);}
            for(int player=0;player<snapshot.players.Length;player++)
            {
                var saved=snapshot.players[player];var p=saved.state;
                var rule=FindRevolution(rules,p.civilization,p.revolutionId);
                Require(Enum.IsDefined(typeof(PoliticalPhase),p.politicalPhase)&&SnapshotCodec.Finite(p.revolutionAt)&&SnapshotCodec.Finite(p.civilianRebuiltAt),"phase or clock");
                bool completed=p.politicalPhase!=PoliticalPhase.Empire;
                Require(completed?rule!=null&&snapshot.maxAge>RevolutionAge(rule)&&p.age==RevolutionAge(rule)&&
                    p.revolutionId==rule.id&&p.revolutionAt>=0&&p.revolutionAt<=snapshot.time:
                    string.IsNullOrEmpty(p.revolutionId)&&p.revolutionAt==0&&p.civilianRebuiltAt==0,"identity or age");
                bool rebuilt=p.politicalPhase==PoliticalPhase.CivilianRebuilt;
                Require(rebuilt?rule?.retainSettlers!=true&&Array.IndexOf(saved.technologies,CivilianRebuildingTechnology)>=0&&p.civilianRebuiltAt>=p.revolutionAt&&p.civilianRebuiltAt<=snapshot.time:
                    Array.IndexOf(saved.technologies,CivilianRebuildingTechnology)<0&&p.civilianRebuiltAt==0,"civilian rebuilding receipt");
                Require(DeckLibrary.Validate(rules,p.civilization,saved.deck)=="","opening deck");
                ValidateFederalStatehood(rules,saved,Require);
                ValidateMexicanRevoltSnapshot(rules,snapshot,saved,Require);
                Require(ValidTexasPoliticalState(saved),"Texas charter and technology receipts");
                Require(ValidCaliforniaPoliticalState(saved),"California charter and technology receipts");
                ValidateDanishPlayer(saved,Require);
                var sent=new HashSet<string>();foreach(string id in saved.sentCards)
                {
                    if(id!=null&&id.EndsWith(SecondShipmentSuffix,StringComparison.Ordinal))
                    {
                        string first=id.Substring(0,id.Length-SecondShipmentSuffix.Length);
                        Require(JapaneseDoubleShipment(p.civilization,rules.Card(first))&&Array.IndexOf(saved.sentCards,first)>=0&&sent.Add(id),"second shipment receipt");
                        continue;
                    }
                    var card=rules.Card(id);
                    Require(card!=null&&sent.Add(id)&&(card.revolutionOnly
                        ?completed&&Array.IndexOf(rule.cards,id)>=0
                        :Array.IndexOf(saved.deck,id)>=0||FederalCardUnlocked(p,card,saved.technologies)||PriorRegionalCard(rules,saved,card)),"card history");
                }
                var japanPending=new Dictionary<string,int>();
                foreach(var shipment in saved.shipments)
                {
                    Require(sent.Contains(shipment.card),"unpaid shipment");
                    if(!JapaneseDoubleShipment(p.civilization,rules.Card(shipment.card)))continue;
                    japanPending.TryGetValue(shipment.card,out int pending);
                    Require(pending==0||pending==1&&sent.Contains(shipment.card+SecondShipmentSuffix),"too many pending Japanese shipments");
                    japanPending[shipment.card]=pending+1;
                }
                // Brazil may retain one partially delivered conversion bonus.
                bool brazil=completed&&rule.id==BrazilRevolution;
                bool pendingBrazilReinforcement=false;
                foreach(var reward in saved.rewards)
                {
                    Require(reward!=null,"missing reward");
                    var unit=rules.Entity(reward.unit);
                    Require(EntityMatchesRevolution(unit,completed?rule.id:null),
                        "reinforcement belongs to selected route");
                    if(unit?.revolutionary!=true)continue;
                    Require(brazil&&!pendingBrazilReinforcement&&reward.unit==rule.unit&&reward.count>0&&
                        reward.count<=rules.populationLimit&&reward.crates.Equals(new Cost()),"direct revolutionary age reward");
                    pendingBrazilReinforcement=true;
                }
                int commitments=0,used=0,reserved=0,rebuilds=0,danishOrders=0;
                foreach(var entity in snapshot.entities)if(entity.state.owner==player)
                {
                    var def=rules.Entity(entity.definition);
                    if(def.id=="town"&&(brazil||completed&&rule.id==CaliforniaRevolt))
                    {
                        float interval=brazil?BrazilVolunteerSeconds:p.politicalPhase==PoliticalPhase.CivilianRebuilt?CaliforniaSettlerSeconds:0;
                        Require(SnapshotCodec.Finite(entity.state.autoRecruitElapsed)&&entity.state.autoRecruitElapsed>=0&&
                            entity.state.autoRecruitElapsed<=interval,"revolutionary recruitment clock");
                    }
                    if(entity.state.Alive)
                    {
                        if(def.kind==EntityKind.Unit)used+=PopulationCost(def,saved.technologies);
                        Require(!def.revolutionary||completed&&(def.id!=BrazilVolunteer||brazil),"soldier without completed revolution");
                        Require(EntityMatchesRevolution(def,completed?rule.id:null),
                            "entity belongs to selected route");
                        if(def.revolutionary)foreach(var order in entity.orders)
                            Require(order.kind!=OrderKind.Build&&order.kind!=OrderKind.Repair&&order.kind!=OrderKind.Manufacture,"infantry cannot perform civilian work");
                        Require(p.politicalPhase!=PoliticalPhase.Revolutionary||rule.retainSettlers||
                            (def.tags&Tags.Villager)==0||def.waterborne||rule.id==CaliforniaRevolt&&def.id=="villager","civilian in military phase");
                    }
                    foreach(var job in entity.queue)
                    {
                        reserved+=job.population;
                        if(job.kind==DanishRequisitionJob)danishOrders++;
                        if(job.kind=="Train"||job.kind=="Gift")
                        {
                            var output=rules.Entity(job.item);
                            Require(output?.revolutionary!=true||job.kind=="Train"&&
                                (entity.definition=="town"&&TrainablePolishLevy(output.id)||TexasInfantry(output.id)&&
                                    ValidTexasTraining(rules,saved,entity.definition,job)||output.id==Californio&&
                                    ValidCalifornioTraining(rules,saved,entity.definition,job)),"direct revolutionary production");
                            Require(EntityMatchesRevolution(output,completed?rule.id:null),
                                "production belongs to selected route");
                        }
                        if(job.kind is "Age" or "Revolution" or RegionalRevoltJob)commitments++;
                        if(job.kind=="Age")Require(!completed,"age after revolution");
                        if(job.kind=="Revolution")
                        {
                            var queued=FindRevolution(rules,p.civilization,job.item);
                            Require(entity.state.Alive&&entity.state.Complete&&entity.definition=="town"&&!completed&&
                                queued!=null&&p.age==RevolutionAge(queued)&&snapshot.maxAge>p.age&&
                                (!IsMexicanIndustrialRevolt(queued.id)||string.IsNullOrEmpty(p.regionalRevolt))&&
                                job.duration==queued.time&&job.count==1&&job.population==0&&job.paid.Equals(queued.cost)&&
                                job.elapsed<=job.duration,"queued commitment");
                        }
                        if(job.kind=="Research"&&job.item==CivilianRebuildingTechnology)
                        {
                            rebuilds++;var tech=rules.Tech(CivilianRebuildingTechnology);
                            Require(entity.state.Alive&&entity.state.Complete&&entity.definition==tech.building&&p.politicalPhase==PoliticalPhase.Revolutionary&&!rule.retainSettlers&&!IsMexicanIndustrialRevolt(rule.id)&&
                                job.duration==tech.time&&job.count==1&&job.population==0&&job.paid.food==tech.cost.food&&job.paid.wood==tech.cost.wood&&job.paid.coin==tech.cost.coin&&job.elapsed<=job.duration,"rebuilding queue");
                        }
                    }
                }
                Require(commitments<=1,"duplicate commitment");
                Require(rebuilds<=1,"duplicate civilian rebuilding");
                Require(danishOrders<=1,"duplicate Danish supplies");
                if(completed)
                {
                    Require(p.usedPopulation>=0&&p.reservedPopulation>=0,"negative population");
                    foreach(var ally in snapshot.neutralAllies??Array.Empty<NeutralAllianceState>())if(ally.owner==player)
                        foreach(var job in ally.jobs)reserved+=job.population;
                    Require(p.usedPopulation==used&&p.reservedPopulation==reserved,"population accounting");
                }
            }
        }
    }
}
