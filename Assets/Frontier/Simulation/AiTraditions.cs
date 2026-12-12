using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        // Run after the ordinary economy and army reviews. No hidden opponent
        // state, free buildings or private simulation timers are used here.
        void ReviewTraditions(PlayerState p,List<EntityState> own,List<EntityState> workers,
            List<EntityState> danger,Cost reserve,bool threatened,bool saving,int soldiers)
        {
            var path=World.DevelopmentFor(p.civilization);
            if(path==null||p.age<3||world.HasScenario)return;
            bool developed=p.technologies.Contains(path.economy)||p.technologies.Contains(path.military);
            if(!developed&&p.age==3&&p.civilization!="river")return;
            var current=world.TraditionSite(player);
            if(current!=null&&p.civilization==World.German&&!threatened)ReturnLoadedRider(own,current,danger);
            if(p.tradition.readyAt>world.Time)return;

            bool Paid(Cost price)=>!saving&&CanSpend(price,reserve);
            bool Ready(EntityState e)=>World.TraditionBuilding(p,e);
            bool Near(EntityState a,EntityState b,float range)=>(a.position-b.position).sqrMagnitude<=range*range;
            bool Safe(EntityState e)=>AiResourceContinuity072.Safe(world,player,e.position,danger);
            bool Idle(EntityState e)=>e.garrisonedIn==0&&e.orders.Count==0&&e.attackTarget==0;
            int Count(string id,EntityState center,float radius)
            {
                int n=0;
                foreach(var e in own)if(e.def.id==id&&e.Complete&&Near(center,e,radius))n++;
                return n;
            }
            // The active shrine redirects only its own resource. Keep the other
            // two sources available during a shortage, and respect planned spending.
            float ShrineSurplus(EntityState shrine)=>world.ShrineOutputResource(shrine) switch
            {
                ResourceKind.Wood=>p.resources.wood-reserve.wood,
                ResourceKind.Coin=>p.resources.coin-reserve.coin,
                _=>p.resources.food-reserve.food
            };
            bool school=p.civilization=="ottoman";
            bool limitSchool=workers.Count<16||world.CommerceLeagueActive||world.TreatyRemainingSeconds>90;
            if(current!=null)
            {
                bool close=p.civilization switch
                {
                    "ottoman"=>limitSchool||!threatened&&workers.Count<24&&soldiers>=10,
                    World.Japanese=>p.export>=310||ShrineSurplus(current)<100||world.ShrineAnimalCount(current)==0,
                    World.Indian=>!own.Exists(e=>World.IsIndianWarElephant(e.def.id)&&e.hp<world.MaxHp(e)&&Near(current,e,15)),
                    World.Mexico=>p.resources.food<120,
                    World.Denmark=>p.resources.coin<100,
                    World.Portuguese=>!Safe(current),
                    _=>false
                };
                if(close)Send(world.TraditionCommand(player,current));
                else if(p.civilization==World.UnitedStates&&threatened)
                {
                    var line=own.Find(e=>e.def.id==World.AmericanRegular&&Idle(e)&&Near(e,current,24));
                    var rifle=line==null?null:own.Find(e=>e.def.id==World.AmericanRifleman&&Idle(e)&&Near(line,e,6));
                    if(rifle!=null&&(!line.hold||!rifle.hold))Send(new GameCommand{
                        kind=CommandKind.Order,actors=new[]{line.id,rifle.id},order=OrderKind.Hold});
                }
                else if(p.civilization==World.Haudenosaunee)
                {
                    var archer=own.Find(e=>e.def.id is World.HaudArcher or World.HaudMarksman&&Idle(e)&&!e.hold&&Near(e,current,18)&&
                        own.Find(u=>u.def.id==e.def.id&&u.hold&&Near(u,current,18))==null&&world.WoodlandNearby(e));
                    if(archer!=null)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{archer.id},order=OrderKind.Hold});
                }
                return;
            }
            if(school&&(limitSchool||!threatened&&workers.Count<24))return;

            // Wait for special construction already in progress. Socket posts,
            // towns and deposit-bound monasteries keep their own placement rules.
            if(!own.Exists(Ready))
            {
                if(threatened||saving||workers.Count<14||own.Exists(e=>e.def.id==path.building)||
                    (int)(world.Time/5)%4!=player%4)return;
                if(p.civilization=="france")BuildBestTradePost(own,workers,danger,reserve,false);
                else if(path.building is "stable" or "mosque" or "church" or "blockhouse" or "malta_relief_hall" or
                    "usa_federal_armory" or "mx_hacienda" or "italian_loggia" or "caravanserai" or "workshop" or "waystation")
                {
                    var definition=world.Rules.Entity(path.building);
                    if(definition!=null&&Paid(world.EntityCost(player,definition)))Build(own,workers,path.building);
                }
                return;
            }

            EntityState selected=null;int best=0;
            foreach(var site in own)
            {
                if(!Ready(site))continue;
                int score=1;
                switch(p.civilization)
                {
                    case "coast":
                        if(!threatened||!danger.Exists(e=>Near(e,site,24)))continue;
                        score=Count("house",site,18);
                        if(!CanSpend(new Cost(40*Mathf.Min(5,world.WatchSize(site)),0,0),reserve,urgentDefense:true))continue;
                        break;
                    case "river":
                        if(p.tradition.debt>0||p.resources.coin>=Mathf.Max(120,reserve.coin))return;
                        break;
                    case "france":
                        foreach(var worker in workers)
                            if(worker.def.id=="coureur"&&Near(worker,site,28))score+=4;
                        if(Safe(site))score+=2;
                        break;
                    case "wayfarer":
                        if(!own.Exists(e=>e.routeStation==site.id))continue;
                        score+=Count("escort",site,10)+Count("outrider",site,10);
                        break;
                    case World.Portuguese:
                        if(!Safe(site))continue;
                        score+=Count("dock",site,22)*4;
                        break;
                    case World.Spanish:
                        if(p.shipments.Count==0||!Paid(new Cost(0,0,45)))return;
                        if(world.Rules.Card(p.shipments[0].card).travel-p.shipments[0].elapsed<6)return;
                        score+=Count("missionary",site,12);
                        break;
                    case World.Swedish:
                        if(threatened||!Paid(new Cost(85,0,0)))return;
                        if(!Safe(site))continue;
                        break;
                    case World.Japanese:
                        if(p.export>=180)return;
                        if(ShrineSurplus(site)<200)continue;
                        score=world.ShrineAnimalCount(site);
                        break;
                    case World.Chinese:
                        score=Count(World.WarAcademy,site,18)+Count(World.ChineseCastle,site,18);
                        break;
                    case World.Indian:
                        if(!own.Exists(e=>World.IsIndianWarElephant(e.def.id)&&e.hp<world.MaxHp(e)&&Near(e,site,15)))continue;
                        score=Count(World.SacredCow,site,10);
                        break;
                    case World.Russian:
                        int guests=site.occupants.Count;
                        if(guests==0&&!threatened&&!saving&&CanSpend(new Cost(20,0,18),reserve))
                        {
                            var recruit=own.Find(e=>e.def.id==World.Strelet&&Idle(e)&&!e.hold&&Near(e,site,12)&&world.CanUseShelter(e,site));
                            if(recruit!=null)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{recruit.id},
                                order=OrderKind.Garrison,target=site.id});
                            continue;
                        }
                        if(!Paid(new Cost(20,0,18)*guests))continue;
                        break;
                    case World.Hausa:
                        if(p.influence<100&&Count(World.HausaUniversity,site,20)==0)continue;
                        score+=Count(World.HausaUniversity,site,20);
                        break;
                    case World.Ethiopian:
                        if(p.influence<150)return;
                        break;
                    case World.Inca:
                        if(threatened||!Safe(site))continue;
                        score+=Mathf.RoundToInt(Vector2.Distance(site.position,home));
                        break;
                    case World.Aztec:
                        if(!Paid(new Cost(0,world.ChinampaIrrigated(site.position)?40:120,0)))continue;
                        score=world.ConnectedChinampas(site)-2;
                        break;
                    case World.Lakota:
                        var chief=own.Find(e=>e.def.id==World.LakotaWarChief&&e.garrisonedIn==0);
                        if(chief==null||!Paid(new Cost(0,20,0))||!Safe(chief))return;
                        if(own.Exists(e=>e.Military&&Near(e,site,14))||!own.Exists(e=>e!=chief&&e.Military&&Near(e,chief,14)))continue;
                        break;
                    case World.Mexico:
                        if(p.resources.food<350||world.UnitCountIncludingProduction(player,World.BeefCattle)>=5)return;
                        break;
                    case World.Denmark:
                        if(p.resources.coin<280||world.CommerceLeagueActive)return;
                        break;
                    case World.Poland:
                        if(site.folwarkCharter!=FolwarkCharter.Remount||
                            !own.Exists(e=>e.folwarkCharter==FolwarkCharter.Grain&&Near(e,site,28)))continue;
                        break;
                }
                if(score<=best||world.TraditionReason(player,site)!="")continue;
                best=score;selected=site;
            }
            if(selected!=null)Send(world.TraditionCommand(player,selected));
        }

        void ReturnLoadedRider(List<EntityState> own,EntityState stable,List<EntityState> danger)
        {
            var rider=own.Find(e=>e.spoils>0&&e.garrisonedIn==0&&!e.hold&&e.attackTarget==0&&
                e.orders.Count==0&&(e.position-stable.position).sqrMagnitude>100&&
                (e.spoils>=90||e.hp<world.MaxHp(e)*.65f)&&
                AiResourceContinuity072.SegmentSafe(world,player,e.position,stable.position,danger));
            if(rider!=null)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{rider.id},
                order=OrderKind.Move,point=world.WorkPoint(stable,rider)});
        }
    }
}
