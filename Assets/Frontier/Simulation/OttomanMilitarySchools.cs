using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string DerbentlerTechnology="ottoman_derbentler";
        public const string MatrakciSchoolTechnology="ottoman_matrakci_school";
        public const string EnderunSchoolTechnology="ottoman_enderun_school";
        public const string TopcularTechnology="ottoman_topcular";
        public const string AcemiOglanTechnology="ottoman_acemi_oglan";
        public const string GrenadeLaunchersTechnology="ottoman_grenade_launchers";
        public const string IncendiaryGrenadesTechnology="ottoman_incendiary_grenades";
        public const string Humbaraci="humbaraci";

        static Cost OttomanTrainingCost(EntityDef unit,Cost baseCost,bool acemi,bool ulufeli)
        {
            float discount=acemi?unit.id switch
            {
                "janissary" or "azap"=>.20f,
                NizamFusilier or Humbaraci=>.10f,
                _=>0
            }:0;
            var cost=baseCost*(1-discount);
            if(ulufeli&&unit.id==Humbaraci)cost.coin=Mathf.Max(0,cost.coin-5);
            return cost;
        }

        static bool ValidOttomanTrainingPayment(EntityDef unit,ProductionJob job,ICollection<string> technologies)
        {
            // A card or promotion can arrive while a batch is still in the queue.
            // Its receipt retains the quote accepted at the time of the order.
            bool acemi=technologies.Contains(AcemiOglanTechnology);
            bool ulufeli=unit.id==Humbaraci&&technologies.Contains("guard_humbaraci");
            return job.paid.Equals(unit.cost*job.count)||
                acemi&&job.paid.Equals(OttomanTrainingCost(unit,unit.cost,true,false)*job.count)||
                ulufeli&&job.paid.Equals(OttomanTrainingCost(unit,unit.cost,false,true)*job.count)||
                acemi&&ulufeli&&job.paid.Equals(OttomanTrainingCost(unit,unit.cost,true,true)*job.count);
        }

        float OttomanTrainingTimeFactor(int player,EntityDef unit)
        {
            if(unit.id==CavalryArcher&&Players[player].technologies.Contains(AkincisTechnology))return .85f;
            if((unit.tags&Tags.Infantry)==0||!Players[player].technologies.Contains(MatrakciSchoolTechnology))return 1;
            return unit.id is "janissary" or "azap" or "abus" or Humbaraci or NizamFusilier?.60f:.70f;
        }

        public bool HasGrenadeLaunchers(EntityState unit)=>
            unit.def.id==Humbaraci&&P(unit.owner)?.technologies.Contains(GrenadeLaunchersTechnology)==true;

        public bool HasIncendiaryGrenades(EntityState unit)=>
            unit.def.id==Humbaraci&&P(unit.owner)?.technologies.Contains(IncendiaryGrenadesTechnology)==true;

        public float VisionRange(EntityState unit)=>unit.def.id==TexasInspiringFlag?TexasFlagSupportRadius(unit.owner):
            unit.def.vision+(ExplorerFind(unit,ExpeditionFind.FieldGlass)?3:0)+(HasGrenadeLaunchers(unit)?2:0)+MississippiSteamerSightBonus(unit)+MichoacanVisionBonus(unit)+MassinaVision(unit)+MoroccanVision(unit)+HausaArsenalVision(unit)+(HasFulaniMigrations(unit)?2:0);

        public float ProjectileSplash(EntityState unit)=>unit.def.splash+(HasIncendiaryGrenades(unit)?1:0);

        float SiegeAttackFactor(EntityState unit)=>HasIncendiaryGrenades(unit)?1.15f:1;
    }
}
