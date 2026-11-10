using System;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private void AddLakotaCeremonyActions(EntityState plaza,Action<string,Action,string,bool> add)
        {
            void Mode(LakotaCeremonyMode mode,string label,string hint,bool available=true)
            {
                add((plaza.lakotaCeremony==mode?"[ACTIVE] ":"")+label,()=>{
                    SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.LakotaCeremony,
                        actors=new[]{plaza.id},index=(int)mode});
                    InvalidateActions();
                },hint,game.CanSubmitOrders&&available);
            }
            Mode(LakotaCeremonyMode.Gift,"GIFT CEREMONY","Earn experience with each participating villager. Right-click the plaza with villagers selected.",
                !game.World.IndependenceActive);
            Mode(LakotaCeremonyMode.Harvest,"HARVEST CEREMONY","Train paid military units faster while villagers participate.");
            Mode(LakotaCeremonyMode.Idle,"PAUSE CEREMONY","Pause the bonus. Use Return Villagers to send the participants back to work.");
        }

        private static string LakotaEconomySummary(World world,EntityState entity)
        {
            if(entity.def.id==World.LakotaTribalMarketplace)
            {
                var mine=world.TribalMarketplaceMine(entity);
                return mine?.Alive==true&&mine.remaining>0?$"Mine stock {mine.remaining:0}\nRight-click with settlers to work the deposit. Up to 10 miners.":
                    "Mine exhausted. Establish a market by another deposit.";
            }
            if(entity.def.id==World.LakotaCommunityPlaza)
                return $"{entity.lakotaCeremony} ceremony · {world.LakotaCeremonyWorkers(entity)}/{entity.def.garrison} villagers\nAssigned villagers contribute here instead of gathering.";
            return null;
        }
    }
}
