using System;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private void AddHausaActions121(EntityState site,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            if(site.def.id==World.HausaUniversity)
            {
                for(int i=0;i<2;i++)
                {
                    int output=i;
                    bool xp=output==1;
                    string label=(site.hausaUniversityXp==xp?"[ACTIVE] ":"")+(xp?"XP":"INFLUENCE");
                    add(label,()=>{
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.HausaUniversityMode,actors=new[]{site.id},index=output});
                        InvalidateActions();
                    },world.UniversityDistrictsEnabled?"Set the output of all your completed Universities.":
                        "Choose this University's output. A nearby completed civic building doubles the rate.",game.CanSubmitOrders);
                }
                return;
            }

            var cow=world.HausaCattleForSale(player,site);
            for(int i=0;i<2;i++)
            {
                int mode=i;
                bool wood=mode==1;
                string resource=wood?"WOOD":"COIN";
                int amount=world.HausaCattleSaleValue(cow,wood);
                add("SELL ZEBU\n"+(cow==null?resource:amount+" "+resource),()=>{
                    if(cow!=null)SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.HausaSellCattle,
                        actors=new[]{site.id},target=cow.id,index=mode});
                    InvalidateActions();
                },cow==null?"Bring an owned Zebu within 12 units on the same bank.":
                    "Sell the oldest nearby Zebu. Keeping it near this market produces Influence and raises its price over time.",
                    game.CanSubmitOrders&&cow!=null);
            }
        }

        private static string HausaSummary121(World world,EntityState site)=>site.def.id switch
        {
            World.HausaUniversity=>BuildPlacementPreview079.UniversityIncomeLabel(world.HausaUniversityRate(site),
                site.hausaUniversityXp,world.HausaUniversityLinks(site))+
                (world.GriotInspiring(site)!=null?" · Griot":""),
            World.HausaMarket=>"Keep Zebu within 12 for Influence or sell the oldest for wood or coin.",
            World.HausaZebu=>$"Maturity {site.hausaCattleAge/World.HausaMatureAge:P0} · {world.HausaCattleInfluenceRate(site):0.##} Influence/s\nSale value {world.HausaCattleSaleValue(site,true)}W or {world.HausaCattleSaleValue(site,false)}C",
            World.HausaPalace=>"Spend Influence on Maigadi, artillery or troops unlocked by your alliances.",
            _=>null
        };
    }
}
