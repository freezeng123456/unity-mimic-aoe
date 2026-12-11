using System;
using UnityEngine;
namespace Frontier
{
    public partial class World
    {
        public Cost EntityCost(int player,EntityDef definition)
        {
            var civ=Rules.Civ(Players[player].civilization);
            if(civ.id==Russian&&definition.id=="villager")return RussianSettlerCost;
            if(definition.id=="villager"&&HasTexasRevolt(player))return TexasSettlerCost;
            if((definition.tags&Tags.Villager)!=0&&civ.coinVillager)return new Cost(0,0,100);
            if(IndependenceActive&&definition.id=="factory")return IndependenceFactoryCost*(civ.id=="coast"?.6f:1);
            var cost=definition.id=="house"?civ.houseCost:definition.cost;
            return definition.kind==EntityKind.Building&&ActiveConsulateRelation(player)==Portuguese?cost*.85f:cost;
        }
        private static readonly System.Collections.Generic.Dictionary<string,(string building,Cost cost)> IndependenceResearch =
            new System.Collections.Generic.Dictionary<string,(string,Cost)>
            {
                ["coast_foundry_sawmills"]=("factory",new Cost(0,150,100)),
                ["river_clearing_houses"]=("bank",new Cost(0,100,175)),
                ["france_cavalry_school"]=("stable",new Cost(100,0,125)),
                ["ottoman_spahi_horses"]=(IndependenceFort,new Cost(125,0,175)),
                ["portuguese_cassador_drill"]=(IndependenceFort,new Cost(0,125,125)),
                ["spanish_caballeros"]=("stable",new Cost(150,0,175)),
                ["german_germantown_farmers"]=("farm",new Cost(150,150,0)),
                ["swedish_engelsberg"]=("market",new Cost(0,150,125)),
                ["wayfarer_customs_agreements"]=("waystation",new Cost(0,150,100)),
                ["highland_workshop_shifts"]=("workshop",new Cost(0,125,150)),
            };
        public string ResearchBuilding(TechDef technology)
            =>IndependenceActive&&IndependenceResearch.TryGetValue(technology.id,out var rule)?rule.building:technology.building;
        public Cost ResearchCost(TechDef technology,int player=-1)
            =>IsCapitolIntelligence(technology.id)?CapitolIntelligenceCost(technology.id,CapitolEnemyUnitCount(player)):
                IndependenceActive&&IndependenceResearch.TryGetValue(technology.id,out var rule)?rule.cost:
                SpanishTercioResearch(Rules,P(player)?.civilization,technology.id)?SpanishTercioCost(P(player).technologies):
                MosqueResearchCost(technology,P(player)?.technologies.Contains(MosqueConstructionTechnology)==true);
        public int CountingHouseLimit(int player)
        {
            int limit=Rules.Civ(Players[player].civilization).bankLimit;
            foreach(var id in Players[player].technologies){var t=Rules.Tech(id);if(t!=null)limit+=t.bankLimit;}
            return limit;
        }
        public float CountingHouseRate(int player)
        {
            float factor=1;foreach(var id in Players[player].technologies){var t=Rules.Tech(id);if(t!=null)factor+=t.bankIncome;}
            return Rules.Civ(Players[player].civilization).bankRate*factor;
        }
        public EntityDef WorkerDefinition(int player)
        {
            var id=Rules.Civ(Players[player].civilization).workerUnit;
            return Rules.Entity(string.IsNullOrEmpty(id)?"villager":id);
        }
        public int UnitAge(int player,EntityDef definition)
            => UnitAge(Rules,Players[player].civilization,definition);

        private static int UnitAge(RuleCatalog rules,string civilization,EntityDef definition)
        {
            var overrides=rules.Civ(civilization).unitAges;
            if(overrides!=null)foreach(var item in overrides)if(item.unit==definition.id)return item.age;
            return definition.age;
        }

