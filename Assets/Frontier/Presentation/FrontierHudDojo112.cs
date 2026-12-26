using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private Transform dojoBox112;
        private World dojoWorld112;
        private int dojoSite112;
        private Text dojoStatus112,dojoToggleCaption112;
        private Button dojoToggle112;
        private readonly List<(Button button,Text label,string unit,int count,float seconds,EntityPortraitBinding portrait)> dojoButtons112=new();

        private static string DojoSummary112(World world,EntityState site)
        {
            var job=World.DojoDrillJob(site);
            if(job==null)return "Choose a drill to begin automatic recruitment.";
            var output=world.MeijiOutputDefinition(site.owner,world.Rules.Entity(job.item));
            int population=(output?.population??0)*job.count;
            string summary=$"{output?.name??job.item} ×{job.count} · {population} POP";
            if(World.DojoPaused(site))return summary+$"\nPAUSED · {job.elapsed:0.#}/{job.duration:0.#}s";
            if(job.elapsed<job.duration)return summary+$"\nDrilling · {Mathf.CeilToInt(job.duration-job.elapsed)}s until the next batch";
            var player=world.Players[site.owner];
            int room=Math.Min(player.populationCap,world.Rules.populationLimit)-player.usedPopulation-player.reservedPopulation;
            return summary+(room<population?"\nWaiting for housing":"\nWaiting for a clear exit");
        }

        private void AddDojoActions112(EntityState site,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            string reason=world.DojoModeReason(player,site,"");
            add("DOJO DRILLS",()=>ShowDojo112(site.id),"Choose an infantry or cavalry batch to train automatically.",game.CanSubmitOrders);
            add(World.DojoPaused(site)?"RESUME DRILL":"PAUSE DRILL",()=>{
                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.DojoMode,actors=new[]{site.id},item=""});
                InvalidateActions();
            },"Pause or resume the selected drill while keeping progress. "+reason,reason=="");
        }

        private void ShowDojo112(int siteId)
        {
            var world=game.World;
            var site=world?.Get(siteId);
            int player=game.LocalPlayerSlot;
            if(!game.CanSubmitOrders||site==null||!site.Alive||!site.Complete||site.owner!=player||site.def.id!=World.Dojo)return;
            var box=Modal("DOJO · AUTOMATIC DRILLS",560);
            dojoBox112=box;dojoWorld112=world;dojoSite112=siteId;
            Label(box,"Batches cost no additional resources. The full group needs housing and a clear exit when the drill finishes.",
                new Rect(25,76,815,45),18,muted);
            dojoStatus112=Label(box,"",new Rect(25,125,815,64),19,gold);
            int i=0;
            foreach(var drill in World.DojoDrills)
            {
                string unit=drill.unit;
                var button=Button(box,unit,new Rect(25+(i%2)*414,200+(i/2)*86,400,77),()=>Choose(unit),"",false);
                var label=button.GetComponentInChildren<Text>();
                var portrait=AddRecruitmentPortrait(button,new Rect(9,8,61,61));
                FitRecruitmentLabel(label,80);
                dojoButtons112.Add((button,label,unit,drill.count,drill.seconds,portrait));
                i++;
            }
            dojoToggle112=Button(box,"PAUSE DRILL",new Rect(25,482,397,53),()=>Choose(""),"Pause or resume the selected drill while keeping progress.",false);
            dojoToggleCaption112=dojoToggle112.GetComponentInChildren<Text>();
            Button(box,"BACK TO FIELD",new Rect(443,482,397,53),CloseModal);
            RefreshDojo112();

            void Choose(string unit)
            {
                string unavailable=world.DojoModeReason(player,site,unit);
                if(unavailable!=""){game.Notify(unavailable);return;}
                SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.DojoMode,actors=new[]{siteId},item=unit},box,_=>{
                    InvalidateActions();RefreshDojo112();
                });
            }
        }

        private void RefreshDojo112()
        {
            if(dojoBox112==null)return;
            var world=game.World;
            var site=world?.Get(dojoSite112);
            int player=game.LocalPlayerSlot;
            if(!ReferenceEquals(world,dojoWorld112)||site==null||!site.Alive||!site.Complete||site.owner!=player||site.def.id!=World.Dojo)
            {CloseModal();return;}
            string summary=DojoSummary112(world,site);
            if(dojoStatus112.text!=summary)dojoStatus112.text=summary;
            string toggle=World.DojoPaused(site)?"RESUME DRILL":"PAUSE DRILL";
            if(dojoToggleCaption112.text!=toggle)dojoToggleCaption112.text=toggle;
            dojoToggle112.interactable=game.CanSubmitOrders&&world.DojoModeReason(player,site,"")=="";
            var current=World.DojoDrillJob(site);
            foreach(var option in dojoButtons112)
            {
                var output=world.MeijiOutputDefinition(player,world.Rules.Entity(option.unit));
                if(output==null){option.button.interactable=false;continue;}
                bool active=current?.item==option.unit;
                string reason=world.DojoModeReason(player,site,option.unit);
                string title=(active?"[SELECTED] ":"")+output.name.ToUpperInvariant()+$" ×{option.count}\n{option.seconds:0}s · {output.population*option.count} POP";
                if(reason!="")title+="\n"+reason;
                option.button.interactable=game.CanSubmitOrders&&reason=="";
                BindEntityPortrait(option.portrait,output,player,option.button.interactable);
                if(option.label.text!=title)option.label.text=title;
                var hover=option.button.GetComponent<FrontierHover>();
                if(hover!=null)hover.SetMessage(title+(active?"\nReselecting keeps progress.":"\nChanging drills starts a new batch."));
            }
        }

        private void CloseDojo112()
        {
            dojoBox112=null;dojoWorld112=null;dojoSite112=0;dojoStatus112=null;
            dojoToggle112=null;dojoToggleCaption112=null;dojoButtons112.Clear();
        }
    }
}
