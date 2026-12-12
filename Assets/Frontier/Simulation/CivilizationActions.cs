using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // Each player has one civilization. A seat is a real building, not a map coordinate.
    // Balances that survive losing a building (e.g. bank debt) live with the player.
    [Serializable]
    public struct TraditionState
    {
        public int site;
        public float readyAt,until;
        public float debt,pelts,insurance,fodder,remounts;
        public string lastBanner;
        public Vector2 inspection;
        public float inspectionUntil;
    }

    public partial class World
    {
        public sealed class Tradition
        {
            public readonly string id,name,description,portrait;
            public readonly bool sustained;
            public readonly int cooldown;
            internal Tradition(string id,string name,string description,string portrait,bool sustained,int cooldown)
            {
                this.id=id;this.name=name;this.description=description;
                this.portrait=portrait;this.sustained=sustained;this.cooldown=cooldown;
            }
        }

        public static Tradition TraditionFor(string civilization)=>
            civilization!=null&&traditions.TryGetValue(civilization,out var definition)?definition:null;

        public static bool TraditionBuilding(PlayerState player,EntityState site)=>
            site!=null&&player!=null&&site.Alive&&site.Complete&&site.owner==player.id&&
            site.def.id==DevelopmentFor(player.civilization)?.building;

        public EntityState TraditionSite(int player)
        {
            var p=P(player);
            if(p==null||p.age<3||p.tradition.site==0)return null;
            var site=Get(p.tradition.site);
            return TraditionBuilding(p,site)?site:null;
        }

        public GameCommand TraditionCommand(int player,EntityState site)
        {
            var p=Players[player];var tradition=TraditionFor(p.civilization);
            // Give the server an explicit intent. Duplicate "open" requests must never close a site.
            return new GameCommand{kind=CommandKind.CivilizationAction,player=player,actors=new[]{site.id},item=tradition.id,
                choice=tradition.sustained?(p.tradition.site==site.id?"close":"open"):"use"};
        }

        static int Tier(PlayerState p,int third,int fourth,int fifth)=>p.age>=5?fifth:p.age>=4?fourth:third;

        public string TraditionReason(int player,EntityState site)
        {
            var p=P(player);
            if(!TraditionBuilding(p,site)||!IsPlayerActive(player))return "Select the matching completed building";
            if(p.age<3)return "Requires age 3";
            if(p.tradition.readyAt>Time)return "Recharging";
            if(p.tradition.site==site.id&&TraditionFor(p.civilization).sustained)return "";
            switch(p.civilization)
            {
                case "coast":return WatchCost(p,site,out _,out _);
                case "river":return p.tradition.debt>0?"Repay the outstanding loan first":"";
                case "ottoman":return WorkerSourcesClosed(player)||!CivilianWorkersEnabled(player)?"Settler recruitment is closed":"";
                case "highland":
                    if(p.prefabCharges<1)return "Manufacture a prefab kit first";
                    if(AssignedArtisans(site)==0)return "Assign settlers to manufacture";
                    return WorksTarget(site)==null?"Start a nearby military foundation":"";
                case "portuguese":return ColonyReason(site);
                case "spanish":return DispatchReason(p);
                case "swedish":return GroveReason(p,site);
                case "russia":return RefitReason(p,site,out _,out _);
                case "hausa":return FairReason(site);
                case "ethiopia":return ShaftReason(p,site);
                case "inca":return RoadMarchReason(site,out _,out _);
                case "aztec":return PaymentReason(player,PumpCost(site));
                case "lakota":return MoveCampReason(site,out _);
                case "poland":return site.folwarkCharter==FolwarkCharter.Remount?"":"Requires Remount charter";
                default:return "";
            }
        }

        string PaymentReason(int player,Cost price)=>
            !CanAfford(player,price)?"Need "+price:!TeamAgeBudgetAllows(player,price)?"Reserved for the next age":"";

        CommandResult UseTradition(GameCommand command)
        {
            var p=Players[command.player];var tradition=TraditionFor(p.civilization);
            if(tradition==null||command.item!=tradition.id||command.actors.Length!=1||
                command.count!=1||command.target!=0||command.index!=0||command.append)
                return CommandResult.Fail("Invalid civilization action");
            var site=Get(command.actors[0]);
            var reason=TraditionReason(p.id,site);
            if(reason!="")return CommandResult.Fail(reason);
            if(command.choice!=TraditionCommand(p.id,site).choice)return CommandResult.Fail("Order already changed");

            bool close=command.choice=="close";
            if(tradition.sustained)
            {
                if(p.civilization==Aztec&&!close)Pay(p.id,PumpCost(site),site.id,tradition.name);
                if(p.tradition.site!=0)ReleaseTraditionSite(p);
                if(!close)p.tradition.site=site.id;
            }
            else
            {
                switch(p.civilization)
                {
                    case "coast":RingWatchBells(p,site);break;
                    case "river":IssueBankAdvance(p,site);break;
                    case "highland":
                        p.prefabCharges--;p.tradition.site=site.id;p.tradition.until=Time+Tier(p,30,40,50);break;
                    case "spanish":DispatchFleet(p,site);break;
                    case "swedish":PlantGrove(p,site);break;
                    case "russia":RefitStrelets(p,site);break;
                    case "hausa":HoldHerdFair(p,site);break;
                    case "ethiopia":SinkDeepShaft(p,site);break;
                    case Inca:
                        var march=MarchRoadColumn(site);
                        if(!march.accepted)return march;
                        break;
                    case "lakota":MoveCamp(site);break;
                    default:return CommandResult.Fail("Invalid civilization action");
                }
            }
            p.tradition.readyAt=Time+tradition.cooldown;
            Emit(close?"TraditionClosed":"TraditionUsed",p.id,site.id,tradition.name,tradition.cooldown);
            return CommandResult.Ok(tradition.name);
        }

        void ReleaseTraditionSite(PlayerState p)
        {
            canals.Remove(p.id);
            p.tradition.site=0;
            if(p.civilization!="malta")p.tradition.until=0;
            p.tradition.pelts=0;p.tradition.lastBanner="";p.tradition.fodder=0;
            p.tradition.remounts=0;
            if(p.civilization==Denmark&&p.tradition.inspectionUntil>0)
            {
                p.tradition.inspectionUntil=0;p.tradition.inspection=default;
                RefreshWorldVisibility();
            }
        }

        void OnTraditionLoss(EntityState lost,int killer)
        {
            InvalidateCanals(lost);
            lost.spoils=0;lost.returnPost=0;
            var p=P(lost.owner);
            if(p==null)return;
            if(p.tradition.site==lost.id)ReleaseTraditionSite(p);
            if(killer>=0&&AreEnemies(killer,lost.owner)&&p.civilization==Italian)
                SettleInsurance(p,lost);
        }

        // Use the fixed simulation clock. No render-frame timers or mutable global definitions.
        void TickTraditions(float previous)
        {
            int seconds=Mathf.FloorToInt(Time)-Mathf.FloorToInt(previous);
            if(seconds<=0)return;
            foreach(var p in Players)
            {
                if(p.tradition.site==0||!IsPlayerActive(p.id))continue;
                var site=TraditionSite(p.id);
                if(site==null||p.civilization!="malta"&&p.tradition.until>0&&Time>=p.tradition.until)
                {ReleaseTraditionSite(p);continue;}
                switch(p.civilization)
                {
                    case "german":ReturnSpoils(p,site);break;
                    case "indian":TendElephants(p,site,seconds);break;
                    case "poland":RotateRemounts(p,site);break;
                }
            }
        }

        // Entity lists are kept in creation order. Explicit tie breaks also cover cold restores.
        List<EntityState> TraditionNeighbors(EntityState site,float range,Predicate<EntityState> match)
        {
            var list=new List<EntityState>();
            foreach(var e in Entities)
                if(e.Alive&&e.owner==site.owner&&e.Complete&&e.garrisonedIn==0&&
                    (e.position-site.position).sqrMagnitude<=range*range&&match(e))list.Add(e);
            list.Sort((a,b)=>a.id.CompareTo(b.id));return list;
        }
    }
}
