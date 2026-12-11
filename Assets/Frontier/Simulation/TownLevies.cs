using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Yoruk="yoruk";
        public const string Bashibozuk="bashibozuk";
        public const string Militiaman="militiaman";
        public const string TownLevy="town_levy";
        public const string TownConscription="town_conscription";
        public const string OttomanCityLevy="ottoman_city_levy";
        public const string OttomanCityDefenseCard="card_ottoman_city_defense";
        public const string TownMilitiaCard="card_town_militia";
        public const float TexasLevyCooldown=160f;

        public static bool TexasLevyProducer(string building)=>building is "town" or "tower" or IndependenceFort;

        public float TexasLevyCooldownRemaining(int player)=>
            HasTexasRevolt(player)?Mathf.Max(0,P(player).texasLevyReadyAt-Time):0;

        public static bool HasEuropeanTownLevy(string civilization)=>
            civilization is "coast" or "river" or "france" or "ottoman" or Portuguese or Spanish or German or "swedish" or Russian;

        private static bool TownLevyAvailable(string civilization,string revolution,TechDef technology)=>
            technology.id==SonghaiRaid?civilization==Hausa:
            revolution==TexasRevolt?technology.id==TexasLevy:technology.id!=TexasLevy&&HasEuropeanTownLevy(civilization)&&
            (technology.id!=TownConscription||civilization!="ottoman")&&
            (technology.id!=OttomanCityLevy||civilization=="ottoman");

        public EntityDef TownLevyUnit(int player,string technology=null)=>Rules.Entity(technology==SonghaiRaid?HausaRaider:HasTexasMarines(player)?TexasMarine:
            HasTexasRevolt(player)?TexasMinuteman:P(player)?.civilization=="ottoman"?Bashibozuk:Militiaman);

        public IEnumerable<TechDef> TownLevyOptions(int player)
        {
            var owner=P(player);
            if(HasSonghaiAlliance(player))
            {
                yield return Rules.Tech(SonghaiRaid);
                yield break;
            }
            if(HasTexasRevolt(player)){yield return Rules.Tech(TexasLevy);yield break;}
            if(owner==null||!HasEuropeanTownLevy(owner.civilization))yield break;
            yield return Rules.Tech(TownLevy);
            var second=Rules.Tech(owner.civilization=="ottoman"?OttomanCityLevy:TownConscription);
            if(owner.technologies.Contains(second.requires))yield return second;
        }

        string TownLevyReason(int player,TechDef technology)
        {
            var owner=P(player);
            if(!TownLevyAvailable(owner.civilization,owner.revolutionId,technology))return "No levy available for this civilization";
            if(technology.id==TexasLevy)
            {
                float remaining=TexasLevyCooldownRemaining(player);
                if(remaining>0)return $"Levy recharging · {Mathf.CeilToInt(remaining)}s";
            }
            var unit=TownLevyUnit(player,technology.id);
            if(owner.usedPopulation+owner.reservedPopulation+PopulationCost(player,unit)*technology.levyCount>
                Mathf.Min(owner.populationCap,Rules.populationLimit))return "Need more housing for the levy";
            return "";
        }

        bool TryDeliverTownLevy(EntityState producer,ProductionJob job,TechDef technology)
        {
            var owner=P(producer.owner);
            var unit=TownLevyUnit(producer.owner,technology.id);
            if(owner.usedPopulation+job.population>Mathf.Min(owner.populationCap,Rules.populationLimit))
            {
                producer.status="Levy waiting for housing";
                return false;
            }
            if(!FindSpawnPositions(producer,job.count,unit,out var positions))
            {
                producer.status=producer.def.name+" exit blocked";
                return false;
            }
            owner.reservedPopulation=Mathf.Max(0,owner.reservedPopulation-job.population);
            var defenders=new List<EntityState>(job.count);
            foreach(var position in positions)defenders.Add(Spawn(unit.id,producer.owner,position));
            AssignProducerRally(producer,defenders);
            if(technology.id==TexasLevy)
            {
                owner.texasLevyReadyAt=Time+TexasLevyCooldown;
                if(unit.trainXp>0)AwardXp(producer.owner,unit.trainXp*defenders.Count,producer.id,"Texian Marines recruited");
            }
            producer.status="Levy ready";
            Emit("TownLevyMustered",producer.owner,producer.id,unit.id,technology.levyCount,defenders[0].id);
            return true;
        }

        private static bool ValidTownLevyReceipt(RuleCatalog rules,PlayerSnapshot player,ProductionJob job,float time)
        {
            var technology=rules.Tech(job.item);
            var civilization=player.state.civilization;
            var revolution=player.state.revolutionId;
            var unit=rules.Entity(technology.id==SonghaiRaid?HausaRaider:revolution==TexasRevolt?TexasMinuteman:civilization=="ottoman"?Bashibozuk:Militiaman);
            return TownLevyAvailable(civilization,revolution,technology)&&player.state.age>=technology.age&&
                (technology.id==TexasLevy?player.state.texasLevyReadyAt<=time:Array.IndexOf(player.technologies,technology.id)<0)&&
                (string.IsNullOrEmpty(technology.requires)||Array.IndexOf(player.technologies,technology.requires)>=0)&&
                job.count==technology.levyCount&&job.population==unit.population*job.count&&
                job.paid.Equals(technology.cost)&&job.duration==technology.time&&job.elapsed<=job.duration;
        }

        private void TickLevyHealth(EntityState unit,float dt)
        {
            if(unit.def.healthDecay<=0||unit.hp<=1||dt<=0)return;
            if(unit.garrisonedIn!=0&&Get(unit.garrisonedIn)?.def.transportShip==true)return;
            float max=MaxHp(unit);
            bool wrestling=HasYorubaWrestling(unit);
            float floor=wrestling?max*.25f:1;
            if(unit.hp<=floor)return;
            float rate=unit.def.healthDecay*(wrestling?.75f:1);
            unit.hp=Mathf.Max(floor,unit.hp-max*rate*dt);
        }
    }
}
