using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string IncaTerraceFestival="inca_terrace_festival";
        public const string IncaGranaries="inca_mountain_granaries";
        public const string IncaTimberWorkshops="inca_timber_workshops";
        public const string IncaGranariesCard="inca_mountain_granaries_2";
        public const string IncaTimberWorkshopsCard="inca_timber_workshops_4";
        public const int IncaHouseLimit=12, IncaFestivalSettlers=4;

        public static ResourceKind IncaHouseResource(EntityState house)=>
            house.tradeMode==ResourceKind.Wood?ResourceKind.Wood:ResourceKind.Food;

        public float IncaHouseRate(EntityState house)
        {
            if(house?.def.id!=IncaHouse||!house.Alive||!house.Complete||!IsPlayerActive(house.owner))return 0;
            if(IncaHouseResource(house)==ResourceKind.Wood)return .50f;
            return Players[house.owner].technologies.Contains(IncaGranaries)?.672f:.42f;
        }

        private void TickIncaHouse(EntityState house,float dt)
        {
            float income=IncaHouseRate(house)*dt;
            if(income<=0)return;
            var resource=IncaHouseResource(house);
            Credit(house.owner,resource,income,house.id,house.id,
                resource==ResourceKind.Wood?"TerraceWoodIncome":"TerraceFoodIncome");
        }

        private CommandResult SetIncaHouseResource(GameCommand command,EntityState house)
        {
            if(command.actors.Length!=1||!house.Alive||!house.Complete||house.owner!=command.player||
                P(command.player)?.civilization!=Inca||!IsPlayerActive(command.player))
                return CommandResult.Fail("Select your completed Terrace House");
            var resource=(ResourceKind)command.index;
            if(resource!=ResourceKind.Food&&resource!=ResourceKind.Wood)return CommandResult.Fail("Choose food or wood");
            if(resource==ResourceKind.Wood&&!Players[house.owner].technologies.Contains(IncaTimberWorkshops))
                return CommandResult.Fail("Requires the Timber Workshops shipment");
            if(IncaHouseResource(house)==resource)return CommandResult.Ok();
            FlushGather(house.id);
            house.tradeMode=resource;
            Emit("TerraceSupplyChanged",house.owner,house.id,resource.ToString());
            return CommandResult.Ok("Terrace House now supplies "+resource.ToString().ToLowerInvariant());
        }

        private string IncaFestivalReason(int player)
        {
            if(WorkerSourcesClosed(player))return "Settler sources are closed";
            var settler=WorkerDefinition(player);
            string limit=UnitLimitReason(player,settler,IncaFestivalSettlers);
            if(limit!="")return limit;
            var owner=Players[player];
            return owner.usedPopulation+owner.reservedPopulation+PopulationCost(player,settler)*IncaFestivalSettlers>
                Mathf.Min(owner.populationCap,Rules.populationLimit)?"Need housing for four settlers":"";
        }

        private bool TryDeliverIncaFestival(EntityState house,ProductionJob job)
        {
            var owner=Players[house.owner];
            if(owner.usedPopulation+job.population>Mathf.Min(owner.populationCap,Rules.populationLimit))
            {house.status="Festival waiting for housing";return false;}
            var settler=WorkerDefinition(owner.id);
            if(!FindSpawnPositions(house,job.count,settler.radius,out var points,null,0,sameDryLand:true))
            {house.status="Clear space beside the Terrace House";return false;}
            owner.reservedPopulation-=job.population;
            var arrivals=new List<EntityState>(job.count);
            foreach(var point in points)arrivals.Add(Spawn(settler.id,owner.id,point));
            AssignProducerRally(house,arrivals);
            house.status="Festival complete";
            Emit("IncaFestivalSettled",owner.id,house.id,"Terrace Festival welcomed four settlers",arrivals.Count);
            return true;
        }
    }
}
