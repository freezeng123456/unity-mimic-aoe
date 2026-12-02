using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable]
    public sealed class RegionalRevoltDef
    {
        public string id,name,description,unit="",earlyRecruit="";
        public int age,count;
        public Cost cost,returnCost,crates;
        public float seconds,haciendaFoodBonus,recruitmentBonus;
        public string[] cards=Array.Empty<string>();
    }

    public partial class World
    {
        public const string Mexico="mexico";
        public const string MexicanHacienda="mx_hacienda";
        public const string MexicanSurveyor="mx_surveyor";
        public const string MexicanGuard="mx_guard";
        public const string MexicanRifleman="mx_rifle";
        public const string MexicanVaquero="mx_vaquero";
        public const string RegionalRevoltJob="RegionalRevolt";
        const float HaciendaFoodPerSecond=.55f;

        public RegionalRevoltDef MexicanRevolt(int player)=>RegionalRevolt(Rules,P(player)?.regionalRevolt);
        static RegionalRevoltDef RegionalRevolt(RuleCatalog rules,string id)=>string.IsNullOrEmpty(id)?null:
            Array.Find(rules.regionalRevolts,route=>route.id==id);

        public Cost AgeCommitmentCost(int player,int age)=>AgeCommitmentCost(Rules,P(player),age);
        static Cost AgeCommitmentCost(RuleCatalog rules,PlayerState player,int age)=>
            RegionalRevolt(rules,player?.regionalRevolt) is RegionalRevoltDef route&&age==route.age+1
                ?route.returnCost:rules.Age(age)?.cost??new Cost();

        public string RegionalRevoltReason(int player,EntityState town,RegionalRevoltDef route)
        {
            var state=P(player);
            if(state?.civilization!=Mexico||route==null)return "Choose a Mexican regional revolt";
            if(IndependenceActive)return "Regional revolts are unavailable in Independence";
            if(!IsPlayerActive(player)||IsMatchEnded||Paused)return "Resume a live match";
            if(town==null||town.owner!=player||!town.Alive||!town.Complete||town.def.id!="town")return "Select your completed town center";
            if(!string.IsNullOrEmpty(state.regionalRevolt))return "Reunify before choosing another revolt";
            if(state.age!=route.age||state.age>=MaxAge||state.technologies.Contains(route.id))return "Requires age "+route.age+" with another age available";
            if(town.queue.Count>=6||PoliticalCommitmentQueued(player))return "Finish or cancel your current political decision";
            return CanAfford(player,route.cost)?"":"Need "+route.cost;
        }

        private CommandResult StartRegionalRevolt(GameCommand command,EntityState town)
        {
            var route=RegionalRevolt(Rules,command.choice);
            string reason=RegionalRevoltReason(command.player,town,route);
            if(reason!="")return CommandResult.Fail(reason);
            Pay(command.player,route.cost,town.id,route.name);
            town.queue.Add(new ProductionJob{kind=RegionalRevoltJob,item=route.id,paid=route.cost,duration=route.seconds});
            Emit("RegionalRevoltQueued",command.player,town.id,route.id);
            return CommandResult.Ok(route.name+" queued");
        }

        private void CompleteRegionalRevolt(EntityState town,ProductionJob job)
        {
            var route=RegionalRevolt(Rules,job.item);
            var state=Players[town.owner];
            town.queue.RemoveAt(0);
            state.regionalRevolt=route.id;
            ApplyTechnology(state.id,route.id);
            if(route.count>0)state.rewards.Add(new RewardJob{unit=route.unit,count=route.count});
            if(route.crates.food+route.crates.wood+route.crates.coin>0)state.rewards.Add(new RewardJob{crates=route.crates});
            state.ageHistory.Add(route.name+" @ "+Time.ToString("0.0")+"s");
            Emit("RegionalRevoltCompleted",state.id,town.id,route.id);
        }

        private void ReunifyMexico(EntityState town)
        {
            var state=Players[town.owner];
            if(string.IsNullOrEmpty(state.regionalRevolt))return;
            string route=state.regionalRevolt;
            state.regionalRevolt="";
            Emit("MexicoReunified",state.id,town.id,route);
        }

        public float MexicanHaciendaFoodRate(int player)=>HaciendaFoodPerSecond*(1+(MexicanRevolt(player)?.haciendaFoodBonus??0));
        private float RegionalTrainingRate(int player,EntityDef unit)
        {
            var route=MexicanRevolt(player);
            return route!=null&&route.earlyRecruit==unit.id?1+route.recruitmentBonus:1;
        }

        private static bool PriorRegionalCard(RuleCatalog rules,PlayerSnapshot saved,CardDef card)
        {
            if(saved.state.civilization!=Mexico||card.civilization!=Mexico)return false;
            var route=RegionalRevolt(rules,card.regionalRevolt);
            return route!=null&&Array.IndexOf(route.cards,card.id)>=0&&Array.IndexOf(saved.technologies,route.id)>=0;
        }

        private static void ValidateMexicanRevoltSnapshot(RuleCatalog rules,WorldSnapshot snapshot,PlayerSnapshot saved,Action<bool,string> require)
        {
            var state=saved.state;
            if(!string.IsNullOrEmpty(state.regionalRevolt))
            {
                var active=RegionalRevolt(rules,state.regionalRevolt);
                require(state.civilization==Mexico&&active!=null&&active.age==state.age&&state.age<snapshot.maxAge&&
                    Array.IndexOf(saved.technologies,state.regionalRevolt)>=0,"active regional revolt");
            }
            int completedAges=0;
            foreach(var route in rules.regionalRevolts)
            {
                if(Array.IndexOf(saved.technologies,route.id)<0)continue;
                int mask=1<<route.age;
                require(state.civilization==Mexico&&route.age<=state.age&&(completedAges&mask)==0&&
                    (route.age<state.age||state.regionalRevolt==route.id),"regional revolt history");
                completedAges|=mask;
            }
        }

        private static void ValidateRegionalRevoltJob(RuleCatalog rules,WorldSnapshot snapshot,EntitySnapshot entity,ProductionJob job,
            Action<bool,string> require)
        {
            int owner=entity.state.owner;
            var route=RegionalRevolt(rules,job.item);
            var state=owner>=0?snapshot.players[owner].state:null;
            require(state!=null&&state.civilization==Mexico&&state.age<snapshot.maxAge&&string.IsNullOrEmpty(state.regionalRevolt)&&
                route!=null&&route.age==state.age&&entity.state.Alive&&entity.state.Complete&&entity.definition=="town"&&
                job.count==1&&job.population==0&&job.elapsed<=job.duration&&job.duration==route.seconds&&job.paid.Equals(route.cost),
                "regional revolt commitment");
        }
    }
}
