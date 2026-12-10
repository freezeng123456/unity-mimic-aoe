using UnityEngine;

namespace Frontier
{
    public readonly struct TradeRouteUpgrade
    {
        public readonly int tier,age;
        public readonly string name;
        public readonly Cost cost;
        public readonly float seconds,speedMultiplier;

        public TradeRouteUpgrade(int tier,int age,string name,Cost cost,float seconds,float speedMultiplier)
        {
            this.tier=tier;this.age=age;this.name=name;this.cost=cost;
            this.seconds=seconds;this.speedMultiplier=speedMultiplier;
        }
    }

    public partial class World
    {
        private const string TradeUpgradeJob="TradeUpgrade";
        private static readonly TradeRouteUpgrade Stagecoach=new TradeRouteUpgrade(1,2,"Stagecoach",new Cost(200,200,0),35,1.4f);
        private static readonly TradeRouteUpgrade Railroad=new TradeRouteUpgrade(2,4,"Railroad",new Cost(0,300,300),55,2);
        public int TradeRouteTier {get;private set;}

        public static TradeRouteUpgrade TradeRouteUpgradeFor(int tier)
        {
            if(tier==1)return Stagecoach;
            if(tier==2)return Railroad;
            return default;
        }

        public TradeRouteUpgrade TradeRouteUpgradeForPlayer(int player,int tier)
        {
            var upgrade=TradeRouteUpgradeFor(tier);
            return upgrade.tier!=0&&HasPortugueseRoadCharter(player)
                ?new TradeRouteUpgrade(tier,1,upgrade.name,new Cost(),upgrade.seconds,upgrade.speedMultiplier)
                :upgrade;
        }

        public float TradeRouteSpeed
        {
            get
            {
                float speed=Mathf.Max(0,Rules.landmarks?.caravanSpeed??0);
                return TradeRouteTier==0?speed:speed*TradeRouteUpgradeFor(TradeRouteTier).speedMultiplier;
            }
        }

        public bool CanSelectTradeResources(int player)=>P(player)!=null&&
            (TradeRouteTier>0||!IndependenceActive&&P(player).technologies.Contains("cargo_ledgers"));

        public EntityState TradeRouteUpgradePost=>Entities.Find(e=>e.Alive&&e.Complete&&e.def.id=="trade_post"&&
            IsPlayerActive(e.owner)&&e.queue.Exists(job=>job.kind==TradeUpgradeJob));

        public string TradeRouteUpgradeReason(int player,EntityState post,int tier)
        {
            var upgrade=TradeRouteUpgradeForPlayer(player,tier);
            if(TradeRoute.Length<2||TradeRouteSpeed<=0||TradeSockets.Count==0)return "No active trade route";
            if(upgrade.tier==0||tier!=TradeRouteTier+1)return "Choose the next trade route upgrade";
            if(!IsPlayerActive(player)||post==null||!post.Alive||!post.Complete||post.owner!=player||
                post.def.id!="trade_post"||SocketAt(post.position)==null)return "Select your completed trade route post";
            if(P(player).age<upgrade.age)return "Requires age "+upgrade.age;
            if(TradeRouteUpgradePost!=null)return "A route upgrade is already in progress";
            if(post.queue.Count>=6)return "Production queue full";
            if(!HasPortugueseRoadCharter(player)&&!CanAfford(player,upgrade.cost))return "Need "+upgrade.cost;
            return "";
        }

        private CommandResult StartTradeRouteUpgrade(GameCommand command)
        {
            var post=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=TradeRouteUpgradeReason(command.player,post,command.index);
            if(reason!="")return CommandResult.Fail(reason);
            var upgrade=TradeRouteUpgradeForPlayer(command.player,command.index);
            bool chartered=HasPortugueseRoadCharter(command.player);
            if(!chartered)Pay(command.player,upgrade.cost,post.id,upgrade.name);
            post.queue.Add(new ProductionJob{kind=TradeUpgradeJob,item=upgrade.name,paid=upgrade.cost,duration=upgrade.seconds,
                choice=chartered?PortugueseRoadCharter:""});
            return CommandResult.Ok(upgrade.name+" queued");
        }

        private void CompleteTradeRouteUpgrade(EntityState post,ProductionJob job)
        {
            post.queue.RemoveAt(0);
            var upgrade=TradeRouteUpgradeFor(TradeRouteTier+1);
            if(upgrade.tier==0||job.item!=upgrade.name)return;
            TradeRouteTier=upgrade.tier;
            var complete=Emit("TradeRouteUpgraded",post.owner,0,upgrade.name,upgrade.tier);
            complete.visibilityMask=(1<<Players.Length)-1;
        }
    }
}
