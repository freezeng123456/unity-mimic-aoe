using UnityEngine;

namespace Frontier
{
    public partial class FrontierHud
    {
        private PoliticalPhase homePoliticalPhase071;
        private void ShowDisband071(bool fishing)
        {
            if(game.Controls.Selected.Count==0)return;
            var actors=new System.Collections.Generic.List<int>();
            foreach(int id in game.Controls.Selected)
            {
                var e=game.World.Get(id);
                if(World.CanDisbandUnit(e,game.LocalPlayerSlot)&&e.def.waterborne==fishing)actors.Add(id);
            }
            if(actors.Count==0)return;
            var box=Modal(fishing?"RETIRE FISHING BOATS":"DISBAND LAND UNITS",320);
            string consequence=fishing||game.World.IndependenceActive?"Their population is released. No resources are refunded.":
                "Their population is released. No resources or combat XP are refunded.\nUse a free population slot to resume settlers after civilian rebuilding.";
            string shipCount=actors.Count==1?"1 fishing boat":actors.Count+" fishing boats";
            Label(box,(fishing?"Retire "+shipCount+".":"Dismiss "+actors.Count+" selected land units permanently in this match.")+
                "\n"+consequence,new Rect(25,85,815,130),19);
            Button(box,fishing?(actors.Count==1?"RETIRE BOAT":"RETIRE "+actors.Count+" BOATS"):"DISBAND "+actors.Count+" UNITS",new Rect(25,235,397,60),
                ()=>SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Disband,actors=actors.ToArray()},box,
                    r=>{if(r.accepted){CloseModal();InvalidateActions();}}),"",game.CanSubmitOrders);
            Button(box,fishing?"KEEP BOATS":"KEEP UNITS",new Rect(443,235,397,60),CloseModal);
        }
        private void ShowPolishRevolutions(EntityState town)
        {
            var world=game.World;
            var player=world.Players[game.LocalPlayerSlot];
            if(player.politicalPhase!=PoliticalPhase.Empire)
            {
                var route=world.RevolutionDefinition(player.id);
                var chosen=Modal(route.name.ToUpperInvariant(),325);
                string committedAge=World.RevolutionAge(route)==4?"IV":"III";
                Label(chosen,route.description+"\n\nAge "+committedAge+" · Warsaw now offers this route's shipments.",
                    new Rect(25,85,815,140),18);
                Button(chosen,"CLOSE",new Rect(443,245,397,55),CloseModal);
                return;
            }
            bool industrial=player.age>=4;
            int age=industrial?4:3;
            var routes=System.Array.FindAll(world.Rules.revolutions,route=>route.civilization==player.civilization&&World.RevolutionAge(route)==age);
            float keepY=167+routes.Length*135;
            var box=Modal("CHOOSE A REVOLUTION",keepY+74);
            string description=industrial?
                "Remain in Age IV. Warsaw keeps its settlers. The Hungarian and American routes turn them into soldiers.":
                "Remain in Age III and keep your settlers. Advance one age to pursue an industrial revolution.";
            Label(box,description,new Rect(25,74,815,57),18);
            for(int index=0;index<routes.Length;index++)
            {
                var route=routes[index];
                var reason=world.RevolutionReason(player.id,town,route);
                float y=145+index*135;
                string reinforcements=route.retainSettlers?" · "+route.initialCount+" × "+world.Rules.Entity(route.unit).name:"";
                Label(box,route.name,new Rect(25,y,810,34),23,gold);
                Label(box,route.description+"\n"+route.cost+" · "+route.time+"s"+reinforcements+(reason==""?"":" · "+reason),
                    new Rect(25,y+37,560,82),16);
                Button(box,"JOIN "+route.name.ToUpperInvariant(),new Rect(606,y+36,230,62),()=>
                    SubmitModalCommand(new GameCommand{player=player.id,kind=CommandKind.Revolution,actors=new[]{town.id},
                        choice=route.id},box,result=>{if(result.accepted){CloseModal();InvalidateActions();}}),
                    reason,game.CanSubmitOrders&&reason=="");
            }
            Button(box,"KEEP PLAYING",new Rect(443,keepY,397,55),CloseModal);
        }

        private void ShowRevolution071(EntityState town)
        {
            if(game.World==null||town==null)return;
            var w=game.World;var p=w.Players[game.LocalPlayerSlot];var rule=w.RevolutionDefinition(p.id);if(rule==null)return;
            if(p.civilization==World.Poland&&(p.politicalPhase==PoliticalPhase.Empire||rule.retainSettlers))
            {
                ShowPolishRevolutions(town);
                return;
            }
            if(p.civilization==World.Mexico&&p.politicalPhase==PoliticalPhase.Empire)
            {ShowMexicanIndustrialRevolts(town);return;}
            if(rule.id==World.TexasRevolt){ShowTexasGovernment(town,rule);return;}
            if(rule.id==World.CaliforniaRevolt){ShowCaliforniaGovernment(town,rule);return;}
            bool brazil=rule.id==World.BrazilRevolution;
            var box=Modal(rule.name.ToUpperInvariant(),620);
            if(p.politicalPhase==PoliticalPhase.Empire)
            {
                int count=0;foreach(var e in w.Entities)if(e.Alive&&e.owner==p.id&&e.Worker&&!e.def.waterborne)count++;
                string change=brazil?
                    "Each land settler becomes a Voluntário da Pátria and calls one additional volunteer. The reinforcements arrive when housing and a town exit are available. Every completed town musters "+World.BrazilVolunteerBatch+" free volunteers every "+World.BrazilVolunteerSeconds+"s.":
                    "On completion, all living land settlers become revolutionary infantry, including sheltered and transported settlers. Health ratios, IDs and population remain intact.";
                Label(box,"AGE IV COMMITMENT\n"+rule.cost+" · "+rule.time+"s · "+count+" settlers currently eligible\n\n"+change+
                    " Age V is permanently closed.\n\nNew settler training closes when this order is accepted. Cancelling refunds the payment; losing the town center loses the investment. Old paid shipments and training still arrive.\n\nThe active deck changes. Soldiers can collect supply crates. Natural gathering, construction and repairs need settlers.",
                    new Rect(25,80,815,390),19);
                string reason=w.RevolutionReason(p.id,town);
                var first=w.WorkerDefinition(p.id);string restart=w.AutoRecruitSeconds(p.id)>0?"Automatic settlers resume after rebuilding.":"Then the first settler needs "+w.UnitCost(p.id,first)+" and a population slot.";
                Label(box,reason==""?"Civilian rebuilding: 400 F / 400 C, 60s.\n"+restart:reason,new Rect(25,475,815,55),18,gold);
                Button(box,"START REVOLUTION",new Rect(25,540,397,60),()=>SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Revolution,actors=new[]{town.id}},box,r=>{if(r.accepted){CloseModal();InvalidateActions();}}),reason,game.CanSubmitOrders&&reason=="");
            }
            else
            {
                var tech=game.Rules.Tech(World.CivilianRebuildingTechnology);string reason=w.ProductionReason(p.id,town,tech.id,true);
                string muster=brazil?" Town centers keep mustering volunteers after civilian rebuilding.":"";
                Label(box,"REVOLUTION COMPLETED · AGE IV\n\nThe opening deck and its card history are retained for already accepted deliveries. Your available Home City shipments now follow "+rule.name+".\n\nCivilian rebuilding restores your civilization's settler sources and existing worker technologies. Current revolutionaries remain soldiers; age V stays closed."+muster+"\n\n"+tech.cost+" · "+tech.time+"s\n"+(p.politicalPhase==PoliticalPhase.CivilianRebuilt?"Civilian government restored.":reason),new Rect(25,90,815,370),20);
                Button(box,"REBUILD CIVILIAN GOVERNMENT",new Rect(25,540,397,60),()=>SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Research,actors=new[]{town.id},item=tech.id},box,r=>{if(r.accepted){CloseModal();InvalidateActions();}}),reason,game.CanSubmitOrders&&reason=="");
            }
            Button(box,"KEEP PLAYING",new Rect(443,540,397,60),CloseModal);
        }
    }
}
