using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private EntityState WorkingEthiopianMine(List<EntityState> own,List<EntityState> workers,AiGatherRoutes074 routes)
        {
            EntityState best=null;
            float closest=float.MaxValue;
            foreach(var monastery in own)
            {
                if(monastery.def.id!=World.MountainMonastery||!monastery.Complete)continue;
                var mine=world.MonasteryMine(monastery);
                if(mine==null||!mine.Alive||mine.remaining<=0||!routes.PointSafe(mine.position)||
                    !workers.Exists(worker=>routes.CanGather(worker,mine)))continue;
                float distance=(mine.position-home).sqrMagnitude;
                if(distance<closest||distance==closest&&mine.id<best.id){best=mine;closest=distance;}
            }
            return best;
        }

        private EntityState EthiopianMineForConstruction(List<EntityState> own,EntityState workingMine,
            List<EntityState> workers,List<EntityState> threats)
        {
            if(workers.Count==0||Unfinished(own,World.MountainMonastery)||
                workingMine!=null&&(workingMine.remaining>140||workers.Count<16))return null;
            var definition=world.Rules.Entity(World.MountainMonastery);
            bool funded=world.CanAfford(player,world.EntityCost(player,definition));
            var sites=new List<EntityState>();
            foreach(var mine in world.Entities)
                if(mine.Alive&&mine.owner<0&&mine.def.id=="mine"&&mine.remaining>140&&world.IsVisible(player,mine)&&
                    world.MonasteryAtMine(mine.id)==null&&(!funded||world.CanBuild(player,definition.id,mine.position)==""))
                    sites.Add(mine);
            sites.Sort((a,b)=>
            {
                int distance=(a.position-home).sqrMagnitude.CompareTo((b.position-home).sqrMagnitude);
                return distance!=0?distance:a.id.CompareTo(b.id);
            });
            foreach(var mine in sites)
                if(AiResourceContinuity072.TryConstructionWorker(world,player,definition,mine.position,workers,threats,out _))
                    return mine;
            return null;
        }

        private bool DeployEthiopianMonasteryBuilder(List<EntityState> own,AiGatherRoutes074 routes)
        {
            if(Unfinished(own,World.MountainMonastery))return false;
            var builder=own.Find(unit=>unit.def.id==World.MountainMonasteryBuilder&&unit.orders.Count>0&&
                unit.orders.Peek().kind==OrderKind.DeployMonastery);
            if(builder!=null)return true;
            builder=own.Find(unit=>unit.def.id==World.MountainMonasteryBuilder&&unit.orders.Count==0&&
                !unit.hold&&world.CanConstruct(unit,World.MountainMonastery));
            if(builder==null)return false;
            var definition=world.Rules.Entity(World.MountainMonastery);
            EntityState site=null;
            float distance=float.MaxValue;
            foreach(var mine in world.Entities)
            {
                if(mine.def.id!="mine"||mine.remaining<=140||!routes.PointSafe(mine.position))continue;
                var delta=builder.position-mine.position;
                if(delta.sqrMagnitude>=distance||world.MonasteryBuilderDeploymentReason(player,mine.position,builder.id)!="")continue;
                var direction=delta.sqrMagnitude>.01f?delta.normalized:Vector2.right;
                float reach=Mathf.Max(definition.width,definition.depth)*.5f+builder.def.radius+1.5f;
                var approach=world.Navigation.NearestWalkable(mine.position+direction*reach,builder.def.radius);
                if(!routes.OrdinaryPathSafe(builder,approach))continue;
                distance=delta.sqrMagnitude;site=mine;
            }
            return site!=null&&Send(new GameCommand{kind=CommandKind.Build,actors=new[]{builder.id},
                item=World.MountainMonastery,point=site.position}).accepted;
        }

        private bool BuildEthiopianMonastery(List<EntityState> own,List<EntityState> workers,EntityState mine,
            List<EntityState> threats,Cost reserve)
        {
            var definition=world.Rules.Entity(World.MountainMonastery);
            if(!CanSpend(world.EntityCost(player,definition),reserve,definition.id)||
                world.CanBuild(player,definition.id,mine.position)!=""||
                !AiResourceContinuity072.TryConstructionWorker(world,player,definition,mine.position,workers,threats,out var worker))
                return false;
            if(!Send(new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},item=definition.id,point=mine.position}).accepted)
                return false;
            var foundation=world.MonasteryAtMine(mine.id);
            if(foundation!=null&&!own.Contains(foundation))own.Add(foundation);
            return true;
        }

        private void AssignEthiopianAbun(List<EntityState> own,EntityState mine,AiGatherRoutes074 routes)
        {
            bool assigned=false;
            foreach(var doctor in own)
            {
                if(doctor.def.id!=World.Abun||doctor.orders.Count!=1||doctor.orders.Peek().kind!=OrderKind.Gather)continue;
                var current=world.Get(doctor.orders.Peek().target);
                if(!routes.CanGather(doctor,current))
                    Send(new GameCommand{kind=CommandKind.Order,actors=new[]{doctor.id},order=OrderKind.Stop});
                else assigned=true;
            }
            if(assigned||mine==null)return;
            foreach(var doctor in own)
                if(doctor.def.id==World.Abun&&doctor.orders.Count==0&&routes.CanGather(doctor,mine)&&
                    Send(new GameCommand{kind=CommandKind.Order,actors=new[]{doctor.id},order=OrderKind.Gather,target=mine.id}).accepted)
                    return;
        }

        private bool DevelopEthiopianMonastery(EntityState site,EntityState workingMine,int soldiers,Cost reserve,bool underAttack)
        {
            var p=world.Players[player];
            var mine=world.MonasteryMine(site);
            if(mine?.Alive!=true||mine.remaining<=0)return false;
            int abuns=world.UnitCountIncludingProduction(player,World.Abun);
            int wanted=workingMine==mine?(p.age>=2&&soldiers>=8?2:1):0;
            var definition=world.Rules.Entity(World.Abun);
            if(!underAttack&&abuns<wanted&&CanSpend(world.UnitCost(player,definition),reserve)&&
                world.ProductionReason(player,site,World.Abun)=="")
                return Send(new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=World.Abun}).accepted;
            int hymnCost=world.InfluenceCost(World.EthiopianMiningHymns);
            int armyReserve=p.age>=4&&world.UnitCountIncludingProduction(player,World.SebastopolMortar)==0?
                world.InfluenceCost(World.SebastopolMortar):p.age>=3?140:0;
            return !underAttack&&p.influence>=hymnCost+armyReserve&&
                world.ProductionReason(player,site,World.EthiopianMiningHymns,true)==""&&
                Send(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=World.EthiopianMiningHymns}).accepted;
        }

        private bool TryRecruitEthiopianPalace(EntityState palace,List<EntityState> visible,bool emergency,AllyTrainingFocus focus)
        {
            var p=world.Players[player];
            var mortar=world.Rules.Entity(World.SebastopolMortar);
            if(!emergency&&p.age>=mortar.age&&p.populationCap-p.usedPopulation-p.reservedPopulation>=mortar.population&&
                world.UnitCountIncludingProduction(player,mortar.id)==0)
                return Recruit(mortar.id);

            string best=null;
            float score=float.MinValue;
            foreach(var item in world.PalaceRoster(player))
            {
                if(world.ProductionReason(player,palace,item)!="")continue;
                float candidate=ArmyTrainingScore(world.Rules.Entity(item),visible,focus);
                if(item==mortar.id)candidate+=visible.FindAll(e=>e.def.kind==EntityKind.Building).Count*6;
                if(candidate>score){score=candidate;best=item;}
            }
            return best!=null&&Recruit(best);

            bool Recruit(string unit)=>world.ProductionReason(player,palace,unit)==""&&
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{palace.id},item=unit}).accepted;
        }
    }
}
