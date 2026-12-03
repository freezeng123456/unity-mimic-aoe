namespace Frontier
{
    public partial class World
    {
        public const string IncaRavineRunner="inca_ravine_runner";
        public const string IncaRavineCompany="inca_ravine_company_2";
        public const float RavineSprintSeconds=4.5f;
        public const float RavineSprintCooldown=33f;
        public const float RavineSprintSpeed=1.25f;

        public static bool RavineSprintActive(EntityState unit,float time)=>
            unit?.def.id==IncaRavineRunner&&unit.Alive&&unit.garrisonedIn==0&&
            unit.ravineSprintReadyAt-time>RavineSprintCooldown-RavineSprintSeconds;

        public bool CanSprintRavine(EntityState unit,int player)=>
            unit?.def.id==IncaRavineRunner&&unit.Alive&&unit.Complete&&unit.owner==player&&
            unit.garrisonedIn==0&&Time>=unit.ravineSprintReadyAt;

        private CommandResult SprintRavine(GameCommand command)
        {
            int count=0;
            foreach(int id in command.actors)
            {
                var unit=Get(id);
                if(!CanSprintRavine(unit,command.player))continue;
                unit.ravineSprintReadyAt=Time+RavineSprintCooldown;
                unit.meleeSnareUntil=0;
                Emit("RavineSprint",unit.owner,unit.id,"Ravine Runner sprint",RavineSprintSeconds);
                count++;
            }
            return count>0?CommandResult.Ok("Ravine Runners sprint"):
                CommandResult.Fail("Select your available Ravine Runners");
        }
    }
}
