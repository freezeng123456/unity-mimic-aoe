using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string PolishPig="pl_manor_pig";
        public const float PolishPastureRadius=10, PolishPigMaturity=85;

        private bool IsPasture(EntityState estate,int owner)=>
            estate!=null&&estate.Alive&&estate.Complete&&estate.owner==owner&&
            estate.def.id==PolishFolwark&&estate.folwarkCharter==FolwarkCharter.Pasture;

        public EntityState PolishPigPasture(EntityState pig)
        {
            if(pig?.def.id!=PolishPig||!pig.Alive||pig.garrisonedIn!=0||P(pig.owner)?.civilization!=Poland)return null;
            EntityState nearest=null;
            float nearestDistance=PolishPastureRadius*PolishPastureRadius;
            foreach(var site in Nearby(pig.position,PolishPastureRadius))
            {
                if(!IsPasture(site,pig.owner))continue;
                float distance=(site.position-pig.position).sqrMagnitude;
                if(distance>nearestDistance||distance==nearestDistance&&nearest!=null&&site.id>nearest.id||
                    !DryResourceConnection(pig.position,site.position))continue;
                nearest=site;
                nearestDistance=distance;
            }
            return nearest;
        }

        public static int PolishPigFood(EntityState pig)=>pig?.def.id==PolishPig
            ?Mathf.RoundToInt(Mathf.Lerp(45,155,pig.polishPigFedSeconds/PolishPigMaturity)):0;

        private void TickPolishPig(EntityState pig,float dt)
        {
            if(pig.polishPigFedSeconds<PolishPigMaturity&&PolishPigPasture(pig)!=null)
                pig.polishPigFedSeconds=Mathf.Min(PolishPigMaturity,pig.polishPigFedSeconds+dt);
        }

        private CommandResult ProcessPolishPig(GameCommand command,EntityState pig)
        {
            if(pig?.owner!=command.player||command.actors.Length!=1)
                return CommandResult.Fail("Select one of your Manor Pigs");
            var pasture=PolishPigPasture(pig);
            if(pasture==null)return CommandResult.Fail("Bring the pig within 10 m of a completed Pasture Folwark on the same bank");
            int food=PolishPigFood(pig);
            if(!SpawnCrates(command.player,pasture.position,new Cost(food,0,0),deliveryReceiver:pasture))
                return CommandResult.Fail("Clear the pasture entrance for food");
            RemoveEntity(pig,-1,true);
            Emit("ManorPigProcessed",command.player,pasture.id,"Food crate",food,pig.id);
            return CommandResult.Ok(food+" food in a crate");
        }

        public int ShipmentCargoCount(int player,CardDef card,ShipmentJob shipment=null)
        {
            if(card==null)return 0;
            if(card.musterCap>0)return shipment?.quotedUnits??MusterCargo(player,card);
            if(card.id==TexasSettlementCard)return shipment?.quotedUnits??TexasSettlementQuote(player);
            if(card.id==TexasGonzalesCard)return TexasGunCargoCount(player);
            if(card.id==SpanishReconquistaCard)return shipment?.quotedUnits??ReconquistaCargo(player);
            if(card.folwarkBonusCap<=0||P(player)?.civilization!=Poland)return card.count;
            if(shipment!=null)return shipment.quotedUnits;
            int bonus=0;
            foreach(var entity in Entities)
                if(entity.Alive&&entity.Complete&&entity.owner==player&&entity.def.id==PolishFolwark&&
                    ++bonus>=card.folwarkBonusCap)break;
            return card.count+bonus;
        }

        private static bool ValidShipmentQuote(PlayerState owner,CardDef card,ShipmentJob shipment)
        {
            if(card.musterCap>0)return owner.civilization==card.civilization&&
                shipment.quotedUnits>=card.count&&shipment.quotedUnits<=card.count+card.musterCap;
            if(card.id==TexasSettlementCard)
                return owner.revolutionId==TexasRevolt&&shipment.quotedUnits>=0&&shipment.quotedUnits<=TexasSettlementCap;
            if(card.id==MichoacanFishermen)
                return owner.civilization==Mexico&&shipment.quotedUnits>0&&
                    shipment.quotedUnits<=Math.Min(MichoacanFleetCap,owner.shipsSent);
            if(card.id==SpanishReconquistaCard)
                return owner.civilization==Spanish&&shipment.quotedUnits==owner.spanishReconquistaLosses/ReconquistaLossesPerRider;
            return card.folwarkBonusCap>0
                ?owner.civilization==Poland&&card.civilization==Poland&&
                    shipment.quotedUnits>=card.count&&shipment.quotedUnits<=card.count+card.folwarkBonusCap
                :shipment.quotedUnits==0;
        }
    }
}
