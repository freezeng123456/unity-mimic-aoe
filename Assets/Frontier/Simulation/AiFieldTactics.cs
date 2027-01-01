using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class AiArmyPlan072
    {
        // Explicit ally orders take precedence over the difficulty's tempo.
        int MusterSize(int age)
        {
            int standard=RequiredMuster(age);
            if(ActiveStrategy!=AllyStrategy.Balanced||world.HasScenario)return standard;
            return difficulty.Id switch
            {
                "easy"=>standard+2,
                "hard" when age==2=>standard-1,
                _=>standard
            };
        }

        int ReinforcementSize(AllyStrategy strategy)
        {
            if(strategy==AllyStrategy.Rush)return 3;
            if(strategy==AllyStrategy.Turtle)return 5;
            if(world.HasScenario)return 4;
            return difficulty.Id switch { "easy"=>5,"hard"=>3,_=>4 };
        }

        // Only observed land guns influence spacing. No last-known or unobserved
        // target id is ever sent to the ordinary fire-discipline command.
        bool ReviewFireOrders(List<EntityState> soldiers,List<EntityState> enemies)
        {
            if(difficulty.Id!="hard"||world.HasScenario||soldiers.Count==0)return false;
            bool gun=false;
            foreach(var enemy in enemies)
                if(enemy.Alive&&enemy.garrisonedIn==0&&!enemy.def.waterborne&&IsActiveRival(enemy)&&
                    (enemy.def.tags&Tags.Artillery)!=0&&world.IsVisible(player,enemy))
                {gun=true;break;}
            List<int> counter=null,battery=null;
            foreach(var soldier in soldiers)
            {
                if(!World.CanSetFireDiscipline(soldier))continue;
                bool hunt=gun&&((soldier.def.tags&(Tags.Cavalry|Tags.Artillery))!=0||world.RangedRange(soldier)>=16);
                if(hunt&&soldier.fireDiscipline!=FireDiscipline.ArtilleryFirst)(battery??=new List<int>()).Add(soldier.id);
                if(!hunt&&soldier.fireDiscipline!=FireDiscipline.Counter)(counter??=new List<int>()).Add(soldier.id);
            }
            void Set(List<int> ids,FireDiscipline priority)
            {
                if(ids==null)return;
                var result=Send(new GameCommand{kind=CommandKind.FireDiscipline,actors=ids.ToArray(),index=(int)priority});
                if(result.accepted)world.Emit("AIFireControl",player,ids[0],priority.ToString(),ids.Count);
            }
            Set(counter,FireDiscipline.Counter);
            Set(battery,FireDiscipline.ArtilleryFirst);
            return gun;
        }

        // Split off at most three healthy riders for an exposed worker. Keep a
        // main force of at least four and return to its orders as soon as cover
        // appears, line of sight breaks, or the rider falls behind.
        void ScreenExposedWorkers(List<EntityState> march,List<EntityState> enemies)
        {
            if(difficulty.Id!="hard"||world.HasScenario||world.Layout.RequiresTransport||
                ActiveStrategy==AllyStrategy.Turtle||march.Count<6||HasTransportWave)return;
            var cavalry=march.FindAll(unit=>(unit.def.tags&Tags.Cavalry)!=0&&unit.hp>world.MaxHp(unit)*.55f&&
                unit.garrisonedIn==0&&!TransportOwns(unit.id));
            if(cavalry.Count<2)return;
            bool Watched(EntityState worker)
            {
                foreach(var guard in enemies)
                {
                    if(!guard.Alive||!IsActiveRival(guard)||!world.IsVisible(player,guard))continue;
                    float reach=IsArmedBuilding(guard)?world.RangedRange(guard)+5:
                        guard.Military&&(guard.def.tags&(Tags.HeavyInfantry|Tags.LightCavalry))!=0?15:0;
                    if(reach>0&&(guard.position-worker.position).sqrMagnitude<=reach*reach)return true;
                }
                return false;
            }
            EntityState target=null;
            float best=26*26;
            foreach(var enemy in enemies)
            {
                if(!enemy.Alive||!enemy.Worker||enemy.def.waterborne||enemy.garrisonedIn!=0||
                    !IsActiveRival(enemy)||!world.IsVisible(player,enemy))continue;
                float nearest=float.PositiveInfinity,second=float.PositiveInfinity;
                foreach(var rider in cavalry)
                {
                    float cost=(rider.position-enemy.position).sqrMagnitude;
                    if(cost>=second||!CanPursueTarget(rider,enemy))continue;
                    if(cost<nearest){second=nearest;nearest=cost;}
                    else second=cost;
                }
                if(second>=best||Watched(enemy))continue;
                target=enemy;best=second;
            }
            if(target==null)return;
            int size=Math.Min(3,march.Count-4);
            var party=new List<int>();
            bool changed=false;
            foreach(var rider in cavalry)
            {
                if((rider.position-target.position).sqrMagnitude>=26*26||!CanPursueTarget(rider,target))continue;
                if(rider.orders.Count==0||rider.orders.Peek().kind!=OrderKind.Attack||rider.orders.Peek().target!=target.id)changed=true;
                party.Add(rider.id);
                if(party.Count==size)break;
            }
            if(party.Count<2)return;
            if(changed)
            {
                var result=Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=party.ToArray(),target=target.id});
                if(!result.accepted)return;
                world.Emit("AIRaidingParty",player,party[0],"Visible unguarded workers",party.Count,target.id,target.position);
            }
            march.RemoveAll(member=>party.Contains(member.id));
        }
    }
}
