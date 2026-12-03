using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private bool InvestInLakotaHunt(List<EntityState> own,List<EntityState> workers,Cost reserve)
        {
            if(Find(own,World.LakotaTeepee)!=null||workers.Count<8)return false;
            var lodge=world.Rules.Entity(World.LakotaTeepee);
            if(!CanSpend(world.EntityCost(player,lodge),reserve,World.LakotaTeepee))return false;
            var food=world.Entities.FindAll(source=>source.def.id==World.LakotaBison&&source.remaining>0&&
                world.IsVisible(player,source)&&(source.position-home).sqrMagnitude<28*28);
            if(food.Count==0)return false;
            return Build(own,workers,World.LakotaTeepee,eligibleSite:point=>
                food.Exists(source=>(point-source.position).sqrMagnitude<=10*10&&world.Navigation.ClearLine(point,source.position,.35f)));
        }

        private EntityState WorkingLakotaMine(List<EntityState> own,List<EntityState> workers,List<EntityState> threats)
        {
            if(workers.Count==0)return null;
            foreach(var market in own)
            {
                if(market.def.id!=World.LakotaTribalMarketplace||!market.Alive)continue;
                if(world.TribalMarketplaceMine(market) is EntityState existing&&existing.Alive&&existing.remaining>0)
                    return market.Complete?existing:null;
            }
            var origin=home;
            var definition=world.Rules.Entity(World.LakotaTribalMarketplace);
            var mines=world.Entities.FindAll(mine=>mine.def.id=="mine"&&mine.remaining>0&&world.IsVisible(player,mine));
            mines.Sort((a,b)=>
            {
                int order=(a.position-origin).sqrMagnitude.CompareTo((b.position-origin).sqrMagnitude);
                return order!=0?order:a.id.CompareTo(b.id);
            });
            foreach(var mine in mines)
            {
                if(world.TribalMarketplaceAtMine(mine.id)!=null||!AiResourceContinuity072.Safe(world,player,mine.position,threats))continue;
                var toward=(origin-mine.position).normalized;
                float start=Mathf.Atan2(toward.y,toward.x);
                for(int ring=0;ring<3;ring++)
                    for(int i=0;i<8;i++)
                    {
                        float angle=start+i*Mathf.PI/4;
                        var point=mine.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(3+ring);
                        if(world.CanBuild(player,definition.id,point)!=""||
                            !AiResourceContinuity072.TryConstructionWorker(world,player,definition,point,workers,threats,out var worker))continue;
                        if(!Send(new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},item=definition.id,point=point}).accepted)continue;
                        var market=world.Entities.FindLast(entity=>entity.Alive&&entity.owner==player&&entity.def.id==definition.id);
                        if(market!=null)own.Add(market);
                        return null;
                    }
            }
            return null;
        }

        private void ReviewLakotaPlaza(List<EntityState> own,List<EntityState> workers,List<EntityState> threats,Cost reserve,bool invest)
        {
            var plaza=Find(own,World.LakotaCommunityPlaza);
            if(plaza==null)
            {
                var definition=world.Rules.Entity(World.LakotaCommunityPlaza);
                if(invest&&workers.Count>=17&&CanSpend(world.EntityCost(player,definition),reserve))
                    Build(own,workers,World.LakotaCommunityPlaza);
                return;
            }
            if(!plaza.Complete)return;
            int militaryQueues=own.FindAll(building=>building.queue.Exists(job=>job.kind=="Train"&&
                world.Rules.Entity(job.item) is EntityDef unit&&(unit.tags&Tags.Villager)==0&&!unit.civilian)).Count;
            if(!invest||world.IndependenceActive&&militaryQueues==0||!AiResourceContinuity072.Safe(world,player,plaza.position,threats))
            {
                if(plaza.occupants.Count>0)Send(new GameCommand{kind=CommandKind.Ungarrison,actors=new[]{plaza.id}});
                foreach(var worker in workers)
                    if(worker.orders.Count>0&&worker.orders.Peek().kind==OrderKind.Garrison&&worker.orders.Peek().target==plaza.id)
                        Send(new GameCommand{kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Stop});
                return;
            }

            var mode=world.IndependenceActive||militaryQueues>=2?LakotaCeremonyMode.Harvest:LakotaCeremonyMode.Gift;
            if(plaza.lakotaCeremony!=mode)
                Send(new GameCommand{kind=CommandKind.LakotaCeremony,actors=new[]{plaza.id},index=(int)mode});
            int pending=workers.FindAll(worker=>worker.orders.Count>0&&worker.orders.Peek().kind==OrderKind.Garrison&&worker.orders.Peek().target==plaza.id).Count;
            int goal=workers.Count>=25?3:workers.Count>=17?2:0;
            if(plaza.occupants.Count+pending>=goal)return;
            var routes=new AiGatherRoutes074(world,player,threats);
            EntityState participant=null;float distance=22*22;
            foreach(var worker in workers)
            {
                float candidate=(worker.position-plaza.position).sqrMagnitude;
                if(candidate>=distance||!AiCivilizationEconomy.CanReassign(worker)||
                    !routes.OrdinaryPathSafe(worker,world.WorkPoint(plaza,worker)))continue;
                participant=worker;distance=candidate;
            }
            if(participant!=null)
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{participant.id},order=OrderKind.Garrison,target=plaza.id});
        }

        private bool LeadLakotaArmy(EntityState chief)
            =>chief.def.id==World.LakotaWarChief&&FollowCommandCompany(chief);

        private bool FollowCommandCompany(EntityState chief)
        {
            var company=armyPlan.WaveMembers;
            if(company.Length<3)company=armyPlan.GuardMembers;
            if(company.Length<3)return false;
            Vector2 center=Vector2.zero;
            int count=0;
            foreach(int id in company)
            {
                var soldier=world.Get(id);
                if(soldier==null||!soldier.Alive||soldier.garrisonedIn!=0||soldier.def.waterborne)continue;
                center+=soldier.position;
                count++;
            }
            if(count<3)return false;
            center/=count;
            var origin=home;
            var point=chief.hp<world.MaxHp(chief)*.4f?origin:center+(origin-center).normalized*5;
            var navigation=world.Navigation;
            point=navigation.NearestWalkable(point,chief.def.radius);
            if(chief.orders.Count==1&&chief.orders.Peek().kind==OrderKind.Move&&
                (chief.orders.Peek().point-point).sqrMagnitude<16)return true;
            if((chief.position-point).sqrMagnitude<9)
            {
                if(chief.orders.Count>0)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{chief.id},order=OrderKind.Stop});
                return true;
            }
            if(!navigation.ClearLine(chief.position,point,chief.def.radius))
            {
                var path=navigation.FindPath(chief.position,point,chief.def.radius);
                if(path.Count==0||(path[path.Count-1]-point).sqrMagnitude>.01f)return true;
            }
            Send(new GameCommand{kind=CommandKind.Order,actors=new[]{chief.id},order=OrderKind.Move,point=point});
            return true;
        }
    }
}
