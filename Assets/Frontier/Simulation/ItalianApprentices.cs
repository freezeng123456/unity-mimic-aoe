using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public bool AttractsApprentice(int player,TechDef technology)
        {
            var owner=P(player);
            if(owner?.civilization!=Italian||technology==null||string.IsNullOrEmpty(technology.building)||
                owner.technologies.Contains(technology.id)||WorkerSourcesClosed(player)||IsCivicOrder(technology.id)||
                technology.levyCount>0||technology.requiresRevolution)return false;
            var cost=ResearchCost(technology,player);
            return cost.food+cost.wood+cost.coin>0;
        }

        // Each paid first completion brings one civilian. Stock the invitation rather
        // than occupying the production queue if the town has no free housing yet.
        private void InviteApprentice(EntityState building,ProductionJob job,TechDef technology)
        {
            if(P(building.owner)?.civilization!=Italian||job.paid.food+job.paid.wood+job.paid.coin<=0||
                !AttractsApprentice(building.owner,technology))return;
            Players[building.owner].apprenticesWaiting++;
            Emit("ApprenticeInvited",building.owner,building.id,technology.id,1);
        }

        private void SettleApprentice(PlayerState p)
        {
            if(p.apprenticesWaiting==0||WorkerSourcesClosed(p.id)||!HasRoomForWorkerReward(p.id))return;
            var worker=WorkerDefinition(p.id);
            foreach(var town in Entities)
            {
                if(town.owner!=p.id||town.def.id!="town"||!town.Alive||!town.Complete||
                    !FindSpawnPositions(town,1,worker.radius,out var places,null,0,true))continue;
                var arrival=Spawn(worker.id,p.id,places[0]);
                p.apprenticesWaiting--;
                AssignProducerRally(town,new System.Collections.Generic.List<EntityState>{arrival});
                Emit("ApprenticeArrived",p.id,town.id,"A guild apprentice joined your town",1,arrival.id);
                return;
            }
        }
    }
}
