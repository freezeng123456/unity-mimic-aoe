using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        private struct FormationMarch
        {
            public int members;
            public float arrival;
            public bool constrained;
        }

        // A zero sequence preserves the original movement of older saves and recordings.
        private int nextFormationGroup=1;
        internal bool FormationMarchEnabled=>nextFormationGroup>0;
        private readonly Dictionary<int,FormationMarch> formationMarches=new Dictionary<int,FormationMarch>();

        private void ObserveFormationMarch(EntityState unit,float speed)
        {
            if(nextFormationGroup<=1||unit.orders.Count==0||!IsPlayerActive(unit.owner))return;
            var order=unit.orders.Peek();
            if(order.formationGroup==0)return;
            formationMarches.TryGetValue(order.formationGroup,out var march);
            march.members++;
            if(!march.constrained)
            {
                var goal=order.hasResolvedPoint?order.resolvedPoint:order.point;
                if(speed<=0||!FormationRouteIsOpen(unit,goal))march.constrained=true;
                else march.arrival=Mathf.Max(march.arrival,Vector2.Distance(unit.position,goal)/speed);
            }
            formationMarches[order.formationGroup]=march;
        }

        private bool FormationRouteIsOpen(EntityState unit,Vector2 destination)
        {
            // Through traffic, detours and an ongoing attack use existing pathing.
            if(unit.fireAt>=0||unit.shielded||Time<unit.shieldReadyAt||IsTrainingTransportRecruiting(unit)||
                unit.orders.Peek().kind==OrderKind.AttackMove&&unit.attackTarget!=0||
                unit.detourUntil>Time||unit.pathAvoidsAllies||InBridgeSteeringArea084(unit))return false;
            return (unit.position-destination).sqrMagnitude<.05f*.05f||
                unit.path.Count>0&&unit.pathIndex==unit.path.Count-1&&unit.pathVersion==NavigationFor(unit).Version&&
                (unit.pathGoal-destination).sqrMagnitude<.04f&&(unit.path[unit.pathIndex]-destination).sqrMagnitude<.04f;
        }

        private float FormationTravelSpeed(EntityState unit,UnitOrder order,Vector2 destination,float speed)
        {
            if(order==null||order.formationGroup==0||
                !formationMarches.TryGetValue(order.formationGroup,out var march)||march.members<2||march.constrained||
                march.arrival<=.01f||!FormationRouteIsOpen(unit,destination))return speed;
            // Permit a member already near its slot to finish without crawling.
            return Mathf.Min(speed,Mathf.Max(.8f,Vector2.Distance(unit.position,destination)/march.arrival));
        }
    }
}
