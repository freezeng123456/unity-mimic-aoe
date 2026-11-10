using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public enum LakotaCeremonyMode { Idle, Gift, Harvest }

    public partial class World
    {
        public const string LakotaCommunityPlaza="lakota_community_plaza";
        public const int LakotaCeremonyCapacity=10;
        public const float LakotaGiftXpPerWorker=.2f,LakotaHarvestSpeedPerWorker=.04f;
        private const string GiftCeremonyReceipt="Gift Ceremony";

        private static bool CanAttendLakotaCeremony(EntityDef definition) =>
            definition.kind==EntityKind.Unit&&!definition.waterborne&&(definition.tags&Tags.Villager)!=0;

        public int LakotaCeremonyWorkers(EntityState plaza)
        {
            if(plaza?.def.id!=LakotaCommunityPlaza||!plaza.Alive||!plaza.Complete||
                !IsPlayerActive(plaza.owner)||Players[plaza.owner].civilization!=Lakota)return 0;
            int participants=0;
            foreach(int id in plaza.occupants)
            {
                var worker=Get(id);
                if(worker?.Alive==true&&worker.Complete&&worker.garrisonedIn==plaza.id&&worker.owner==plaza.owner&&
                    CanAttendLakotaCeremony(worker.def)&&++participants==LakotaCeremonyCapacity)break;
            }
            return participants;
        }

        private CommandResult SetLakotaCeremony(GameCommand command)
        {
            var plaza=command.actors.Length==1?Get(command.actors[0]):null;
            if(plaza?.def.id!=LakotaCommunityPlaza||plaza.owner!=command.player||!plaza.Alive||!plaza.Complete||
                Players[command.player].civilization!=Lakota)
                return CommandResult.Fail("Select your completed Community Plaza");
            if(command.index<(int)LakotaCeremonyMode.Idle||command.index>(int)LakotaCeremonyMode.Harvest)
                return CommandResult.Fail("Unknown ceremony");
            var mode=(LakotaCeremonyMode)command.index;
            if(mode==LakotaCeremonyMode.Gift&&IndependenceActive)
                return CommandResult.Fail("Gift Ceremony requires Home City experience");
            if(plaza.lakotaCeremony==mode)return CommandResult.Ok();
            plaza.lakotaCeremony=mode;
            Emit("LakotaCeremonyChanged",command.player,plaza.id,mode.ToString(),LakotaCeremonyWorkers(plaza));
            return CommandResult.Ok();
        }

        private void TickLakotaCeremony(EntityState plaza,float dt)
        {
            if(!plaza.Complete||IndependenceActive)return;
            if(plaza.lakotaCeremony==LakotaCeremonyMode.Gift)
            {
                int participants=LakotaCeremonyWorkers(plaza);
                if(participants>0&&dt>0)
                {
                    if(plaza.nextEconomyLog==0)plaza.nextEconomyLog=Time+Mathf.Max(0,1-dt);
                    plaza.lakotaGiftXp+=LakotaGiftXpPerWorker*participants*dt;
                }
            }
            if(plaza.nextEconomyLog>0&&Time+.0001f>=plaza.nextEconomyLog)FlushLakotaGift(plaza);
        }

        private void FlushLakotaGift(EntityState plaza)
        {
            if(plaza.lakotaGiftXp>0&&IsPlayerActive(plaza.owner))
                AwardXp(plaza.owner,plaza.lakotaGiftXp,plaza.id,GiftCeremonyReceipt);
            plaza.lakotaGiftXp=0;
            plaza.nextEconomyLog=0;
        }

        private float LakotaHarvestTrainingFactor(int player,EntityDef recruit)
        {
            if(P(player)?.civilization!=Lakota||recruit==null||recruit.kind!=EntityKind.Unit||
                recruit.civilian||recruit.waterborne||recruit.scout||recruit.healer||
                (recruit.tags&(Tags.Villager|Tags.Explorer))!=0||
                recruit.damage<=0&&recruit.meleeDamage<=0&&recruit.siegeDamage<=0)return 1;
            foreach(var plaza in Entities)
            {
                if(plaza.owner!=player||plaza.def.id!=LakotaCommunityPlaza||!plaza.Alive||!plaza.Complete||
                    plaza.lakotaCeremony!=LakotaCeremonyMode.Harvest)continue;
                return 1+LakotaHarvestSpeedPerWorker*LakotaCeremonyWorkers(plaza);
            }
            return 1;
        }

        private static bool ValidLakotaCeremonyClock(WorldSnapshot saved,EntityState plaza,bool independence)
        {
            if(plaza.owner<0||saved.players[plaza.owner].state.civilization!=Lakota||
                plaza.lakotaCeremony<LakotaCeremonyMode.Idle||plaza.lakotaCeremony>LakotaCeremonyMode.Harvest||
                independence&&plaza.lakotaCeremony==LakotaCeremonyMode.Gift||
                !SnapshotCodec.Finite(plaza.lakotaGiftXp)||plaza.lakotaGiftXp<0||plaza.lakotaGiftXp>2.001f||
                !SnapshotCodec.Finite(plaza.nextEconomyLog)||plaza.nextEconomyLog<0||plaza.nextEconomyLog>saved.time+1.01f)
                return false;
            if(plaza.lakotaGiftXp==0)return plaza.nextEconomyLog==0&&(plaza.Complete||plaza.lakotaCeremony==LakotaCeremonyMode.Idle);
            return plaza.Alive&&plaza.Complete&&!independence&&plaza.nextEconomyLog>0&&
                (saved.players[plaza.owner].state.eliminated||plaza.nextEconomyLog>saved.time);
        }

        private static void ValidateLakotaCeremonyRoster(WorldSnapshot saved,RuleCatalog rules,
            Dictionary<int,EntitySnapshot> plazas)
        {
            if(plazas==null)return;
            var seats=new Dictionary<int,int>();
            foreach(var plaza in plazas.Values)
            {
                int capacity=Math.Min(LakotaCeremonyCapacity,rules.Entity(LakotaCommunityPlaza).garrison);
                if(plaza.occupants.Length>capacity||!plaza.state.Complete&&plaza.occupants.Length>0)
                    throw new ArgumentException("Invalid saved match: Community Plaza capacity");
                foreach(int id in plaza.occupants)
                    if(!seats.TryAdd(id,plaza.state.id))
                        throw new ArgumentException("Invalid saved match: duplicate ceremony participant");
            }
            foreach(var person in saved.entities)
            {
                var worker=person.state;
                bool assigned=plazas.TryGetValue(worker.garrisonedIn,out var plaza);
                bool listed=seats.TryGetValue(worker.id,out int place);
                if(assigned!=listed||assigned&&(place!=plaza.state.id||!worker.Alive||!worker.Complete||
                    worker.owner!=plaza.state.owner||!CanAttendLakotaCeremony(rules.Entity(person.definition))))
                    throw new ArgumentException("Invalid saved match: Community Plaza participant");
                if(listed)seats.Remove(worker.id);
            }
            if(seats.Count>0)throw new ArgumentException("Invalid saved match: missing ceremony participant");
        }
    }
}
