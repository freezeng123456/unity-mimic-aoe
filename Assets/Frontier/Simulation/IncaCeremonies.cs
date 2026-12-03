using UnityEngine;

namespace Frontier
{
    public enum IncaCeremonyMode { Rest, Timber, Muster, Healers, StoneOath }

    public partial class World
    {
        public const string IncaPlaza="inca_assembly_court";
        public const string IncaLlama="inca_llama";
        public const string IncaTerraceHerd="inca_terrace_herd_2";
        public const string IncaMaulguard="inca_maulguard";
        public const float IncaLlamaMatureFood=290, IncaTimberPerWorker=.32f, IncaMusterWork=230f, IncaHealerWork=135f;
        public const float IncaStoneOathWork=325f;

        public static bool IsCeremonyPlaza(string id)=>id is LakotaCommunityPlaza or IncaPlaza;

        public bool CanAttendIncaCeremony(EntityState animalOrWorker,EntityState plaza)
        {
            return plaza?.def.id==IncaPlaza&&plaza.Alive&&plaza.Complete&&animalOrWorker?.Alive==true&&
                animalOrWorker.Complete&&animalOrWorker.owner==plaza.owner&&P(plaza.owner)?.civilization==Inca&&
                (CanAttendLakotaCeremony(animalOrWorker.def)||animalOrWorker.def.id==IncaPriestess||
                    animalOrWorker.def.id==IncaLlama&&!animalOrWorker.livestockHarvesting);
        }

        public (int workers,int llamas,int priestesses) IncaCeremonyRoster(EntityState plaza)
        {
            if(plaza?.def.id!=IncaPlaza||!IsPlayerActive(plaza.owner))return (0,0,0);
            int workers=0,llamas=0,priestesses=0;
            foreach(int id in plaza.occupants)
            {
                var attendee=Get(id);
                if(!CanAttendIncaCeremony(attendee,plaza)||attendee.garrisonedIn!=plaza.id)continue;
                if(attendee.def.id==IncaLlama)llamas++;
                else if(attendee.def.id==IncaPriestess)priestesses++;
                else workers++;
            }
            return (workers,llamas,priestesses);
        }

        public static int IncaCeremonyAge(IncaCeremonyMode mode)=>mode switch
        {
            IncaCeremonyMode.Rest=>1,
            IncaCeremonyMode.Timber or IncaCeremonyMode.Healers=>2,
            IncaCeremonyMode.Muster or IncaCeremonyMode.StoneOath=>3,
            _=>int.MaxValue
        };

        private CommandResult SetIncaCeremony(GameCommand command)
        {
            var plaza=command.actors.Length==1?Get(command.actors[0]):null;
            if(plaza?.def.id!=IncaPlaza||plaza.owner!=command.player||!plaza.Alive||!plaza.Complete||
                P(command.player)?.civilization!=Inca)
                return CommandResult.Fail("Select your completed Assembly Court");
            var mode=(IncaCeremonyMode)command.index;
            int age=IncaCeremonyAge(mode);
            if(age==int.MaxValue)return CommandResult.Fail("Unknown ceremony");
            if(Players[command.player].age<age)return CommandResult.Fail("Requires age "+age);
            if(plaza.incaCeremony==mode)return CommandResult.Ok();
            plaza.incaCeremony=mode;
            Emit("IncaCeremonyChanged",command.player,plaza.id,mode.ToString());
            return CommandResult.Ok();
        }

        private void TickIncaCeremony(EntityState plaza,float dt)
        {
            if(plaza.incaCeremony==IncaCeremonyMode.Rest||!plaza.Complete||dt<=0)return;
            var (workers,llamas,priestesses)=IncaCeremonyRoster(plaza);
            float power=workers+llamas*.25f+priestesses*2;
            if(power<=0)return;
            if(plaza.incaCeremony==IncaCeremonyMode.Timber)
            {
                Credit(plaza.owner,ResourceKind.Wood,power*IncaTimberPerWorker*dt,plaza.id,plaza.id,"IncaTimberIncome");
                return;
            }
            if(plaza.incaCeremony==IncaCeremonyMode.Healers)
                AdvanceIncaRiteRecruit(plaza,Rules.Entity(IncaPriestess),ref plaza.incaHealerWork,IncaHealerWork,power*dt);
            else if(plaza.incaCeremony==IncaCeremonyMode.StoneOath)
                AdvanceIncaRiteRecruit(plaza,Rules.Entity(IncaMaulguard),ref plaza.incaStoneOathWork,IncaStoneOathWork,power*dt);
            else
                AdvanceIncaRiteRecruit(plaza,Rules.Entity(IncaGuard),ref plaza.incaMusterWork,IncaMusterWork,power*dt);
        }

        private void AdvanceIncaRiteRecruit(EntityState plaza,EntityDef recruit,ref float work,float required,float added)
        {
            var state=Players[plaza.owner];
            if(UnitLimitReason(plaza.owner,recruit,1)!=""){plaza.status=recruit.name+" limit reached";return;}
            plaza.status=plaza.incaCeremony switch
            {
                IncaCeremonyMode.Healers=>"Healers' Rite",
                IncaCeremonyMode.StoneOath=>"Stone Oath",
                _=>"Muster"
            };
            work=Mathf.Min(required,work+added);
            if(work<required)return;
            if(state.usedPopulation+state.reservedPopulation+PopulationCost(plaza.owner,recruit)>state.populationCap)
            {plaza.status="Rite waiting for housing";return;}
            if(!FindSpawnPositions(plaza,1,recruit.radius,out var points,null,0,sameDryLand:true))
            {plaza.status="Rite waiting for a clear exit";return;}
            var arrival=Spawn(recruit.id,plaza.owner,points[0]);
            work=0;
            AssignProducerRally(plaza,new System.Collections.Generic.List<EntityState>{arrival});
            var (eventKind,message)=plaza.incaCeremony switch
            {
                IncaCeremonyMode.Healers=>("IncaPriestessReady","Court Priestess arrived"),
                IncaCeremonyMode.StoneOath=>("IncaStoneOathReady","Terrace Maulguard arrived"),
                _=>("IncaMusterReady","Pass Guard mustered")
            };
            Emit(eventKind,plaza.owner,plaza.id,message,1,arrival.id);
        }

        private void AddIncaOpeningLlamas()
        {
            if(HasScenario||Rules.Entity(IncaLlama)==null)return;
            foreach(var player in Players)
            {
                if(player.civilization!=Inca)continue;
                var town=FindReceiver(player.id);
                if(town!=null&&FindSpawnPositions(town,1,Rules.Entity(IncaLlama),out var positions))
                    Spawn(IncaLlama,player.id,positions[0]);
            }
        }
    }
}
