using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string FishTrap="fish_trap";
        public const float FishTrapDockRange=16;
        private const float FishTrapBankBand=8;

        private string FishTrapFoundationReason(int player,EntityDef definition,Vector2 point)
        {
            if(!IsWater(point)||Layout.SignedBankDistance(point)<-FishTrapBankBand)
                return "Place the fish trap in nearshore water";
            if(BridgeFootprintOverlaps(point,definition.width+1,definition.depth+1))
                return "Keep bridge decks and approaches clear";
            if(!WaterNavigation.IsAreaFree(point,definition.width+.5f,definition.depth+.5f))
                return "Find clear water for the fish trap";
            foreach(var dock in Entities)
                if(dock.Alive&&dock.Complete&&dock.owner==player&&dock.def.id=="dock"&&
                    (dock.position-point).sqrMagnitude<=FishTrapDockRange*FishTrapDockRange)return "";
            return "Place within 16 m of your completed dock";
        }

        private bool CanReachFishTrapFoundation(EntityState boat,EntityDef definition,Vector2 point)
        {
            if(!IsWater(boat.position))return false;
            // Test the same work approach used by the build order. The future
            // enclosure must stay clear of both the berth and the final leg.
            var model=new EntityState{def=definition,position=point};
            var approach=WorkPoint(model,boat);
            var arrival=new EntityState{def=boat.def,position=approach};
            if(EdgeDistance(arrival,model)>1.35f||!WaterNavigation.IsWalkable(approach,boat.def.radius))
                return false;
            bool OutsideTrap(Vector2 candidate)=>!BuildingFootprintContains(definition,point,candidate,boat.def.radius+.35f);
            var path=WaterNavigation.FindPath(boat.position,approach,boat.def.radius,OutsideTrap);
            return path.Count>0&&(path[path.Count-1]-approach).sqrMagnitude<.01f;
        }

        internal static bool FishingTarget(EntityState resource)=>resource?.def.id is "fish" or FishTrap or HumpbackWhale;
    }
}
