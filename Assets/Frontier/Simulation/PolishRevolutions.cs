using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string PolishFrontierHost="rev_polish_frontier";
        public const string PolishLivonianLeague="rev_polish_livonia";
        public const string PolishWarsawDirectorate="rev_polish_warsaw";
        public const string PolishHungarianUprising="rev_polish_hungary";
        public const string PolishAmericanVolunteers="rev_polish_america";
        public const string PolishGrenzer="pl_grenzer", PolishHonved="pl_honved", PolishMagyarHussar="pl_magyar_hussar";
        public const string PolishContinentalMilitia="pl_continental_militia", PolishSharpshooter="pl_continental_sharpshooter", PolishPulaskiUhlan="pl_pulaski_uhlan";
        internal const string PolishBorderDrill="pl_hungary_border_drill", PolishContinentalDrill="pl_america_continental_drill";
        public const string PolishLegionLine="pl_legion_line";
        public const string PolishArsenalGun="pl_arsenal_gun";
        public const string PolishFrontierArcher="pl_frontier_archer";
        public const string PolishOrderFootman="pl_order_footman";
        public const string PolishCharterBastion="pl_charter_bastion";
        public const float CharterTradeRadius=17;

        public bool HasPolishFrontierHost(int player)=>P(player)?.revolutionId==PolishFrontierHost;
        public bool HasPolishLivonianLeague(int player)=>P(player)?.revolutionId==PolishLivonianLeague;
        public bool HasPolishWarsawDirectorate(int player)=>P(player)?.revolutionId==PolishWarsawDirectorate;

        public bool HasPolishHungarianUprising(int player)=>P(player)?.revolutionId==PolishHungarianUprising;
        private static bool TrainablePolishLevy(string definition)=>definition is PolishGrenzer or PolishContinentalMilitia;

        private void GrantMagyarTowerReserve(EntityState tower)
        {
            if(tower.def.id!="tower"||!HasPolishHungarianUprising(tower.owner))return;
            P(tower.owner).rewards.Add(new RewardJob{unit=PolishMagyarHussar,count=1});
            Emit("MagyarTowerReserve",tower.owner,tower.id,"Watchtower called a Magyar Hussar",1);
        }

        public bool PolishBastionProtects(int player,Vector2 bastion,EntityState post)
        {
            return post!=null&&post.Alive&&post.Complete&&post.def.id=="trade_post"&&post.owner==player&&
                (bastion-post.position).sqrMagnitude<=CharterTradeRadius*CharterTradeRadius&&
                DryResourceConnection(bastion,post.position);
        }

        public bool PolishCharteredTrade(EntityState post)
        {
            if(!HasPolishLivonianLeague(post.owner))return false;
            foreach(var bastion in Nearby(post.position,CharterTradeRadius))
                if(bastion.def.id==PolishCharterBastion&&bastion.Complete&&bastion.owner==post.owner&&
                    PolishBastionProtects(post.owner,bastion.position,post))return true;
            return false;
        }

        private float PolishFrontierHarvest(int player,EntityState resource)
            =>HasPolishFrontierHost(player)&&resource.owner==player&&resource.def.id==PolishFolwark?1.2f:1f;
    }
}
