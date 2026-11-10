using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string LakotaTribalMarketplace="lakota_tribal_marketplace";
        public const float TribalMarketplaceLinkRadius=6f;
        public const int TribalMarketplaceWorkerLimit=10;

        public EntityState TribalMarketplaceMine(EntityState market)
            =>market?.def.id==LakotaTribalMarketplace?Get(market.monasteryMine):null;

        public EntityState TribalMarketplaceAtMine(int mineId)
        {
            if(mineId<=0)return null;
            foreach(var market in Entities)
                if(market.Alive&&market.def.id==LakotaTribalMarketplace&&market.monasteryMine==mineId)return market;
            return null;
        }

        public EntityState TribalMarketplaceGatherTarget(int player,EntityState market)
            =>market?.def.id==LakotaTribalMarketplace&&market.owner==player&&market.Complete&&IsVisible(player,market)?
                TribalMarketplaceMine(market):null;

        private EntityState VisibleTribalMarketplaceMine(int player,EntityDef definition,Vector2 point)
        {
            EntityState nearest=null;
            float distanceLimit=TribalMarketplaceLinkRadius*TribalMarketplaceLinkRadius;
            foreach(var mine in Entities)
            {
                if(mine.def.id!="mine"||mine.owner!=-1||mine.remaining<=0||!IsVisible(player,mine))continue;
                float distance=(mine.position-point).sqrMagnitude;
                if(distance>distanceLimit||distance==distanceLimit&&nearest!=null&&mine.id>=nearest.id||
                    !AdjacentTribalMarketplaceMine(definition,point,mine.def,mine.position)||
                    !DryResourceConnection(point,mine.position)||TribalMarketplaceAtMine(mine.id)!=null)continue;
                nearest=mine;
                distanceLimit=distance;
            }
            return nearest;
        }

        private static bool AdjacentTribalMarketplaceMine(EntityDef market,Vector2 point,EntityDef mine,Vector2 deposit)
        {
            var delta=deposit-point;
            if(delta.sqrMagnitude>TribalMarketplaceLinkRadius*TribalMarketplaceLinkRadius)return false;
            return RectangleDistance(delta,-market.width*.5f,market.width*.5f,market.depth*.5f)>mine.radius;
        }

        private bool TribalMarketplaceCanWork(int player,EntityState mine)
            =>TribalMarketplaceAtMine(mine.id) is EntityState market&&market.owner==player&&market.Complete;

        private bool TribalMarketplaceHasRoom(EntityState workplace,EntityState worker,int mine)
        {
            int ahead=0;
            float radius=Mathf.Max(workplace.def.width,workplace.def.depth)*.71f+worker.def.radius+2;
            foreach(var other in Nearby(workplace.position,radius))
            {
                if(other.id>=worker.id||other.owner!=worker.owner||!other.Worker||other.def.waterborne||
                    other.garrisonedIn!=0||!other.Complete||other.orders.Count==0||EdgeDistance(other,workplace)>1.5f)continue;
                var order=other.orders.Peek();
                if(order.kind==OrderKind.Gather&&order.target==mine&&++ahead>=TribalMarketplaceWorkerLimit)return false;
            }
            return true;
        }
    }
}
