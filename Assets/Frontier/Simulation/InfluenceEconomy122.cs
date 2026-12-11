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

        private static InfluenceOrder SpecializedInfluenceQuote(string item)=>item switch
        {
            Maigadi=>new InfluenceOrder(Hausa,HausaPalace,190),
            HausaCannon=>new InfluenceOrder(Hausa,HausaPalace,320),
            HausaAkanMusketeer=>new InfluenceOrder(Hausa,HausaPalace,125,HausaAkanAlliance),
            HausaBerberCamel=>new InfluenceOrder(Hausa,HausaPalace,145,HausaBerberAlliance),
            SebastopolMortar=>new InfluenceOrder(Ethiopian,EthiopianPalace,360),
            EthiopianPortugueseMusketeer=>new InfluenceOrder(Ethiopian,EthiopianPalace,140,EthiopianJesuitAlliance),
            EthiopianSomaliJavelin=>new InfluenceOrder(Ethiopian,EthiopianPalace,115,EthiopianSomaliAlliance),
            EthiopianMiningHymns=>new InfluenceOrder(Ethiopian,MountainMonastery,110,research:true),
            RotaryCamel=>new InfluenceOrder(Ethiopian,EthiopianPalace,450,ArabAlliance),
            AkanMining=>new InfluenceOrder(Hausa,HausaUniversity,140,AkanCharter,true),
            AkanGoldEconomy=>new InfluenceOrder(Hausa,HausaUniversity,585,HausaAkanAlliance,true),
            AkanPalmOil=>new InfluenceOrder(Hausa,HausaUniversity,90,HausaAkanAlliance,true),
            BerberCaravans=>new InfluenceOrder(Hausa,HausaUniversity,120,BerberCharter,true),
            BerberNomad=>new InfluenceOrder(Hausa,"town",120,HausaBerberAlliance),
            BerberKings=>new InfluenceOrder(Hausa,HausaUniversity,400,HausaBerberAlliance,true),
            BerberGhorfas=>new InfluenceOrder(Hausa,HausaUniversity,620,HausaBerberAlliance,true),
            KanoScholarships=>new InfluenceOrder(Hausa,HausaUniversity,120,HausaCharter,true),
            HausaBakwai=>new InfluenceOrder(Hausa,HausaUniversity,500,research:true),
            BanzaBakwai=>new InfluenceOrder(Hausa,HausaUniversity,3000,HausaBakwai,true),
            KingdomBuilder=>new InfluenceOrder(Hausa,"town",400,HausaHomeCharter),
            HausaBuilder=>new InfluenceOrder(Hausa,"town",200,HausaHomeCharter),
            KanoChronicle=>new InfluenceOrder(Hausa,HausaUniversity,600,HausaHomeCharter,true),
            Arewa=>new InfluenceOrder(Hausa,HausaUniversity,250,HausaHomeCharter,true),
            BayajiddaEpic=>new InfluenceOrder(Hausa,HausaUniversity,750,HausaHomeCharter,true),
            SonghaiRaid=>new InfluenceOrder(Hausa,"town",500,SonghaiCharter,true),
            TimbuktuChronicle=>new InfluenceOrder(Hausa,HausaUniversity,500,SonghaiCharter,true),
            MansaMusaEpic=>new InfluenceOrder(Hausa,HausaUniversity,500,SonghaiCharter,true),
            YorubaLegionary or YorubaEsoRider=>new InfluenceOrder(Hausa,HausaPalace,160,YorubaCharter),
            YorubaWrestling=>new InfluenceOrder(Hausa,HausaUniversity,540,YorubaCharter,true),
            YorubaTwins=>new InfluenceOrder(Hausa,HausaUniversity,1500,YorubaCharter,true),
            FulaniMigrations=>new InfluenceOrder(Hausa,HausaUniversity,1000,FulaniCharter,true),
            GerewolFestival=>new InfluenceOrder(Hausa,HausaUniversity,75,FulaniCharter,true),
            HausaArsenalWagon=>new InfluenceOrder(Hausa,"town",250,HausaBritishCharter),
            HausaHeavyCannon=>new InfluenceOrder(Hausa,HausaPalace,800,BritishArtilleryEngineers),
            HausaBritishFrigate=>new InfluenceOrder(Hausa,"dock",1000,HausaBritishCharter),
            BritishArtilleryEngineers=>new InfluenceOrder(Hausa,HausaUniversity,1500,HausaBritishCharter,true),
            BritishArmyResearch=>new InfluenceOrder(Hausa,HausaUniversity,3500,HausaBritishCharter,true),
            HausaCounterRifling=>new InfluenceOrder(Hausa,HausaArsenal,400,HausaBritishCharter,true),
            HausaInfantryBreastplate=>new InfluenceOrder(Hausa,HausaArsenal,200,HausaBritishCharter,true),
            HausaSocketBayonet=>new InfluenceOrder(Hausa,HausaArsenal,400,HausaBritishCharter,true),
            HausaCavalryCuirass=>new InfluenceOrder(Hausa,HausaArsenal,300,HausaBritishCharter,true),
            HausaRangedCaracole=>new InfluenceOrder(Hausa,HausaArsenal,460,HausaBritishCharter,true),
            HausaGunnersQuadrant=>new InfluenceOrder(Hausa,HausaArsenal,180,HausaBritishCharter,true),
            HausaHeatedShot=>new InfluenceOrder(Hausa,HausaArsenal,270,HausaBritishCharter,true),
            MoroccanMosqueWagon=>new InfluenceOrder(Hausa,"town",150,HausaMoroccanAlliance),
            MoroccanMuhbir=>new InfluenceOrder(Hausa,HausaMosque,130,HausaMoroccanAlliance),
            MoroccanZouave=>new InfluenceOrder(Hausa,HausaPalace,300,HausaMoroccanAlliance),
            ArganTreePlanting=>new InfluenceOrder(Hausa,HausaUniversity,250,HausaMoroccanAlliance,true),
            ArmaGarrisons=>new InfluenceOrder(Hausa,HausaUniversity,300,HausaMoroccanAlliance,true),
            MoroccanTownWatch=>new InfluenceOrder(Hausa,HausaMosque,120,HausaMoroccanAlliance,true),
            MoroccanGasLighting=>new InfluenceOrder(Hausa,HausaMosque,60,HausaMoroccanAlliance,true),
            MoroccanStandingArmy=>new InfluenceOrder(Hausa,HausaMosque,350,HausaMoroccanAlliance,true),
            MoroccanMassCavalry=>new InfluenceOrder(Hausa,HausaMosque,750,HausaMoroccanAlliance,true),
            MoroccanMissionFervor=>new InfluenceOrder(Hausa,HausaMosque,225,HausaMoroccanAlliance,true),
            MoroccanMercantilism=>new InfluenceOrder(Hausa,HausaMosque,1500,HausaMoroccanAlliance,true),
            MoroccanCityWalls=>new InfluenceOrder(Hausa,HausaMosque,1200,HausaMoroccanAlliance,true),
            MoroccanDrill=>new InfluenceOrder(Hausa,HausaUniversity,150,MoroccanCharter,true),
            JesuitSchools=>new InfluenceOrder(Ethiopian,MountainMonastery,150,JesuitCharter,true),
            PortuguesePowder=>new InfluenceOrder(Ethiopian,MountainMonastery,160,PortugueseCharter,true),
            SomaliRunners=>new InfluenceOrder(Ethiopian,MountainMonastery,120,SomaliCharter,true),
            BerberaSeaport=>new InfluenceOrder(Ethiopian,MountainMonastery,500,EthiopianSomaliAlliance,true),
            SomaliCoinage=>new InfluenceOrder(Ethiopian,MountainMonastery,450,EthiopianSomaliAlliance,true),
            _=>default
        };

        static InfluenceOrder InfluenceQuote(RuleCatalog rules,string civilization,string item)
        {
            if(UsesInfluence(civilization)&&(item==LeviedGunner||IsPublicMercenary(item))&&AfricanRecruitmentEnabled(rules))
            {
                int cost=item==LeviedGunner?90:Mathf.RoundToInt(rules.Entity(item)?.cost.coin??0);
                return new InfluenceOrder(civilization,ContractHouseFor(civilization),cost);
            }
            return SpecializedInfluenceQuote(item);
        }

        public int InfluenceCost(string item)=>SpecializedInfluenceQuote(item).Cost;
        public int InfluenceCost(int player,string item)
        {
            int price=InfluenceQuote(Rules,P(player)?.civilization,item).Cost;
            return LoyalPalaceUnit(item)&&HasLoyalWarriors(player)?LoyalWarriorPrice(price):price;
        }

        public static bool UsesInfluence(string civilization)=>civilization==Hausa||civilization==Ethiopian;

        private void ChangeInfluence(int player,float amount)
            =>Players[player].influence=Mathf.Clamp(Players[player].influence+amount,0,InfluenceLimit);

        private string InfluenceOrderReason(int player,EntityState site,string item,bool research,int count)
        {
            var quote=InfluenceQuote(Rules,Players[player].civilization,item);
            if(quote.Cost==0)return "";
            if(quote.Civilization!=Players[player].civilization||
                quote.Site!=site.def.id&&!(item==SonghaiRaid&&SonghaiRaidProducer(site.def.id))&&
                !(AllianceEmbassyRecruit(item)&&site.def.id==NativeEmbassy)||quote.Research!=research)
                return "Requires "+Rules.Entity(quote.Site).name;
            if(quote.Alliance!=""&&!HasAlliance(Players[player].technologies,quote.Alliance))
            {
                string alliance=Rules.Tech(quote.Alliance)?.name;
                if(alliance==null&&quote.Alliance==HausaHomeCharter)alliance=Rules.Tech(HausaCharter)?.name;
                return "Requires "+(alliance??quote.Alliance);
            }
            int total=InfluenceCost(player,item)*count;
            return Players[player].influence<total?"Need "+total+" Influence":"";
        }

        private float PayInfluence(int player,int site,string item,int count=1)
        {
            int amount=InfluenceCost(player,item)*count;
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
            if(owner==null)return false;
            if(job.item==SonghaiRaid)
                return owner.state.civilization==Hausa&&site.Alive&&site.Complete&&SonghaiRaidProducer(definition.id)&&
                    job.kind=="Research"&&job.paidInfluence==quote.Cost&&HasAlliance(owner.technologies,SonghaiCharter);
            int age=unit?.id is HausaAkanMusketeer or HausaBerberCamel or BerberNomad or HausaBuilder or EthiopianPortugueseMusketeer or EthiopianSomaliJavelin?
                MinimumTrainingAge(rules,owner.state.civilization,owner.technologies,unit,definition.id):unit?.age??tech?.age??int.MaxValue;
            float duration=unit?.time??tech?.time??-1;
            return owner.state.civilization==quote.Civilization&&owner.state.age>=age&&
                site.Alive&&site.Complete&&(definition.id==quote.Site||AllianceEmbassyRecruit(job.item)&&definition.id==NativeEmbassy)&&
                job.kind==(quote.Research?"Research":"Train")&&
                (quote.Alliance==""||HasAlliance(owner.technologies,quote.Alliance))&&
                (job.item!=Arewa||Array.IndexOf(owner.technologies,KanoChronicle)>=0)&&
                job.count<=(unit?.batch??1)&&job.population==(unit?.population??0)*job.count&&
                job.paid.Equals(IsPublicMercenary(job.item)?new Cost():(unit?.cost??tech?.cost??new Cost())*job.count)&&
                (job.paidInfluence==quote.Cost*job.count||LoyalPalaceUnit(job.item)&&
                    Array.IndexOf(owner.technologies,LoyalWarriors)>=0&&job.paidInfluence==LoyalWarriorPrice(quote.Cost)*job.count)&&
                job.duration==duration&&job.elapsed<=job.duration;
        }
    }
}
