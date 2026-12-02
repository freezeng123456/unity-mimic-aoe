using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Swedish="swedish";
        public const string Torp="torp";
        public const float TorpCollectionRadius=8;
        public const float TorpSeparation=6;
        internal const string TorpGardenJob="TorpGarden";
        private const float TorpGardenFood=125;

        public EntityDef HousingDefinition(int player)=>Rules.Entity(Players[player].civilization switch
        {
            Swedish=>Torp,Japanese=>Shrine,Chinese=>ChineseVillage,Haudenosaunee=>HaudLonghouse,Inca=>IncaHouse,_=>"house"
        });

        private bool DryResourceConnection(Vector2 start,Vector2 end)
            =>DryResourceConnection(Layout,TerrainObstacles,start,end);

        private static bool DryResourceConnection(MapLayout layout,IReadOnlyList<Vector3> obstacles,Vector2 start,Vector2 end)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(start,end)*2));
            for(int i=0;i<=steps;i++)
            {
                Vector2 point=Vector2.Lerp(start,end,(float)i/steps);
                if(layout.IsWater(point)||layout.IsTerrainBlocked(point))return false;
                for(int j=0;j<obstacles.Count;j++)
                {
                    var obstacle=obstacles[j];
                    if(GridNavigation.BlockedFootprint(obstacle,obstacle.z).Contains(point))return false;
                }
            }
            return true;
        }

        private EntityState[] TorpSources(int player,Vector2 center)
        {
            var sources=new EntityState[4];
            foreach(var resource in Entities)
            {
                if(!resource.Alive||resource.owner>=0||resource.remaining<=0||!resource.Complete||
                    resource.def.id!="berry"&&resource.def.id!="tree"&&resource.def.id!="mine")continue;
                float distance=(resource.position-center).sqrMagnitude;
                if(distance>TorpCollectionRadius*TorpCollectionRadius)continue;
                int index=(int)resource.def.resource;
                var current=sources[index];
                if(current!=null)
                {
                    float currentDistance=(current.position-center).sqrMagnitude;
                    if(distance>currentDistance||distance==currentDistance&&resource.id>current.id)continue;
                }
                if(IsVisible(player,resource)&&DryResourceConnection(center,resource.position))sources[index]=resource;
            }
            return sources;
        }

        private Cost TorpRates(int player,EntityState[] sources)
        {
            var tech=Players[player].technologies;
            return new Cost(sources[1]==null?0:.35f*(tech.Contains("swedish_blueberries")?1.35f:1),
                sources[2]==null?0:.30f*(tech.Contains("swedish_northern_forests")?1.60f:1),
                sources[3]==null?0:.30f*(tech.Contains("swedish_engelsberg")?1.50f:1));
        }

        public Cost TorpIncomeRates(EntityState torp)
        {
            if(torp==null||torp.def.id!=Torp||!torp.Alive||!torp.Complete||!IsPlayerActive(torp.owner))return new Cost();
            return TorpRates(torp.owner,TorpSources(torp.owner,torp.position));
        }

        internal float TorpSiteValue(int player,Vector2 point)
        {
            var sources=TorpSources(player,point);
            float value=0;
            for(int i=1;i<sources.Length;i++)
            {
                var source=sources[i];
                if(source==null)continue;
                int neighbors=0;
                foreach(var house in Entities)
                    if(house.Alive&&house.owner==player&&house.def.id==Torp&&
                        (house.position-source.position).sqrMagnitude<=TorpCollectionRadius*TorpCollectionRadius)neighbors++;
                value+=Mathf.Min(1,source.remaining/80)*(i==3?1.25f:1)/(1+neighbors);
            }
            return value;
        }

        private void TickTorpIncome(EntityState torp,float dt)
        {
            if(dt<=0)return;
            // The payment clock is part of the building state.
            if(torp.nextEconomyLog<=0)torp.nextEconomyLog=Time-dt+1;
            if(Time+.0001f<torp.nextEconomyLog)return;
            float seconds=Mathf.Floor(Time+.0001f-torp.nextEconomyLog)+1;
            torp.nextEconomyLog+=seconds;
            var sources=TorpSources(torp.owner,torp.position);
            var rates=TorpRates(torp.owner,sources)*seconds;
            HarvestTorpSource(torp,sources[1],rates.food);
            HarvestTorpSource(torp,sources[2],rates.wood);
            HarvestTorpSource(torp,sources[3],rates.coin);
        }

        private void HarvestTorpSource(EntityState torp,EntityState resource,float rate)
        {
            if(resource==null)return;
            float amount=Mathf.Min(resource.remaining,rate);
            var player=Players[torp.owner];
            var income=ResourceCost(resource.def.resource,amount);
            resource.remaining-=amount;player.resources+=income;player.passiveIncome+=income;
            Emit("TorpIncome",torp.owner,torp.id,resource.def.resource.ToString(),amount,resource.id);
            if(resource.remaining<=0)
            {
                Emit("ResourceDepleted",torp.owner,resource.id,resource.def.name+" exhausted");
                Remove(resource);
            }
        }

        private bool TryPlantTorpGarden(EntityState torp)
        {
            var berry=Rules.Entity("berry");
            for(int ring=0;ring<4;ring++)for(int direction=0;direction<16;direction++)
            {
                float angle=direction*Mathf.PI/8;
                var point=torp.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(3.5f+ring);
                if(!Navigation.IsWalkable(point,berry.radius)||PositionOccupied(point,berry.radius)||!DryResourceConnection(torp.position,point))continue;
                var garden=Spawn(berry.id,-1,point);
                garden.remaining=TorpGardenFood;
                Emit("TorpGardenPlanted",torp.owner,torp.id,"Torp garden planted",TorpGardenFood,garden.id);
                return true;
            }
            return false;
        }
    }
}
