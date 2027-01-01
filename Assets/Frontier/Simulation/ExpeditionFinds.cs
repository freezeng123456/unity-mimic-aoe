using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public enum ExpeditionFind { None, FieldGlass, LoggingSaws, GoldSluice, RiverNets, TrailRations, Rescue, Provisions }

    public partial class World
    {
        // Both sides of a map receive the same offer. Use the match seed, never a runtime hash
        // or a fresh random roll on load. Authored scenario objectives keep their stated prizes.
        private static ExpeditionFind RegionalFind(string map,int seed)
        {
            bool alternate=(seed&1)!=0;
            return map switch
            {
                MapTopology.Highlands or MapTopology.Sahel or MapTopology.SaltBasin =>
                    alternate?ExpeditionFind.GoldSluice:ExpeditionFind.TrailRations,
                MapTopology.PearlSound or MapTopology.CoralIsles or MapTopology.Estuary or MapTopology.GeneratedStrait =>
                    alternate?ExpeditionFind.RiverNets:ExpeditionFind.FieldGlass,
                MapTopology.CedarPass=>alternate?ExpeditionFind.LoggingSaws:ExpeditionFind.FieldGlass,
                MapTopology.BisonRange=>alternate?ExpeditionFind.TrailRations:ExpeditionFind.FieldGlass,
                MapTopology.ThreeBridges or MapTopology.Winding or MapTopology.River or MapTopology.Tributaries or MapTopology.Tropical
                    or MapTopology.GeneratedRiver or MapTopology.GeneratedDelta =>
                    alternate?ExpeditionFind.LoggingSaws:ExpeditionFind.RiverNets,
                _=>alternate?ExpeditionFind.FieldGlass:ExpeditionFind.TrailRations
            };
        }

        public ExpeditionFind TreasureFind(int player,TreasureState site)
        {
            if(HasScenario||site==null||P(player)==null||site.definition.guards<=0||
                !IsVisible(player,Get(site.entity)))return ExpeditionFind.None;
            if(site.definition.xp>0)
                return HasRoomForWorkerReward(player)?ExpeditionFind.Rescue:ExpeditionFind.Provisions;
            return Players[player].expeditionFind==ExpeditionFind.None?
                RegionalFind(MapId,Seed):ExpeditionFind.Provisions;
        }

        private bool HasRoomForWorkerReward(int player)
        {
            var state=Players[player];
            var worker=WorkerDefinition(player);
            return !WorkerSourcesClosed(player)&&UnitLimitReason(player,worker,1)==""&&
                state.usedPopulation+state.reservedPopulation+PopulationCost(player,worker)<=state.populationCap;
        }

        public static string ExpeditionPrize(ExpeditionFind find)=>find switch
        {
            ExpeditionFind.FieldGlass=>"Survey glass · Pathfinder sight +3",
            ExpeditionFind.LoggingSaws=>"Timber saws · tree gathering +10%",
            ExpeditionFind.GoldSluice=>"Gold sluice · mining +10%",
            ExpeditionFind.RiverNets=>"Drift nets · fishing +15%",
            ExpeditionFind.TrailRations=>"Trail rations · Pathfinder speed +12%",
            ExpeditionFind.Rescue=>"Rescue a settler · 80 food if no room",
            ExpeditionFind.Provisions=>"Extra provisions · collect 80 food",
            _=>""
        };

        private bool DeliverExpeditionPrize(int player,TreasureState site,EntityState cache,out string notice)
        {
            var find=TreasureFind(player,site);
            var crates=TreasureCrates(site.definition);
            List<Vector2> landing=null;
            float radius=0;
            if(find==ExpeditionFind.Rescue)
            {
                radius=WorkerDefinition(player).radius;
                if(!FindSpawnPositions(cache,1,radius,out landing,null,0,true))
                {landing=null;find=ExpeditionFind.Provisions;}
            }
            if(find==ExpeditionFind.Provisions)crates+=new Cost(80,0,0);
            notice="Treasure secured; collect any reward crates";
            // Commit the reward only once, after all of the landings fit.
            if(!SpawnCrates(player,cache.position,crates,landing,radius,sameLand:!HasScenario))return false;
            if(find==ExpeditionFind.Rescue)
            {
                Spawn(WorkerDefinition(player).id,player,landing[0]);
                notice="A rescued settler has joined your expedition";
            }
            else if(find!=ExpeditionFind.None)
            {
                if(find!=ExpeditionFind.Provisions)Players[player].expeditionFind=find;
                notice=ExpeditionPrize(find);
            }
            if(find!=ExpeditionFind.None)Emit("ExpeditionFind",player,cache.id,notice,(int)find);
            return true;
        }

        private float ExpeditionGatherBonus(PlayerState player,EntityState worker,EntityState resource)
        {
            switch(player.expeditionFind)
            {
                case ExpeditionFind.LoggingSaws when worker.Worker&&resource.def.id=="tree":return .10f;
                case ExpeditionFind.GoldSluice when worker.Worker&&resource.def.id=="mine":return .10f;
                case ExpeditionFind.RiverNets when worker.def.fishingBoat&&resource.def.resource==ResourceKind.Food:return .15f;
                default:return 0;
            }
        }

        private bool ExplorerFind(EntityState unit,ExpeditionFind find)=>
            (unit.def.tags&Tags.Explorer)!=0&&P(unit.owner)?.expeditionFind==find;
    }
}
