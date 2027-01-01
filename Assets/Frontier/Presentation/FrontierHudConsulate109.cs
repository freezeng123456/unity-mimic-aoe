using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private Transform consulateBox109;
        private World consulateWorld109;
        private int consulateSite109;
        private string consulateMatch109,consulateRelation109;
        private bool consulateMeiji111;
        private Text consulateWallet109,consulateStatus109,consulateQueue109;
        private readonly List<(Button button,Text label,Func<string,string> caption,Func<string> reason)> consulateButtons109
            =new List<(Button,Text,Func<string,string>,Func<string>)>();

        private static string ShipmentEta109(World world,int player,ShipmentJob shipment,string separator=" ")
        {
            var card=world.Rules.Card(shipment.card);
            var original=world.Rules.Entity(card.unit);
            var output=world.ShipmentUnit(player,card);
            string name=output!=original&&output!=null?output.name+" ×"+card.count:world.ShipmentName(player,card);
            if(shipment.quotedUnits>0)name+=" ×"+shipment.quotedUnits;
            if(shipment.berberaFishingBoat)name+=" + Fishing Boat";
            if(world.IsShipmentBlockaded(player))return name+separator+World.BlockadeShipmentReason;
            float remaining=Mathf.Max(0,card.travel-shipment.elapsed)/world.ShipmentTravelRate(player);
            return name+separator+(shipment.waiting!=""?shipment.waiting:remaining.ToString("0")+"s");
        }

        private static string ConsulateStatus109(World world,int player)
        {
            if(world.HasMeijiRestoration(player))
                return world.Players[player].technologies.Contains("meiji_imperial_army")?"Imperial Meiji Army · +10% base attack and health":"Meiji Restoration complete";
            string active=World.GetConsulateRelation(world.ActiveConsulateRelation(player))?.name??"No active relation";
            var pending=World.GetConsulateRelation(world.PendingConsulateRelation(player));
            if(pending!=null)
                active+=" · Negotiating "+pending.name+" ("+Mathf.CeilToInt(world.ConsulateRelationSecondsRemaining(player))+"s)";
            return active;
        }

        private static string ConsulateSummary109(World world,EntityState site)=>
            ConsulateStatus109(world,site.owner)+$"\nExport {world.Players[site.owner].export:0.#} · {site.queue.Count} queued order(s)";

        private void ShowConsulate109(int siteId)
        {
            var world=game.World;int player=game.LocalPlayerSlot;
            var site=world?.Get(siteId);
            if(!game.CanSubmitOrders||site==null||!site.Alive||!site.Complete||site.owner!=player||site.def.id!=World.Consulate)return;
            var active=World.GetConsulateRelation(world.ActiveConsulateRelation(player));
            bool restored=world.HasMeijiRestoration(player);
            bool japanese=world.Players[player].civilization==World.Japanese;
            int offers=active?.offers.Count??0,offerRows=Mathf.Max(1,(offers+1)/2);
            var research=new List<ConsulateResearchOrderDef>();
            if(active!=null)foreach(var order in World.ConsulateResearchOrders)
                if(order.relation==active.id)research.Add(order);
            int researchRows=(research.Count+1)/2;
            float researchTop=387+offerRows*96;
            float footer=restored?390:588+(offerRows-1)*96+(researchRows>0?30+researchRows*95:0);
            var box=Modal(restored?"CONSULATE · MEIJI GOVERNMENT":"CONSULATE · DIPLOMATIC RELATIONS",footer+158);
            consulateBox109=box;consulateWorld109=world;consulateSite109=siteId;consulateMatch109=game.MatchId;
            consulateRelation109=active?.id??"";consulateMeiji111=restored;
            consulateWallet109=Label(box,"",new Rect(25,77,816,29),20,gold);
            Label(box,restored?$"+{World.MeijiExportPerSecond:0.#} Export per second. Experience earned is reduced by half.":
                !japanese?"Settlers earn Export when gathering food, wood or coin. Crates do not count.":
                $"Gain {World.ConsulateExportPerGatheredResource:P0} Export from settler gathering, except crates. Toshogu can grant Export.",
                new Rect(25,107,815,29),16,muted);
            consulateStatus109=Label(box,"",new Rect(25,136,815,27),17);
            if(restored)
            {
                Label(box,"Recruit modern infantry at Barracks and cavalry at Stables. Existing Castle artillery and ships remain available.",
                    new Rect(25,170,815,59),18,muted);
                var gatling=World.MeijiGatlingOffer;
                AddConsulateButton109("ORDER: "+gatling.name,new Rect(25,241,400,106),CommandKind.ConsulateRecruit,gatling.id,reason=>
                    $"{gatling.name} ×{gatling.count} · AGE {gatling.age}\n{gatling.exportCost:0} Export · {gatling.seconds:0}s\n"+
                    (reason==""?"Rapid-fire anti-infantry artillery.":reason),()=>world.ConsulateRecruitReason(player,site,gatling.id));
                AddConsulateButton109("IMPERIAL MEIJI ARMY",new Rect(439,241,400,106),CommandKind.ConsulateRecruit,"meiji_imperial_army",reason=>
                    "IMPERIAL MEIJI ARMY · AGE V\n"+
                    $"{World.MeijiImperialCost:0} Export · {World.MeijiImperialSeconds:0}s\n"+
                    (reason==""?"Modern troops gain +10% attack and health.":reason),()=>world.MeijiImperialReason(player,site));
            }
            else
            {
                var relations=World.RelationsFor(world.Players[player].civilization);
                for(int i=0;i<relations.Count;i++)
                {
                    var relation=relations[i];
                    AddConsulateButton109("RELATION: "+relation.name,new Rect(25+(i%2)*414,173+(i/2)*85,400,77),
                        CommandKind.ConsulateRelation,relation.id,reason=>
                        {
                            bool current=world.ActiveConsulateRelation(player)==relation.id;
                            bool pending=world.PendingConsulateRelation(player)==relation.id;
                            string heading=(current?"[ACTIVE] ":pending?"[NEGOTIATING] ":"")+relation.name.ToUpperInvariant();
                            string price=current?"Providing the benefit above":pending?"Relation change underway":
                                $"{world.ConsulateRelationCost(player):0} Export · {World.ConsulateNegotiationSeconds:0}s";
                            return heading+"\n"+relation.description+"\n"+price+(reason==""||current||pending?"":" · "+reason);
                        },()=>world.ConsulateRelationReason(player,site,relation.id));
                }
                Label(box,"CONTINGENTS",new Rect(25,348,815,30),20,gold);
                if(active==null)
                    Label(box,"Establish a relation to unlock its contingent offers.",new Rect(25,395,815,55),18,muted);
                else for(int i=0;i<offers;i++)
                {
                    var offer=active.offers[i];var unit=world.Rules.Entity(offer.unit);
                    AddConsulateButton109("ORDER: "+offer.name,new Rect(25+(i%2)*414,387+(i/2)*96,400,89),
                        CommandKind.ConsulateRecruit,offer.id,reason=>
                            $"{offer.name} ×{offer.count} · AGE {offer.age}\n{offer.exportCost:0} Export · {offer.seconds:0}s · {(unit?.population??0)*offer.count} POP\n"+(reason==""?unit?.description:reason),
                        ()=>world.ConsulateRecruitReason(player,site,offer.id),unit);
                }
                if(researchRows>0)
                {
                    Label(box,"RELATION RESEARCH",new Rect(25,researchTop,815,25),19,gold);
                    for(int i=0;i<research.Count;i++)
                    {
                        var order=research[i];
                        AddConsulateButton109("RESEARCH: "+order.name,new Rect(25+(i%2)*414,researchTop+29+(i/2)*95,400,89),
                            CommandKind.ConsulateRecruit,order.id,reason=>
                                $"{order.name} · AGE {order.age}\n{order.exportCost:0} Export · {order.seconds:0}s\n"+(reason==""?order.description:reason),
                            ()=>world.ConsulateResearchReason(player,site,order.id));
                    }
                }
                if(!japanese)
                {
                    void Policy(bool foreign)
                    {
                        bool Current()=>world.Players[player].intensiveExport==foreign;
                        AddConsulateButton109(foreign?"EXPORT PRIORITY":"DOMESTIC PRIORITY",
                            new Rect(foreign?439:25,footer-102,400,88),CommandKind.ExportPolicy,foreign?"foreign":"domestic",
                            reason=>(Current()?"[ACTIVE] ":"")+(foreign?"Export priority":"Domestic priority")+"\n"+
                                (foreign?"10 Export per 100 gathered · gathering −8%":"5 Export per 100 gathered · normal speed"),
                            ()=>Current()?"Already active":world.ExportPolicyReason(player,site));
                    }
                    Policy(false);Policy(true);
                }
                else AddConsulateButton109("MEIJI RESTORATION",new Rect(25,footer-102,814,91),CommandKind.ConsulateRecruit,"meiji_restoration",reason=>
                    $"MEIJI RESTORATION · AGE IV · {World.MeijiRestorationCost:0} Export · {World.MeijiRestorationSeconds:0}s\n"+
                    "Permanently modernize troops. End diplomacy and Daimyo retraining. Gain passive Export and halve XP earned."+
                    (reason==""?"":"\n"+reason),()=>world.MeijiRestorationReason(player,site));
            }
            consulateQueue109=Label(box,"",new Rect(25,footer,815,88),16,muted);
            Button(box,"BACK TO FIELD",new Rect(25,footer+95,815,48),CloseModal);
            RefreshConsulate109();

            void AddConsulateButton109(string title,Rect rect,CommandKind kind,string id,Func<string,string> caption,Func<string> reason,EntityDef unit=null)
            {
                var button=Button(box,title,rect,()=>{
                    var unavailable=reason();
                    if(unavailable!=""){game.Notify(unavailable);return;}
                    SubmitModalCommand(new GameCommand{player=player,kind=kind,actors=new[]{siteId},item=id},box,_=>{
                        InvalidateActions();RefreshConsulate109();
                    });
                },"",false);
                AddRecruitmentPortrait(button,rect,unit);
                consulateButtons109.Add((button,button.GetComponentInChildren<Text>(),caption,reason));
            }
        }

        private void RefreshConsulate109()
        {
            if(consulateBox109==null)return;
            var world=game.World;var site=world?.Get(consulateSite109);int player=game.LocalPlayerSlot;
            if(!ReferenceEquals(world,consulateWorld109)||game.MatchId!=consulateMatch109||
                site==null||!site.Alive||!site.Complete||site.owner!=player)
            {CloseModal();return;}
            string relation=world.ActiveConsulateRelation(player);
            if((consulateRelation109!=relation||consulateMeiji111!=world.HasMeijiRestoration(player))&&
                !(uiPointer?.IsPressed??false)&&!(UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed??false))
            {ShowConsulate109(consulateSite109);return;}

            SetText(consulateWallet109,$"EXPORT  {world.Players[player].export:0.#}");
            SetText(consulateStatus109,ConsulateStatus109(world,player));
            var queue=new StringBuilder("ORDERS IN PROGRESS");
            if(site.queue.Count==0)queue.Append("\nNo active orders.");
            for(int i=0;i<site.queue.Count;i++)
            {
                var job=site.queue[i];string name=ConsulateJobName111(world,job);
                if(name==null)continue;
                queue.Append(i%2==0?"\n":"    •    ");
                queue.Append(name);
                if(job.count>1)queue.Append(" ×").Append(job.count);
                queue.Append(" · ");
                if(i>0)queue.Append("queued");
                else if(job.elapsed<job.duration)queue.Append(Mathf.CeilToInt(job.duration-job.elapsed)).Append("s");
                else queue.Append(site.status);
            }
            SetText(consulateQueue109,queue.ToString());
            foreach(var binding in consulateButtons109)
            {
                string reason=binding.reason();
                binding.button.interactable=game.CanSubmitOrders&&reason=="";
                string caption=binding.caption(reason);
                SetText(binding.label,caption);
                var hover=binding.button.GetComponent<FrontierHover>();
                if(hover!=null)hover.SetMessage(caption);
            }

            void SetText(Text label,string value){if(label.text!=value)label.text=value;}
        }

        private static string ConsulateJobName111(World world,ProductionJob job)
        {
            if(job.kind==World.MeijiRestorationJob||job.kind==World.MeijiImperialJob)return world.Rules.Tech(job.item)?.name;
            if(job.kind==World.ConsulateResearchJob)return World.GetConsulateResearchOrder(job.item)?.name;
            if(job.item==World.MeijiGatlingOffer.id)return World.MeijiGatlingOffer.name;
            return job.kind==World.ConsulateContingentJob?World.GetConsulateOffer(job.item)?.name:null;
        }

        private void CloseConsulate109()
        {
            consulateBox109=null;consulateWorld109=null;consulateSite109=0;consulateMatch109=null;consulateRelation109=null;
            consulateWallet109=null;consulateStatus109=null;consulateQueue109=null;
            consulateButtons109.Clear();
        }
    }
}
