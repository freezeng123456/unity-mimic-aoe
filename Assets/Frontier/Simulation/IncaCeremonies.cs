using UnityEngine;

namespace Frontier
{
    public enum IncaCeremonyMode { Rest, Timber, Muster }

    public partial class World
    {
        public const string IncaPlaza="inca_assembly_court";
        public const string IncaLlama="inca_llama";
        public const string IncaTerraceHerd="inca_terrace_herd_2";
        public const float IncaLlamaMatureFood=290, IncaTimberPerWorker=.32f, IncaMusterWork=230f;

        public static bool IsCeremonyPlaza(string id)=>id is LakotaCommunityPlaza or IncaPlaza;

        public bool CanAttendIncaCeremony(EntityState animalOrWorker,EntityState plaza)
        {
            return plaza?.def.id==IncaPlaza&&plaza.Alive&&plaza.Complete&&animalOrWorker?.Alive==true&&
                animalOrWorker.Complete&&animalOrWorker.owner==plaza.owner&&P(plaza.owner)?.civilization==Inca&&
                (CanAttendLakotaCeremony(animalOrWorker.def)||animalOrWorker.def.id==IncaLlama&&!animalOrWorker.livestockHarvesting);
        }

        public (int workers,int llamas) IncaCeremonyRoster(EntityState plaza)
        {
            if(plaza?.def.id!=IncaPlaza||!IsPlayerActive(plaza.owner))return (0,0);
            int workers=0,llamas=0;
            foreach(int id in plaza.occupants)
            {
                var attendee=Get(id);
                if(!CanAttendIncaCeremony(attendee,plaza)||attendee.garrisonedIn!=plaza.id)continue;
                if(attendee.def.id==IncaLlama)llamas++;
                else workers++;
            }
            return (workers,llamas);
        }

        public static int IncaCeremonyAge(IncaCeremonyMode mode)=>mode switch
        {
            IncaCeremonyMode.Rest=>1,
            IncaCeremonyMode.Timber=>2,
            IncaCeremonyMode.Muster=>3,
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
            var (workers,llamas)=IncaCeremonyRoster(plaza);
            float power=workers+llamas*.25f;
            if(power<=0)return;
            if(plaza.incaCeremony==IncaCeremonyMode.Timber)
            {
                Credit(plaza.owner,ResourceKind.Wood,power*IncaTimberPerWorker*dt,plaza.id,plaza.id,"IncaTimberIncome");
                return;
            }
            var guard=Rules.Entity(IncaGuard);
            var state=Players[plaza.owner];
            plaza.incaMusterWork=Mathf.Min(IncaMusterWork,plaza.incaMusterWork+power*dt);
            if(plaza.incaMusterWork<IncaMusterWork)return;
            if(state.usedPopulation+state.reservedPopulation+PopulationCost(plaza.owner,guard)>state.populationCap)
            {plaza.status="Muster waiting for housing";return;}
            if(!FindSpawnPositions(plaza,1,guard.radius,out var points,null,0,sameDryLand:true))
            {plaza.status="Muster waiting for a clear exit";return;}
            var recruit=Spawn(guard.id,plaza.owner,points[0]);
            plaza.incaMusterWork=0;
            plaza.status="Muster";
            AssignProducerRally(plaza,new System.Collections.Generic.List<EntityState>{recruit});
            Emit("IncaMusterReady",plaza.owner,plaza.id,"Pass Guard mustered",1,recruit.id);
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
