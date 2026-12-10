using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public readonly struct PalisadeLine
    {
        public readonly Vector2 Start,Direction;
        public readonly int Count;
        public readonly string Wall,Heading,Reason;
        public readonly Cost Cost;

        internal PalisadeLine(Vector2 start,Vector2 direction,int count,string wall,string heading,string reason,Cost cost)
        {
            Start=start;Direction=direction;Count=count;Wall=wall;Heading=heading;Reason=reason;Cost=cost;
        }

        public Vector2 Center(int segment)=>Start+Direction*(1.5f+segment*World.PalisadeSegmentLength);
        public bool Valid=>Count>0&&Reason=="";
    }

    public partial class World
    {
        public const string PalisadeWall="palisade_wall",PalisadeWallNorth="palisade_wall_north";
        public const string PalisadeGate="palisade_gate",PalisadeGateNorth="palisade_gate_north";
        public const int PalisadeSegmentLength=4,PalisadeLineLimit=12;
        public const string PalisadeMasonry="palisade_masonry";
        public static readonly Cost PalisadeGateCost=new Cost(0,55,0);

        public static bool IsPalisadeWall(string item)=>item is PalisadeWall or PalisadeWallNorth;
        public static bool IsPalisadeGate(string item)=>item is PalisadeGate or PalisadeGateNorth;
        public static bool IsPalisade(string item)=>IsPalisadeWall(item)||IsPalisadeGate(item);

        public bool HasPalisadeMasonry(int player)=>P(player)?.technologies.Contains(PalisadeMasonry)==true;

        internal static bool PalisadeBlocksSegment(EntityState wall,Vector2 from,Vector2 to,float radius,out float entry)
        {
            entry=0;
            if(!wall.Alive||GateClearsPublicRoute(wall)||!IsPalisade(wall.def.id))return false;
            return IntersectsPalisade(wall,from,to,radius,out entry);
        }

        private static bool IntersectsPalisade(EntityState wall,Vector2 from,Vector2 to,float radius,out float entry)
        {
            entry=0;
            Vector2 origin=from-wall.position,delta=to-from;
            float exit=1;
            return ClipPalisadeAxis(origin.x,delta.x,wall.def.width*.5f+radius,ref entry,ref exit)&&
                ClipPalisadeAxis(origin.y,delta.y,wall.def.depth*.5f+radius,ref entry,ref exit);
        }

        private static bool ClipPalisadeAxis(float origin,float delta,float halfWidth,ref float entry,ref float exit)
        {
            if(Mathf.Abs(delta)<.0001f)return Mathf.Abs(origin)<halfWidth;
            float first=(-halfWidth-origin)/delta,second=(halfWidth-origin)/delta;
            entry=Mathf.Max(entry,Mathf.Min(first,second));
            exit=Mathf.Min(exit,Mathf.Max(first,second));
            return entry<exit;
        }

        private static Vector2 PalisadeAxis(string heading)=>heading switch
        {
            "east"=>Vector2.right,"west"=>Vector2.left,"north"=>Vector2.up,"south"=>Vector2.down,_=>Vector2.zero
        };

        public PalisadeLine PreviewPalisadeLine(int player,Vector2 start,Vector2 end)
        {
            if(!SnapshotCodec.Finite(start)||!SnapshotCodec.Finite(end))return default;
            start=Vector2Int.RoundToInt(start);
            end=Vector2Int.RoundToInt(end);
            Vector2 delta=end-start;
            bool horizontal=Mathf.Abs(delta.x)>=Mathf.Abs(delta.y);
            float extent=horizontal?delta.x:delta.y;
            string heading=horizontal?(extent<0?"west":"east"):(extent<0?"south":"north");
            int segments=Mathf.Clamp(Mathf.FloorToInt(Mathf.Abs(extent)/PalisadeSegmentLength)+1,1,PalisadeLineLimit);
            return CheckPalisadeLine(player,start,heading,segments);
        }

        internal PalisadeLine CheckPalisadeLine(int player,Vector2 start,string heading,int count,int gateSegment=0,bool costCovered=false)
        {
            Vector2 direction=PalisadeAxis(heading);
            if(direction==Vector2.zero||count<1||count>PalisadeLineLimit||!SpyglassMapPoint(start))
                return new PalisadeLine(start,direction,0,"",heading,"Choose a straight line of 1–12 wall segments",default);

            start=new Vector2(Mathf.Round(start.x),Mathf.Round(start.y));
            string wall=direction.x!=0?PalisadeWall:PalisadeWallNorth;
            var definition=Rules.Entity(wall);
            if(definition==null||!IsPlayerActive(player))
                return new PalisadeLine(start,direction,0,wall,heading,"Palisade building is unavailable",default);
            if(gateSegment<0||gateSegment>count||gateSegment>0&&Rules.Entity(PalisadeGateForWall(wall))==null)
                return new PalisadeLine(start,direction,count,wall,heading,"Invalid gate segment",default);
            Cost cost=EntityCost(player,definition)*count+(gateSegment>0?PalisadeGateCost:new Cost());
            var line=new PalisadeLine(start,direction,count,wall,heading,"",cost);
            for(int segment=0;segment<count;segment++)
            {
                string reason=CanBuild(player,wall,line.Center(segment),costCovered:true);
                if(reason!="")return new PalisadeLine(start,direction,count,wall,heading,"Segment "+(segment+1)+" · "+reason,cost);
            }
            return costCovered||CanAfford(player,cost)?line:new PalisadeLine(start,direction,count,wall,heading,"Need "+cost,cost);
        }

        private CommandResult BuildPalisadeLine(GameCommand command)
        {
            var line=CheckPalisadeLine(command.player,command.point,command.choice,command.count,command.index);
            if(!line.Valid)return CommandResult.Fail(line.Reason);
            var workers=new List<EntityState>();
            foreach(int id in command.actors)
            {
                var worker=Get(id);
                if(worker?.owner==command.player&&CanConstruct(worker,line.Wall)&&!workers.Contains(worker))workers.Add(worker);
            }
            if(workers.Count==0)return CommandResult.Fail("Select an eligible palisade builder");

            var segmentCost=EntityCost(command.player,Rules.Entity(line.Wall));
            Pay(command.player,line.Cost,workers[0].id,"Palisade line");
            int crews=Math.Min(workers.Count,line.Count);
            for(int i=0;i<crews;i++)
            {
                var worker=workers[i];
                if(!command.append){worker.orders.Clear();InvalidateCommandPath(worker);worker.fireAt=-1;worker.attackTarget=0;}
                worker.hold=false;
                BreakStealth075(worker);
            }
            for(int segment=0;segment<line.Count;segment++)
            {
                bool gate=segment+1==command.index;
                var foundation=Spawn(gate?PalisadeGateForWall(line.Wall):line.Wall,command.player,line.Center(segment),false);
                foundation.paidConstruction=segmentCost+(gate?PalisadeGateCost:new Cost());
                if(gate)foundation.palisadeGatePolicy=PalisadeGatePolicy.Automatic;
                workers[segment%crews].orders.Enqueue(new UnitOrder(OrderKind.Build,foundation.position,foundation.id));
            }
            Emit("PalisadeLineOrdered",command.player,workers[0].id,"Palisade line",line.Count,0,line.Start);
            return CommandResult.Ok("Palisade line · "+line.Count+" segment"+(line.Count==1?"":"s"));
        }

        private static bool PalisadeAligned(EntityDef definition,Vector2 center)
        {
            bool eastWest=definition.width>definition.depth;
            float length=eastWest?center.x:center.y,rank=eastWest?center.y:center.x;
            return SnapshotCodec.Finite(center)&&Mathf.Abs(length-.5f-Mathf.Round(length-.5f))<.001f&&
                Mathf.Abs(rank-Mathf.Round(rank))<.001f;
        }

        private string PalisadeFoundationReason(int player,EntityDef definition,Vector2 center)
        {
            if(!PalisadeAligned(definition,center))return "Place palisades on the construction grid";
            if(BridgeFootprintOverlaps(center,definition.width,definition.depth))return "Keep bridge decks and approaches clear";
            if(Layout.HasLandRelief&&Layout.FoundationHeightRange(center,definition.width,definition.depth)>.35f)
                return "Palisades require reasonably level ground";
            foreach(var cell in BuildingFootprintCells(definition,center))
            {
                if(!SpyglassMapPoint(cell)||IsWater(cell)||!Navigation.IsWalkable(cell,.1f))return "Blocked palisade footprint";
                if(Fog.At(player,cell)!=VisibilityState.Visible)return "Build inside current vision";
            }
            return "";
        }

        private static string PalisadeGateForWall(string wall)=>wall==PalisadeWall?PalisadeGate:PalisadeGateNorth;
        private static string PalisadeWallForGate(string gate)=>gate==PalisadeGate?PalisadeWall:PalisadeWallNorth;

        public string PalisadeGateConversionReason(int player,EntityState wall)
        {
            if(!IsPlayerActive(player)||wall?.Alive!=true||wall.owner!=player||!wall.Complete||!IsPalisadeWall(wall.def.id))
                return "Select a completed palisade segment";
            string gateId=PalisadeGateForWall(wall.def.id);
            if(Rules.Entity(gateId)==null)return "Palisade gates are unavailable";
            return CanAfford(player,PalisadeGateCost)?"":"Need "+PalisadeGateCost;
        }

        private CommandResult ConvertPalisadeGate(GameCommand command)
        {
            var wall=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=PalisadeGateConversionReason(command.player,wall);
            if(reason!="")return CommandResult.Fail(reason);
            string gateId=PalisadeGateForWall(wall.def.id);
            float healthFraction=wall.hp/MaxHp(wall);
            var policy=(PalisadeGatePolicy)command.index;
            if(policy!=PalisadeGatePolicy.Manual&&policy!=PalisadeGatePolicy.Automatic)return CommandResult.Fail("Invalid gate policy");
            Pay(command.player,PalisadeGateCost,wall.id,"Palisade gate conversion");
            wall.def=Rules.Entity(gateId);
            wall.hp=Mathf.Max(1,MaxHp(wall)*healthFraction);
            wall.palisadeGatePolicy=policy;
            if(policy==PalisadeGatePolicy.Automatic)Navigation.InvalidateRoutes();
            Emit("PalisadeGateConverted",command.player,wall.id,"Palisade gate ready");
            return CommandResult.Ok("Palisade gate ready");
        }

        public string PalisadeGateToggleReason(int player,EntityState gate)
        {
            if(!IsPlayerActive(player)||gate?.Alive!=true||gate.owner!=player||!gate.Complete||!IsPalisadeGate(gate.def.id))
                return "Select your completed palisade gate";
            if(gate.palisadeGatePolicy!=PalisadeGatePolicy.Manual)return "Use the gate controls to lock or enable automatic passage";
            return gate.palisadeGateOpen?GateClosingReason(gate):"";
        }

        private string GateClosingReason(EntityState gate)
        {
            var cells=new List<Vector2>(BuildingFootprintCells(gate.def,gate.position));
            foreach(var actor in Entities)
                if(actor.Alive&&actor.garrisonedIn==0&&actor.def.kind==EntityKind.Unit&&!actor.def.waterborne&&
                    FootprintTouchesActor(gate.def,gate.position,cells,actor.def,actor.position))
                    return "Clear the gateway before closing it";
            return "";
        }

        private CommandResult TogglePalisadeGate(GameCommand command)
        {
            var gate=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=PalisadeGateToggleReason(command.player,gate);
            if(reason!="")return CommandResult.Fail(reason);
            gate.palisadeGateOpen=!gate.palisadeGateOpen;
            SetBuildingObstacle(gate,!gate.palisadeGateOpen);
            string status=gate.palisadeGateOpen?"Gate opened":"Gate closed";
            Emit("PalisadeGateToggled",command.player,gate.id,status);
            return CommandResult.Ok(status);
        }
    }
}
