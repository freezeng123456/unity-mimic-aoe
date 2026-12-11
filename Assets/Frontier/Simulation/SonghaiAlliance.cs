using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string SonghaiCharter="hausa_songhai_charter";
        public const string SonghaiCampBuilder="hausa_songhai_camp_builder";
        public const string SonghaiRaid="hausa_songhai_raid";
        public const string TimbuktuChronicle="hausa_timbuktu_chronicle";
        public const string MansaMusaEpic="hausa_mansa_musa_epic";
        public const string HausaRaider="hausa_raider";
        private const string SonghaiAgePrefix="hausa_songhai_alliance_";
        private const float SonghaiCombatCap=30000,SonghaiMiningCap=1000000,SonghaiTradeCap=20000;
        private readonly bool songhaiRulesEnabled;
        static readonly string[] SonghaiCampProjects={"barracks","stable","tower"};

        public bool HasSonghaiAlliance(int player)
            =>P(player)?.civilization==Hausa&&P(player).technologies.Contains(SonghaiCharter);

        private static bool SonghaiResearch(string id)=>id is SonghaiRaid or TimbuktuChronicle or MansaMusaEpic;
        private static bool SonghaiAgeChoice(string id)=>id?.StartsWith(SonghaiAgePrefix,StringComparison.Ordinal)==true;
        public static bool SonghaiRaidProducer(string building)=>building is "town" or "tower";

        private bool TracksSonghai(PlayerState player)=>songhaiRulesEnabled&&player?.civilization==Hausa;

        private void RecordSonghaiDefeat(int player,EntityState target)
        {
            var p=P(player);
            if(!TracksSonghai(p)||!AreEnemies(player,target.owner)||p.technologies.Contains(TimbuktuChronicle))return;
            var cost=target.def.cost;
            float resources=cost.food+cost.wood+cost.coin;
            if(target.def.kind==EntityKind.Building)p.songhaiDefeatedBuildings=Mathf.Min(SonghaiCombatCap,p.songhaiDefeatedBuildings+resources);
            if(target.def.kind==EntityKind.Unit)p.songhaiDefeatedUnits=Mathf.Min(SonghaiCombatCap,p.songhaiDefeatedUnits+resources);
        }

        private void RecordSonghaiMining(int player,float amount)
        {
            var p=P(player);
            if(TracksSonghai(p)&&!p.technologies.Contains(MansaMusaEpic))
                p.songhaiMineIncome=Mathf.Min(SonghaiMiningCap,p.songhaiMineIncome+amount);
        }

        private void RecordSonghaiTrade(PlayerState player,float amount)
        {
            if(TracksSonghai(player)&&!player.technologies.Contains(MansaMusaEpic))
                player.songhaiTradeGoods=Mathf.Min(SonghaiTradeCap,player.songhaiTradeGoods+amount);
        }

        public float SonghaiPayout(int player,string technology)
        {
            var p=P(player);
            if(p==null)return 0;
            return .1f*(technology switch
            {
                TimbuktuChronicle=>p.songhaiDefeatedUnits+p.songhaiDefeatedBuildings,
                MansaMusaEpic=>p.songhaiMineIncome+p.songhaiTradeGoods,
                _=>0
            });
        }

        private void DeliverSonghaiPayout(PlayerState player,string technology)
        {
            float payout=SonghaiPayout(player.id,technology);
            if(technology==TimbuktuChronicle)ChangeInfluence(player.id,payout);
            else
            {
                var coin=new Cost(0,0,payout);
                player.resources+=coin;player.passiveIncome+=coin;
            }
            Emit("SonghaiPayout",player.id,0,technology,payout);
        }

        private static bool ValidSonghaiHistory(RuleCatalog rules,PlayerSnapshot player)
        {
            var p=player.state;
            if(!SnapshotCodec.Finite(p.songhaiDefeatedUnits)||!SnapshotCodec.Finite(p.songhaiDefeatedBuildings)||
                !SnapshotCodec.Finite(p.songhaiMineIncome)||!SnapshotCodec.Finite(p.songhaiTradeGoods))return false;
            if(p.songhaiDefeatedUnits<0||p.songhaiDefeatedUnits>SonghaiCombatCap||p.songhaiDefeatedBuildings<0||p.songhaiDefeatedBuildings>SonghaiCombatCap||
                p.songhaiMineIncome<0||p.songhaiMineIncome>SonghaiMiningCap||p.songhaiTradeGoods<0||p.songhaiTradeGoods>SonghaiTradeCap)return false;
            bool charter=Array.IndexOf(player.technologies,SonghaiCharter)>=0;
            bool research=Array.IndexOf(player.technologies,MansaMusaEpic)>=0||Array.IndexOf(player.technologies,TimbuktuChronicle)>=0;
            bool history=p.songhaiDefeatedUnits+p.songhaiDefeatedBuildings+p.songhaiMineIncome+p.songhaiTradeGoods>0;
            return Array.IndexOf(player.technologies,SonghaiRaid)<0&&
                (!history&&!charter&&!research||rules.Tech(SonghaiCharter)!=null&&p.civilization==Hausa&&
                    (!charter||p.age>=2)&&(!research||charter));
        }

        internal static bool RemoveSonghaiRules(RuleCatalog rules)
        {
            if(rules.Tech(SonghaiCharter)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=SonghaiCampBuilder);
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=SonghaiCharter&&!SonghaiResearch(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>!SonghaiAgeChoice(choice.id)||choice.age==2);
            var original=Array.Find(rules.ageChoices,choice=>SonghaiAgeChoice(choice.id)&&choice.age==2);
            original.description="Receive 220 wood for civilian infrastructure.";
            original.tech="";original.unit="";original.count=0;original.crates=new Cost(0,220,0);
            return true;
        }
    }
}
