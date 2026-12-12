using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        const int ManorReach=18,ForestReach=28,MailReach=10,CrewReach=48,DockReach=22,DispatchReach=12,RiderReach=10;
        const int BannerReach=18,CareReach=15,CowReach=10,FairUniversityReach=20,CanalReach=14;
        const int ReliefReach=16,SurgeonReach=10,GrainReach=28,MountReach=9,LineReach=6;

        internal float TraditionRadius(int owner,string building,out float support)
        {
            support=0;var p=P(owner);
            if(building==null||p==null||p.age<3||MaxAge<3)return 0;
            if(p.civilization==UnitedStates&&building is AmericanRegular or AmericanRifleman)
                return TraditionSite(owner)!=null?LineReach:0;
            if(DevelopmentFor(p.civilization)?.building!=building)return 0;
            switch(p.civilization)
            {
                case "coast":return ManorReach;
                case "france":return ForestReach;
                case "wayfarer":return MailReach;
                case "highland":return CrewReach;
                case Portuguese:return DockReach;
                case Spanish:return DispatchReach;
                case German:return RiderReach;
                case Chinese:return BannerReach;
                case Indian:support=CowReach;return CareReach;
                case Hausa:support=HausaMarketRadius;return FairUniversityReach;
                case Haudenosaunee:return Tier(p,18,23,28);
                case Aztec:return CanalReach;
                case "malta":support=SurgeonReach;return ReliefReach;
                case Poland:support=MountReach;return GrainReach;
                default:return 0;
            }
        }

        internal void TraditionLinks(int player,string building,int source,Vector2 point,List<Vector2> targets)
        {
            targets.Clear();
            int reach=building==AztecChinampa?CanalReach:ManorReach;
            foreach(var other in Entities)
                if(other.owner==player&&other.id!=source&&other.def.id==building&&other.Alive&&other.Complete&&
                    (other.position-point).sqrMagnitude<=reach*reach&&DryResourceConnection(point,other.position))
                    targets.Add(other.position);
        }

        public string TraditionStatus(EntityState site,out string badge)
        {
            var p=Players[site.owner];var state=p.tradition;
            bool active=state.site==site.id;
            badge="";
            string progress="";
            switch(p.civilization)
            {
                case "coast":
                    int houses=WatchChain(p,site).Count;
                    badge=houses.ToString();progress="Manors linked · "+houses+" · "+40*houses+" F";break;
                case "river":
                    int loan=Tier(p,250,400,550);
                    badge=(state.debt>0?Mathf.CeilToInt(state.debt):loan).ToString();
                    progress=(state.debt>0?"Debt outstanding":"Advance available")+" · "+badge+" C";break;
                case "france" when active:
                    badge=Mathf.FloorToInt(state.pelts).ToString();
                    progress="Pelts stored · "+badge+" / "+Tier(p,120,180,240);break;
                case "ottoman" when active:progress=SchoolRecruit(p).name+" · "+AutoRecruitInterval(p.id).ToString("0.#")+"s";break;
                case "highland":
                    badge=p.prefabCharges.ToString();progress="Prefab kits · "+badge+" · "+"Artisans"+" ×"+AssignedArtisans(site);break;
                case "spanish":badge=DispatchSeconds(p,site).ToString("0")+"s";progress="Time saved · "+badge;break;
                case "german" when active:
                    float haul=0;foreach(var e in Entities)if(e.Alive&&e.owner==p.id)haul+=e.spoils;
                    badge=haul.ToString("0");progress="In saddlebags · "+badge+" C";break;
                case Japanese:
                    badge=ShrineAnimalCount(site).ToString();
                    progress="Animals · "+badge;
                    if(active)progress+=" · Export · "+PilgrimExport(site).ToString("0.00")+"/s";break;
                case Chinese when active:
                    var previous=GetBannerArmy(state.lastBanner);
                    progress=previous!=null?"Last banner · "+previous.name:"Train the first formation";break;
                case Indian:badge=CareHerd(site).ToString();progress="Sacred cows · "+badge;break;
                case Russian:
                    RefitReason(p,site,out var trainees,out var price);
                    badge=trainees.Count.ToString();progress="Eligible troops · "+badge+" · "+price;break;
                case Hausa:badge=FairHerd(site).Count.ToString();progress="Eligible zebu · "+badge;break;
                case Ethiopian:
                    var mine=MonasteryMine(site);
                    if(mine?.Alive==true){badge=Mathf.CeilToInt(mine.remaining).ToString();progress="Ore remaining · "+badge;}break;
                case Inca:
                    RoadMarchReason(site,out var troops,out _);
                    badge=troops.Count.ToString();progress="Idle infantry · "+badge;break;
                case Aztec:
                    badge=CanalFields(site).Count.ToString();
                    progress="Connected fields · "+badge;
                    if(!active)progress+=" · "+PumpCost(site).wood+" W";break;
                case Italian:badge=state.insurance.ToString("0");progress="Cover · "+badge+" C";break;
                case "malta":badge=(site.def.garrison-site.occupants.Count).ToString();progress="Free beds · "+badge;break;
                case Mexico when active:
                    badge=Mathf.FloorToInt(state.fodder).ToString();progress="Fodder · "+badge+" / "+Tier(p,100,85,70);break;
                case Denmark when active&&state.inspectionUntil>Time:
                    badge=Mathf.CeilToInt(state.inspectionUntil-Time)+"s";progress="Inspection · "+badge;break;
                case Poland when active:
                    badge=Mathf.FloorToInt(state.remounts/45).ToString();
                    progress="Fresh mounts · "+badge+" / "+Tier(p,2,3,4);break;
            }
            if(state.until>Time&&(active||p.civilization=="malta"))
            {
                badge=Mathf.CeilToInt(state.until-Time)+"s";
                progress+=(progress==""?"":" · ")+(p.civilization=="malta"?"Recovery":"In effect")+" · "+badge;
            }
            if(state.readyAt>Time)
            {
                int seconds=Mathf.CeilToInt(state.readyAt-Time);
                if(state.until<=Time&&string.IsNullOrEmpty(badge))badge=seconds+"s";
                progress+=(progress==""?"":" · ")+"Recharging · "+seconds+"s";
            }
            return progress;
        }
    }
}
