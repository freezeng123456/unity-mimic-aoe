using System;

namespace Frontier
{
    public partial class World
    {
        // The preview and dispatch read the same live economy. Delivery uses only
        // ShipmentJob.quotedUnits, even after a structure burns or workers die.
        int MusterCargo(int player,CardDef card)
        {
            var owner=P(player);
            if(owner==null||owner.civilization!=card.civilization||card.musterStep<=0)return card.count;
            int basis;
            switch(card.musterBasis)
            {
                case "treasures":basis=owner.treasuresClaimed;break;
                case "gathered_food":basis=(int)owner.gathered.food;break;
                case "research":basis=owner.technologies.Count;break;
                case "shipments":basis=owner.shipsSent;break;
                default:
                    basis=0;
                    foreach(var actor in Entities)
                    {
                        if(actor.owner!=player||!actor.Alive||!actor.Complete)continue;
                        bool qualifies=card.musterBasis switch
                        {
                            "workers"=>actor.Worker&&!actor.def.waterborne,
                            "harbors"=>actor.def.id is "dock" or "dk_customs_house",
                            "defenses"=>actor.def.id is "tower" or "fort",
                            _=>actor.def.id==card.musterBasis
                        };
                        if(qualifies&&++basis>=card.musterStep*card.musterCap)break;
                    }
                    break;
            }
            return card.count+Math.Min(card.musterCap,basis/card.musterStep);
        }

        bool AlliedShipmentQueued(int sender,CardDef card)
        {
            foreach(var ally in Players)
                if(sender!=ally.id&&AreAllies(sender,ally.id)&&IsPlayerActive(ally.id)&&
                    ally.shipments.Exists(job=>job.card==card.id))return true;
            return false;
        }

        void DeliverShipmentTech(int sender,CardDef card)
        {
            ApplyTechnology(sender,card.tech);
            if(!card.teamTech)return;
            foreach(var ally in Players)
            {
                if(ally.id==sender||!AreAllies(sender,ally.id)||!IsPlayerActive(ally.id))continue;
                ApplyTechnology(ally.id,card.tech);
                Emit("AlliedShipment",ally.id,0,card.name,1,sender);
            }
        }
    }
}
