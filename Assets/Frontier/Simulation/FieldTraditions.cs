using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        // Trace the real road network backwards, then collect volunteers from
        // the nearest connected town. Held, fighting and busy units keep their orders.
        string RoadMarchReason(EntityState destination,out List<int> column,out List<Vector2> legs)
        {
            column=new List<int>();legs=new List<Vector2>();
            if(!IncaRoadToTown(destination.id))return "Connect a road to a town";
            var next=new Dictionary<int,int>{{destination.id,0}};
            var approach=new Dictionary<int,Vector2>();
            var frontier=new Queue<int>();frontier.Enqueue(destination.id);
            int capacity=Tier(Players[destination.owner],4,6,8);
            while(frontier.Count>0)
            {
                var id=frontier.Dequeue();var node=Get(id);
                if(node.def.id=="town")
                {
                    foreach(var troop in TraditionNeighbors(node,14,e=>e.Military&&!e.def.waterborne&&
                        (e.def.tags&Tags.Infantry)!=0&&!e.hold&&e.attackTarget==0&&e.orders.Count==0))
                    {
                        column.Add(troop.id);
                        if(column.Count==capacity)break;
                    }
                    if(column.Count==0)continue;
                    while(id!=destination.id)
                    {
                        legs.Add(approach[id]);id=next[id];
                    }
                    // Preflight the normal fallback slots along the whole road.
                    // No command or recharge starts if even one stop is blocked.
                    float spacing=1.8f;
                    foreach(int member in column)spacing=Mathf.Max(spacing,Get(member).def.radius*4+.3f);
                    foreach(var leg in legs)
                        if(Navigation.FormationSlots(leg,column.Count,spacing).Count<column.Count)
                            return "No room for this formation in its movement channel";
                    return "";
                }
                foreach(var road in IncaRoads)
                {
                    if(road.Owner!=destination.owner||road.From!=id&&road.To!=id)continue;
                    int neighbor=road.From==id?road.To:road.From;
                    if(next.ContainsKey(neighbor))continue;
                    next.Add(neighbor,id);approach.Add(neighbor,road.From==id?road.Start:road.End);
                    frontier.Enqueue(neighbor);
                }
            }
            return "Gather idle infantry near a connected town";
        }

        CommandResult MarchRoadColumn(EntityState destination)
        {
            RoadMarchReason(destination,out var column,out var legs);
            var ids=column.ToArray();
            var p=Players[destination.owner];
            for(int i=0;i<legs.Count;i++)
            {
                var result=Issue(new GameCommand{player=p.id,kind=CommandKind.Order,order=OrderKind.Move,actors=ids,
                    point=legs[i],formation=MovementFormation.Column,append=i!=0});
                if(!result.accepted)return result;
            }
            p.tradition.site=destination.id;p.tradition.until=Time+24;
            Emit("RoadColumn",p.id,destination.id,"Road muster",ids.Length);
            return CommandResult.Ok();
        }

        public bool InWoodlandCover(EntityState unit)
        {
            if(unit==null||!unit.hold||unit.def.id is not (HaudArcher or HaudMarksman)||
                !unit.Alive||unit.garrisonedIn!=0||unit.owner<0||Time<unit.revealedUntil)return false;
            var p=Players[unit.owner];
            if(p.civilization!=Haudenosaunee||TraditionSite(p.id) is not EntityState lodge)return false;
            int radius=Tier(p,18,23,28);
            if((unit.position-lodge.position).sqrMagnitude>radius*radius)return false;
            return WoodlandNearby(unit);
        }

        internal bool WoodlandNearby(EntityState unit)
        {
            foreach(var tree in Nearby(unit.position,4))
                if(tree.def.id=="tree"&&tree.remaining>0)return true;
            return false;
        }

        public bool FederalLine(EntityState unit)
        {
            if(unit==null||!unit.hold||unit.def.id is not (AmericanRegular or AmericanRifleman)||
                !unit.Alive||unit.garrisonedIn!=0||unit.owner<0||Players[unit.owner].civilization!=UnitedStates||
                TraditionSite(unit.owner)==null)return false;
            string companion=unit.def.id==AmericanRegular?AmericanRifleman:AmericanRegular;
            foreach(var partner in Nearby(unit.position,LineReach))
                if(partner.owner==unit.owner&&partner.hold&&partner.def.id==companion&&partner.garrisonedIn==0)return true;
            return false;
        }

        // One staffed ward can save one nearby infantryman. The same unit
        // occupies a real bed and remains wounded until the player releases it.
        bool TryFieldEvacuation(EntityState unit,int attacker)
        {
            if(unit.owner<0||attacker<0||!AreEnemies(unit.owner,attacker)||!unit.Military||unit.garrisonedIn!=0||
                unit.def.waterborne||(unit.def.tags&(Tags.Infantry|Tags.Explorer))!=Tags.Infantry||
                unit.def.id==RegentDefinition||unit.def.healthDecay>0)return false;
            var p=Players[unit.owner];
            if(p.civilization!="malta"||Time<p.tradition.until||TraditionSite(unit.owner) is not EntityState hall||
                hall.occupants.Count>=hall.def.garrison||!CanUseShelter(unit,hall)||
                (unit.position-hall.position).sqrMagnitude>ReliefReach*ReliefReach||!DryResourceConnection(unit.position,hall.position))return false;
            if(!Entities.Exists(e=>e.owner==p.id&&e.Alive&&e.def.id=="malta_surgeon"&&
                (e.garrisonedIn==hall.id||e.garrisonedIn==0&&(e.position-hall.position).sqrMagnitude<=SurgeonReach*SurgeonReach)))return false;
            var fee=new Cost(45,0,0);
            if(!CanAfford(p.id,fee))return false;
            Pay(p.id,fee,hall.id,"Field evacuation",unit.id);
            unit.hp=MaxHp(unit)*.2f;unit.garrisonedIn=hall.id;
            unit.orders.Clear();InvalidateCommandPath(unit);unit.attackTarget=0;unit.fireAt=-1;unit.hold=false;
            unit.hillsideWound=default;unit.meleeSnareUntil=0;unit.cordBindUntil=0;
            ClearHealing076(unit);ClearPatientHealingLinks076(unit);BreakStealth075(unit);
            hall.occupants.Add(unit.id);unit.status="Garrisoned";
            p.tradition.until=Time+Tier(p,65,50,35);
            Emit("FieldEvacuation",p.id,hall.id,"Field evacuation",unit.hp,unit.id);
            return true;
        }

        string MoveCampReason(EntityState tent,out Vector2 point)
        {
            point=default;
            if(tent.queue.Count>0)return "Wait for the training queue";
            var chief=Entities.Find(e=>e.Alive&&e.owner==tent.owner&&e.def.id==LakotaWarChief&&e.garrisonedIn==0);
            if(chief==null)return "Bring the war chief into the field";
            if((chief.position-tent.position).sqrMagnitude<12*12)return "Move the chief at least 12 from the camp";
            var fee=PaymentReason(tent.owner,new Cost(0,20,0));
            if(fee!="")return fee;
            for(int ring=0;ring<3;ring++)for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6;
                var candidate=chief.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(4+ring*2);
                if(!DryResourceConnection(chief.position,candidate)||CanBuild(tent.owner,LakotaTeepee,candidate,true)!="")continue;
                point=candidate;return "";
            }
            return "Clear a camp site near the chief";
        }

        void MoveCamp(EntityState tent)
        {
            MoveCampReason(tent,out var point);
            Pay(tent.owner,new Cost(0,20,0),tent.id,"Move camp");
            SetBuildingObstacle(tent,false);
            tent.position=tent.previousPosition=tent.origin=point;
            tent.rally=point+Vector2.down*(tent.def.depth*.5f+3);tent.rallyTarget=0;tent.rallyResource=ResourceKind.None;
            SetBuildingObstacle(tent,true);
            RebuildSpatial();
            Emit("CampMoved",tent.owner,tent.id,"Move camp",position:point);
        }
    }
}
