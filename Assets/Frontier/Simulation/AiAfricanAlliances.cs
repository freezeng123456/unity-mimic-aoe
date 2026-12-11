using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private bool DeployAllianceBuilder(List<EntityState> own,EntityState town,List<EntityState> threats)
        {
            if(town?.Complete!=true)return false;
            var builder=own.Find(unit=>World.AllianceBuilderProject(unit.def.id)!=null&&unit.garrisonedIn==0);
            if(builder==null)return false;
            string project=World.AllianceBuilderProject(builder.def.id);
            if(builder.orders.Count>0)return builder.orders.Peek().kind==OrderKind.DeployAlliance&&project==World.HausaUniversity;
            var definition=world.Rules.Entity(project);
            var routes=new AiGatherRoutes074(world,player,threats);
            float reach=Mathf.Max(definition.width,definition.depth)*.5f+builder.def.radius+1.5f;
            for(int ring=0;ring<3;ring++)
                for(int direction=0;direction<16;direction++)
                {
                    float angle=direction*Mathf.PI/8;
                    var point=world.BuildPoint(player,project,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*4));
                    if(project==World.HausaUniversity&&!world.HausaUniversityHasAnchor(player,point))continue;
                    if(!routes.PointSafe(point)||world.AllianceBuilderDeploymentReason(player,point,builder.id)!="")continue;
                    var towardBuilder=(builder.position-point).normalized;
                    var approach=world.Navigation.NearestWalkable(point+towardBuilder*reach,builder.def.radius);
                    if(!routes.OrdinaryPathSafe(builder,approach))continue;
                    if(Send(new GameCommand{kind=CommandKind.Build,actors=new[]{builder.id},item=project,point=point}).accepted)
                        return project==World.HausaUniversity;
                }
            return false;
        }

        private bool ResearchAllianceUpgrade(EntityState producer)
        {
            if(producer.def.id is not (World.HausaUniversity or World.MountainMonastery))return false;
            var leader=world.Players[player];
            int reserve=leader.age>=3?190:115;
            if(producer.def.id==World.MountainMonastery&&world.HasSomaliAlliance(player))
            {
                if(world.Layout.HasWater&&world.Rules.Tech(World.BerberaSeaport)!=null&&!world.IndependenceActive&&
                    !world.BerberaFishingBonus(player))return Research(World.BerberaSeaport);
                if(Research(World.SomaliCoinage))return true;
            }
            foreach(var technology in world.Rules.techs)
            {
                if(technology.building!=producer.def.id||!World.IsColonialResearch(technology.id)||
                    !leader.technologies.Contains(technology.requires))continue;
                if(Research(technology.id))return true;
            }
            return false;

            bool Research(string item)=>leader.influence>=world.InfluenceCost(player,item)+reserve&&
                world.ProductionReason(player,producer,item,true)==""&&
                Send(new GameCommand{kind=CommandKind.Research,actors=new[]{producer.id},item=item}).accepted;
        }
    }
}
