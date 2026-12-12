using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        static bool ValidTradition(WorldSnapshot snapshot,PlayerState p)
        {
            var t=p.tradition;
            var spec=TraditionFor(p.civilization);
            static bool Balance(float value,float limit)=>SnapshotCodec.Finite(value)&&value>=0&&value<=(limit==0?0:limit+.001f);
            if(!Balance(t.readyAt,snapshot.time+(spec?.cooldown??0))||
                !Balance(t.until,snapshot.time+65)||!Balance(t.inspectionUntil,snapshot.time+20)||
                !SnapshotCodec.Finite(t.inspection)||!Balance(t.inspection.x,128)||!Balance(t.inspection.y,128))return false;
            var civ=p.age>=3?p.civilization:"";
            if(t.site!=0)
            {
                var src=Array.Find(snapshot.entities,e=>e?.state!=null&&e.state.id==t.site);
                if(spec==null||p.age<3||src==null||!src.state.Alive||!src.state.Complete||src.state.owner!=p.id||
                    src.definition!=DevelopmentFor(civ)?.building||!spec.sustained&&civ is not ("highland" or Inca)||
                    civ==Poland&&src.state.folwarkCharter!=FolwarkCharter.Remount)return false;
            }
            if(t.readyAt>0&&(spec==null||p.age<3))return false;
            if(t.until>0&&civ!="malta"&&(t.site==0||civ is not ("highland" or Inca)))return false;
            if(t.site!=0&&civ is ("highland" or Inca)&&t.until<=0)return false;
            if((t.inspectionUntil>0||t.inspection!=Vector2.zero)&&(civ!=Denmark||t.site==0))return false;
            if(!string.IsNullOrEmpty(t.lastBanner)&&(civ!=Chinese||t.site==0||GetBannerArmy(t.lastBanner)==null))return false;
            return Balance(t.debt,civ=="river"?Tier(p,250,400,550)*1.2f:0)&&
                Balance(t.pelts,civ=="france"&&t.site!=0?Tier(p,120,180,240):0)&&
                Balance(t.insurance,civ==Italian?Tier(p,240,360,480):0)&&
                Balance(t.fodder,civ==Mexico&&t.site!=0?100:0)&&
                Balance(t.remounts,civ==Poland&&t.site!=0?Tier(p,90,135,180):0);
        }

        static bool ValidTraditionEntity(WorldSnapshot snapshot,EntityState e,string id)
        {
            if(e.deepShaft&&(e.owner!=-1||id!="mine"))return false;
            if(!SnapshotCodec.Finite(e.spoils)||!SnapshotCodec.Finite(e.returnPost)||e.spoils<0||e.returnPost<0)return false;
            if(e.spoils==0&&e.returnPost==0)return true;
            if(!e.Alive||e.owner<0||e.owner>=snapshot.players.Length||snapshot.players[e.owner].state.age<3)return false;
            var p=snapshot.players[e.owner].state;
            if(e.spoils>0)return e.returnPost==0&&p.civilization==German&&
                id is (Uhlan or "war_wagon")&&e.spoils<=Tier(p,90,135,180)&&e.spoils%45==0;
            return p.civilization=="wayfarer"&&id=="caravan"&&e.routeLeg==3&&
                e.returnPost<=Mathf.Round(Mathf.Min(e.routeDistance,55)*Tier(p,80,110,140)/100f);
        }
    }
}
