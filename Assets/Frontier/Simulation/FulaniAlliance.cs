using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string FulaniCharter="hausa_fulani_charter";
        public const string FulaniGoat="hausa_fulani_goat";
        public const string FulaniArcher="fulani_archer";
        public const string FulaniMigrations="hausa_fulani_migrations";
        public const string GerewolFestival="hausa_gerewol_festival";
        public const float FulaniGoatMatureFood=300;
        private const float FulaniGoatBonusFood=70;
        private const float FulaniLongRangeAddition=4;
        private const float FulaniLongRangeDamage=13;

        public bool HasFulaniAlliance(int player)=>P(player) is PlayerState owner&&owner.civilization==Hausa&&
            owner.age>=3&&owner.technologies.Contains(FulaniCharter);
        private static bool FulaniResearch(string tech)=>tech is FulaniMigrations or GerewolFestival;

        public bool HasFulaniMigrations(EntityState archer)=>archer.def.id==FulaniArcher&&
            P(archer.owner)?.technologies.Contains(FulaniMigrations)==true;

        private bool FulaniCanGather(EntityState archer,EntityState target)=>
            IsEdibleLivestock(target.def.id)&&target.owner==archer.owner||
            target.def.id=="tree"&&HasFulaniMigrations(archer);

        private bool UsesFulaniLongShot(EntityState archer,bool melee,EntityState target)=>
            !melee&&target?.def.kind==EntityKind.Unit&&HasFulaniMigrations(archer)&&
            WeaponDistance(archer,target)>ShortRangedRange(archer,target);

        private void AwardTrainBounty(EntityState producer,EntityDef unit)
        {
            if(!unit.waterborne&&(unit.tags&Tags.Villager)!=0&&P(producer.owner).technologies.Contains(GerewolFestival))
            {
                ChangeInfluence(producer.owner,unit.trainXp);
                Emit("GerewolInfluence",producer.owner,producer.id,unit.id,unit.trainXp);
            }
            else AwardXp(producer.owner,unit.trainXp,producer.id,"Unit trained");
        }

        private bool TryDeliverFulaniHerd(PlayerState owner,RewardJob reward)
        {
            if(reward.unit!=FulaniGoat)return false;
            var goat=Rules.Entity(FulaniGoat);
            bool argan=reward.technology==ArganTreePlanting;
            int count=argan?1:reward.count;
            int reserved=argan?PendingLivestockCount(owner.id,FulaniGoat,null):0;
            if(UnitCountIncludingProduction(owner.id,FulaniGoat)+reserved+count>UnitLimit(owner.id,goat))
            {reward.waiting="Goat limit reached";return true;}
            var receiver=Entities.Find(site=>HausaSite(owner.id,site,HausaMarket));
            if(receiver==null||!FindLivestockLanding(receiver,count,goat.radius,null,out var positions,out _))
            {
                receiver=FindReceiver(owner.id);
                if(receiver==null||!FindLivestockLanding(receiver,count,goat.radius,null,out positions,out _))
                {
                    reward.waiting="Fulani herd needs a clear land receiver";
                    return true;
                }
            }
            foreach(var point in positions)
            {
                var animal=Spawn(FulaniGoat,owner.id,point);
                animal.remaining+=FulaniGoatBonusFood;
            }
            reward.count-=count;
            if(reward.count==0)owner.rewards.Remove(reward);
            Emit(argan?"ArganGoatArrived":"FulaniHerdArrived",owner.id,receiver.id,argan?"Argan shipment goat arrived":"Fulani goats arrived",count);
            return true;
        }

        private static bool ValidFulaniOwner(PlayerSnapshot owner)=>owner.state.civilization==Hausa&&
            owner.state.age>=3&&Array.IndexOf(owner.technologies,FulaniCharter)>=0;

        private static bool ValidFulaniReward(PlayerSnapshot owner,RewardJob reward)=>
            ValidFulaniOwner(owner)&&(reward.count switch
            {
                7=>true,
                9=>owner.state.age>=4,
                18=>owner.state.age>=5,
                _=>false
            });

        internal static bool RemoveFulaniRules(RuleCatalog rules)
        {
            if(rules.Tech(FulaniCharter)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id!=FulaniGoat);
            var archer=rules.Entity(FulaniArcher);
            archer.damage=13;archer.range=15;archer.period=2.15f;archer.siegeRange=0;
            archer.description="Fast-firing light archer that punishes heavy infantry and ranged cavalry. Protect it from charging cavalry.";
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=FulaniCharter&&!FulaniResearch(tech.id));
            rules.ageChoices=Array.FindAll(rules.ageChoices,choice=>choice.tech!=FulaniCharter);
            Array.Find(rules.ageChoices,choice=>choice.id=="hausa_fulani_alliance_2").name="Fulani Alliance";
            return true;
        }
    }
}