        public int MinimumTrainingAge(int player,EntityDef unit,string producer)
        {
            var state=P(player);
            if(state==null)return int.MaxValue;
            if(HasCaliforniaRevolt(player)&&producer==MexicanHacienda&&unit?.id is "villager" or BeefCattle)return 4;
            if(IsContractTroop(unit?.id)&&!IsContractTrainingOffer(player,producer,unit.id))return int.MaxValue;
            return MinimumTrainingAge(Rules,state.civilization,state.technologies,unit,producer,IndependenceActive);
        }

        private static int MinimumTrainingAge(RuleCatalog rules,string civilization,System.Collections.Generic.ICollection<string> technologies,
            EntityDef unit,string producer,bool independence=false)
        {
            if(unit==null||unit.kind!=EntityKind.Unit||string.IsNullOrEmpty(producer))return int.MaxValue;
            if(CaliforniaCapitolTrainable(unit.id))
                return civilization==Mexico&&producer==CaliforniaCapitol&&
                    (technologies.Contains(CaliforniaStatehoodPermit)||technologies.Contains(TexasStatehoodPermit))?4:int.MaxValue;
            if(unit.id=="frigate"&&civilization==Hausa&&rules.Tech(HausaBritishCharter)!=null)return int.MaxValue;
            if(unit.id==Californio)return civilization==Mexico&&CalifornioProducer(producer)?unit.age:int.MaxValue;
            if(TexasInfantry(unit.id))return civilization==Mexico&&TexasInfantryProducer(unit.id,producer)?unit.age:int.MaxValue;
            if(civilization==Mexico&&unit.id==Galleon&&producer=="dock")return int.MaxValue;
            if(unit.id==IncaCourier)return civilization==Inca&&producer is "town" or IncaTambo?2:int.MaxValue;
            if(civilization==Inca&&producer==IncaRidgeCitadel&&unit.id is IncaGuard or IncaBowman or IncaSlinger or IncaRavineRunner or IncaCordThrower or IncaMaulguard)return 3;
            if(civilization=="coast"&&producer=="barracks"&&unit.id=="longbow"&&
                (technologies.Contains(QueensRangersTechnology)||technologies.Contains(BritishRangersTechnology)))return int.MaxValue;
            if(IsBannerProducer(producer))return int.MaxValue;
            if(producer==Daimyo)
                return civilization==Japanese&&DaimyoCanTrain(unit)?Math.Max(3,UnitAge(rules,civilization,unit)):int.MaxValue;
            if(producer==Atakebune)
                return civilization==Japanese&&AtakebuneCanTrain(unit)?Math.Max(3,UnitAge(rules,civilization,unit)):int.MaxValue;
            if(producer==TexasSteamer)
                return civilization==Mexico&&TrainingTransportCanTrain(civilization,unit)
                    ?Math.Max(4,MinimumTrainingAge(rules,civilization,technologies,unit,unit.producer,independence))
                    :int.MaxValue;
            if(producer==AmericanSteamer)
                return civilization==UnitedStates&&unit.id is AmericanRegular or AmericanRifleman or AmericanDragoon
                    ?Math.Max(3,UnitAge(rules,civilization,unit)):int.MaxValue;
            if(IsTrainingTransport(producer))
                return producer==TrainingTransportFor(civilization)&&TrainingTransportCanTrain(civilization,unit)
                    ?Math.Max(2,MinimumTrainingAge(rules,civilization,technologies,unit,unit.producer,independence))
                    :int.MaxValue;
            if(producer==AgraFort)
                return civilization==Indian&&unit.civilization==Indian&&(unit.producer is "barracks" or Caravanserai)&&!IsIndianWarElephant(unit.id)
                    ?Math.Max(2,UnitAge(rules,civilization,unit)):int.MaxValue;
            if(producer==IndependenceFort)
            {
                if(!independence)return int.MaxValue;
                if(civilization=="coast"&&unit.id=="longbow"||civilization=="river"&&unit.id=="carabineer"||
                    civilization=="france"&&unit.id=="cuirassier"||civilization==Portuguese&&(unit.id=="cassador"||unit.id=="cannon")||
                    civilization==Spanish&&(unit.id=="rodelero"||unit.id=="lancer")||
                    civilization==German&&(unit.id==Uhlan||unit.id=="doppelsoldner")||
                    civilization==Swedish&&(unit.id=="carolean"||unit.id=="leather_cannon")||
                    civilization==Russian&&(unit.id=="cossack"||unit.id=="oprichnik"))return 3;
                return civilization=="ottoman"&&unit.id=="spahi"?4:int.MaxValue;
            }
            if(unit.id==LeviedGunner&&UsesInfluence(civilization)&&ContractHouseFor(civilization)==producer)return unit.age;
            bool baseProduction=IsContractTroop(unit.id)?
                !IsCharteredCompany(unit.id)&&ContractProducer(civilization,unit.id)==producer:unit.producer==producer;
            int minimum=baseProduction?UnitAge(rules,civilization,unit):int.MaxValue;
            foreach(var charter in rules.productionCharters??Array.Empty<ProductionCharterDef>())
            {
                if(charter==null||charter.unit!=unit.id||charter.producer!=producer||charter.age<2||charter.age>=minimum||
                    !technologies.Contains(charter.technology))continue;
                var technology=rules.Tech(charter.technology);
                if(technology!=null&&technology.civilization==civilization&&technology.age<=charter.age)minimum=charter.age;
            }
            return minimum;
        }
        public int WorkerLimit(int player)
        {
            int limit=Rules.Civ(Players[player].civilization).villagerLimit;
            foreach(var id in Players[player].technologies)limit+=Rules.Tech(id)?.villagerLimit??0;
            return Mathf.Clamp(limit,0,Rules.populationLimit);
        }
        public int UnitLimit(int player,EntityDef definition)
        {
            if(definition.id==BeefCattle&&HasCaliforniaRevolt(player))return CaliforniaCattleLimit;
            if(definition.id==IncaCourier)return IncaCourierLimit(Players[player].age);
            if(definition.id==IncaRaft)
                return definition.trainingLimit+(P(player)?.technologies.Contains(IncaReedWeave)==true?IncaReedWeaveExtraRafts:0);
            if((definition.tags&Tags.Villager)!=0)
                return definition.trainingLimit>0?Math.Min(WorkerLimit(player),definition.trainingLimit):WorkerLimit(player);
            if(definition.id=="native_scout")return 4;
            if(definition.id=="envoy")
            {
                // Project balance curve by actual current age: I/II/III/IV/V.
                switch(Players[player].age){case 1:return 3;case 2:return 5;case 3:return 8;case 4:return 13;default:return 18;}
            }
            return definition.trainingLimit>0?definition.trainingLimit:int.MaxValue;
        }
        public int WorkerCountIncludingProduction(int player)
        {
            int count=0;foreach(var entity in Entities)
            {
                if(!entity.Alive||entity.owner!=player)continue;
                if(entity.Worker)count++;
                foreach(var job in entity.queue)
                    if(job.kind=="Train"&&(Rules.Entity(job.item).tags&Tags.Villager)!=0||
                        job.kind=="Research"&&job.item==IncaTerraceFestival)count+=job.count;
            }
            return count;
        }
        public int UnitCountIncludingProduction(int player,string id)
        {
            int count=0;foreach(var e in Entities)
            {
                if(!e.Alive||e.owner!=player)continue;
                if(e.def.id==id)count++;
                foreach(var job in e.queue)
                {
                    if(job.kind=="Train"&&job.item==id)count+=job.count;
                    else if(job.kind==BannerArmyJob)
                        foreach(var member in GetBannerArmy(job.item).units)if(member.unit==id)count+=member.count;
                }
            }
            return count;
        }
        public string UnitLimitReason(int player,EntityDef definition,int count)
            =>UnitLimitReason(player,definition,count,null);

