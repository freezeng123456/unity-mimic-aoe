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

        private bool LeadLakotaArmy(EntityState chief)
        {
            if(chief.def.id!=World.LakotaWarChief)return false;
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
