using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Lakota="lakota", LakotaWarChief="lakota_war_chief", LakotaTeepee="lakota_teepee",
            LakotaWarHut="lakota_war_hut", LakotaCorral="lakota_corral", LakotaBison="lakota_bison",
            LakotaBowRider="lakota_bow_rider", LakotaAxeRider="lakota_axe_rider", LakotaRifleRider="lakota_rifle_rider",
            LakotaTokala="lakota_tokala", LakotaCetanBow="lakota_cetan_bow", LakotaClubWarrior="lakota_club_warrior";

        private void AddLakotaOpeningBison()
        {
            if(HasScenario)return;
            for(int player=0;player<Players.Length;player++)
            {
                if(Players[player].civilization!=Lakota)continue;
                var town=OpeningTownPosition(player);
                var direction=new Vector2(town.x<64?1:-1,town.y<64?1:-1);
                foreach(var offset in new[]{new Vector2(10,-1),new Vector2(13,1),new Vector2(11,4)})
                {
                    var point=town+Vector2.Scale(direction,offset);
                    Spawn(LakotaBison,-1,MapLandPosition(LakotaBison,point,player));
                }
            }
        }
    }
}
