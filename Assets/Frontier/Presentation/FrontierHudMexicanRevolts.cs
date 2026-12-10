using UnityEngine;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private string homeRegionalRevolt;
        private bool MexicanRevoltMenuAvailable(World world,int player)
        {
            var state=world.Players[player];
            return state.civilization==World.Mexico&&state.politicalPhase==PoliticalPhase.Empire&&!world.IndependenceActive&&state.age>=2&&
                state.age<world.MaxAge&&world.MexicanRevolt(player)==null;
        }

        private void ShowMexicanRevolts(EntityState town)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            if(!MexicanRevoltMenuAvailable(world,player))return;
            var box=Modal("REGIONAL REVOLT",458);
            int row=0;
            foreach(var route in game.Rules.regionalRevolts)
            {
                if(route.age!=world.Players[player].age)continue;
                string reason=world.RegionalRevoltReason(player,town,route);
                Button(box,route.name.ToUpperInvariant()+"  ·  "+ShortCost(route.cost)+"  ·  "+route.seconds+"s\n"+
                    route.description+"\nReunify for "+ShortCost(route.returnCost),
                    new Rect(25,90+row*150,815,133),
                    ()=>SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.RegionalRevolt,
                        actors=new[]{town.id},choice=route.id},box,result=>{if(result.accepted)CloseModal();}),
                    reason,game.CanSubmitOrders&&reason=="");
                row++;
            }
        }
    }
}
