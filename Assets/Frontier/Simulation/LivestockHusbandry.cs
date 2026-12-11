using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Sheepfold="sheepfold";
        public const string BeefCattle="beef_cattle", PastureWagon="pasture_wagon";
        public const string CattleDrive="card_valley_cattle_drive";
        public const string DroversPassage="card_drovers_passage";
        public const string DownlandFlocks="card_coast_downland_flocks";
        public const string MeadowRotation="meadow_rotation";
        public const float LivestockPaddockRadius=7, SheepMatureFood=260, CattleMatureFood=460;
        private const float LivestockClaimRadius=4.5f;

        public static bool IsEdibleLivestock(string id)=>id is Sheep or BeefCattle or IncaLlama or FulaniGoat;
        public static float LivestockMatureFood(string id)=>id switch
        {
            BeefCattle=>CattleMatureFood,
            IncaLlama=>IncaLlamaMatureFood,
            FulaniGoat=>FulaniGoatMatureFood,
            _=>SheepMatureFood
        };

        public bool MayRaiseSheep(int player)
            =>P(player)!=null&&DeckLibrary.EntityAllowed(Rules,P(player).civilization,Sheep);

        private int PendingLivestockCount(int player,string animal,ShipmentJob arriving)
        {
            int count=0;
            foreach(var shipment in Players[player].shipments)
            {
                if(shipment==arriving)continue;
                var card=Rules.Card(shipment.card);
                if(card?.unit==animal)count+=ShipmentCargoCount(player,card,shipment);
            }
            if(animal==FulaniGoat)
                foreach(var reward in Players[player].rewards)
                    if(reward.unit==FulaniGoat&&reward.technology!=ArganTreePlanting)count+=reward.count;
            return count;
        }

        private bool FindLivestockShipmentLanding(int player,int count,EntityDef animal,EntityDef wagon,
            out EntityState receiver,out List<Vector2> positions,out List<Vector2> wagonPositions)
        {
            foreach(var paddock in Entities)
            {
                if(paddock.owner!=player||!PaddockSupports(paddock,animal.id))continue;
                if(!FindLivestockLanding(paddock,count,animal.radius,wagon,out positions,out wagonPositions))continue;
                if(!positions.TrueForAll(point=>(point-paddock.position).sqrMagnitude<=LivestockPaddockRadius*LivestockPaddockRadius))continue;
                receiver=paddock;
                return true;
            }
            receiver=SpecialLandShipmentReceiver(player)??FindReceiver(player);
            positions=null;
            wagonPositions=null;
            return receiver!=null&&FindLivestockLanding(receiver,count,animal.radius,wagon,out positions,out wagonPositions);
        }

        private bool FindLivestockLanding(EntityState receiver,int count,float radius,EntityDef wagon,
            out List<Vector2> positions,out List<Vector2> wagonPositions)
        {
            wagonPositions=null;
            return FindSpawnPositions(receiver,count,radius,out positions,null,0,sameDryLand:true)&&
                (wagon==null||FindSpawnPositions(receiver,1,wagon.radius,out wagonPositions,positions,radius,sameDryLand:true));
        }

        private void TickLivestock(float dt)
        {
            foreach(var animal in Entities)
            {
                if(!IsEdibleLivestock(animal.def.id)||!animal.Alive||animal.garrisonedIn!=0||animal.livestockHarvesting)continue;
                if(animal.owner<0)
                {
                    var herder=FindLivestockHerder(animal);
                    if(herder==null||UnitLimitReason(herder.owner,animal.def,1)!="")continue;
                    animal.owner=herder.owner;
                    animal.status="Herded";
                    string kind=animal.def.id==Sheep?"SheepClaimed":animal.def.id==IncaLlama?"LlamaClaimed":"CattleClaimed";
                    Emit(kind,animal.owner,herder.id,animal.def.name+" joined the herd",1,animal.id,animal.position);
                }
                float limit=LivestockMatureFood(animal.def.id);
                if(!IsPlayerActive(animal.owner)||animal.remaining>=limit)continue;
                animal.remaining=Mathf.Min(limit,animal.remaining+LivestockFatteningRate(animal)*dt);
            }
        }

        private EntityState FindLivestockHerder(EntityState animal)
        {
            EntityState nearest=null;
            float distance=LivestockClaimRadius*LivestockClaimRadius;
            bool contested=false;
            foreach(var actor in Nearby(animal.position,LivestockClaimRadius))
            {
                if(actor.owner<0||!IsPlayerActive(actor.owner)||!actor.Alive||
                    !actor.Complete||actor.garrisonedIn!=0||actor.def.waterborne||
                    !(actor.Worker||actor.Military||actor.Scout||(actor.def.tags&Tags.Explorer)!=0)||
                    !EntityAvailable(actor.owner,animal.def)||!IsVisible(actor.owner,animal)||
                    !DryResourceConnection(actor.position,animal.position))continue;
                float candidate=(actor.position-animal.position).sqrMagnitude;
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

        public bool IsLivestockPaddock(EntityState building)
            =>building!=null&&building.Alive&&building.Complete&&
                (building.def.id==Sheepfold||building.def.id==MexicanHacienda||
                    building.def.id==PolishFolwark&&building.folwarkCharter==FolwarkCharter.Pasture);

        public bool PaddockSupports(EntityState building,string animal)=>animal==IncaLlama?
            building?.def.id=="farm"&&building.Alive&&building.Complete&&P(building.owner)?.civilization==Inca:
            animal==FulaniGoat?
                building?.def.id==HausaMarket&&HausaSite(building.owner,building,HausaMarket):
                IsLivestockPaddock(building);

        private static string LivestockProducer(string animal)=>animal switch
        {
            IncaLlama=>"farm",
            FulaniGoat=>HausaMarket,
            _=>Sheepfold
        };

        public float LivestockFatteningRate(EntityState animal)
        {
            if(animal==null||!IsEdibleLivestock(animal.def.id)||!animal.Alive||!IsPlayerActive(animal.owner)||
                animal.livestockHarvesting||animal.garrisonedIn!=0||animal.orders.Count>0||
                animal.remaining>=LivestockMatureFood(animal.def.id))return 0;
            string species=animal.def.id;
            foreach(var building in Nearby(animal.position,LivestockPaddockRadius))
                if(building.owner==animal.owner&&PaddockSupports(building,species)&&
                    DryResourceConnection(building.position,animal.position))
                    return species==IncaLlama?1.4f:species==FulaniGoat?1f:
                        (species==BeefCattle?2f:1.25f)*(Players[animal.owner].technologies.Contains(MeadowRotation)?1.3f:1);
            return species==BeefCattle?.32f:species==IncaLlama?.29f:.24f;
        }

        private void BeginLivestockHarvest(EntityState animal)
        {
            if(animal.livestockHarvesting)return;
            animal.livestockHarvesting=true;
            animal.orders.Clear();
            InvalidateCommandPath(animal);
            animal.status="Being dressed";
            string kind=animal.def.id switch
            {
                Sheep=>"SheepHarvestStarted",
                IncaLlama=>"LlamaHarvestStarted",
                FulaniGoat=>"GoatHarvestStarted",
                _=>"CattleHarvestStarted"
            };
            Emit(kind,animal.owner,animal.id,"Gathering "+animal.def.name,animal.remaining);
        }

        public string PastureWagonDeploymentReason(int player,Vector2 point,int wagonId)
        {
            var wagon=Get(wagonId);
            if(wagon?.def.id!=PastureWagon||wagon.owner!=player||!CanConstruct(wagon,Sheepfold))
                return "Select your available Pasture Wagon";
            string reason=CanBuild(player,Sheepfold,point,true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,wagonId,Sheepfold,OrderKind.DeployPasture);
        }
    }
}
