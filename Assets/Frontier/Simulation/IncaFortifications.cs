using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string IncaReserveHall="inca_reserve_hall";
        public const string IncaRidgeCitadel="inca_ridge_citadel";
        public const string IncaSlinger="inca_ridgeline_slinger";
        public const string IncaRidgeworksTrain="inca_ridgeworks_train";
        public const string IncaRidgeworksCard="inca_ridgeworks_3";
        public const string IncaRidgeMasonsRoute="inca_ridge_masons_3";
        public const string IncaPassEngineerRoute="inca_pass_engineer_4";
        private const float IncaShelterEntrySeconds=2.5f;
        private const float IncaCitadelCrewDamage=6;

        public static bool IsIncaMilitaryShelter(string id)=>id is IncaReserveHall or IncaRidgeCitadel;

        public static int IncaMilitaryBuildingLimit(string id,int age)=>id==IncaReserveHall?3:
            id==IncaRidgeCitadel?(age>=4?2:1):0;

        public string IncaMilitaryBuildingLimitReason(int player,string id)
        {
            if(!IsIncaMilitaryShelter(id))return "";
            int limit=IncaMilitaryBuildingLimit(id,Players[player].age);
            return UnitCountIncludingProduction(player,id)>=limit
                ?Rules.Entity(id).name+" limit reached ("+limit+")":"";
        }

        public string RidgeworksDeploymentReason(int player,Vector2 point,int trainId)
        {
            var train=Get(trainId);
            if(train?.def.id!=IncaRidgeworksTrain||train.owner!=player||!CanConstruct(train,IncaRidgeCitadel))
                return "Select your available Ridgeworks Pack Train";
            string reason=CanBuild(player,IncaRidgeCitadel,point,costCovered:true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,trainId,IncaRidgeCitadel,OrderKind.DeployRidgeCitadel);
        }

        private static bool IncaMilitaryShelterUnit(EntityDef unit)=>unit.kind==EntityKind.Unit&&!unit.waterborne&&
            !unit.civilian&&!unit.scout&&!unit.healer&&
            (unit.tags&(Tags.Infantry|Tags.Cavalry))!=0&&
            (unit.tags&(Tags.Villager|Tags.Explorer|Tags.Scout|Tags.Artillery|Tags.Healer))==0;

        public bool CanUseShelter(EntityState unit,EntityState building)
        {
            if(unit.def.waterborne||unit.def.id==RegentDefinition||!building.Complete||
                building.def.kind!=EntityKind.Building||building.def.garrison<=0||building.owner!=unit.owner)return false;
            return building.def.id switch
            {
                MexicanHacienda=>(unit.def.tags&Tags.Villager)!=0,
                IncaTambo=>CanShelterInTambo(unit.def),
                LakotaCommunityPlaza=>CanAttendLakotaCeremony(unit.def),
                IncaPlaza=>CanAttendIncaCeremony(unit,building),
                IncaReserveHall or IncaRidgeCitadel=>IncaMilitaryShelterUnit(unit.def),
                _=>unit.def.id!=IncaLlama
            };
        }

        private bool IncaShelterEntryReady(EntityState unit,EntityState building,UnitOrder order,float dt)
        {
            if(!IsIncaMilitaryShelter(building.def.id))return true;
            unit.status="Entering shelter";
            unit.path.Clear();
            order.elapsed+=dt;
            return order.elapsed+.0001f>=IncaShelterEntrySeconds;
        }

        private static int IncaShelterPopulationDiscount(string host,int cost)=>host==IncaReserveHall&&cost>0?1:0;

        private int IncaShelterPopulationDiscount(EntityState unit,EntityState host)=>
            IncaShelterPopulationDiscount(host?.def.id,PopulationCost(unit.owner,unit.def));

        public int IncaReservePopulationSaved(EntityState building)
        {
            if(building.def.id!=IncaReserveHall)return 0;
            int saved=0;
            foreach(int id in building.occupants)
            {
                var unit=Get(id);
                if(unit?.Alive==true&&unit.garrisonedIn==building.id)
                    saved+=IncaShelterPopulationDiscount(unit,building);
            }
            return saved;
        }

        private float IncaCitadelWeaponFactor(EntityState actor,EntityState target)
        {
            if(actor.def.id!=IncaRidgeCitadel||target?.def.waterborne==true)return 1;
            return 1+GarrisonFirepowerCount(actor)*IncaCitadelCrewDamage/actor.def.damage;
        }

        private static float MinimumWeaponRange(EntityState actor,EntityState target,bool melee)=>
            actor.def.id==IncaRidgeCitadel&&target.def.waterborne||melee&&actor.def.id is (Griot or YorubaLegionary)?0:actor.def.minRange;

        private float WeaponDistance(EntityState actor,EntityState target)=>
            actor.def.id==IncaRidgeCitadel&&target.def.kind==EntityKind.Unit?EdgeDistance(target,actor):EdgeDistance(actor,target);

        public bool IsEnteringIncaShelter(EntityState unit)=>unit.orders.Count>0&&
            unit.orders.Peek().kind==OrderKind.Garrison&&Get(unit.orders.Peek().target) is EntityState host&&
            host.Alive&&IsIncaMilitaryShelter(host.def.id);
    }
}
