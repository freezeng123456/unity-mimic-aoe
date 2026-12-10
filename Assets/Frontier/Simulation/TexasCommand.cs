using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string TexasGeneral="mx_texas_general";
        public const string TexasInspiringFlag="mx_texas_inspiring_flag";
        public const string TexasCadets="mx_texas_cadets";
        public const string TexasBrigadier="mx_texas_brigadier";
        public const float TexasFlagRadius=18;
        public const float TexasFlagCooldown=160;
        private const float TexasFlagPlacementRange=20;

        private static bool TexasLeadershipResearch(string technology)=>
            technology is TexasCadets or TexasBrigadier;

        private void ConvertTexasGeneral(int player,bool notify)
        {
            var general=Rules.Entity(TexasGeneral);
            if(general==null)return;
            foreach(var unit in Entities)
            {
                if(unit.owner!=player||unit.def.id!=MexicanSurveyor||!unit.Alive&&!unit.ExplorerDowned)continue;
                float healthRatio=unit.Alive?Mathf.Clamp01(unit.hp/MaxHp(unit)):0;
                unit.def=general;
                unit.hp=MaxHp(unit)*healthRatio;
                if(notify)Emit("TexasGeneralCommissioned",player,unit.id,"The district scout is now the Texas General");
            }
        }

        public string TexasFlagReason(int player,EntityState general)
        {
            if(!IsPlayerActive(player)||!HasTexasRevolt(player)||general?.Alive!=true||
                !general.Complete||general.owner!=player||general.def.id!=TexasGeneral||general.garrisonedIn!=0)
                return "Select your active Texas General";
            if(general.texasFlagReadyAt>Time)return "Inspiring Flag is recharging";
            return "";
        }

        public string TexasFlagTargetReason(int player,EntityState general,Vector2 point)
        {
            string reason=TexasFlagReason(player,general);
            if(reason!="")return reason;
            if(!SpyglassMapPoint(point)||(point-general.position).sqrMagnitude>TexasFlagPlacementRange*TexasFlagPlacementRange||
                Fog.At(player,point)!=VisibilityState.Visible||!Navigation.IsWalkable(point,.45f)||
                !DryResourceConnection(general.position,point)||PositionOccupied(point,.45f)||
                Entities.Exists(e=>e.Alive&&e.def.id=="town"&&(e.position-point).sqrMagnitude<8*8)||
                EnemyNearFieldStandard(player,point))
                return "Choose clear nearby land, away from town centers and enemies";
            return "";
        }

        private CommandResult RaiseTexasFlag(GameCommand command)
        {
            var general=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=TexasFlagTargetReason(command.player,general,command.point);
            if(reason!="")return CommandResult.Fail(reason);
            foreach(var flag in Entities)
                if(flag.Alive&&flag.owner==command.player&&flag.def.id==TexasInspiringFlag)Remove(flag);
            var placed=Spawn(TexasInspiringFlag,command.player,command.point);
            RefreshTexasFlagHealth();
            general.texasFlagReadyAt=Time+TexasFlagCooldown;
            Emit("TexasFlagRaised",command.player,general.id,placed.def.name,0,placed.id,placed.position);
            return CommandResult.Ok("Inspiring Flag planted");
        }

        private void TickTexasFlag(EntityState flag)
        {
            if(!IsPlayerActive(flag.owner))
            {
                Remove(flag);
                return;
            }
            if(!EnemyNearFieldStandard(flag.owner,flag.position))return;
            Remove(flag);
            Emit("TexasFlagLost",flag.owner,flag.id,"Enemy troops overran the Inspiring Flag");
        }

        private bool SupportedByTexasFlag(EntityState unit)
        {
            if(unit.owner<0||unit.def.waterborne||unit.garrisonedIn!=0)return false;
            bool alliedTexas=false;
            foreach(var player in Players)
                if(AreAllies(unit.owner,player.id)&&HasTexasRevolt(player.id)&&IsPlayerActive(player.id))
                {alliedTexas=true;break;}
            if(!alliedTexas)return false;
            var candidates=resolvingTick?Nearby(unit.position,TexasBurnetRadius):Entities;
            foreach(var flag in candidates)
                if(flag.Alive&&flag.def.id==TexasInspiringFlag&&IsPlayerActive(flag.owner)&&TexasFlagCovers(flag,unit))return true;
            return false;
        }

        private static void ValidateTexasCommandSnapshot(RuleCatalog rules,WorldSnapshot snapshot,MapLayout layout,Action<bool,string> Require)
        {
            var generals=new int[snapshot.players.Length];
            var flags=new int[snapshot.players.Length];
            var burnet=new List<EntitySnapshot>();
            foreach(var candidate in snapshot.entities)
                if(candidate.definition==TexasInspiringFlag&&candidate.state.Alive&&candidate.state.owner>=0&&
                    !snapshot.players[candidate.state.owner].state.eliminated&&
                    !snapshot.players[candidate.state.owner].state.resigned&&
                    Array.IndexOf(snapshot.players[candidate.state.owner].technologies,TexasBurnetPermit)>=0)
                    burnet.Add(candidate);
            foreach(var saved in snapshot.entities)
            {
                var state=saved.state;
                bool texas=state.owner>=0&&snapshot.players[state.owner].state.revolutionId==TexasRevolt;
                Require(SnapshotCodec.Finite(state.texasFlagReadyAt)&&state.texasFlagReadyAt>=0&&
                    state.texasFlagReadyAt<=snapshot.time+TexasFlagCooldown+.01f&&
                    (state.texasFlagReadyAt==0||saved.definition==TexasGeneral&&texas),"Texas flag cooldown");
                Require(SnapshotCodec.Finite(state.texasSaberReadyAt)&&state.texasSaberReadyAt>=0&&
                    state.texasSaberReadyAt<=snapshot.time+TexasSaberCooldown+.01f&&
                    (state.texasSaberReadyAt==0||saved.definition==TexasGeneral&&texas),"Texas saber cooldown");
                if(state.texasFlagHealth)
                {
                    var unit=rules.Entity(saved.definition);
                    Require(state.Alive&&state.owner>=0&&state.garrisonedIn==0&&unit.kind==EntityKind.Unit&&!unit.waterborne&&
                        !snapshot.players[state.owner].state.eliminated&&!snapshot.players[state.owner].state.resigned&&
                        snapshot.schema>=3&&burnet.Exists(flag=>snapshot.teams[state.owner]==snapshot.teams[flag.state.owner]&&
                            (state.position-flag.state.position).sqrMagnitude<=TexasBurnetRadius*TexasBurnetRadius&&
                            TexasFlagLandCorridor(layout,flag.state.position,state.position)),
                        "Land of Burnet hit point aura");
                }
                if(saved.definition==TexasGeneral&&(state.Alive||state.ExplorerDowned))
                    Require(texas&&state.Complete&&++generals[state.owner]<=1,"Texas General ownership and limit");
                if(saved.definition==TexasInspiringFlag&&state.Alive)
                    Require(texas&&state.Complete&&++flags[state.owner]<=1,"Texas flag ownership and limit");
            }
        }

        internal static bool RemoveTexasCommandRules(RuleCatalog rules)
        {
            if(rules.Entity(TexasGeneral)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id is not (TexasGeneral or TexasInspiringFlag));
            rules.techs=Array.FindAll(rules.techs,tech=>!TexasLeadershipResearch(tech.id));
            return true;
        }
    }
}
