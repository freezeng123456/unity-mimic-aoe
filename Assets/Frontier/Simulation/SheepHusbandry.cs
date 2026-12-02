using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Sheepfold="sheepfold";
        public const string DroversPassage="card_drovers_passage";
        public const string DownlandFlocks="card_coast_downland_flocks";
        public const string MeadowRotation="meadow_rotation";
        public const float SheepPaddockRadius=7, SheepMatureFood=260;
        private const float SheepClaimRadius=4.5f;

        public bool MayRaiseSheep(int player)
            =>P(player)!=null&&DeckLibrary.EntityAllowed(Rules,P(player).civilization,Sheep);

        private int PendingSheepCount(int player,ShipmentJob arriving)
        {
            int count=0;
            foreach(var shipment in Players[player].shipments)
            {
                if(shipment==arriving)continue;
                var card=Rules.Card(shipment.card);
                if(card?.unit==Sheep)count+=ShipmentCargoCount(player,card,shipment);
            }
            return count;
        }

        private bool FindSheepShipmentLanding(int player,int count,float radius,out EntityState receiver,out List<Vector2> positions)
        {
            foreach(var paddock in Entities)
            {
                if(paddock.owner!=player||!IsSheepPaddock(paddock))continue;
                if(!FindSpawnPositions(paddock,count,radius,out positions,null,0,sameDryLand:true))continue;
                if(!positions.TrueForAll(point=>(point-paddock.position).sqrMagnitude<=SheepPaddockRadius*SheepPaddockRadius))continue;
                receiver=paddock;
                return true;
            }
            receiver=SpecialLandShipmentReceiver(player)??FindReceiver(player);
            positions=null;
            return receiver!=null&&FindSpawnPositions(receiver,count,radius,out positions,null,0,sameDryLand:true);
        }

        private void TickSheep(float dt)
        {
            foreach(var sheep in Entities)
            {
                if(sheep.def.id!=Sheep||!sheep.Alive||sheep.garrisonedIn!=0||sheep.sheepHarvesting)continue;
                if(sheep.owner<0)
                {
                    var herder=FindSheepHerder(sheep);
                    if(herder==null||UnitLimitReason(herder.owner,sheep.def,1)!="")continue;
                    sheep.owner=herder.owner;
                    sheep.status="Herded";
                    Emit("SheepClaimed",sheep.owner,herder.id,"Sheep joined the flock",1,sheep.id,sheep.position);
                }
                if(!IsPlayerActive(sheep.owner)||sheep.remaining>=SheepMatureFood)continue;
                sheep.remaining=Mathf.Min(SheepMatureFood,sheep.remaining+SheepFatteningRate(sheep)*dt);
            }
        }

        private EntityState FindSheepHerder(EntityState sheep)
        {
            EntityState nearest=null;
            float distance=SheepClaimRadius*SheepClaimRadius;
            bool contested=false;
            foreach(var actor in Nearby(sheep.position,SheepClaimRadius))
            {
                if(actor.owner<0||!IsPlayerActive(actor.owner)||!MayRaiseSheep(actor.owner)||!actor.Alive||
                    !actor.Complete||actor.garrisonedIn!=0||actor.def.waterborne||
                    !IsVisible(actor.owner,sheep)||!DryResourceConnection(actor.position,sheep.position)||
                    !(actor.Worker||actor.Military||actor.Scout||(actor.def.tags&Tags.Explorer)!=0))continue;
                float candidate=(actor.position-sheep.position).sqrMagnitude;
                if(candidate<distance-.001f)
                {
                    nearest=actor;
                    distance=candidate;
                    contested=false;
                }
                else if(nearest!=null&&Mathf.Abs(candidate-distance)<=.001f&&actor.owner!=nearest.owner)contested=true;
            }
            return contested?null:nearest;
        }

        public bool IsSheepPaddock(EntityState building)
            =>building!=null&&building.Alive&&building.Complete&&
                (building.def.id==Sheepfold||building.def.id==MexicanHacienda||
                    building.def.id==PolishFolwark&&building.folwarkCharter==FolwarkCharter.Pasture);

        public float SheepFatteningRate(EntityState sheep)
        {
            if(sheep?.def.id!=Sheep||!sheep.Alive||!IsPlayerActive(sheep.owner)||sheep.sheepHarvesting||
                sheep.garrisonedIn!=0||sheep.remaining>=SheepMatureFood)return 0;
            if(sheep.orders.Count>0)return 0;
            foreach(var building in Nearby(sheep.position,SheepPaddockRadius))
                if(building.owner==sheep.owner&&IsSheepPaddock(building)&&
                    DryResourceConnection(building.position,sheep.position))
                    return Players[sheep.owner].technologies.Contains(MeadowRotation)?1.625f:1.25f;
            return .24f;
        }

        private void BeginSheepHarvest(EntityState sheep)
        {
            if(sheep.sheepHarvesting)return;
            sheep.sheepHarvesting=true;
            sheep.orders.Clear();
            InvalidateCommandPath(sheep);
            sheep.status="Being dressed";
            Emit("SheepHarvestStarted",sheep.owner,sheep.id,"Gathering the sheep",sheep.remaining);
        }
    }
}
