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

            AddSale(World.HausaZebu,"Zebu");
            if(world.HasFulaniAlliance(player)||world.HausaArganShipments(player))AddSale(World.FulaniGoat,"Goat");

            void AddSale(string species,string name)
            {
                var animal=world.HausaCattleForSale(player,site,species);
                for(int mode=0;mode<2;mode++)
                {
                    int output=mode;
                    string resource=output==1?"WOOD":"COIN";
                    int amount=world.HausaCattleSaleValue(animal,output==1);
                    add("SELL "+name.ToUpperInvariant()+"\n"+(animal==null?resource:amount+" "+resource),()=>{
                        if(animal!=null)SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.HausaSellCattle,
                            actors=new[]{site.id},target=animal.id,index=output});
                        InvalidateActions();
                    },animal==null?"Bring an owned "+name+" within 12 units on the same bank.":
                        "Sell the most mature nearby "+name+". Keeping it near the market earns Influence.",
                        game.CanSubmitOrders&&animal!=null);
                }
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
