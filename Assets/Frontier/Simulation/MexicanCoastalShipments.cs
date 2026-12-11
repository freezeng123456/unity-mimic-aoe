using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string DockWagon="dock_wagon";
        public const string GulfOfMexico="mx_team_gulf_of_mexico";
        public const string MichoacanAge="mx_michoacan_2";
        public const string MichoacanState="mx_state_michoacan";
        public const string MichoacanFishermen="mx_michoacan_fishermen";
        public const string MichoacanCollege="mx_colegio_de_san_nicolas";
        public const string MichoacanCollegeTech="mx_colegio_sight";
        public const float GulfSurveySeconds=12, MichoacanSurveySeconds=20;
        public const int MichoacanFleetCap=24;
        private const int FishingBoatBatch=4;

        public string DockWagonDeploymentReason(int player,Vector2 point,int wagonId)
        {
            var wagon=Get(wagonId);
            if(wagon?.def.id!=DockWagon||wagon.owner!=player||!CanConstruct(wagon,"dock"))
                return "Select your available Dock Wagon";
            string reason=CanBuild(player,"dock",point,true,earlyDock:true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,wagonId,"dock",OrderKind.DeployDock);
        }

        public int MichoacanBoatCount(int player,ShipmentJob shipment=null)=>
            shipment?.quotedUnits??(1+Mathf.Clamp(P(player)?.shipsSent??0,0,MichoacanFleetCap-1));

        private void CompleteMexicanCoastalShipment(PlayerState player,CardDef card,ShipmentJob receipt)
        {
            if(card.id==MichoacanFishermen)
            {
                player.rewards.Add(new RewardJob{unit="fishing_boat",count=MichoacanBoatCount(player.id,receipt),
                    shipmentSource=MichoacanFishermen,shipmentSender=player.id});
                return;
            }
            if(card.id==MichoacanCollege)
            {
                AwardXp(player.id,500,0,"Colegio de San Nicolas");
                player.michoacanSurveyUntil=Time+MichoacanSurveySeconds;
                RefreshWorldVisibility();
                Emit("MichoacanSurvey",player.id,0,"Enemy positions charted",MichoacanSurveySeconds);
                return;
            }
            if(card.id!=GulfOfMexico)return;
            player.gulfSurveyUntil=Time+GulfSurveySeconds;
            foreach(var ally in Players)
                if(ally.id!=player.id&&AreAllies(player.id,ally.id)&&IsPlayerActive(ally.id))
                    ally.rewards.Add(new RewardJob{unit=DockWagon,count=1,shipmentSource=GulfOfMexico,shipmentSender=player.id});
            RefreshWorldVisibility();
            Emit("GulfSurvey",player.id,0,"Team water survey",GulfSurveySeconds);
        }

        private void RevealMexicanSurveys(int source)
        {
            var player=Players[source];
            bool gulf=player.gulfSurveyUntil>Time,college=player.michoacanSurveyUntil>Time;
            if(!gulf&&!college)return;
            foreach(var entity in Entities)
            {
                if(!entity.Alive||entity.garrisonedIn!=0)continue;
                bool water=gulf&&(entity.def.id is "fish" or HumpbackWhale or "dock"||
                    entity.def.waterborne&&entity.def.kind==EntityKind.Unit);
                bool enemy=college&&entity.def.kind==EntityKind.Unit&&AreEnemies(source,entity.owner);
                if(water||enemy)Fog.Reveal(source,entity.position,3);
            }
        }

        private float MichoacanVisionBonus(EntityState entity)=>
            P(entity.owner)?.technologies.Contains(MichoacanCollegeTech)==true?
                entity.def.kind==EntityKind.Unit?4:entity.def.kind==EntityKind.Building&&!IsPalisade(entity.def.id)?8:0:0;

        private bool DeliverCoastalReward(PlayerState player,RewardJob reward)
        {
            bool berbera=reward.technology==BerberaSeaport;
            if(reward.shipmentSource==GulfOfMexico||berbera&&reward.unit==DockWagon)
            {
                var receiver=FindReceiver(player.id);
                if(receiver==null){reward.waiting="Dock Wagon needs a completed land receiver";return true;}
                var wagon=Rules.Entity(DockWagon);
                if(!FindSpawnPositions(receiver,1,wagon.radius,out var sites,null,0,sameDryLand:true))
                {reward.waiting="Dock Wagon needs a clear exit";return true;}
                var delivered=Spawn(DockWagon,player.id,sites[0]);
                player.rewards.Remove(reward);
                Emit(berbera?"BerberaDockWagonArrived":"GulfDockWagonArrived",player.id,receiver.id,
                    berbera?"Berbera Dock Wagon":"Team Dock Wagon",1,delivered.id);
                return true;
            }
            if(reward.shipmentSource!=MichoacanFishermen&&!(berbera&&reward.unit=="fishing_boat"))return false;
            var boat=Rules.Entity("fishing_boat");
            var harbor=FindNavalReceiver(player.id);
            if(harbor==null){reward.waiting="Fishing boats need a completed harbor";return true;}
            int room=Mathf.Min(player.populationCap,Rules.populationLimit)-player.usedPopulation-player.reservedPopulation;
            int size=Mathf.Min(FishingBoatBatch,reward.count,room/Mathf.Max(1,PopulationCost(player.id,boat)));
            if(size<=0){reward.waiting="Fishing boats need population capacity";return true;}
            for(int count=size;count>0;count--)
            {
                System.Collections.Generic.List<Vector2> berths=null;
                var available=Entities.Find(site=>site.Alive&&site.Complete&&site.owner==player.id&&site.def.id=="dock"&&
                    FindSpawnPositions(site,count,boat,out berths));
                if(available==null)continue;
                var launched=new System.Collections.Generic.List<EntityState>(count);
                foreach(var point in berths)launched.Add(Spawn(boat.id,player.id,point));
                AssignProducerRally(available,launched);
                reward.count-=count;
                if(reward.count==0)player.rewards.Remove(reward);
                else reward.waiting=reward.count+" fishing boats awaiting launch";
                Emit(berbera?"BerberaBoatsArrived":"MichoacanBoatsArrived",player.id,available.id,
                    berbera?"Berbera fishing boats launched":"Michoacán fishing boats launched",count);
                return true;
            }
            reward.waiting="Fishing boats need a clear berth";
            return true;
        }

        private static bool ValidCoastalSurvey(PlayerSnapshot player,float until,float time,float duration,string card)=>
            SnapshotCodec.Finite(until)&&until>=0&&until<=time+duration+.001f&&
            (until==0||player.state.civilization==Mexico&&PoliticalCardDelivered(player,card));

        private static bool ValidMexicanCoastalReward(WorldSnapshot snapshot,int recipient,RewardJob reward)
        {
            int sender=reward.shipmentSender;
            if(sender<0||sender>=snapshot.players.Length||reward.count<=0||!reward.crates.Equals(default(Cost))||
                !string.IsNullOrEmpty(reward.technology))return false;
            var source=snapshot.players[sender];
            if(source.state.civilization!=Mexico||!PoliticalCardDelivered(source,reward.shipmentSource))return false;
            return reward.shipmentSource switch
            {
                GulfOfMexico=>sender!=recipient&&snapshot.players[recipient].state.team==source.state.team&&
                    reward.unit==DockWagon&&reward.count==1,
                MichoacanFishermen=>sender==recipient&&reward.unit=="fishing_boat"&&
                    reward.count<=Math.Min(MichoacanFleetCap,source.state.shipsSent)&&
                    Array.IndexOf(source.technologies,MichoacanState)>=0,
                _=>false
            };
        }

        internal static bool RemoveMexicanCoastalRules(RuleCatalog rules)
        {
            if(rules.Entity(DockWagon)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=DockWagon);
            rules.cards=Array.FindAll(rules.cards,card=>card.id is not (GulfOfMexico or MichoacanFishermen or MichoacanCollege));
            rules.techs=Array.FindAll(rules.techs,technology=>technology.id is not (MichoacanState or MichoacanCollegeTech));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.id!=MichoacanAge);
            return true;
        }
    }
}
