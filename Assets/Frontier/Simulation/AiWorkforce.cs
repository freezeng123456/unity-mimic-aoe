using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // Reassigns ordinary workers against a cost forecast supplied by strategy.
    // Own accounts and currently visible resources/threats are its only inputs.
    public sealed class AiWorkforce
    {
        internal const int WorkersPerSource=8;
        private readonly World world;
        private readonly int player;
        private float rebalanceAt;
        private readonly List<EntityState> available=new List<EntityState>();
        private readonly List<EntityState> resources=new List<EntityState>();
        private readonly Dictionary<int,int> assigned=new Dictionary<int,int>();
        public AiWorkforce(World world,int player){this.world=world;this.player=player;}
        public AiWorkforceSnapshot CaptureState()=>new AiWorkforceSnapshot{rebalanceAt=rebalanceAt};
        public void RestoreState(AiWorkforceSnapshot state)
        {
            AiSaveValidation.Require(state!=null&&AiSaveValidation.Clock(state.rebalanceAt),"workforce clock");
            rebalanceAt=state.rebalanceAt;
            // Available workers and resource occupancy are rebuilt before each decision.
            available.Clear();resources.Clear();assigned.Clear();
        }
        public bool HasSafeSource(ResourceKind kind)=>resources.Exists(e=>e.def.resource==kind);
        public (int missingCoinPlaces,float coinPerMinute) Assign(List<EntityState> workers,Cost target,List<EntityState> visibleEnemies,
            EntityState preferredCoinMine=null,int minimumMineWorkers=0)
        {
            if(world.Paused||world.IsMatchEnded||!world.IsPlayerActive(player))return default;
            available.Clear();resources.Clear();assigned.Clear();var current=new int[(int)ResourceKind.Experience+1];
            foreach(var worker in workers)
            {
                if(!worker.Alive||worker.owner!=player||worker.garrisonedIn!=0)continue;
                var order=worker.orders.Count>0?worker.orders.Peek():null;
                var resource=order!=null&&order.kind==OrderKind.Gather?world.Get(order.target):null;
                // Queued/held work is not ours to replace, but its existing slot
                // still counts against the ordinary eight-worker occupancy.
                if(resource!=null&&resource.Alive)
                {assigned.TryGetValue(resource.id,out int count);assigned[resource.id]=count+1;}
                if(!AiCivilizationEconomy.CanReassign(worker))continue;
                available.Add(worker);
                if(resource==null||!resource.Alive)continue;
                current[(int)resource.def.resource]++;
            }
            if(available.Count==0)return default;
            var routes=new AiGatherRoutes074(world,player,visibleEnemies);
            var exchange=world.Players[player].civilization=="france"?world.TraditionSite(player):null;
            foreach(var resource in world.Entities)
            {
                if(resource.def.waterborne||!world.GatherableResource(player,resource))continue;
                if(!routes.PointSafe(resource.position))continue;
                // The sustained-source forecast and assignment now agree on an
                // actually commandable ordinary Gather route, not just its end.
                foreach(var worker in available)if(routes.CanGather(worker,resource)){resources.Add(resource);break;}
            }
            if(resources.Exists(source=>source.def.resource==ResourceKind.Food&&!World.IsEdibleLivestock(source.def.id)))
                resources.RemoveAll(source=>World.IsEdibleLivestock(source.def.id)&&!source.livestockHarvesting&&
                    source.remaining<World.LivestockMatureFood(source.def.id)*.80f);
            if(World.UsesInfluence(world.Players[player].civilization))AssignCrateCollector(routes,current,ResourceKind.Influence);
            if(world.HasMoroccanAlliance(player))AssignCrateCollector(routes,current,ResourceKind.Experience);
            if(available.Count==0)return default;
            var rate=new float[4];int coinPlaces=0;float coinPerMinute=0;
            foreach(var resource in resources)
            {
                // Short-lived crates are collected opportunistically, not used to
                // predict sustained extraction rates for the whole workforce.
                if(resource.def.id.StartsWith("crate_")||resource.def.resource>ResourceKind.Coin)continue;
                int kind=(int)resource.def.resource;
                float gatherRate=world.GatherRate(available[0],resource);
                rate[kind]=Mathf.Max(rate[kind],gatherRate);
                if(resource.def.resource==ResourceKind.Coin)
                {
                    coinPlaces+=WorkersPerSource;
                    float fullMinute=gatherRate*WorkersPerSource*60;
                    coinPerMinute+=World.Sustainable(resource)?fullMinute:Mathf.Min(fullMinute,resource.remaining);
                }
            }
            var p=world.Players[player];int banks=0;
            foreach(var entity in world.Entities)if(entity.Alive&&entity.owner==player&&entity.def.id=="bank"&&entity.Complete)banks++;
            float bankForecast=banks*world.CountingHouseRate(player)*60;
            float[] demand={0,Mathf.Max(0,target.food-p.resources.food),Mathf.Max(0,target.wood-p.resources.wood),Mathf.Max(0,target.coin-p.resources.coin-bankForecast)};
            float total=0;
            for(int kind=1;kind<4;kind++){demand[kind]=rate[kind]>0?demand[kind]/rate[kind]:0;total+=demand[kind];}
            if(total<.01f)
            {
                // If all immediate orders are funded, gather for a repeat of the
                // same production mix rather than idling or inventing income.
                demand[1]=rate[1]>0?target.food/rate[1]:0;
                demand[2]=rate[2]>0?target.wood/rate[2]:0;
                demand[3]=rate[3]>0?Mathf.Max(0,target.coin-bankForecast)/rate[3]:0;
                total=demand[1]+demand[2]+demand[3];
                if(total<.01f){for(int kind=1;kind<4;kind++){demand[kind]=rate[kind]>0?1:0;total+=demand[kind];}}
            }
            var wantedCounts=new int[4];var fraction=new float[4];int remaining=available.Count;
            for(int kind=1;kind<4;kind++)
            {
                float share=total>0?available.Count*demand[kind]/total:0;
                wantedCounts[kind]=Mathf.FloorToInt(share);fraction[kind]=share-wantedCounts[kind];remaining-=wantedCounts[kind];
            }
            while(remaining-->0&&total>0){int kind=1;for(int k=2;k<4;k++)if(fraction[k]>fraction[kind])kind=k;wantedCounts[kind]++;fraction[kind]=-1;}
            int mineQuota=preferredCoinMine!=null&&resources.Contains(preferredCoinMine)?
                Mathf.Clamp(minimumMineWorkers,0,available.Count):0;
            while(wantedCounts[3]<mineQuota&&wantedCounts[1]+wantedCounts[2]>0)
            {
                int replace=wantedCounts[1]>=wantedCounts[2]?1:2;
                wantedCounts[replace]--;
                wantedCounts[3]++;
            }
            bool rebalance=world.Time>=rebalanceAt;if(rebalance)rebalanceAt=world.Time+12;
            int changes=0,limit=Mathf.Max(2,Mathf.CeilToInt(available.Count*.25f));
            // Idle workers fill shortages before already productive workers move.
            available.Sort((a,b)=>a.orders.Count.CompareTo(b.orders.Count));
            foreach(var worker in available)
            {
                var order=worker.orders.Count>0?worker.orders.Peek():null;
                var previous=order!=null?world.Get(order.target):null;
                bool countedPrevious=previous!=null&&previous.Alive;
                // Revalidate active work before either the 12-second rebalance
                // gate or the satisfied quota can retain a now unsafe/depleted
                // or disconnected route. Depletion's ordinary auto-retarget is
                // also inspected at this next AI review; this is not a tick guard.
                bool unsafeOrder=order!=null&&(previous==null||!routes.CanGather(worker,previous));
                if(!routes.PointSafe(worker.position)&&SeekShelter(worker,visibleEnemies,routes))
                {if(countedPrevious){current[(int)previous.def.resource]--;if(assigned.ContainsKey(previous.id))assigned[previous.id]--;}continue;}
                if(order!=null&&!unsafeOrder&&(!rebalance||changes>=limit||previous.def.resource>ResourceKind.Coin))continue;
                bool fillMine=false;
                if(mineQuota>0)
                {
                    assigned.TryGetValue(preferredCoinMine.id,out int miners);
                    if(previous==preferredCoinMine&&miners<=mineQuota&&!unsafeOrder)continue;
                    fillMine=previous!=preferredCoinMine&&miners<mineQuota&&routes.CanGather(worker,preferredCoinMine);
                }
                if(countedPrevious&&!unsafeOrder&&!fillMine&&current[(int)previous.def.resource]<=wantedCounts[(int)previous.def.resource])continue;
                int kind=1;for(int k=2;k<4;k++)if(wantedCounts[k]-current[k]>wantedCounts[kind]-current[kind])kind=k;
                EntityState best=fillMine?preferredCoinMine:null;float bestScore=float.MaxValue;
                if(!fillMine)foreach(var resource in resources)
                {
                    if(resource.def.resource==ResourceKind.Experience)continue;
                    assigned.TryGetValue(resource.id,out int count);if(previous==resource)count--;
                    if(count>=WorkersPerSource)continue;
                    float distance=(resource.position-worker.position).sqrMagnitude;
                    float score=distance+(resource.def.resource==(ResourceKind)kind?0:4000)+count*25;
                    // Prefer exchange hinterland over a slightly closer tree,
                    // never over a missing resource or an unsafe route.
                    if(exchange!=null&&worker.def.id=="coureur"&&resource.def.id is "tree" or "deer" or "berry"&&
                        (resource.position-exchange.position).sqrMagnitude<=28*28)score-=360;
                    if(resource.def.id.StartsWith("crate_")&&distance<24*24)score-=4500;
                    if(score<bestScore&&routes.CanGather(worker,resource)){bestScore=score;best=resource;}
                }
                if(best==null)
                {
                    if(unsafeOrder&&(SeekShelter(worker,visibleEnemies,routes)||
                        world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Stop}).accepted))
                    {if(countedPrevious){current[(int)previous.def.resource]--;if(assigned.ContainsKey(previous.id))assigned[previous.id]--;}}
                    continue;
                }
                if(best==previous)continue;
                var result=world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Gather,target=best.id});
                if(!result.accepted)continue;
                if(countedPrevious){current[(int)previous.def.resource]--;if(assigned.ContainsKey(previous.id))assigned[previous.id]--;}
                if(order!=null)changes++;
                current[(int)best.def.resource]++;assigned.TryGetValue(best.id,out int old);assigned[best.id]=old+1;
            }
            return (Math.Max(0,wantedCounts[(int)ResourceKind.Coin]-coinPlaces),coinPerMinute);
        }
        private void AssignCrateCollector(AiGatherRoutes074 routes,int[] current,ResourceKind kind)
        {
            EntityState crate=resources.Find(resource=>resource.def.resource==kind);
            if(crate==null||resources.Exists(resource=>resource.def.resource==kind&&
                assigned.TryGetValue(resource.id,out int workers)&&workers>0))return;
            EntityState collector=null;float nearest=float.MaxValue;
            foreach(var worker in available)
            {
                if(worker.orders.Count>0&&world.Get(worker.orders.Peek().target) is EntityState source&&
                    source.Alive&&source.def.resource>ResourceKind.Coin&&routes.CanGather(worker,source))continue;
                float distance=(worker.position-crate.position).sqrMagnitude;
                if(distance<nearest&&routes.CanGather(worker,crate)){collector=worker;nearest=distance;}
            }
            if(collector==null)return;
            var previous=collector.orders.Count>0&&collector.orders.Peek().kind==OrderKind.Gather?
                world.Get(collector.orders.Peek().target):null;
            if(!world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{collector.id},
                order=OrderKind.Gather,target=crate.id}).accepted)return;
            available.Remove(collector);
            assigned[crate.id]=1;
            if(previous!=null&&previous.Alive)
            {
                current[(int)previous.def.resource]--;
                assigned[previous.id]--;
            }
        }
        private bool SeekShelter(EntityState worker,List<EntityState> visibleEnemies,AiGatherRoutes074 routes)
        {
            EntityState shelter=null;float nearest=float.MaxValue;
            bool alreadyExposed=!routes.PointSafe(worker.position);
            foreach(var building in world.Entities)
            {
                if(!building.Alive||!building.Complete||building.owner!=player||World.IsCeremonyPlaza(building.def.id)||building.def.garrison<=building.occupants.Count)continue;
                // A worker still outside danger must not be diverted through it
                // merely because the nearest shelter is on the opposite bank.
                // Preserve the existing emergency exit for an already exposed
                // worker; an all-safe route cannot start inside a threat circle.
                if(!alreadyExposed&&(!routes.PointSafe(building.position)||world.EdgeDistance(worker,building)>1.5f&&
                    !routes.OrdinaryPathSafe(worker,world.WorkPoint(building,worker))))continue;
                float distance=(building.position-worker.position).sqrMagnitude;if(distance<nearest){nearest=distance;shelter=building;}
            }
            if(shelter!=null)return world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Garrison,target=shelter.id}).accepted;
            Vector2 away=Vector2.zero;
            foreach(var enemy in visibleEnemies)if(!AiResourceContinuity072.Safe(world,player,worker.position,new List<EntityState>{enemy}))away+=(worker.position-enemy.position).normalized;
            if(away.sqrMagnitude<.01f)return false;
            return world.Issue(new GameCommand{player=player,kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Move,point=worker.position+away.normalized*12}).accepted;
        }
    }
}
