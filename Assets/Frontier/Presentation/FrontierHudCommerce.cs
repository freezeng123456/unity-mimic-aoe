using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private static readonly ResourceKind[] leagueSupplies={ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin};
        private readonly Button[] leagueButtons=new Button[3];
        private readonly Text[] leagueProgress=new Text[3];
        private Transform leagueBox;
        private World leagueWorld;
        private int leagueMarket;

        private void ShowCommerceContracts(EntityState market)
        {
            if(!game.CanSubmitOrders||!game.World.CommerceLeagueActive)return;
            leagueBox=Modal("SUPPLY CONTRACTS",435);
            leagueWorld=game.World;
            leagueMarket=market.id;
            Label(leagueBox,"Production milestones",new Rect(25,75,385,28),19,gold);
            Label(leagueBox,"Fund a contract",new Rect(450,75,370,28),19,gold);

            for(int i=0;i<leagueSupplies.Length;i++)
            {
                var resource=leagueSupplies[i];
                var box=leagueBox;
                leagueProgress[i]=Label(box,"",new Rect(25,119+74*i,385,46),20,ink);
                var button=Button(box,"FUND "+resource.ToString().ToUpperInvariant(),new Rect(450,116+74*i,365,56),()=>
                {
                    SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.FundCommerceContract,
                        actors=new[]{market.id},item=World.CommerceContractItem(resource)},box,_=>RefreshCommerceContracts());
                },"Contracts of the same resource award fewer points when funded in quick succession.");
                leagueButtons[i]=button;
            }

            Button(leagueBox,"DONE",new Rect(605,350,210,50),CloseModal);
            RefreshCommerceContracts();
        }

        private void CloseCommerceContracts()
        {
            leagueBox=null;
            leagueWorld=null;
            leagueMarket=0;
            System.Array.Clear(leagueButtons,0,leagueButtons.Length);
            System.Array.Clear(leagueProgress,0,leagueProgress.Length);
        }

        private void RefreshCommerceContracts()
        {
            if(leagueBox==null)return;
            var world=game.World;
            if(!ReferenceEquals(world,leagueWorld)||!world.CommerceLeagueActive){CloseModal();return;}
            var market=world.Get(leagueMarket);
            int player=game.LocalPlayerSlot;
            for(int i=0;i<leagueSupplies.Length;i++)
            {
                var resource=leagueSupplies[i];
                var button=leagueButtons[i];
                int award=world.CommerceMilestoneAward(player,resource);
                int target=World.CommerceMilestoneTarget(resource);
                int production=world.CommerceMilestoneProgress(player,resource);
                string progress=resource+"  "+Mathf.Min(production,target)+" / "+target+(award>0?"  ·  +"+award:"");
                if(leagueProgress[i].text!=progress)leagueProgress[i].text=progress;
                string reason=world.CommerceContractReason(player,market,resource);
                bool enabled=game.CanSubmitOrders&&reason=="";
                button.interactable=enabled;
                var label=button.GetComponentInChildren<Text>();
                string caption="FUND "+resource.ToString().ToUpperInvariant()+"  ·  "+ShortCost(World.CommerceContractCost(resource))+
                    "\n"+(reason!=""?reason:"+"+world.CommerceContractQuote(player,resource)+" points");
                if(label.text!=caption)label.text=caption;
            }
        }

        private string CommerceObjectiveSummary()
        {
            var world=game.World;
            int player=game.ObserverPlayer;
            int score=world.CommerceTeamScore(world.Players[player].team);
            if(world.IsMatchEnded)return "COMMERCE LEAGUE · "+score+" points";
            int rival=world.CommerceRivalScore(player);
            int seconds=Mathf.CeilToInt(world.TreatyRemainingSeconds);
            var objective=world.MapObjective;
            string scoreLine="COMMERCE LEAGUE · "+score+" / "+rival+" pts";
            if(objective.player>=0)
            {
                string leader=world.AreAllies(player,objective.player)?"Your team":"Rival team";
                return scoreLine+"\n"+leader+" leads · "+Mathf.CeilToInt(World.CommerceLeadSeconds-objective.progress)+"s to win";
            }
            return scoreLine+"\n"+(seconds/60)+":"+(seconds%60).ToString("00")+" left · Truce active";
        }
    }
}
