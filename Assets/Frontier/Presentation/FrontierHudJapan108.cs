using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private Text homeDestination108;
        private bool homeMeiji111,mobileRecruitmentMeiji111,ageChoicesMeiji111;
        private bool mobileRecruitmentBushido112,mobileRecruitmentOrdenanca,mobileRecruitmentRangers,mobileRecruitmentNizam;
        private float homeCrateMultiplier112,ageChoicesCrateMultiplier112;
        private int ageChoicesTrastamaraArrivals;
        private Transform mobileRecruitmentBox111,ageChoicesBox111;
        private int mobileRecruitmentProducer111;

        private void RefreshMeijiMenus111()
        {
            if(mobileRecruitmentBox111==null&&ageChoicesBox111==null||game.World==null||
                (uiPointer?.IsPressed??false)||(UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed??false))return;
            bool restored=game.World.HasMeijiRestoration(game.LocalPlayerSlot);
            if(mobileRecruitmentBox111!=null&&(mobileRecruitmentMeiji111!=restored||
                mobileRecruitmentBushido112!=game.World.Players[game.LocalPlayerSlot].technologies.Contains(World.BushidoPrinciples)||
                mobileRecruitmentOrdenanca!=game.World.HasPortugueseOrdenanca(game.LocalPlayerSlot)||
                mobileRecruitmentRangers!=game.World.CanTrainBritishRangers(game.LocalPlayerSlot)||
                mobileRecruitmentNizam!=game.World.HasNewOrderInfantry(game.LocalPlayerSlot)))
                ShowMobileRecruitment(game.World.Get(mobileRecruitmentProducer111));
            else if(ageChoicesBox111!=null&&(ageChoicesMeiji111!=restored||
                ageChoicesCrateMultiplier112!=game.World.ConsulateCrateMultiplier(game.LocalPlayerSlot)||
                ageChoicesTrastamaraArrivals!=game.World.SpanishTrastamaraQuote(game.LocalPlayerSlot,game.World.Players[game.LocalPlayerSlot].age+1)))
            {
                CloseModal();
                ShowAgeChoices();
            }
        }

        private static string InformersSummary108(World world,int player)
        {
            float active=world.InformersActiveRemaining(player),cooldown=world.InformersCooldownRemaining(player);
            if(active>0)return "Informers: enemy sight shared · "+Mathf.CeilToInt(active)+"s left";
            return cooldown>0?"Informers: "+Mathf.CeilToInt(cooldown)+"s cooldown":"Informers ready";
        }

        private static string LandShipmentDestination108(World world,int player)
        {
            var receiver=world.SpecialLandShipmentReceiver(player);
            string destination=receiver==null?"LAND SHIPMENTS · HOME":"LAND SHIPMENTS · "+receiver.def.name.ToUpperInvariant()+" #"+receiver.id;
            float bonus=world.ConsulateShipmentRate(player)-1;
            return bonus>0?destination+$"  ·  SHIPMENT SPEED +{bonus:P0}":destination;
        }

        private static string DaimyoSummary108(World world,EntityState daimyo)
        {
            string summary=$"Command aura: +{World.DaimyoAuraBonus:P0} attack within {World.DaimyoAuraRadius:0.#}";
            if(world.LandShipmentDaimyo(daimyo.owner)==daimyo)summary+="\nReceiving Edo land shipments";
            return summary;
        }

        private void AddInformersAction108(EntityState wonder,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            string reason=world.InformersReason(player,wonder);
            string tooltip="Share the enemy team's current vision with your allies for "+World.InformersDuration+
                "s. Cooldown: "+World.InformersCooldown+"s.";
            add("INFORMERS\n"+ShortCost(World.InformersCost),()=>{
                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.Informers,actors=new[]{wonder.id}});
                InvalidateActions();
            },tooltip+"\n"+reason,reason=="");
        }

        private void AddDaimyoActions108(EntityState daimyo,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            add("RECRUIT TROOPS",()=>ShowMobileRecruitment(daimyo),
                "Pay for Japanese infantry or cavalry. Recruits arrive next to the Daimyo.",world.IsDaimyo(daimyo));
            if(world.IndependenceActive)return;
            bool active=world.LandShipmentDaimyo(player)==daimyo;
            string reason=world.DaimyoShipmentReason(player,daimyo);
            string tooltip=active?"Return land shipments to your home settlement."
                :"Send Edo land troops and supply crates to this Daimyo. Naval shipments still arrive at a harbor.";
            add(active?"RESET LAND DROP-OFF":"RECEIVE LAND SHIPMENTS",()=>{
                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.SetShipmentReceiver,
                    actors=new[]{daimyo.id},index=active?0:1});
                InvalidateActions();
            },tooltip+"\n"+reason,active||reason=="");
        }

        // Recruitment rows keep the original localized label and button hit area.
        private EntityPortraitBinding AddRecruitmentPortrait(Button button,Rect art)
        {
            var fallback=DecisionGlyph(button.transform,art,BattleCommandIcon.Glyph.Group);
            var portrait=AddEntityPortrait(button.transform,art,fallback);
            Gilt((RectTransform)portrait.transform,true);
            return portrait;
        }

        private static void FitRecruitmentLabel(Text label,float left)
        {
            var bounds=((RectTransform)label.transform.parent).rect;
            Position(label.rectTransform,left,3,bounds.width-left-10,bounds.height-6);
            label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=15;
            label.verticalOverflow=VerticalWrapMode.Truncate;
        }

        private void ShowMobileRecruitment(EntityState producer)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            if(!game.CanSubmitOrders||producer==null||!producer.Alive||!producer.Complete||producer.owner!=player||producer.garrisonedIn!=0)
            {CloseModal();return;}
            var units=Array.FindAll(game.Rules.entities,unit=>world.EntityAvailable(player,unit)&&
                world.MinimumTrainingAge(player,unit,producer.def.id)!=int.MaxValue);
            int footer=135+((units.Length+1)/2)*113;
            var box=Modal(producer.def.name.ToUpperInvariant()+" · FIELD RECRUITMENT",footer+85);
            mobileRecruitmentBox111=box;mobileRecruitmentProducer111=producer.id;mobileRecruitmentMeiji111=world.HasMeijiRestoration(player);
            mobileRecruitmentBushido112=world.Players[player].technologies.Contains(World.BushidoPrinciples);
            mobileRecruitmentOrdenanca=world.HasPortugueseOrdenanca(player);
            mobileRecruitmentRangers=world.CanTrainBritishRangers(player);
            mobileRecruitmentNizam=world.HasNewOrderInfantry(player);
            string briefing=World.IsTrainingTransport(producer.def.id)
                ?"Stop beside a visible clear shore. Cancel recruitment to sail before the queue finishes."
                :producer.def.waterborne?"Recruits wait until the ship approaches a clear land shore."
                :"Paid recruits appear in open ground beside the Daimyo.";
            Label(box,briefing,new Rect(25,78,820,43),20,muted);
            var refreshRows=new List<Action<EntityState>>(units.Length);
            int row=0;
            foreach(var unit in units)
            {
                int age=world.MinimumTrainingAge(player,unit,producer.def.id);
                int fixedCount=world.TrainingBatchSize(player,unit.id);
                int count=fixedCount>1?fixedCount:batchTraining?world.TrainingBatchLimit(player,unit):1;
                string reason=world.ProductionReason(player,producer,unit.id,false,count);
                string Caption(string availability)=>
                    $"{unit.name} ×{count} · AGE {age}\n{ShortCost(world.UnitCost(player,unit)*count)} · {unit.population*count} POP\n{(availability==""?unit.description:availability)}";
                var button=Button(box,Caption(reason),new Rect(25+(row%2)*414,125+(row/2)*113,400,104),()=>{
                    SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.Train,actors=new[]{producer.id},
                        item=unit.id,count=count},box,_=>RefreshRows());
                },unit.description,reason=="");
                var label=button.GetComponentInChildren<FrontierInterfaceText>();
                var portrait=AddRecruitmentPortrait(button,new Rect(9,18,68,68));
                FitRecruitmentLabel(label,87);
                var output=world.TrainingOutputDefinition(player,unit,producer.def.id);
                BindEntityPortrait(portrait,output,player,button.interactable);
                refreshRows.Add(current=>
                {
                    string availability=world.ProductionReason(player,current,unit.id,false,count);
                    string caption=Caption(availability);
                    button.interactable=availability=="";
                    BindEntityPortrait(portrait,output,player,button.interactable);
                    button.name=caption;
                    label.text=caption;
                });
                row++;
            }
            if(Array.Exists(units,unit=>world.TrainingBatchSize(player,unit.id)==1&&world.TrainingBatchLimit(player,unit)>1))
                Button(box,batchTraining?"TRAIN: BATCH":"TRAIN: SINGLE",new Rect(25,footer,220,53),()=>{
                    batchTraining=!batchTraining;ShowMobileRecruitment(producer);
                },"Choose one unit or the allowed batch per order.");
            Button(box,"BACK TO FIELD",new Rect(634,footer,200,53),CloseModal);

            void RefreshRows()
            {
                var current=world.Get(producer.id);
                if(current==null||!current.Alive||current.owner!=player){CloseModal();return;}
                foreach(var refresh in refreshRows)refresh(current);
            }
        }
    }
}
