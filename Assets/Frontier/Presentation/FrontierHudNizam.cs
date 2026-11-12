using System;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        static string NizamStanceLabel(World world, EntityState unit) =>
            world.NizamAssaultActive(unit) ? "Sürat Assault" : unit.forceMelee ? "Melee" :
                unit.hold ? "Stand Ground" : unit.nizamStance.ToString();

        static string NizamStanceDescription(World world, EntityState unit) =>
            NizamStanceLabel(world, unit) + " · " +
            (world.IsMeleeMode(unit) ? "3× melee damage against cavalry" :
                unit.hold ? "18 ranged reach" :
                unit.nizamStance switch
                {
                    NizamStance.Stagger => "2× ranged damage against artillery",
                    NizamStance.Defend => "2.5× ranged damage against cavalry",
                    _ => "2× ranged damage against heavy infantry"
                });

        void AddNizamActions(EntityState unit, Action<string,Action,string,bool> add)
        {
            var world = game.World;
            int player = unit.owner;
            bool assault = world.NizamAssaultActive(unit);
            var next = unit.forceMelee || unit.hold ? NizamStance.Volley :
                (NizamStance)(((int)unit.nizamStance + 1) % 3);
            int[] Selection() => game.Controls.Selected.FindAll(id => world.Get(id)?.def.id == World.NizamFusilier).ToArray();
            add("FUSILIER STANCE · " + NizamStanceLabel(world,unit), () =>
            {
                SubmitUiCommand(new GameCommand { player=player, kind=CommandKind.NizamStance,
                    actors=Selection(), index=(int)next });
                InvalidateActions();
            }, NizamStanceDescription(world,unit) + "\nSwitch to " + next + ". Hold uses Stand Ground.", !assault);
            add(unit.forceMelee?"RANGED MODE":"MELEE MODE", () =>
            {
                SubmitUiCommand(new GameCommand { player=player, kind=CommandKind.ToggleMode, actors=Selection() });
                InvalidateActions();
            }, "Toggle the bayonet preference. Melee attacks counter cavalry.", !assault);
            string reason = world.NizamAssaultReason(player,unit);
            float cooldown = world.NizamAssaultCooldownRemaining(player);
            add("SÜRAT ASSAULT" + (cooldown > 0 ? " · "+cooldown.ToString("0")+"s" : ""), () =>
            {
                SubmitUiCommand(new GameCommand { player=player, kind=CommandKind.NizamAssault, actors=new[]{unit.id} });
                InvalidateActions();
            }, "All your Nizam Fusiliers use bayonets and gain 1 speed for 8 seconds. Shared 90-second cooldown."+
                (reason == "" ? "" : "\n"+reason), reason == "");
        }
    }
}
