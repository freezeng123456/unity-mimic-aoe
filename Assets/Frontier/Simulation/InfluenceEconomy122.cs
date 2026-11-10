using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        private const float InfluenceLimit=1000000;
        private readonly struct InfluenceOrder
        {
            public readonly string Civilization,Site,Alliance;
            public readonly int Cost;
            public readonly bool Research;
            public InfluenceOrder(string civilization,string site,int cost,string alliance="",bool research=false)
            {Civilization=civilization;Site=site;Cost=cost;Alliance=alliance;Research=research;}
        }

        private static InfluenceOrder InfluenceQuote(string item)=>item switch
        {
            Maigadi=>new InfluenceOrder(Hausa,HausaPalace,190),
            HausaCannon=>new InfluenceOrder(Hausa,HausaPalace,320),
            HausaAkanMusketeer=>new InfluenceOrder(Hausa,HausaPalace,125,HausaAkanAlliance),
            HausaBerberCamel=>new InfluenceOrder(Hausa,HausaPalace,145,HausaBerberAlliance),
            SebastopolMortar=>new InfluenceOrder(Ethiopian,EthiopianPalace,360),
            EthiopianPortugueseMusketeer=>new InfluenceOrder(Ethiopian,EthiopianPalace,140,EthiopianJesuitAlliance),
            EthiopianSomaliJavelin=>new InfluenceOrder(Ethiopian,EthiopianPalace,115,EthiopianSomaliAlliance),
            EthiopianMiningHymns=>new InfluenceOrder(Ethiopian,MountainMonastery,110,research:true),
            _=>default
        };

        public int InfluenceCost(string item)=>InfluenceQuote(item).Cost;

        public static bool UsesInfluence(string civilization)=>civilization==Hausa||civilization==Ethiopian;

        private void ChangeInfluence(int player,float amount)
            =>Players[player].influence=Mathf.Clamp(Players[player].influence+amount,0,InfluenceLimit);

        private string InfluenceOrderReason(int player,EntityState site,string item,bool research,int count)
        {
            var quote=InfluenceQuote(item);
            if(quote.Cost==0)return "";
            if(quote.Civilization!=Players[player].civilization||quote.Site!=site.def.id||quote.Research!=research||count!=1)
                return "Requires "+Rules.Entity(quote.Site).name;
            if(quote.Alliance!=""&&!Players[player].technologies.Contains(quote.Alliance))
                return "Requires "+Rules.Tech(quote.Alliance).name;
            return Players[player].influence<quote.Cost?"Need "+quote.Cost+" Influence":"";
        }

        private float PayInfluence(int player,int site,string item)
        {
            int amount=InfluenceCost(item);
            if(amount>0)ChangePaidInfluence(player,site,item,-amount,"Paid");
            return amount;
        }

        private void ChangePaidInfluence(int player,int site,string item,float amount,string action)
        {
            ChangeInfluence(player,amount);
            string prefix=Players[player].civilization==Hausa?"HausaInfluence":"EthiopianInfluence";
            Emit(prefix+action,player,site,item,Mathf.Abs(amount));
        }

        private static bool ValidInfluenceOrder(RuleCatalog rules,PlayerSnapshot owner,EntityState site,
            EntityDef definition,ProductionJob job,InfluenceOrder quote)
        {
            var unit=quote.Research?null:rules.Entity(job.item);
            var tech=quote.Research?rules.Tech(job.item):null;
            int age=unit?.age??tech?.age??int.MaxValue;
            float duration=unit?.time??tech?.time??-1;
            return owner!=null&&owner.state.civilization==quote.Civilization&&owner.state.age>=age&&
                site.Alive&&site.Complete&&definition.id==quote.Site&&job.kind==(quote.Research?"Research":"Train")&&
                (quote.Alliance==""||Array.IndexOf(owner.technologies,quote.Alliance)>=0)&&
                job.count==1&&job.population==(unit?.population??0)&&job.paid.Equals(unit?.cost??tech?.cost??new Cost())&&
                job.paidInfluence==quote.Cost&&job.duration==duration&&job.elapsed<=job.duration;
        }
    }
}
