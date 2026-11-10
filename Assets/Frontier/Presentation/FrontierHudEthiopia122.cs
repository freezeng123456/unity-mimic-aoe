using System;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private static readonly string[] MonasteryOutputs122={"BALANCED","COIN","INFLUENCE"};

        private void AddMonasteryActions122(EntityState site,Action<string,Action,string,bool> add)
        {
            bool working=game.World.MonasteryMine(site)?.Alive==true;
            int player=game.LocalPlayerSlot;
            for(int i=0;i<MonasteryOutputs122.Length;i++)
            {
                int output=i;
                add((site.monasteryMode==output?"[ACTIVE] ":"")+MonasteryOutputs122[output],()=>{
                    SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.EthiopianMonasteryMode,actors=new[]{site.id},index=output});
                    InvalidateActions();
                },"Choose how workers divide the mine's remaining stock. Select settlers or an Abun and right-click the monastery.",
                    game.CanSubmitOrders&&working);
            }
        }

        private static string EthiopianSummary122(World world,EntityState site)=>site.def.id switch
        {
            World.MountainMonastery=>world.MonasteryMine(site) is EntityState mine&&mine.Alive?
                $"Mine stock {mine.remaining:0} · {MonasteryOutputs122[site.monasteryMode]}\nSettlers and Abuns work the same deposit.":
                "Mine exhausted · Abuns and research remain available.",
            World.EthiopianPalace=>"Spend Influence to recruit allied troops and Sebastopol mortars.",
            _=>null
        };
    }
}
