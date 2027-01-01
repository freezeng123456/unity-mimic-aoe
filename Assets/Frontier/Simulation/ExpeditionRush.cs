using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string ExpeditionRushMode="expedition_rush";
        public const string ExpeditionRushName="Expedition Rush";
        public const string FieldWorksWagon="field_works_wagon";

        public bool ExpeditionRushActive=>MapObjective.mode==ExpeditionRushMode;
        public float ShipmentTravelRate(int player)
        {
            float rate=ConsulateShipmentRate(player)*(ExpeditionRushActive?1.5f:1);
            if(P(player)?.technologies.Contains(RelayCouriers)==true&&LandShipmentRelay(player)!=null)
                rate*=1.25f;
            return rate;
        }
        public string FieldWorksDefense(int player)=>FieldWorksDefenseFor(P(player)?.civilization);
        private static string FieldWorksDefenseFor(string civilization)=>civilization==Russian?Blockhouse:"tower";
        // Stored in deployment orders as one-based indexes. Append new projects at the end.
        private static readonly string[] FieldWorksProjects=
        {
            "barracks","stable","foundry","dock","farm","estate","church","mosque",
            WarAcademy,ChineseCastle,JapaneseCastle,Caravanserai,LakotaWarHut,LakotaCorral,
            AztecCausewayLodge,AztecSiegeHouse,HaudLodge,HaudYard,IncaLodge,IncaYard,
            "waystation","workshop","italian_loggia","malta_relief_hall"
        };

        public bool IsFieldWorksBuilding(int player,string building)=>P(player)!=null&&
            IsFieldWorksProject(Rules,P(player).civilization,building);

        private static bool IsFieldWorksProject(RuleCatalog rules,string civilization,string building)
            =>(building=="market"||building==FieldWorksDefenseFor(civilization)||Array.IndexOf(FieldWorksProjects,building)>=0)&&
                DeckLibrary.EntityAllowed(rules,civilization,building);

        public int FieldWorksAge(int player,EntityDef definition)=>FieldWorksAge(Rules,P(player).civilization,definition);
        private static int FieldWorksAge(RuleCatalog rules,string civilization,EntityDef definition)
            =>Mathf.Max(1,UnitAge(rules,civilization,definition)-1);

        internal static bool IsFieldWorksOrder(OrderKind kind)
            =>kind is OrderKind.DeployFieldDefense or OrderKind.DeployFieldMarket or OrderKind.DeployFieldWorks;

        internal static string FieldWorksProject(string civilization,OrderKind kind,int index)=>kind switch
        {
            OrderKind.DeployFieldDefense when index==0=>FieldWorksDefenseFor(civilization),
            OrderKind.DeployFieldMarket when index==0=>"market",
            OrderKind.DeployFieldWorks when index>0&&index<=FieldWorksProjects.Length=>FieldWorksProjects[index-1],
            _=>null
        };

        private static (int workers,Cost reserves) ExpeditionOpeningFor(string civilization)=>civilization switch
        {
            "france"=>(3,new Cost(220,200,100)),
            "ottoman"=>(3,new Cost(100,330,100)),
            "coast" or "usa"=>(5,new Cost(250,250,100)),
            "river"=>(5,new Cost(100,175,375)),
            German=>(2,new Cost(200,200,275)),
            Portuguese=>(5,new Cost(180,225,100)),
            Russian=>(6,new Cost(350,200,100)),
            Japanese=>(5,new Cost(200,225,100)),
            Chinese=>(5,new Cost(180,275,100)),
            Indian=>(4,new Cost(125,325,100)),
            Hausa=>(2,new Cost(125,350,100)),
            Ethiopian=>(4,new Cost(150,175,150)),
            "swedish" or "denmark"=>(4,new Cost(200,275,100)),
            Inca or Haudenosaunee or Lakota=>(5,new Cost(250,175,100)),
            _=>(4,new Cost(200,225,100))
        };

        private string ExpeditionOpeningReason()
        {
            if(HasScenario)return "Expedition Rush is available on standard maps";
            if(Array.Exists(Players,p=>p.shipments.Count!=0||p.shipsSent!=0))
                return "Choose Expedition Rush before sending any shipments";
            return TryFieldWorksStarts(out _)?"":"No clear Expedition Rush opening for each player";
        }

        private bool TryFieldWorksStarts(out (Vector2 wagon,List<Vector2> workers)[] starts)
        {
            starts=new (Vector2,List<Vector2>)[Players.Length];
            var wagon=Rules.Entity(FieldWorksWagon);
            if(wagon==null||wagon.kind!=EntityKind.Unit||wagon.waterborne)return false;
            for(int player=0;player<starts.Length;player++)
            {
                var town=ObjectiveTown(player);
                var worker=OpeningWorkerDefinition(player);
                if(town==null||worker==null||!FindSpawnPositions(town,1,wagon.radius,out var exits,null,0,sameDryLand:true))return false;
                var state=Players[player];
                int room=Mathf.Max(0,Mathf.Min(state.populationCap,Rules.populationLimit)-state.usedPopulation-state.reservedPopulation);
                int count=Mathf.Min(ExpeditionOpeningFor(state.civilization).workers,room/Mathf.Max(1,PopulationCost(player,worker)));
                if(!FindSpawnPositions(town,count,worker.radius,out var workers,exits,wagon.radius,sameDryLand:true))return false;
                starts[player]=(exits[0],workers);
            }
            return true;
        }

        private void ApplyExpeditionOpening((Vector2 wagon,List<Vector2> workers)[] starts)
        {
            foreach(var player in Players)
            {
                Cost age=MaxAge>=2?AgeCommitmentCost(player.id,2):new Cost();
                var reserved=ExpeditionOpeningFor(player.civilization).reserves;
                var old=player.resources;
                player.resources=new Cost(
                    Mathf.Max(old.food,age.food+reserved.food),
                    Mathf.Max(old.wood,age.wood+reserved.wood),
                    Mathf.Max(old.coin,age.coin+reserved.coin));
                var start=starts[player.id];
                var wagon=Spawn(FieldWorksWagon,player.id,start.wagon);
                var worker=OpeningWorkerDefinition(player.id);
                foreach(var point in start.workers)Spawn(worker.id,player.id,point);
                Emit("FieldWorksOpeningWagon",player.id,wagon.id,"Opening Field Works Wagon and supplies",start.workers.Count);
            }
            RefreshWorldVisibility();
        }

        private void GrantExpeditionAgeReward(PlayerState player,EntityState site,int previousAge)
        {
            player.rewards.Add(new RewardJob{unit=FieldWorksWagon,count=1});
            if(previousAge!=1||player.age!=2)return;
            player.shipmentTokens++;
            Emit("ShipmentEarned",player.id,site.id,"Expedition Rush Commerce shipment opportunity");
        }

        public string FieldWorksDeploymentReason(int player,Vector2 point,int wagonId,string building)
        {
            var wagon=Get(wagonId);
            if(!ExpeditionRushActive||!IsFieldWorksBuilding(player,building)||
                wagon?.def.id!=FieldWorksWagon||wagon.owner!=player||!CanConstruct(wagon,building))
                return "Select your available Field Works Wagon";
            var definition=Rules.Entity(building);
            int age=FieldWorksAge(player,definition);
            if(P(player).age<age)return "Requires age "+age;
            string reason=CanBuild(player,building,point,costCovered:true,fieldWorks:true);
            if(reason!="")return reason;
            return WagonSiteReservationReason(player,point,wagonId,building,
                OrderKind.DeployFieldWorks);
        }
    }
}
