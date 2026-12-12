using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        bool GrovePoint(EntityState torp,out Vector2 point)
        {
            float radius=Rules.Entity("tree").radius;
            for(int ring=0;ring<4;ring++)for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI/8;
                point=torp.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(4+ring);
                if(Navigation.IsWalkable(point,radius)&&!PositionOccupied(point,radius)&&
                    DryResourceConnection(torp.position,point))return true;
            }
            point=default;return false;
        }

        string GroveReason(PlayerState p,EntityState torp)
        {
            if(TorpSources(p.id,torp.position)[2]!=null)return "This croft still has timber";
            if(!GrovePoint(torp,out _))return "Clear space for the grove";
            return PaymentReason(p.id,new Cost(85,0,0));
        }

        void PlantGrove(PlayerState p,EntityState torp)
        {
            GrovePoint(torp,out var point);
            Pay(p.id,new Cost(85,0,0),torp.id,"Replant woodlot");
            // A real neutral resource. The enemy can cut it first.
            var grove=Spawn("tree",-1,point);
            grove.remaining=Tier(p,260,360,480);
            Emit("WoodlotPlanted",p.id,torp.id,"Replant woodlot",grove.remaining,grove.id);
        }

        public float PilgrimExport(EntityState shrine)
        {
            var p=P(shrine.owner);
            if(p?.civilization!=Japanese||p.tradition.site!=shrine.id)return 0;
            return ShrineAnimalCount(shrine)*Tier(p,6,9,12)*.01f;
        }

        bool CowAtCaravanserai(EntityState cow,EntityState site)=>
            cow.def.id==SacredCow&&site!=null&&(cow.position-site.position).sqrMagnitude<=CowReach*CowReach&&
            DryResourceConnection(cow.position,site.position);

        int CareHerd(EntityState site)=>Mathf.Min(4,TraditionNeighbors(site,CowReach,e=>CowAtCaravanserai(e,site)).Count);

        void TendElephants(PlayerState p,EntityState site,int seconds)
        {
            if(IndependenceActive)return;
            int herd=CareHerd(site);
            if(herd==0)return;
            // The herd supplies a fixed pool. Concentrating wounded elephants
            // cannot multiply it. Prefer patients with the lowest health fraction.
            float care=herd*seconds*Tier(p,3,5,7);
            var patients=TraditionNeighbors(site,CareReach,e=>IsIndianWarElephant(e.def.id)&&e.hp<MaxHp(e)&&
                Time>=e.healingBlockedUntil&&DryResourceConnection(site.position,e.position));
            patients.Sort((a,b)=>{
                int order=(a.hp/MaxHp(a)).CompareTo(b.hp/MaxHp(b));
                return order==0?a.id.CompareTo(b.id):order;
            });
            foreach(var elephant in patients)
            {
                float healed=Mathf.Min(care,MaxHp(elephant)-elephant.hp);
                elephant.hp+=healed;care-=healed;
                Emit("ElephantCare",p.id,site.id,"Elephant hospice",healed,elephant.id);
                if(care<=0)break;
            }
        }

        List<EntityState> FairHerd(EntityState market)=>TraditionNeighbors(market,HausaMarketRadius,
            e=>e.def.id==HausaZebu&&!e.livestockHarvesting&&e.hausaCattleAge>=HausaMatureAge*.5f&&HausaMarketCovers(market,e));

        string FairReason(EntityState market)=>FairHerd(market).Count>=2?"":"Bring two half-grown zebu to market";

        void HoldHerdFair(PlayerState p,EntityState market)
        {
            var herd=FairHerd(market);
            int entries=Mathf.Min(herd.Count,Tier(p,3,4,5));
            float prestige=0;
            for(int i=0;i<entries;i++)
            {
                prestige+=Mathf.Round(80*HausaHerdMaturity(herd[i]));
                herd[i].hausaCattleAge=0;
            }
            AwardXp(p.id,prestige,market.id,"Herd fair");
            if(Entities.Exists(e=>e.Alive&&e.owner==p.id&&e.Complete&&e.def.id==HausaUniversity&&
                (e.position-market.position).sqrMagnitude<=FairUniversityReach*FairUniversityReach))
                ChangeInfluence(p.id,prestige*.5f);
            Emit("HerdFair",p.id,market.id,"Herd fair",entries);
        }

        string ShaftReason(PlayerState p,EntityState monastery)
        {
            var mine=MonasteryMine(monastery);
            if(mine==null||!mine.Alive||mine.remaining<=0||mine.def.id!="mine")return "Choose a working mine";
            if(mine.deepShaft)return "This vein was already deepened";
            if(mine.remaining>400)return "Mine down to 400 or less first";
            if(p.influence<110)return "Requires 110 Influence";
            return "";
        }

        void SinkDeepShaft(PlayerState p,EntityState monastery)
        {
            var mine=MonasteryMine(monastery);
            ChangeInfluence(p.id,-110);
            float amount=Tier(p,360,540,720);
            mine.deepShaft=true;mine.remaining+=amount;
            Emit("ShaftOpened",p.id,monastery.id,"Deep shaft",amount,mine.id);
        }

        Cost PumpCost(EntityState field)=>new Cost(0,ChinampaIrrigated(field.position)?40:120,0);

        // Chains can extend inland. The own harvest penalty applies even if
        // the player picked a naturally irrigated bed as the pump.
        readonly Dictionary<int,HashSet<int>> canals=new Dictionary<int,HashSet<int>>();
        void InvalidateCanals(EntityState field)
        {
            if(field.def.id==AztecChinampa)canals.Remove(field.owner);
        }

        HashSet<int> CanalFields(EntityState pump)
        {
            if(canals.TryGetValue(pump.owner,out var cached)&&cached.Contains(pump.id))return cached;
            var links=new HashSet<int>{pump.id};
            var frontier=new Queue<EntityState>();frontier.Enqueue(pump);
            while(frontier.Count>0)
            {
                var source=frontier.Dequeue();
                foreach(var e in Entities)
                {
                    if(e.def.id!=AztecChinampa||e.owner!=pump.owner||!e.Alive||!e.Complete||links.Contains(e.id)||
                        (e.position-source.position).sqrMagnitude>CanalReach*CanalReach||!DryResourceConnection(source.position,e.position))continue;
                    links.Add(e.id);frontier.Enqueue(e);
                }
            }
            return canals[pump.owner]=links;
        }

        internal int ConnectedChinampas(EntityState field)=>CanalFields(field).Count;

        public float CanalFactor(EntityState field)
        {
            if(field.def.id!=AztecChinampa||TraditionSite(field.owner) is not EntityState pump)return 1;
            return field==pump?.5f:CanalFields(pump).Contains(field.id)?
                1+.01f*Tier(Players[field.owner],30,40,50):1;
        }

        void RecordGrainHarvest(EntityState worker,EntityState field,float harvested)
        {
            if(field.def.id!=PolishFolwark||field.folwarkCharter!=FolwarkCharter.Grain||field.owner!=worker.owner)return;
            var p=Players[worker.owner];var yard=TraditionSite(p.id);
            if(yard==null||yard.folwarkCharter!=FolwarkCharter.Remount||
                (field.position-yard.position).sqrMagnitude>GrainReach*GrainReach)return;
            p.tradition.remounts=Mathf.Min(Tier(p,90,135,180),p.tradition.remounts+.45f*harvested);
        }

        void RotateRemounts(PlayerState p,EntityState yard)
        {
            if(p.tradition.remounts<45||yard.folwarkCharter!=FolwarkCharter.Remount)return;
            foreach(var lancer in TraditionNeighbors(yard,MountReach,e=>e.def.id==PolishLancer&&Time>=e.healingBlockedUntil))
            {
                float missing=MaxHp(lancer)-lancer.hp;
                if(missing<40&&Time>=lancer.polishChargeReadyAt)continue;
                p.tradition.remounts-=45;
                lancer.polishChargeReadyAt=0;lancer.polishRun=0;
                float amount=Mathf.Min(missing,Tier(p,80,110,140));lancer.hp+=amount;
                Emit("FreshMount",p.id,yard.id,"Fresh mounts",amount,lancer.id);
                if(p.tradition.remounts<45)break;
            }
        }
    }
}