        private string UnitLimitReason(int player,EntityDef definition,int count,ShipmentJob arriving)
        {
            if(definition.id==IncaCourier)return IncaCourierLimitReason(player,count);
            if((definition.tags&Tags.Villager)!=0)
            {
                int workers=WorkerLimit(player);
                if(WorkerCountIncludingProduction(player)+count>workers)return definition.name+" limit reached ("+workers+")";
                if(definition.trainingLimit<=0)return "";
            }
            if(definition.id==HausaArsenalWagon&&UnitCountIncludingProduction(player,HausaArsenal)>0)
                return "Only one active Arsenal or Arsenal Wagon";
            if(definition.id==HausaBritishFrigate&&UnitCountIncludingProduction(player,"frigate")>0||
                definition.id=="frigate"&&UnitCountIncludingProduction(player,HausaBritishFrigate)>0)
                return "Frigate limit reached (1)";
            if(definition.id==MoroccanMosqueWagon&&UnitCountIncludingProduction(player,HausaMosque)>0)
                return "Only one active Mosque or Mosque Wagon";
            if(definition.id==BerberSaltCamel&&UnitCountIncludingProduction(player,BerberSaltMine)>0)
                return "Only one active Salt Camel or Salt Mine";
            if(definition.id==CaliforniaOutpostWagon)
                return UnitCountIncludingProduction(player,"tower")+UnitCountIncludingProduction(player,definition.id)+count>CaliforniaOutpostLimit
                    ?"Watchtower and wagon limit reached ("+CaliforniaOutpostLimit+")":"";
            int limit=UnitLimit(player,definition);
            if(definition.id==KingdomBuilder)
                foreach(var reward in Players[player].rewards)
                    if(reward.technology==BanzaBakwai)count+=reward.count;
            if(IsEdibleLivestock(definition.id))count+=PendingLivestockCount(player,definition.id,arriving);
            if(definition.id==IncaRaft)count+=IncaRaftsInTransit(player,arriving);
            if(IsTrainingTransport(definition.id))count+=TrainingShipsInTransit(player,definition.id,arriving);
            if(IsIronclad(definition.id)||definition.id==FederalSloop)count+=NavalHullsInTransit(player,definition.id,arriving);
            return UnitCountIncludingProduction(player,definition.id)+count>limit?definition.name+" limit reached ("+limit+")":"";
        }
        public static bool Sustainable(EntityState resource)=>resource!=null&&
            (resource.def.id==HumpbackWhale||resource.def.kind==EntityKind.Building&&resource.def.resource!=ResourceKind.None);
        public Cost AgeCommitmentCost(int player,int age)=>
            SpanishTrastamaraCost(AgeCommitmentCost(Rules,P(player),age),SpanishTrastamaraQuote(player,age));

        static Cost AgeCommitmentCost(RuleCatalog rules,PlayerState player,int age)
        {
            if(RegionalRevolt(rules,player?.regionalRevolt) is RegionalRevoltDef route&&age==route.age+1)
                return route.returnCost;
            var cost=rules.Age(age)?.cost??new Cost();
            return player?.civilization==Denmark?cost*.90f:cost;
        }

        public string AgeReason(int player,EntityState town)
        {
            if(town==null||!town.Alive||town.owner!=player||town.def.id!="town"||!town.Complete)return "Select a completed town center";
            var p=Players[player];if(p.age>=MaxAge)return "Maximum era reached";
            if(p.politicalPhase!=PoliticalPhase.Empire)return "Revolution permanently retains age "+(p.age==3?"III":"IV");
            bool wonder=UsesWonderAges(player);
            if(!wonder&&town.queue.Count>=6)return "Production queue full";
            if(PoliticalCommitmentQueued(player))return wonder?"Finish or cancel your current age wonder":"Age advancement or revolution already queued";
            var next=Rules.Age(p.age+1);if(next==null)return "Age undefined";
            var cost=AgeCommitmentCost(player,next.age);
            return CanAfford(player,cost)?"":"Need "+cost;
        }
    }
}
