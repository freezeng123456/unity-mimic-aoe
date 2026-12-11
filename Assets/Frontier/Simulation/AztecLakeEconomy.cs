using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Aztec="aztec";
        public const string AztecChinampa="aztec_chinampa";
        public const string AztecCausewayLodge="aztec_causeway_lodge";
        public const string AztecSiegeHouse="aztec_siege_house";
        public const string AztecLakeGuide="aztec_lake_guide";
        public const string AztecCausewayGuard="aztec_causeway_guard";
        public const string AztecLakeBowman="aztec_lake_bowman";
        public const string AztecSapper="aztec_embankment_sapper";
        public const float ChinampaBankReach=7;
        public const float ChinampaIrrigationBonus=.30f;

        public EntityDef FoodFieldDefinition(int player) =>
            Rules.Entity(Players[player].civilization switch { Aztec=>AztecChinampa,Poland=>PolishFolwark,_=>"farm" });

        public bool ChinampaIrrigated(Vector2 point)
        {
            if(!Layout.HasWater)return false;
            float distance=Layout.SignedBankDistance(point);
            return distance>0&&distance<=ChinampaBankReach&&!Layout.IsBridgeApproach(point);
        }

        public float ChinampaTerrainFactor(Vector2 point,int player)
        {
            if(ChinampaIrrigated(point))return 1+ChinampaIrrigationBonus;
            return P(player)?.technologies.Contains(ReservoirGardens)==true?1.25f:1;
        }
    }
}
