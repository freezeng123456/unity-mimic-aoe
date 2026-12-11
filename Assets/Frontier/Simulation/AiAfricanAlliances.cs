using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private bool TryTrainKingdomBuilder(EntityState town,List<EntityState> own)
        {
            var leader=world.Players[player];
            return leader.technologies.Contains(World.HausaBakwai)&&leader.influence>=world.InfluenceCost(player,World.KingdomBuilder)+320&&
                own.FindAll(site=>site.def.id=="town").Count==1&&world.UnitCountIncludingProduction(player,World.KingdomBuilder)==0&&
                !leader.rewards.Exists(reward=>reward.technology==World.BanzaBakwai)&&
                world.ProductionReason(player,town,World.KingdomBuilder)==""&&
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item=World.KingdomBuilder}).accepted;
        }

        private bool TryTrainHausaBuilder(EntityState town,List<EntityState> own)
        {
            var owner=world.Players[player];
            return world.HasHausaHomeAlliance(player)&&world.Rules.Tech(World.KanoChronicle)!=null&&
                owner.influence>=world.InfluenceCost(player,World.HausaBuilder)+250&&
                world.UnitCountIncludingProduction(player,World.HausaBuilder)==0&&
                (owner.populationCap-owner.usedPopulation-owner.reservedPopulation<6||
                    !own.Exists(site=>site.def.id==World.HausaMarket))&&
                world.ProductionReason(player,town,World.HausaBuilder)==""&&
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item=World.HausaBuilder}).accepted;
        }

        private bool DeployAllianceBuilder(List<EntityState> own,EntityState town,List<EntityState> threats)
        {
            if(town?.Complete!=true)return false;
            bool universityEnRoute=own.Exists(unit=>world.AllianceDeploymentProject(unit)==World.HausaUniversity);
            var builder=own.Find(NeedsSite);
            if(builder==null)return universityEnRoute;
            var routes=new AiGatherRoutes074(world,player,threats);
            if(builder.def.id==World.SonghaiCampBuilder)
            {
                if(!HasCamp("barracks")&&TryPlace("barracks"))return universityEnRoute;
                if(!HasCamp("stable")&&TryPlace("stable"))return universityEnRoute;
                TryPlace("tower");
                return universityEnRoute;
            }
            if(builder.def.id==World.HausaBuilder)
            {
                if(!universityEnRoute&&!HasCamp(World.HausaUniversity)&&TryPlace(World.HausaUniversity))return true;
                if(world.Players[player].populationCap-world.Players[player].usedPopulation<8&&TryPlace("house"))return universityEnRoute;
                if(!HasCamp(World.HausaMarket)&&TryPlace(World.HausaMarket))return universityEnRoute;
                if(!HasCamp("barracks")&&TryPlace("barracks"))return universityEnRoute;
                if(!HasCamp("stable")&&TryPlace("stable"))return universityEnRoute;
                if(!HasCamp("tower"))TryPlace("tower");
                return universityEnRoute;
            }
            if(builder.def.id!=World.KingdomBuilder)
            {
                string project=World.AllianceBuilderProject(builder.def.id);
                return TryPlace(project)&&project==World.HausaUniversity||universityEnRoute;
            }

            if(!universityEnRoute&&!own.Exists(site=>site.def.id==World.HausaUniversity)&&TryPlace(World.HausaUniversity))return true;
            if(own.FindAll(site=>site.def.id=="town").Count<2&&
                !own.Exists(unit=>world.AllianceDeploymentProject(unit)=="town")&&TryPlace("town"))return universityEnRoute;
            if(!own.Exists(site=>site.def.id==World.HausaPalace||world.AllianceDeploymentProject(site)==World.HausaPalace)&&
                TryPlace(World.HausaPalace))return universityEnRoute;
            return TryPlace(World.HausaUniversity)||universityEnRoute;

            bool NeedsSite(EntityState unit)
            {
                if(!World.IsAllianceBuilder(unit.def.id)||unit.garrisonedIn!=0)return false;
                if(unit.orders.Count==0)return true;
                if(unit.def.id==World.HausaBuilder)return unit.orders.Peek().kind==OrderKind.Move;
                if(unit.def.id is not (World.AkanProspector or World.BerberSaltCamel))return false;
                var order=unit.orders.Peek();
                if(unit.def.id==World.BerberSaltCamel&&order.kind==OrderKind.Move)return true;
                if(order.kind!=OrderKind.DeployAlliance)return false;
                var point=order.point;
                return world.Fog.At(player,point)==VisibilityState.Visible&&
                    world.AllianceBuilderDeploymentReason(player,point,unit.id)!="";
            }

            bool HasCamp(string id)=>own.Exists(site=>site.def.id==id||world.AllianceDeploymentProject(site)==id);

            bool TryPlace(string project)
            {
                if(world.HausaCivicBuildingLimitReason(player,project)!="")return false;
                var definition=world.Rules.Entity(project);
                float reach=Mathf.Max(definition.width,definition.depth)*.5f+builder.def.radius+1.5f;
                bool university=project==World.HausaUniversity;
                var sites=university&&world.UniversityDistrictsEnabled?new List<(Vector2 point,float score)>():null;
                for(int ring=0;ring<3;ring++)
                for(int direction=0;direction<16;direction++)
                {
                    float angle=direction*Mathf.PI/8;
                    float distance=project=="town"?14+ring*6:8+ring*4;
                    var point=world.BuildPoint(player,project,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*distance);
                    if(!routes.PointSafe(point)||world.AllianceBuilderDeploymentReason(player,point,builder.id,project)!="")continue;
                    if(sites!=null)sites.Add((point,world.PreviewHausaUniversityLinks(player,point).Income));
                    else if((!university||world.HausaUniversityHasAnchor(player,point))&&Deploy(point))return true;
                }
                if(sites==null)return false;
                sites.Sort((a,b)=>
                {
                    int income=b.score.CompareTo(a.score);
                    if(income!=0)return income;
                    int distance=(a.point-builder.position).sqrMagnitude.CompareTo((b.point-builder.position).sqrMagnitude);
                    if(distance!=0)return distance;
                    return a.point.x!=b.point.x?a.point.x.CompareTo(b.point.x):a.point.y.CompareTo(b.point.y);
                });
                foreach(var site in sites)if(Deploy(site.point))return true;
                return false;

                bool Deploy(Vector2 point)
                {
                    var towardBuilder=(builder.position-point).normalized;
                    var approach=world.Navigation.NearestWalkable(point+towardBuilder*reach,builder.def.radius);
                    return routes.OrdinaryPathSafe(builder,approach)&&
                        Send(new GameCommand{kind=CommandKind.Build,actors=new[]{builder.id},item=project,point=point}).accepted;
                }
            }
        }

        private bool RecruitBerberEconomy(EntityState producer,int workers,Cost reserve)
        {
            if(!world.HasBerberAlliance(player)||producer.def.id is not ("town" or World.NativeEmbassy))return false;
            var owner=world.Players[player];
            if(workers>=12&&owner.resources.coin<850&&Train(World.BerberSaltCamel))return true;
            return owner.influence>=world.InfluenceCost(player,World.BerberNomad)+190&&
                world.UnitCountIncludingProduction(player,World.BerberNomad)<3&&Train(World.BerberNomad);

            bool Train(string unit)=>world.Rules.Entity(unit) is EntityDef definition&&
                CanSpend(world.UnitCost(player,definition),reserve)&&world.ProductionReason(player,producer,unit)==""&&
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{producer.id},item=unit}).accepted;
        }

        private bool ResearchAllianceUpgrade(EntityState producer,int workers)
        {
            if(producer.def.id is not (World.HausaUniversity or World.MountainMonastery or World.HausaMosque or World.HausaArsenal))return false;
            var leader=world.Players[player];
            int reserve=leader.age>=3?190:115;
            if(producer.def.id==World.HausaUniversity&&world.HasSonghaiAlliance(player))
            {
                if(world.SonghaiPayout(player,World.TimbuktuChronicle)>650&&Research(World.TimbuktuChronicle))return true;
                if(world.SonghaiPayout(player,World.MansaMusaEpic)>500&&leader.resources.coin<1500&&Research(World.MansaMusaEpic))return true;
            }
            if(producer.def.id==World.HausaUniversity&&world.HasHausaHomeAlliance(player))
            {
                if(workers>=14&&Research(World.KanoChronicle))return true;
                if(workers>=18&&Research(World.BayajiddaEpic))return true;
                if(world.UnitCountIncludingProduction(player,World.HausaBuilder)>0&&Research(World.Arewa))return true;
            }
            if(producer.def.id==World.HausaUniversity&&world.HasAkanAlliance(player))
            {
                if(workers>=10&&Research(World.AkanGoldEconomy))return true;
                if(!world.SharedTeamResources&&leader.resources.food>=800&&leader.resources.wood<200&&leader.resources.coin<200&&
                    Research(World.AkanPalmOil))return true;
            }
            if(producer.def.id==World.HausaUniversity&&world.HasBerberAlliance(player))
            {
                if(workers>=14&&Research(World.BerberKings))return true;
                if(world.Entities.FindAll(site=>site.owner==player&&site.Alive&&site.Complete&&site.def.id is "farm" or "estate").Count>=2&&
                    Research(World.BerberGhorfas))return true;
            }
            if(producer.def.id==World.HausaUniversity&&world.HasFulaniAlliance(player))
            {
                if(workers>=12&&Research(World.GerewolFestival))return true;
                if(world.UnitCountIncludingProduction(player,World.FulaniArcher)>=5&&Research(World.FulaniMigrations))return true;
            }
            if(producer.def.id==World.HausaUniversity&&world.HasYorubaAlliance(player))
            {
                int riders=world.UnitCountIncludingProduction(player,World.YorubaEsoRider);
                int legionaries=world.UnitCountIncludingProduction(player,World.YorubaLegionary);
                if(riders>=2&&Research(World.YorubaWrestling))return true;
                if(riders+legionaries>=5&&leader.usedPopulation+leader.reservedPopulation+riders*2+legionaries<=leader.populationCap&&
                    Research(World.YorubaTwins))return true;
            }
            if(producer.def.id==World.HausaUniversity&&workers>=14)
            {
                if(Research(World.BanzaBakwai))return true;
                if((leader.age>=3||world.HasHausaHomeAlliance(player))&&Research(World.HausaBakwai))return true;
            }
            if(producer.def.id==World.MountainMonastery&&world.HasSomaliAlliance(player))
            {
                if(world.Layout.HasWater&&world.Rules.Tech(World.BerberaSeaport)!=null&&!world.IndependenceActive&&
                    !world.BerberaFishingBonus(player))return Research(World.BerberaSeaport);
                if(Research(World.SomaliCoinage))return true;
            }
            if(world.HasHausaBritishAlliance(player))
            {
                if(producer.def.id==World.HausaUniversity)
                {
                    int room=Mathf.Min(leader.populationCap,world.Rules.populationLimit)-leader.usedPopulation-leader.reservedPopulation;
                    if(room>=35&&Research(World.BritishArmyResearch))return true;
                    if(Research(World.BritishArtilleryEngineers))return true;
                }
                if(producer.def.id==World.HausaArsenal&&workers>=16&&
                    (Research(World.HausaInfantryBreastplate)||Research(World.HausaCavalryCuirass)||Research(World.HausaGunnersQuadrant)))return true;
            }
            if(world.HasMoroccanAlliance(player))
            {
                if(producer.def.id==World.HausaUniversity)
                {
                    if(workers>=10&&!world.IndependenceActive&&Research(World.ArganTreePlanting))return true;
                    if(workers>=12&&Research(World.ArmaGarrisons))return true;
                }
                if(producer.def.id==World.HausaMosque)
                {
                    if(workers>=12&&(Research(World.MoroccanTownWatch)||Research(World.MoroccanGasLighting)))return true;
                    if(workers>=16&&(Research(World.MoroccanStandingArmy)||Research(World.MoroccanMassCavalry)))return true;
                }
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
