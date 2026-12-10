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

        private bool CanAskAllyTactics(int ally)=>game.Guided==null&&game.World.SupportsAiDiplomacy&&game.Simulation?.HasAiPlayer(ally)==true;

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
            var box=Modal("ALLY AID",funds?(tactics?464:356):250);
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
                    },tactic==AllyTactic.Defend?"Mark a friendly building for the ally to defend.":
                        world.Layout.HasWater?"Mark a visible enemy building or charted water.":"Mark a visible enemy building on the map.");
                }
                Order("ASK TO ATTACK",AllyTactic.Attack,25);
                Order("ASK TO DEFEND",AllyTactic.Defend,303);
                var focus=game.Simulation.GetAllyTrainingFocus(recipient.id);
                string label=focus==AllyTrainingFocus.Balanced?"ARMY FOCUS":"FOCUS · "+focus.ToString().ToUpperInvariant();
                Button(box,label,new Rect(581,row,260,42),()=>ShowAllyTrainingFocus(recipient.id),
                    "Ask the ally to favor infantry, cavalry or artillery.");
                var strategy=game.Simulation.GetAllyStrategy(recipient.id);
                string strategyLabel=strategy==AllyStrategy.Balanced?"STRATEGY":"STRATEGY · "+strategy.ToString().ToUpperInvariant();
                Button(box,strategyLabel,new Rect(funds?303:25,row+54,260,42),()=>ShowAllyStrategy(recipient.id),
                    "Set the ally's long-term attack or defense plan.");
                if(!funds&&game.Simulation.CanRequestTeamAgeBudget(player))
                    Button(box,"TEAM BUDGET",new Rect(303,row+54,260,42),()=>ShowTeamAgeBudget(recipient.id),
                        "Ask AI allies to save shared funds for the next age.");
            }
            if(!funds)return;
            if(tactics)
            {
                var recurring=game.Simulation.GetRecurringAllyAid(player,recipient.id);
                string title=recurring.HasValue?"REPEAT AID · "+recurring.Value.resource.ToString().ToUpperInvariant():"REPEAT AID";
                Button(box,title,new Rect(25,363,260,42),()=>ShowRecurringAllyAid(recipient.id),
                    "Ask the ally to check for surplus once per minute.");
            }
            var status=Label(box,"",new Rect(25,tactics?419:310,820,25),15,gold);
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

        private void ShowTeamAgeBudget(int ally)
        {
            int player=game.LocalPlayerSlot;
            var match=game.Simulation;
            if(!game.CanSubmitOrders||!CanOpenAllyAid(ally)||match?.CanRequestTeamAgeBudget(player)!=true)return;
            var world=match.World;
            var budget=match.GetTeamAgeBudget(player);
            bool own=budget.HasValue&&budget.Value.player==player;
            bool teammateReserved=budget.HasValue&&budget.Value.expiresAt>0&&!own;
            bool canReserve=!own&&!teammateReserved&&world.CanPlanTeamAgeBudget(player);
            var box=Modal("TEAM BUDGET",258);
            string plan=budget.HasValue
                ?$"Player {budget.Value.player+1} · Age {budget.Value.age} · {world.AgeCommitmentCost(budget.Value.player,budget.Value.age)}"
                :"No age funds reserved";
            Label(box,plan,new Rect(25,77,820,28),19);
            string detail=own?"AI allies save for your upgrade for up to two minutes.":
                canReserve?$"Your Age {world.Players[player].age+1} · {world.AgeCommitmentCost(player,world.Players[player].age+1)}":
                teammateReserved?"A teammate has reserved the next age budget.":"Requires a completed town center and an available age.";
            var status=Label(box,detail,new Rect(25,110,820,26),16,muted);
            void Submit(bool reserve)
            {
                if(!game.CanSubmitOrders)return;
                SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.SetTeamAgeBudget,index=reserve?1:0},
                    box,result=>
                    {
                        if(result.accepted)ShowTeamAgeBudget(ally);
                        else status.text=result.reason;
                    });
            }
            if(own)
                Button(box,"RELEASE AGE FUNDS",new Rect(25,151,260,42),()=>Submit(false));
            else
                Button(box,"RESERVE FOR NEXT AGE",new Rect(25,151,260,42),()=>Submit(true),
                    "Allies spend surplus normally and can still respond to a raid.",canReserve);
            Button(box,"BACK TO ALLY AID",new Rect(25,207,260,32),()=>ShowAllyAid(ally));
        }

        private void ShowAllyStrategy(int ally)
        {
            if(!game.CanSubmitOrders||!CanOpenAllyAid(ally)||!CanAskAllyTactics(ally))return;
            var current=game.Simulation.GetAllyStrategy(ally);
            bool ready=game.World.Players[ally].age>=2;
            var box=Modal("ALLY STRATEGY",248);
            Label(box,$"Player {ally+1} · {current}",new Rect(25,77,820,28),19);
            var status=Label(box,ready?"":"Strategy requests become available in Age II.",
                new Rect(25,202,820,26),16,muted);
            void Submit(AllyStrategy strategy)
            {
                if(!game.CanSubmitOrders)return;
                var command=new GameCommand{player=game.LocalPlayerSlot,target=ally,kind=CommandKind.SetAllyStrategy,index=(int)strategy};
                SubmitModalCommand(command,box,result=>
                {
                    if(result.accepted)ShowAllyStrategy(ally);
                    else status.text=result.reason;
                });
            }
            Button(box,"RUSH",new Rect(25,117,260,38),()=>Submit(AllyStrategy.Rush),
                "Depart with a smaller assembled force and send smaller reinforcements.",ready&&current!=AllyStrategy.Rush);
            Button(box,"TURTLE",new Rect(303,117,260,38),()=>Submit(AllyStrategy.Turtle),
                "Build home defenses and keep a larger guard before sending an army.",ready&&current!=AllyStrategy.Turtle);
            Button(box,"BALANCED STRATEGY",new Rect(581,117,260,38),()=>Submit(AllyStrategy.Balanced),
                "Resume the ally's usual muster and guard sizes.",current!=AllyStrategy.Balanced);
            Button(box,"BACK TO ALLY AID",new Rect(25,164,260,32),()=>ShowAllyAid(ally));
        }

        private void ShowAllyTrainingFocus(int ally)
        {
            if(!game.CanSubmitOrders||!CanOpenAllyAid(ally)||!CanAskAllyTactics(ally))return;
            var current=game.Simulation.GetAllyTrainingFocus(ally);
            var player=game.World.Players[ally];
            var box=Modal("ARMY FOCUS",284);
            Label(box,$"Player {ally+1} · {current}",new Rect(25,77,820,28),19);
            string instructions=player.age<2?"Army focus becomes available in Age II.":
                "The ally favors this branch when it can afford it and adapts to threats.";
            Label(box,instructions,new Rect(25,110,820,26),16,muted);
            var status=Label(box,"",new Rect(25,240,820,26),15,gold);
            void Submit(AllyTrainingFocus focus)
            {
                if(!game.CanSubmitOrders)return;
                var command=new GameCommand{player=game.LocalPlayerSlot,target=ally,kind=CommandKind.SetAllyTrainingFocus,index=(int)focus};
                SubmitModalCommand(command,box,result=>
                {
                    if(result.accepted)ShowAllyTrainingFocus(ally);
                    else status.text=result.reason;
                });
            }
            var branches=new[]{AllyTrainingFocus.Infantry,AllyTrainingFocus.Cavalry,AllyTrainingFocus.Artillery};
            for(int i=0;i<branches.Length;i++)
            {
                var branch=branches[i];
                Button(box,branch.ToString().ToUpperInvariant(),new Rect(25+278*i,147,260,38),()=>Submit(branch),
                    "Prioritize the branch through normal production.",player.age>=2&&branch!=current);
            }
            Button(box,"BACK TO ALLY AID",new Rect(25,194,260,38),()=>ShowAllyAid(ally));
            if(current!=AllyTrainingFocus.Balanced)
                Button(box,"BALANCED TRAINING",new Rect(303,194,260,38),()=>Submit(AllyTrainingFocus.Balanced));
        }

        private void ShowRecurringAllyAid(int ally)
        {
            if(!game.CanSubmitOrders||game.World.SharedTeamResources||!CanOpenAllyAid(ally)||!CanAskAllyTactics(ally))return;
            int player=game.LocalPlayerSlot;
            var current=game.Simulation.GetRecurringAllyAid(player,ally);
            var donor=game.World.Players[ally];
            var box=Modal("RECURRING AID",284);
            string text=current.HasValue?$"Player {ally+1} · {current.Value.resource} scheduled":
                $"Player {ally+1} · {game.Rules.Civ(donor.civilization).name}";
            Label(box,text,new Rect(25,77,820,28),19);
            int gross=MatchSimulation.RecurringAidAmount;
            int arrival=World.AllyAidArrival(gross,donor.age);
            string details=donor.age<2?"The ally can send recurring aid from Age II.":
                $"Checks once a minute · {gross} sent from surplus · {arrival} arrives at the ally's current age";
            Label(box,details,new Rect(25,110,820,26),16,muted);
            var status=Label(box,"",new Rect(25,240,820,26),15,gold);
            void Submit(CommandKind kind,ResourceKind resource=ResourceKind.None)
            {
                if(!game.CanSubmitOrders)return;
                SubmitModalCommand(new GameCommand{player=player,target=ally,kind=kind,index=(int)resource},box,result=>
                {
                    if(result.accepted)ShowRecurringAllyAid(ally);
                    else status.text=result.reason;
                });
            }
            var resources=new[]{ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin};
            for(int i=0;i<resources.Length;i++)
            {
                var resource=resources[i];
                string title="REPEAT "+resource.ToString().ToUpperInvariant();
                Button(box,title,new Rect(25+278*i,147,260,38),()=>Submit(CommandKind.StartRecurringAllyAid,resource),
                    "Send if the ally can spare it after protecting its own economy.",donor.age>=2&&current?.resource!=resource);
            }
            Button(box,"BACK TO ALLY AID",new Rect(25,194,260,38),()=>ShowAllyAid(ally));
            if(current.HasValue)
                Button(box,"CANCEL RECURRING AID",new Rect(303,194,260,38),()=>Submit(CommandKind.CancelRecurringAllyAid));
        }
    }
}
