using System;
using UnityEngine;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private bool HasEligibleAidAlly()
        {
            var world=game.World;
            return !game.IsWatching&&!game.Autoplay&&Array.Exists(world.Players,ally=>CanOpenAllyAid(ally.id));
        }

        private bool CanAskAllyTactics(int ally)=>game.Guided==null&&game.World.SupportsAllyTactics&&game.Simulation?.HasAiPlayer(ally)==true;

        private bool CanOpenAllyAid(int ally)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            return ally!=player&&world.IsPlayerActive(ally)&&world.AreAllies(player,ally)&&
                (!world.SharedTeamResources||CanAskAllyTactics(ally));
        }

        private void ShowAllyAid(int chosen=-1)
        {
            if(!game.CanSubmitOrders)return;
            var world=game.World;
            int player=game.LocalPlayerSlot;
            var allies=Array.FindAll(world.Players,ally=>CanOpenAllyAid(ally.id));
            if(allies.Length==0){game.Notify("There are no allies available for assistance");return;}
            var recipient=Array.Find(allies,ally=>ally.id==chosen)??allies[0];
            bool ask=game.Guided==null&&game.Simulation?.HasAiPlayer(recipient.id)==true;
            bool funds=!world.SharedTeamResources;
            bool tactics=CanAskAllyTactics(recipient.id);
            var box=Modal("ALLY AID",funds?(tactics?408:356):199);
            for(int i=0;i<allies.Length;i++)
            {
                var ally=allies[i];
                string name="P"+(ally.id+1)+" · "+game.Rules.Civ(ally.civilization).name;
                Button(box,name,new Rect(25+278*i,79,260,38),()=>ShowAllyAid(ally.id),"Choose the recipient.",ally!=recipient);
            }
            if(tactics)
            {
                int row=funds?309:132;
                void Order(string title,AllyTactic tactic,int x)
                {
                    Button(box,title,new Rect(x,row,260,42),()=>
                    {
                        CloseModal();
                        game.Controls.BeginAllyTactic(recipient.id,tactic);
                    },tactic==AllyTactic.Attack?"Mark a visible enemy building on the map.":"Mark a friendly building for the ally to defend.");
                }
                Order("ASK TO ATTACK",AllyTactic.Attack,25);
                Order("ASK TO DEFEND",AllyTactic.Defend,303);
            }
            if(!funds)return;
            var status=Label(box,"",new Rect(25,tactics?363:310,820,25),15,gold);
            void Offer(ResourceKind kind,int gross,int x,int y,bool request)
            {
                int donorAge=request?recipient.age:world.Players[player].age;
                int arrival=World.AllyAidArrival(gross,donorAge);
                string title=(request?"ASK ":"SEND ")+gross+" · "+arrival+" ARRIVES";
                var button=Button(box,title,new Rect(x,y,170,42),()=>
                {
                    if(!game.CanSubmitOrders)return;
                    var command=new GameCommand{player=player,target=recipient.id,index=(int)kind,count=gross,
                        kind=request?CommandKind.RequestAllyAid:CommandKind.SendAllyAid,choice=donorAge.ToString()};
                    SubmitModalCommand(command,box,result=>status.text=result.reason);
                },request?"Ask the AI ally to send from its available surplus.":"Debit your stockpile and deliver the amount shown.",true);
                button.name=kind+" "+title;
            }
            int y=132;
            foreach(var resource in new[]{ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin})
            {
                Label(box,resource.ToString(),new Rect(25,y,91,42),18);
                Offer(resource,100,119,y,false);Offer(resource,500,303,y,false);
                if(ask){Offer(resource,100,487,y,true);Offer(resource,500,671,y,true);}
                y+=56;
            }
        }
    }
}
