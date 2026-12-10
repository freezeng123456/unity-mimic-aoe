using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public enum AllyTactic { Attack=1, Defend=2, NavalAttack=3 }

    [Serializable] public sealed class AllyTacticSnapshot
    {
        public AllyTactic tactic;
        public int requester,building;
        public Vector2 position;
        public float endsAt;
        public int[] squad;
    }

    public partial class World
    {
        internal const float AllyTacticSiteRadius=10;
        internal bool SupportsAiDiplomacy=>!HasScenario&&!CommerceLeagueActive;
        internal bool IsOnTacticMap(Vector2 point)=>SnapshotCodec.Finite(point)&&point.x>=0&&point.y>=0&&
            point.x<=Navigation.Width&&point.y<=Navigation.Height;

        private string AllyTacticAvailability(GameCommand command)
        {
            if(!SupportsAiDiplomacy)return "Ally tactics are available in standard battles";
            if(IsMatchEnded||Paused)return "Ally orders need a running match";
            if(TreatyActive||CeasefireActive)return "The armies are standing down during the ceasefire";
            if(command.player==command.target||!IsPlayerActive(command.player)||!IsPlayerActive(command.target)||
                !AreAllies(command.player,command.target))return "Choose an active ally";
            return "";
        }

        internal string AllyTacticTarget(GameCommand command,out EntityState target)
        {
            target=null;
            string reason=AllyTacticAvailability(command);
            if(reason!="")return reason;
            var tactic=(AllyTactic)command.index;
            if(tactic!=AllyTactic.Attack&&tactic!=AllyTactic.Defend||!IsOnTacticMap(command.point)||
                !FormationOrderValid(command)||command.actors?.Length>0)return "Choose a valid battlefield location";
            float best=AllyTacticSiteRadius*AllyTacticSiteRadius;
            foreach(var building in Entities)
            {
                if(!building.Alive||!building.Complete||building.def.kind!=EntityKind.Building||building.def.waterborne||
                    !IsPlayerActive(building.owner))continue;
                bool suitable=tactic==AllyTactic.Attack?AreEnemies(command.player,building.owner):AreAllies(command.player,building.owner);
                if(!suitable||!IsVisible(command.player,building))continue;
                float distance=(building.position-command.point).sqrMagnitude;
                if(distance>best||distance==best&&target!=null&&target.id<building.id)continue;
                best=distance;target=building;
            }
            if(target!=null)return "";
            return tactic==AllyTactic.Attack?"Pick a location near a visible enemy building":"Pick a location near a visible allied building";
        }
    }

    public sealed partial class AiArmyPlan072
    {
        const int MinimumSupport=4,MaximumSupport=8,HomeReserve=2;
        const float SupportSeconds=90;
        AllyTacticSnapshot allyTactic;

        bool AvailableForAllyTactic(EntityState e)
            =>e.Alive&&e.owner==player&&e!=OwnRegent&&e.Military&&!e.def.waterborne&&e.garrisonedIn==0&&
                (e.def.tags&Tags.Explorer)==0&&!TransportOwns(e.id)&&!world.IsEnteringIncaShelter(e)&&
                (e.orders.Count==0||e.orders.Peek().kind!=OrderKind.Embark);

        internal CommandResult AcceptAllyTactic(int requester,AllyTactic tactic,EntityState building,
            AiMedicalSupport076 medical,AiRevolution071 revolution)
        {
            if(allyTactic!=null)return CommandResult.Fail("Ally is already supporting a request");
            if(world.Players[player].age<2)return CommandResult.Fail("Ally is still in the first era");
            if(HasTransportWave)return CommandResult.Fail("Ally already has a force committed to a crossing");
            var own=world.Entities.FindAll(e=>e.Alive&&e.owner==player);
            var threats=world.Entities.FindAll(e=>e.Alive&&world.AreEnemies(player,e.owner)&&world.IsVisible(player,e));
            if(HasImmediateThreat(own,threats))return CommandResult.Fail("Ally needs its army to defend home");
            var candidates=own.FindAll(e=>AvailableForAllyTactic(e)&&!medical.IsRecovering(e.id)&&
                !revolution.KeepSupplyGuard(e,threats)&&e.hp>=world.MaxHp(e)*.4f);
            if(candidates.Count<MinimumSupport+HomeReserve)
                return CommandResult.Fail("Ally needs at least six available land soldiers");

            int shore=world.Layout.LandRegion(building.position);
            var there=candidates.FindAll(e=>!world.Layout.RequiresTransport||world.Layout.LandRegion(e.position)==shore);
            if(there.Count<MinimumSupport)return CommandResult.Fail("Ally has no land squad on that shore");
            there.Sort((a,b)=>
            {
                int order=(a.position-building.position).sqrMagnitude.CompareTo((b.position-building.position).sqrMagnitude);
                return order!=0?order:a.id.CompareTo(b.id);
            });
            int count=Math.Min(MaximumSupport,Math.Min(there.Count,candidates.Count-HomeReserve));
            var squad=new int[count];
            for(int i=0;i<count;i++)squad[i]=there[i].id;
            allyTactic=new AllyTacticSnapshot{tactic=tactic,requester=requester,building=building.id,
                position=building.position,endsAt=world.Time+SupportSeconds,squad=squad};
            wave.Clear();guards.Clear();initialWaveSize=0;
            ChangePhase(AiArmyPhase072.Muster,"Army assigned to an ally's request");
            reviewAt=world.Time;
            string reason=$"Player {player+1} is sending {count} soldiers to "+(tactic==AllyTactic.Attack?"attack":"defend");
            AllyTacticEvent("AllyTacticAccepted",reason);
            return CommandResult.Ok(reason);
        }

        void AllyTacticEvent(string kind,string reason)
        {
            var mission=allyTactic;
            var ev=world.Emit(kind,mission.requester,0,reason,mission.squad.Length,mission.building,mission.position);
            ev.visibilityMask=(1<<player)|(1<<mission.requester);
        }

        internal void FinishAllyTactic(string reason)
        {
            if(allyTactic==null)return;
            AllyTacticEvent("AllyTacticEnded",reason);
            allyTactic=null;
        }

        bool ReviewAllyTactic(List<EntityState> soldiers,List<EntityState> visibleEnemies,AiWaterEconomy water)
        {
            var mission=allyTactic;
            if(mission==null)return false;
            if(world.Time>=mission.endsAt||!world.IsPlayerActive(mission.requester))
            {FinishAllyTactic("Ally support ended. The squad is regrouping");return false;}
            var group=soldiers.FindAll(e=>Array.IndexOf(mission.squad,e.id)>=0);
            if(group.Count<2)
            {FinishAllyTactic("The ally squad took too many losses and is regrouping");return false;}
            bool visible=world.Fog.At(player,mission.position)==VisibilityState.Visible;
            var target=visible?world.Get(mission.building):null;
            if(visible&&target?.Alive!=true)
            {FinishAllyTactic("The marked building fell. The ally squad is regrouping");return false;}
            if(mission.tactic==AllyTactic.Attack&&target!=null)
            {
                var approach=visibleEnemies.FindAll(e=>e.id==target.id||e.def.kind!=EntityKind.Building||World.IsPalisade(e.def.id));
                if(!AiArmySiege105.TryDispatch(world,player,group,approach,Send,out _,mission.position))
                    DispatchTarget(group,target,water);
            }
            else
            {
                var enemy=mission.tactic==AllyTactic.Defend
                    ?visibleEnemies.Find(e=>IsThreat(e)&&(e.position-mission.position).sqrMagnitude<=16*16):null;
                if(enemy!=null)DispatchTarget(group,enemy,water);
                else
                {
                    Vector2 point=world.Navigation.NearestWalkable(mission.position,.5f);
                    var approaching=group.FindAll(e=>(e.position-point).sqrMagnitude>4*4);
                    Dispatch(approaching,OrderKind.AttackMove,point,water);
                    if(mission.tactic==AllyTactic.Defend)
                    {
                        var settled=group.FindAll(e=>(e.position-point).sqrMagnitude<=4*4&&!e.hold);
                        if(settled.Count>0)Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Hold,point=point,
                            actors=settled.ConvertAll(e=>e.id).ToArray()});
                    }
                }
            }
            soldiers.RemoveAll(e=>Array.IndexOf(mission.squad,e.id)>=0);
            return true;
        }

        AllyTacticSnapshot[] CaptureAllyTactic()
            =>allyTactic==null?Array.Empty<AllyTacticSnapshot>():new[]{SnapshotCodec.Clone(allyTactic)};

        void RestoreAllyTactic(AllyTacticSnapshot[] saved)
        {
            allyTactic=null;
            if(saved==null||saved.Length==0)return;
            var item=saved[0];
            AiSaveValidation.Require(saved.Length==1&&item!=null&&(item.tactic==AllyTactic.Attack||item.tactic==AllyTactic.Defend)&&
                item.requester!=player&&world.AreAllies(player,item.requester)&&item.building>0&&world.IsOnTacticMap(item.position)&&
                AiSaveValidation.Clock(item.endsAt)&&item.endsAt<=world.Time+SupportSeconds+.01f&&item.squad!=null&&
                item.squad.Length>=MinimumSupport&&item.squad.Length<=MaximumSupport,"ally tactic");
            var seen=new HashSet<int>();
            foreach(int id in item.squad)
                AiSaveValidation.Require(id>0&&seen.Add(id),"ally tactic squad member");
            allyTactic=SnapshotCodec.Clone(item);
        }
    }
}
