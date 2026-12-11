using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Ethiopian="ethiopia", MountainMonastery="mountain_monastery", EthiopianPalace="ethiopian_palace";
        public const string MountainMonasteryBuilder="mountain_monastery_builder";
        public const float MonasteryBuilderSpeed=3f;
        public const string Abun="abun", Gascenya="gascenya", ShotelWarrior="shotel_warrior", Neftenya="neftenya", OromoWarrior="oromo_warrior";
        public const string SebastopolMortar="sebastopol_mortar", EthiopianMiningHymns="ethiopian_mining_hymns";
        public const string EthiopianPortugueseMusketeer="ethiopian_portuguese_musketeer", EthiopianSomaliJavelin="ethiopian_somali_javelin";
        public const string EthiopianJesuitAlliance="ethiopian_jesuit_alliance", EthiopianSomaliAlliance="ethiopian_somali_alliance";

        public bool GrantsMonasteryBuilder(int player)
            =>P(player)?.civilization==Ethiopian&&Rules.Entity(MountainMonasteryBuilder)!=null;

        internal static bool RemoveMonasteryBuilderRules(RuleCatalog rules)
        {
            if(rules.Entity(MountainMonasteryBuilder)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=MountainMonasteryBuilder);
            return true;
        }

        public string MonasteryBuilderDeploymentReason(int player,Vector2 point,int builderId)
        {
            var builder=Get(builderId);
            if(builder?.def.id!=MountainMonasteryBuilder||builder.owner!=player||!CanConstruct(builder,MountainMonastery))
                return "Select your available Mountain Monastery Builder";
            string reason=CanBuild(player,MountainMonastery,point,true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,builderId,MountainMonastery,OrderKind.DeployMonastery);
        }

        private void LinkMountainMonastery(EntityState site,EntityState mine)
        {
            site.monasteryMine=mine.id;
            Emit("MonasteryLinked",site.owner,site.id,"Mountain Monastery claims coin mine",mine.remaining,mine.id);
        }

        public EntityState MonasteryMine(EntityState monastery)
            =>monastery?.def.id==MountainMonastery?Get(monastery.monasteryMine):null;

        public EntityState MonasteryGatherTarget(int player,EntityState site)
            =>site?.def.id==MountainMonastery&&site.owner==player&&site.Complete&&IsVisible(player,site)?MonasteryMine(site):null;

        public EntityState MonasteryAtMine(int mineId)
        {
            if(mineId<=0||!Array.Exists(Players,p=>p.civilization==Ethiopian))return null;
            foreach(var site in Entities)
                if(site.Alive&&site.def.id==MountainMonastery&&site.monasteryMine==mineId)return site;
            return null;
        }

        private EntityState VisibleMonasteryMine(int player,Vector2 point,float maxDistance)
        {
            EntityState best=null;
            float squared=maxDistance*maxDistance;
            foreach(var mine in Entities)
            {
                if(mine.def.id!="mine"||mine.owner!=-1||mine.remaining<=0||!IsVisible(player,mine))continue;
                float distance=(mine.position-point).sqrMagnitude;
                if(distance<squared||distance==squared&&best!=null&&mine.id<best.id)
                {
                    best=mine;
                    squared=distance;
                }
            }
            return best;
        }

        private bool MonasteryGatherer(EntityState actor)
            =>actor.def.id==Abun&&!actor.def.waterborne&&Players[actor.owner].civilization==Ethiopian;

        public EntityState MiningWorkplace(EntityState mine)=>MiningWorkplace(mine,-1);

        public EntityState MiningWorkplace(EntityState mine,int player)
        {
            if(mine?.def.id!="mine")return mine;
            if(P(player)?.civilization==Lakota)
            {
                var market=TribalMarketplaceAtMine(mine.id);
                return market?.owner==player&&market.Complete?market:mine;
            }
            return MonasteryAtMine(mine.id)??mine;
        }

        private float MonasteryInfluenceShare(EntityState workplace)
            =>workplace?.def.id==MountainMonastery&&workplace.Complete?
                workplace.monasteryMode switch {1=>0,2=>1,_=>.5f}:0;

        private CommandResult SetEthiopianMonasteryMode(GameCommand command)
        {
            var site=command.actors.Length==1?Get(command.actors[0]):null;
            if(site==null||site.def.id!=MountainMonastery||!site.Alive||!site.Complete||site.owner!=command.player||
                Players[command.player].civilization!=Ethiopian||command.index is <0 or >2||
                MonasteryMine(site) is not EntityState mine||!mine.Alive||mine.remaining<=0)
                return CommandResult.Fail("Select your completed Mountain Monastery over a working mine");
            site.monasteryMode=command.index;
            Emit("MonasteryOutputChanged",command.player,site.id,command.index==1?"Coin":command.index==2?"Influence":"Balanced",
                command.index,mine.id);
            return CommandResult.Ok("Monastery output changed");
        }
    }
}
