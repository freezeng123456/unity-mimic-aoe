using System;
using UnityEngine;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private bool HasEligibleAidAlly()
        {
            var world=game.World;
            return !game.IsWatching&&!game.Autoplay&&Array.Exists(world.Players,
                ally=>world.CanExchangeWithAlly(game.LocalPlayerSlot,ally.id));
        }

        private void ShowAllyAid(int chosen=-1)
        {
            if(!game.CanSubmitOrders)return;
            var world=game.World;
            int player=game.LocalPlayerSlot;
            var allies=Array.FindAll(world.Players,ally=>world.CanExchangeWithAlly(player,ally.id));
            if(allies.Length==0){game.Notify("There are no active allies with an independent stockpile");return;}
            var recipient=Array.Find(allies,ally=>ally.id==chosen)??allies[0];
            bool ask=game.Guided==null&&game.Simulation?.HasAiPlayer(recipient.id)==true;
            var box=Modal("ALLY AID",356);
            for(int i=0;i<allies.Length;i++)
            {
                var ally=allies[i];
                string name="P"+(ally.id+1)+" · "+game.Rules.Civ(ally.civilization).name;
                Button(box,name,new Rect(25+278*i,79,260,38),()=>ShowAllyAid(ally.id),"Choose the recipient.",ally!=recipient);
            }
            var status=Label(box,"",new Rect(25,310,820,25),15,gold);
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
