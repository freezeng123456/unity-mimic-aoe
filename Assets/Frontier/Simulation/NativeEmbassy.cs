using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public bool ActiveEmbassyTreaty(int player,NeutralAllianceState state) =>
            state.owner==player&&Get(state.post) is EntityState post&&post.Alive&&post.Complete&&post.owner==player;

        public bool MayFoundNativeEmbassy(int player) =>
            P(player) is PlayerState leader&&(HasTribalEmbassy(leader.civilization)||EmbassyCharter(leader.technologies)||
                NeutralAllies.Exists(state=>ActiveEmbassyTreaty(player,state)));

        bool ValidRecruitingEmbassy(int player,EntityState embassy) =>
            embassy?.def.id==NativeEmbassy&&embassy.Alive&&embassy.Complete&&embassy.owner==player;

        void CancelEmbassyArrival(NeutralAllianceState alliance,NeutralJobState job)
        {
            var owner=Players[alliance.owner];
            owner.reservedPopulation=Mathf.Max(0,owner.reservedPopulation-job.population);
            alliance.jobs.Remove(job);
            var cancelled=Emit("EmbassyRecruitLost",owner.id,job.receiver,"Recruitment lost with the Native Embassy",job.population,alliance.site);
            cancelled.hasPopulation=true;
            cancelled.population=PopulationSnapshot.From(owner);
        }

        void ReleaseEmbassyRecruitment(EntityState embassy)
        {
            foreach(var treaty in NeutralAllies)
                if(treaty.owner==embassy.owner&&treaty.jobs.Count>0&&treaty.jobs[0].receiver==embassy.id)
                    CancelEmbassyArrival(treaty,treaty.jobs[0]);
        }
    }
}
