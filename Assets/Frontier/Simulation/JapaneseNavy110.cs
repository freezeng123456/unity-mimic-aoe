using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Fune="fune",Atakebune="atakebune",Tekkousen="tekkousen";

        public EntityDef FishingShipDefinition(int player)=>Rules.Entity(Players[player].civilization==Japanese?Fune:"fishing_boat");
        public EntityDef TransportShipDefinition(int player)=>Rules.Entity(Players[player].civilization==Japanese?Fune:
            HasFederalSloops(Players[player].civilization)&&Rules.Entity(FederalSloop)!=null?FederalSloop:"transport_ship");
        public EntityDef PatrolShipDefinition(int player)=>Rules.Entity(Players[player].civilization switch{Japanese=>Atakebune,Denmark=>DanishCutter,Inca=>IncaRaft,UnitedStates or Mexico when Rules.Entity(FederalSloop)!=null=>FederalSloop,_=>"gunboat"});
        public EntityDef BombardmentShipDefinition(int player)=>Rules.Entity(Players[player].civilization switch{Japanese=>Tekkousen,Inca=>IncaRaft,_=>"monitor"});

        private static bool AtakebuneCanTrain(EntityDef unit)=>unit?.kind==EntityKind.Unit&&unit.civilization==Japanese&&
            !unit.waterborne&&unit.producer=="barracks"&&(unit.tags&Tags.Infantry)!=0;

        private bool FindShoreRecruitPositions(EntityState ship,int count,EntityDef unit,out List<Vector2> positions)
        {
            positions=new List<Vector2>();
            if(!IsWater(ship.position)||!WaterNavigation.IsWalkable(ship.position,ship.def.radius))return false;
            float reach=ship.def.radius+unit.radius+3.85f;
            for(float distance=1;distance<=reach&&positions.Count<count;distance+=.5f)
                for(int slot=0;slot<24&&positions.Count<count;slot++)
                {
                    float angle=slot*(Mathf.PI/12);
                    var point=ship.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*distance;
                    if(IsWater(point)||IsBridge(point)||IsBridgeApproach(point)||
                        !Navigation.IsWalkable(point,unit.radius)||Fog.At(ship.owner,point)!=VisibilityState.Visible||
                        PositionOccupied(point,unit.radius,null,true))continue;
                    if(positions.Count>0&&!Navigation.ClearLine(positions[0],point,unit.radius))continue;
                    float separation=unit.radius*2+.35f;
                    if(positions.Exists(other=>(other-point).sqrMagnitude<separation*separation))continue;
                    if(HasDirectLandingShore(ship.position,point))positions.Add(point);
                }
            return positions.Count==count;
        }

        // Keep the whole batch on one reachable bank. The short transfer may
        // cross water once, but never a bridge, an intervening bank or a wall.
        private bool HasDirectLandingShore(Vector2 start,Vector2 end)
        {
            int steps=Mathf.CeilToInt(Vector2.Distance(start,end)*2);
            bool ashore=false;
            for(int i=1;i<=steps;i++)
            {
                var sample=Vector2.Lerp(start,end,i/(float)steps);
                if(IsBridge(sample)||IsBridgeApproach(sample))return false;
                if(IsWater(sample))
                {
                    if(ashore||!WaterNavigation.IsWalkable(sample,0))return false;
                }
                else
                {
                    if(!Navigation.IsWalkable(sample,0))return false;
                    ashore=true;
                }
            }
            return ashore;
        }
    }
}
