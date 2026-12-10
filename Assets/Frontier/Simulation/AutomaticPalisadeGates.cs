using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public enum PalisadeGatePolicy { Manual, Automatic, Locked }

    public partial class World
    {
        private readonly Dictionary<int,GridNavigation> gateTeamRoutes=new Dictionary<int,GridNavigation>();
        private readonly HashSet<int> gateRoutesCurrent=new HashSet<int>();
        private readonly List<EntityState> automaticGates=new List<EntityState>();
        private int gateRouteVersion;
        private ulong gateRestoreGeneration;

        private static bool GateClearsPublicRoute(EntityState gate)=>
            gate.palisadeGatePolicy==PalisadeGatePolicy.Manual&&gate.palisadeGateOpen;

        private void RefreshAutomaticGates()
        {
            if(gateRouteVersion==Navigation.Version&&gateRestoreGeneration==Navigation.RestoreGeneration)return;
            gateRouteVersion=Navigation.Version;
            gateRestoreGeneration=Navigation.RestoreGeneration;
            gateRoutesCurrent.Clear();
            automaticGates.Clear();
            foreach(var gate in Entities)
                if(gate.Alive&&gate.Complete&&gate.palisadeGatePolicy==PalisadeGatePolicy.Automatic)automaticGates.Add(gate);
        }

        private GridNavigation LandNavigationForTeam(int team)
        {
            RefreshAutomaticGates();
            if(automaticGates.Count==0)return Navigation;
            if(gateRoutesCurrent.Contains(team))return gateTeamRoutes.TryGetValue(team,out var route)?route:Navigation;
            gateRoutesCurrent.Add(team);
            NavigationSnapshot snapshot=null;
            // Each team sees only its own gate openings. The public grid keeps
            // them blocked for enemies and building placement at all times.
            foreach(var gate in automaticGates)
            {
                if(Players[gate.owner].team!=team)continue;
                snapshot??=Navigation.CaptureState();
                foreach(var cell in BuildingFootprintCells(gate.def,gate.position))
                    snapshot.blocked[(int)cell.x+(int)cell.y*snapshot.width]=false;
            }
            if(snapshot==null){gateTeamRoutes.Remove(team);return Navigation;}
            if(!gateTeamRoutes.TryGetValue(team,out var teamRoute))
                gateTeamRoutes[team]=teamRoute=new GridNavigation(Navigation.Width,Navigation.Height);
            teamRoute.RestoreState(snapshot);
            return teamRoute;
        }

        private string PalisadeGatePolicyReason(int player,EntityState gate,PalisadeGatePolicy policy)
        {
            if(!IsPlayerActive(player)||gate?.Alive!=true||gate.owner!=player||!gate.Complete||!IsPalisadeGate(gate.def.id))
                return "Select your completed palisade gate";
            if(policy!=PalisadeGatePolicy.Automatic&&policy!=PalisadeGatePolicy.Locked)return "Invalid gate policy";
            if(gate.palisadeGatePolicy==policy)return "";
            // A legacy open gate can have an enemy in its opening. Locking an
            // automatic gate can likewise put a blocker under an allied unit.
            return (policy==PalisadeGatePolicy.Locked||GateClearsPublicRoute(gate))?GateClosingReason(gate):"";
        }

        private CommandResult SetPalisadeGatePolicy(GameCommand command)
        {
            var gate=command.actors.Length==1?Get(command.actors[0]):null;
            var policy=(PalisadeGatePolicy)command.index;
            string reason=PalisadeGatePolicyReason(command.player,gate,policy);
            if(reason!="")return CommandResult.Fail(reason);
            string status=policy==PalisadeGatePolicy.Automatic?"Allied gate passage enabled":"Gate locked";
            if(gate.palisadeGatePolicy==policy)return CommandResult.Ok(status);
            int version=Navigation.Version;
            if(GateClearsPublicRoute(gate))SetBuildingObstacle(gate,true);
            gate.palisadeGatePolicy=policy;
            gate.palisadeGateOpen=false;
            if(Navigation.Version==version)Navigation.InvalidateRoutes();
            Emit("PalisadeGatePolicyChanged",command.player,gate.id,status);
            return CommandResult.Ok(status);
        }

        private void TickAutomaticPalisadeGates()
        {
            RefreshAutomaticGates();
            foreach(var gate in automaticGates)
            {
                bool open=false;
                foreach(var unit in Nearby(gate.position,6))
                {
                    if(unit.def.kind!=EntityKind.Unit||unit.def.waterborne||unit.garrisonedIn!=0||!AreAllies(gate.owner,unit.owner))continue;
                    if(IntersectsPalisade(gate,unit.position,unit.position,unit.def.radius,out _)||
                        unit.orders.Count>0&&unit.pathIndex<unit.path.Count&&
                        IntersectsPalisade(gate,unit.position,unit.path[unit.pathIndex],unit.def.radius,out _))
                    {
                        open=true;
                        break;
                    }
                }
                gate.palisadeGateOpen=open;
            }
        }
    }
}
