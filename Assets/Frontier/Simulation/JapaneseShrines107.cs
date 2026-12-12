using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Japanese="japanese", Shrine="shrine", Toshogu="toshogu_shrine", CherryOrchard="cherry_orchard";
        public const float ShrineRadius=9;
        internal const string SecondShipmentSuffix="#2";
        private static readonly HashSet<string> JapaneseDoubleShipments=new HashSet<string>
        {
            "japanese_orchard_food_1","japanese_building_wood_1","japanese_ashigaru_company_2","japanese_yumi_detachment_2",
            "japanese_shrine_timber_2","japanese_samurai_company_3","japanese_naginata_company_3",
            "japanese_imperial_ashigaru_5","japanese_imperial_samurai_5",ShipRonin,ShipRoninArmy
        };

        internal static bool IsShrine(string definition)=>definition==Shrine||definition==Toshogu;
        private static bool IsHunt(EntityState resource)=>resource.def.id is "deer" or Sheep or BeefCattle or LakotaBison;

        private void InitializeJapanOrchards()
        {
            if(HasScenario)return;
            foreach(var player in Players)
            {
                if(player.civilization!=Japanese)continue;
                var town=FindReceiver(player.id);
                var orchard=Rules.Entity(CherryOrchard);
                if(town!=null&&orchard!=null&&FindSpawnPositions(town,1,orchard,out var points))
                    Spawn(CherryOrchard,-1,points[0]);
            }
        }

        public ResourceKind ShrineOutputResource(EntityState shrine)=>shrine.tradeMode==ResourceKind.None?ResourceKind.Food:shrine.tradeMode;

        private bool ActiveShrine(EntityState shrine)=>shrine!=null&&shrine.Alive&&shrine.Complete&&
            IsShrine(shrine.def.id)&&IsPlayerActive(shrine.owner);

        private int ShrineAnimals(int player,Vector2 center,EntityState shrine,int limit)
        {
            int count=0;
            foreach(var animal in Entities)
            {
                if(!animal.Alive||animal.owner>=0||animal.remaining<=0||!IsHunt(animal))continue;
                float distance=(animal.position-center).sqrMagnitude;
                if(distance>ShrineRadius*ShrineRadius||!IsVisible(player,animal)||!DryResourceConnection(center,animal.position))continue;
                bool claimed=false;
                foreach(var neighbor in Entities)
                {
                    if(neighbor==shrine||neighbor.owner!=player||!ActiveShrine(neighbor))continue;
                    float otherDistance=(animal.position-neighbor.position).sqrMagnitude;
                    if((otherDistance<distance||otherDistance==distance&&(shrine==null||neighbor.id<shrine.id))&&
                        DryResourceConnection(neighbor.position,animal.position)){claimed=true;break;}
                }
                if(!claimed&&++count==limit)break;
            }
            return count;
        }

        internal float ShrineSiteValue(int player,Vector2 point)=>ShrineAnimals(player,point,null,4);

        public int ShrineAnimalCount(EntityState shrine)=>ActiveShrine(shrine)?
            ShrineAnimals(shrine.owner,shrine.position,shrine,shrine.def.id==Toshogu?8:4):0;

        public float ShrineIncomeRate(EntityState shrine)
        {
            if(!ActiveShrine(shrine))return 0;
            float rate=ShrineOutputResource(shrine)==ResourceKind.Food?.14f:.10f;
            float baseUnits=shrine.def.id==Toshogu?2:1;
            var tech=Players[shrine.owner].technologies;
            if(tech.Contains("japanese_heavenly_kami"))baseUnits*=1.4f;
            if(tech.Contains("japanese_toshogu_blessing"))rate*=1.2f;
            return rate*(baseUnits+.5f*ShrineAnimalCount(shrine));
        }

        private CommandResult SetShrineMode(GameCommand command,EntityState shrine)
        {
            if(!ActiveShrine(shrine)||shrine.owner!=command.player)return CommandResult.Fail("Select your completed shrine");
            if(command.index<(int)ResourceKind.Food||command.index>(int)ResourceKind.Coin)return CommandResult.Fail("Unknown shrine resource");
            shrine.tradeMode=(ResourceKind)command.index;
            Emit("ShrineMode",command.player,shrine.id,ShrineOutputResource(shrine).ToString());
            return CommandResult.Ok("Shrine production changed");
        }

        private void TickShrineIncome(EntityState shrine,float dt)
        {
            if(dt<=0||!ActiveShrine(shrine))return;
            if(shrine.nextEconomyLog<=0)shrine.nextEconomyLog=Time-dt+1;
            if(Time+.0001f<shrine.nextEconomyLog)return;
            float seconds=Mathf.Floor(Time+.0001f-shrine.nextEconomyLog)+1;
            shrine.nextEconomyLog+=seconds;
            float export=PilgrimExport(shrine);
            if(export>0)
            {
                Players[shrine.owner].export+=export*seconds;
                Emit("PilgrimExport",shrine.owner,shrine.id,"Pilgrim exchange",export*seconds);
                return;
            }
            var resource=ShrineOutputResource(shrine);
            float amount=seconds*ShrineIncomeRate(shrine);
            var income=ResourceCost(resource,amount);
            var player=Players[shrine.owner];
            player.resources+=income;player.passiveIncome+=income;
            Emit("ShrineIncome",shrine.owner,shrine.id,resource.ToString(),amount);
        }

        internal static bool JapaneseDoubleShipment(string civilization,CardDef card)=>
            civilization==Japanese&&card?.civilization==Japanese&&JapaneseDoubleShipments.Contains(card.id);

        public int ShipmentUsesRemaining(int player,CardDef card)
        {
            if(card==null||player<0||player>=Players.Length)return 0;
            if(card.repeatable)return int.MaxValue;
            var p=Players[player];
            if(JapaneseDoubleShipment(p.civilization,card))
                return p.sentCards.Contains(card.id+SecondShipmentSuffix)?0:p.sentCards.Contains(card.id)?1:2;
            return p.sentCards.Contains(card.id)?0:1;
        }

        private void RecordShipment(PlayerState player,CardDef card)
        {
            if(!player.sentCards.Add(card.id)&&JapaneseDoubleShipment(player.civilization,card))
                player.sentCards.Add(card.id+SecondShipmentSuffix);
        }
    }
}
