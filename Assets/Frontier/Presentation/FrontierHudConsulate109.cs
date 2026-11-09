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
        private Text consulateWallet109,consulateStatus109,consulateQueue109;
        private readonly List<(Button button,Text label,Func<string,string> caption,Func<string> reason)> consulateButtons109
            =new List<(Button,Text,Func<string,string>,Func<string>)>();

        private static string ShipmentEta109(World world,int player,ShipmentJob shipment)
        {
            var card=world.Rules.Card(shipment.card);
            float remaining=Mathf.Max(0,card.travel-shipment.elapsed)/world.ConsulateShipmentRate(player);
            return card.name+" "+(shipment.waiting!=""?shipment.waiting:remaining.ToString("0")+"s");
        }

        private static string ConsulateStatus109(World world,int player)
        {
            string active=World.GetConsulateRelation(world.ActiveConsulateRelation(player))?.name??"No active relation";
            var pending=World.GetConsulateRelation(world.PendingConsulateRelation(player));
            if(pending!=null)
                active+=" · Negotiating "+pending.name+" ("+Mathf.CeilToInt(world.ConsulateRelationSecondsRemaining(player))+"s)";
            return active;
        }

        private static string ConsulateSummary109(World world,EntityState site)=>
            ConsulateStatus109(world,site.owner)+$"\nExport {world.Players[site.owner].export:0.#} · {site.queue.Count} contingent order(s)";

        private void ShowConsulate109(int siteId)
        {
            var world=game.World;int player=game.LocalPlayerSlot;
            var site=world?.Get(siteId);
            if(!game.CanSubmitOrders||site==null||!site.Alive||!site.Complete||site.owner!=player||site.def.id!=World.Consulate)return;
            var active=World.GetConsulateRelation(world.ActiveConsulateRelation(player));
            int offers=active?.offers.Count??0,offerRows=Mathf.Max(1,(offers+1)/2);
            float footer=486+(offerRows-1)*96;
            var box=Modal("CONSULATE · DIPLOMATIC RELATIONS",footer+158);
            consulateBox109=box;consulateWorld109=world;consulateSite109=siteId;consulateMatch109=game.MatchId;
            consulateRelation109=active?.id??"";
            consulateWallet109=Label(box,"",new Rect(25,77,816,29),20,gold);
            Label(box,$"Gain {World.ConsulateExportPerGatheredResource:P0} Export from settler gathering, except crates. Toshogu can grant Export.",
                new Rect(25,107,815,29),16,muted);
            consulateStatus109=Label(box,"",new Rect(25,136,815,27),17);
            for(int i=0;i<World.ConsulateRelations.Count;i++)
            {
                var relation=World.ConsulateRelations[i];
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
                    ()=>world.ConsulateRecruitReason(player,site,offer.id));
            }
            consulateQueue109=Label(box,"",new Rect(25,footer,815,88),16,muted);
            Button(box,"BACK TO FIELD",new Rect(25,footer+95,815,48),CloseModal);
            RefreshConsulate109();

            void AddConsulateButton109(string title,Rect rect,CommandKind kind,string id,Func<string,string> caption,Func<string> reason)
            {
                var button=Button(box,title,rect,()=>{
                    var unavailable=reason();
                    if(unavailable!=""){game.Notify(unavailable);return;}
                    SubmitModalCommand(new GameCommand{player=player,kind=kind,actors=new[]{siteId},item=id},box,_=>{
                        InvalidateActions();RefreshConsulate109();
                    });
                },"",false);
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
            if(consulateRelation109!=relation&&!(uiPointer?.IsPressed??false)&&!(UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed??false))
            {ShowConsulate109(consulateSite109);return;}

            SetText(consulateWallet109,$"EXPORT  {world.Players[player].export:0.#}");
            SetText(consulateStatus109,ConsulateStatus109(world,player));
            var queue=new StringBuilder("CONTINGENTS IN PROGRESS");
            if(site.queue.Count==0)queue.Append("\nNo contingent orders.");
            for(int i=0;i<site.queue.Count;i++)
            {
                var job=site.queue[i];var offer=World.GetConsulateOffer(job.item);
                if(offer==null)continue;
                queue.Append(i%2==0?"\n":"    •    ");
                queue.Append(offer.name).Append(" ×").Append(job.count).Append(" · ");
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

        private void CloseConsulate109()
        {
            consulateBox109=null;consulateWorld109=null;consulateSite109=0;consulateMatch109=null;consulateRelation109=null;
            consulateWallet109=null;consulateStatus109=null;consulateQueue109=null;
            consulateButtons109.Clear();
        }
    }
}
