using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string ExpeditionRushMode="expedition_rush";
        public const string ExpeditionRushName="Expedition Rush";
        public const string FieldWorksWagon="field_works_wagon";

        public bool ExpeditionRushActive=>MapObjective.mode==ExpeditionRushMode;
        public float ShipmentTravelRate(int player)=>ConsulateShipmentRate(player)*(ExpeditionRushActive?1.5f:1);
        public string FieldWorksDefense(int player)=>FieldWorksDefenseFor(P(player)?.civilization);
        private static string FieldWorksDefenseFor(string civilization)=>civilization==Russian?Blockhouse:"tower";
        public bool IsFieldWorksBuilding(int player,string building)=>building=="market"||building==FieldWorksDefense(player);

        private string ExpeditionOpeningReason()
        {
            if(HasScenario)return "Expedition Rush is available on standard maps";
            if(Array.Exists(Players,p=>p.shipments.Count!=0||p.shipsSent!=0))
                return "Choose Expedition Rush before sending any shipments";
            return TryFieldWorksStarts(out _)?"":"No clear Field Works Wagon start for each player";
        }

        private bool TryFieldWorksStarts(out Vector2[] starts)
        {
            starts=new Vector2[Players.Length];
            var wagon=Rules.Entity(FieldWorksWagon);
            if(wagon==null||wagon.kind!=EntityKind.Unit||wagon.waterborne)return false;
            for(int player=0;player<starts.Length;player++)
            {
                var town=ObjectiveTown(player);
                if(town==null||!FindSpawnPositions(town,1,wagon.radius,out var exits,null,0,sameDryLand:true))return false;
                starts[player]=exits[0];
            }
            return true;
        }

        private void ApplyExpeditionOpening(Vector2[] starts)
        {
            foreach(var player in Players)
            {
                Cost age=MaxAge>=2?AgeCommitmentCost(player.id,2):new Cost();
                var old=player.resources;
                player.resources=new Cost(
                    Mathf.Max(old.food,age.food+100),
                    Mathf.Max(old.wood,age.wood+150),
                    Mathf.Max(old.coin,age.coin));
                var wagon=Spawn(FieldWorksWagon,player.id,starts[player.id]);
                Emit("FieldWorksOpeningWagon",player.id,wagon.id,"Opening Field Works Wagon and supplies");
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
            string reason=CanBuild(player,building,point,costCovered:true,fieldWorks:true);
            if(reason!="")return reason;
            return WagonSiteReservationReason(player,point,wagonId,building,
                building=="market"?OrderKind.DeployFieldMarket:OrderKind.DeployFieldDefense);
        }
    }
}
