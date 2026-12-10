using UnityEngine;

namespace Frontier
{
    public partial class FrontierHud
    {
        private void ShowMexicanIndustrialRevolts(EntityState town)
        {
            var world = game.World;
            int player = game.LocalPlayerSlot;
            var box = Modal("INDUSTRIAL REVOLT", 300);
            var texas = world.RevolutionDefinition(player, World.TexasRevolt);
            var california = world.RevolutionDefinition(player, World.CaliforniaRevolt);
            Label(box,"Choose a permanent Age IV government.",new Rect(25,76,810,34),20);
            if (texas != null) Button(box,"TEXAS REVOLT",new Rect(25,127,397,60),
                ()=>ShowTexasGovernment(town,texas),"Infantry, Minutemen and Fort companies.");
            if (california != null) Button(box,"CALIFORNIA REVOLT",new Rect(442,127,397,60),
                ()=>ShowCaliforniaGovernment(town,california),"Mounted riflemen, cattle and Hacienda workers.");
            Button(box,"BACK TO FIELD",new Rect(442,222,397,54),CloseModal);
        }

        private void ShowCaliforniaGovernment(EntityState town, RevolutionDef route)
        {
            var world = game.World;
            int player = game.LocalPlayerSlot;
            bool declared = world.HasCaliforniaRevolt(player);
            var box = Modal(declared ? "CALIFORNIA GOVERNMENT" : "CALIFORNIA REVOLT", 310);
            string summary = declared
                ? "Haciendas produce cattle and settlers. Open the Home City for Ranchos and Gold Rush."
                : "Convert land settlers to mounted riflemen. Rebuild at Haciendas. The government stays in Age IV.";
            Label(box,summary,new Rect(25,79,810,58),20);
            if (declared)
                Button(box,"HOME CITY",new Rect(25,226,397,58),ShowHomeCity,"Open the California shipment deck.");
            else
            {
                string reason = world.RevolutionReason(player,town,route);
                Label(box,ShortCost(route.cost)+" · "+route.time+"s",new Rect(25,151,810,30),19,gold);
                if (reason!="") Label(box,reason,new Rect(25,182,810,32),16,muted);
                Button(box,"DECLARE CALIFORNIA",new Rect(25,226,397,58),()=>
                    SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.Revolution,
                        actors=new[]{town.id},choice=route.id},box,result=>{if(result.accepted){CloseModal();InvalidateActions();}}),
                    reason,game.CanSubmitOrders&&reason=="");
            }
            Button(box,"BACK TO FIELD",new Rect(442,226,397,58),CloseModal);
        }

        private void ShowTexasGovernment(EntityState town, RevolutionDef route)
        {
            var world = game.World;
            int player = game.LocalPlayerSlot;
            var state = world.Players[player];
            bool declared = world.HasTexasRevolt(player);
            var box = Modal(declared ? "TEXAS GOVERNMENT" : "TEXAS REVOLT", 310);
            string summary = declared
                ? state.politicalPhase == PoliticalPhase.CivilianRebuilt
                    ? "Town centers recruit settlers for 70 coin. Texas remains in Age IV."
                    : "Send the Settlement Charter to restore settlers. Texas remains in Age IV."
                : "Convert your land settlers to Volunteers, unlock Texas infantry and stay in Age IV.";
            Label(box, summary, new Rect(25, 79, 810, 58), 20);
            if (declared)
                Button(box, "HOME CITY", new Rect(25, 226, 397, 58), ShowHomeCity,
                    "Open the active Texas shipment deck.");
            else
            {
                string reason = world.RevolutionReason(player, town, route);
                Label(box, ShortCost(route.cost) + " · " + route.time + "s", new Rect(25, 151, 810, 30), 19, gold);
                if (reason != "") Label(box, reason, new Rect(25, 182, 810, 32), 16, muted);
                Button(box, "DECLARE TEXAS", new Rect(25, 226, 397, 58), () =>
                    SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.Revolution,
                        actors=new[]{town.id},choice=route.id},box,result=>{if(result.accepted){CloseModal();InvalidateActions();}}),
                    reason,game.CanSubmitOrders&&reason=="");
            }
            Button(box, "BACK TO FIELD", new Rect(442, 226, 397, 58), CloseModal);
        }

        private void ShowTexasMuster(EntityState fort)
        {
            if (!game.World.HasTexasFortDrill(game.LocalPlayerSlot) || fort?.Complete != true) return;
            var box = Modal("FORT MUSTER", 374);
            int row = 0;
            foreach (string unit in new[] { World.TexasVolunteer, World.TexasRegular, World.TexasSharpshooter })
            {
                var definition = game.Rules.Entity(unit);
                string active = fort.texasMusterUnit == unit
                    ? " · " + Mathf.CeilToInt(World.TexasMusterSeconds(unit) - fort.texasMusterElapsed) + "s" : "";
                Button(box, definition.name + " ×" + World.TexasMusterCount(unit) + active,
                    new Rect(25, 80 + row * 63, 815, 54), () => Submit(unit),
                    World.TexasMusterSeconds(unit) + "s per company. Paid training takes priority.");
                row++;
            }
            Button(box, "STOP MUSTER", new Rect(25, 292, 397, 56), () => Submit(""), "", fort.texasMusterUnit!="");
            Button(box, "BACK TO FIELD", new Rect(442, 292, 397, 56), CloseModal);
            void Submit(string unit)
            {
                SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.TexasFortMuster,
                    actors=new[]{fort.id},item=unit},box,result=>{if(result.accepted){CloseModal();InvalidateActions();}});
            }
        }
    }
}
