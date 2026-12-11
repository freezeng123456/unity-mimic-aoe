using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private string HausaBuildingNeeded(List<EntityState> own,int age,int workers,bool savingForAge)
        {
            var market=Find(own,World.HausaMarket);
            if(age==1)return market==null?World.HausaMarket:"";

            var university=Find(own,World.HausaUniversity);
            if(university==null)return World.HausaUniversity;
            var palace=Find(own,World.HausaPalace);
            bool earlyPalace=world.Rules.Entity(World.LeviedGunner)!=null&&workers>=12&&!savingForAge&&
                university.Complete&&world.Players[player].influence>=90;
            if(palace==null&&(age>=3||earlyPalace))return World.HausaPalace;
            if(market==null&&!savingForAge)return World.HausaMarket;
            return palace?.Complete==true&&!savingForAge&&workers>=23&&university.Complete&&
                own.FindAll(site=>site.def.id==World.HausaUniversity).Count<2?World.HausaUniversity:"";
        }

        private bool BuildHausaInfrastructure(List<EntityState> own,List<EntityState> workers,string building,Cost cost,Cost reserve)
        {
            if(!CanSpend(cost,reserve,building))return false;
            if(building==World.HausaUniversity&&!world.UniversityDistrictsEnabled&&
                Build(own,workers,building,eligibleSite:point=>world.HausaUniversityHasAnchor(player,point)))
                return true;
            return Build(own,workers,building);
        }

        private int DesiredHausaHerd()=>world.Players[player].age>=3?4:2;

        private Cost HausaHerdForecast(List<EntityState> own,bool savingForAge)
            =>!savingForAge&&world.Players[player].age>=2&&
                own.Exists(site=>site.def.id==World.HausaMarket&&site.Complete)&&
                world.UnitCountIncludingProduction(player,World.HausaZebu)<DesiredHausaHerd()
                ?world.UnitCost(player,world.Rules.Entity(World.HausaZebu)):new Cost();

        private void DevelopHausaLivestock(List<EntityState> own,List<EntityState> threats,Cost reserve,Cost infrastructure,
            bool savingForAge,bool underAttack)
        {
            var state=world.Players[player];
            bool favorScholarship=state.influence>=700&&state.shipmentTokens==0;
            foreach(var site in own)
                if(site.def.id==World.HausaUniversity&&site.Complete&&site.hausaUniversityXp!=favorScholarship)
                    Send(new GameCommand{kind=CommandKind.HausaUniversityMode,actors=new[]{site.id},index=favorScholarship?1:0});

            var market=own.Find(site=>site.def.id==World.HausaMarket&&site.Complete&&
                AiResourceContinuity072.Safe(world,player,site.position,threats));
            if(market==null)return;
            HerdHausaCattle(own,market,threats);
            int living=own.FindAll(cow=>cow.Alive&&cow.def.id==World.HausaZebu).Count;
            var oldest=world.HausaCattleForSale(player,market);
            if(living>=3&&oldest!=null&&oldest.hausaCattleAge>=World.HausaMatureAge*.875f)
            {
                var recovery=continuity.Evaluate();
                float woodGap=Mathf.Max(recovery.ResourceNeed.wood,infrastructure.wood)-state.resources.wood;
                float coinGap=Mathf.Max(recovery.ResourceNeed.coin,reserve.coin)-state.resources.coin;
                if(woodGap>30||coinGap>40)
                {
                    int mode=woodGap>30&&(coinGap<=40||woodGap>=coinGap)?1:0;
                    if(Send(new GameCommand{kind=CommandKind.HausaSellCattle,actors=new[]{market.id},target=oldest.id,index=mode}).accepted)
                        return;
                }
            }
            if(underAttack||savingForAge||state.age<2||market.queue.Count>0||
                world.UnitCountIncludingProduction(player,World.HausaZebu)>=DesiredHausaHerd())return;
            var cattle=world.Rules.Entity(World.HausaZebu);
            if(CanSpend(world.UnitCost(player,cattle),reserve)&&world.ProductionReason(player,market,cattle.id)=="")
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{market.id},item=cattle.id});
        }

        private void HerdHausaCattle(List<EntityState> own,EntityState market,List<EntityState> threats)
        {
            int region=world.Layout.LandRegion(market.position);
            foreach(var cow in own)
            {
                if(!cow.Alive||cow.def.id!=World.HausaZebu||cow.garrisonedIn!=0||
                    world.HausaCattleInfluenceRate(cow)>0||world.Layout.LandRegion(cow.position)!=region)continue;
                if(cow.orders.Count>0&&cow.orders.Peek().kind!=OrderKind.Stop)continue;
                if(!world.FindSpawnPositions(market,1,cow.def,out var positions))return;
                var point=positions[0];
                if((point-market.position).sqrMagnitude>World.HausaMarketRadius*World.HausaMarketRadius||
                    world.Layout.LandRegion(point)!=region||
                    !AiResourceContinuity072.SegmentSafe(world,player,cow.position,point,threats))continue;
                if(Send(new GameCommand{kind=CommandKind.Order,actors=new[]{cow.id},order=OrderKind.Move,point=point}).accepted)return;
            }
        }

        private bool TryRecruitHausaPalace(EntityState palace,List<EntityState> enemies,bool underAttack,AllyTrainingFocus focus)
        {
            var state=world.Players[player];
            int available=Mathf.Min(state.populationCap,world.Rules.populationLimit)-state.usedPopulation-state.reservedPopulation;
            if(!underAttack)
            {
                // Reserve Influence independently of food, wood and coin.
                // The cheapest allied option should not consume every increment.
                if(state.age>=4&&available>=world.Rules.Entity(World.HausaCannon).population&&
                    world.UnitCountIncludingProduction(player,World.HausaCannon)==0)
                    return RecruitHausaInfluence(palace,World.HausaCannon);
                var royalGuard=world.Rules.Entity(World.Maigadi);
                if(state.age>=royalGuard.age&&available>=royalGuard.population&&world.UnitCountIncludingProduction(player,World.Maigadi)==0)
                    return RecruitHausaInfluence(palace,World.Maigadi);
            }

            string best=null;
            float score=float.MinValue;
            foreach(string id in world.PalaceRoster(player))
            {
                if(world.ProductionReason(player,palace,id)!="")continue;
                var unit=world.Rules.Entity(id);
                float candidate=ArmyTrainingScore(unit,enemies,focus);
                if(id==World.HausaCannon)
                    candidate+=6*Mathf.Min(4,enemies.FindAll(enemy=>enemy.def.kind==EntityKind.Building).Count);
                if(candidate<=score)continue;
                score=candidate;
                best=id;
            }
            return best!=null&&RecruitHausaInfluence(palace,best);
        }

        private bool RecruitHausaInfluence(EntityState palace,string unit)
            =>world.ProductionReason(player,palace,unit)==""&&
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{palace.id},item=unit}).accepted;
    }
}
