using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private Action deckSetupBack;

        internal bool BackFromDeckSetup()
        {
            if(deckSetupBack==null)return false;
            deckSetupBack();
            return true;
        }

        private bool CanConfigureDeck => game.InMenu && (!game.IsLan ||
            game.LanLobby?.started != true && LocalLobbySlot()?.ready != true);

        private Text DeckPlanLabel(Transform parent,string value,Rect bounds,int size,Color color,bool translate=true)
        {
            var label=Label(parent,value,bounds,size,color,translate);
            label.supportRichText=false;
            label.verticalOverflow=VerticalWrapMode.Truncate;
            return label;
        }

        private void ShowSavedDecks(int editorPage,bool fromMenu)
        {
            if(!CanConfigureDeck){ShowMenu();return;}
            string civilization=game.PlayerCivilization;
            var plans=game.SavedDecks.ForCivilization(civilization);
            string selectedName=game.SelectedSavedDeckName;
            string invalid=DeckLibrary.Validate(game.Rules,civilization,game.SelectedDeck);
            void Back()
            {
                if(fromMenu||!CanConfigureDeck)ShowMenu();
                else ShowDeckEditor(editorPage);
            }

            var box=Modal("SAVED DECKS",713,Back);
            deckSetupBack=Back;
            string civilizationName=game.Rules.Civ(civilization).name;
            string draft=string.IsNullOrEmpty(selectedName)?FrontierLocale.Translate(interfaceLanguage,"Current draft"):
                FrontierLocale.Translate(interfaceLanguage,"Selected: ")+selectedName;
            string saved=FrontierLocale.Translate(interfaceLanguage,civilizationName+" · "+plans.Count+"/"+SavedDeckLibrary.CapacityPerCivilization+" saved");
            string cards=FrontierLocale.Translate(interfaceLanguage,game.SelectedDeck.Count+"/"+game.Rules.deckCapacity+" cards");
            DeckPlanLabel(box,saved+" · "+draft+" · "+cards,new Rect(25,71,815,27),18,muted,translate:false);
            DeckPlanLabel(box,"USE selects a deck for the next match. Editing cards changes the draft until you save.",
                new Rect(25,104,815,26),17,muted);

            string initialMessage=invalid;
            if(initialMessage==""&&plans.Count>=SavedDeckLibrary.CapacityPerCivilization)
                initialMessage="Library full. Replace or delete a deck to make room.";
            if(initialMessage=="")initialMessage=game.SavedDecks.LoadError??"";
            var error=DeckPlanLabel(box,initialMessage,new Rect(25,568,815,72),17,gold);
            if(plans.Count==0)
            {
                Insignia(box,new Rect(363,156,144,144),game.PlayerCivilization);
                var empty=DeckPlanLabel(box,"No saved decks for "+civilizationName+".",new Rect(25,317,815,40),20,muted);
                empty.alignment=TextAnchor.MiddleCenter;
            }
            for(int i=0;i<plans.Count;i++)
            {
                var plan=plans[i];
                bool selected=string.Equals(plan.Name,selectedName,StringComparison.Ordinal);
                var row=Panel(box,"Saved deck row "+plan.Name,new Rect(25,140+i*54,815,46),panelColor);
                DeckPlanLabel(row,plan.Name,new Rect(12,10,340,26),19,selected?gold:ink,translate:false);
                DeckPlanLabel(row,plan.Cards.Count+" cards",new Rect(365,12,90,23),15,muted);
                Button(row,selected?"SELECTED":"USE",new Rect(470,4,105,38),()=>
                {
                    if(!CanConfigureDeck){ShowMenu();return;}
                    if(game.TryUseSavedDeck(plan,out string reason))ShowSavedDecks(editorPage,fromMenu);
                    else error.text=reason;
                },"Copy this saved deck into the draft for your next match.",!selected);
                Button(row,"REPLACE",new Rect(588,4,105,38),()=>ConfirmSavedDeckChange(plan,true,editorPage,fromMenu),
                    "Replace this saved deck with the current draft.",invalid==""&&!selected);
                Button(row,"DELETE",new Rect(706,4,105,38),()=>ConfirmSavedDeckChange(plan,false,editorPage,fromMenu),
                    "Remove this deck from the library.");
            }

            DeckPlanLabel(box,"SAVE CURRENT DRAFT AS",new Rect(25,478,815,23),15,gold);
            var name=EditorInput069(box,"Deck name","",new Rect(25,508,515,47),SavedDeckLibrary.MaxNameLength);
            name.GetComponent<Image>().color=panelColor;
            name.placeholder=DeckPlanLabel(name.transform,"Deck name",new Rect(9,9,497,29),17,muted);
            Button(box,"SAVE AS NEW",new Rect(560,508,280,47),()=>
            {
                if(!CanConfigureDeck){ShowMenu();return;}
                if(game.SavedDecks.TrySave(civilization,name.text,game.SelectedDeck,false,out string reason))
                    ShowSavedDecks(editorPage,fromMenu);
                else error.text=reason;
            },"Save a separate named copy of the draft.",invalid==""&&plans.Count<SavedDeckLibrary.CapacityPerCivilization);
            Button(box,"BACK",new Rect(25,641,220,48),Back);
        }

        private void ConfirmSavedDeckChange(SavedDeckPlan plan,bool replace,int editorPage,bool fromMenu)
        {
            if(!CanConfigureDeck){ShowMenu();return;}
            string civilization=game.PlayerCivilization;
            void Back()=>ShowSavedDecks(editorPage,fromMenu);
            var box=Modal(replace?"REPLACE SAVED DECK":"DELETE SAVED DECK",364,Back);
            deckSetupBack=Back;
            DeckPlanLabel(box,plan.Name,new Rect(25,82,815,37),24,gold,translate:false);
            string detail=replace?"Replace its cards with the current draft?":
                "Remove this deck from the library? The current draft will keep its cards.";
            DeckPlanLabel(box,detail,new Rect(25,137,815,62),19,ink);
            var error=DeckPlanLabel(box,"",new Rect(25,212,815,57),17,gold);
            Button(box,"CANCEL",new Rect(25,282,395,56),Back);
            Button(box,replace?"CONFIRM REPLACE":"CONFIRM DELETE",new Rect(445,282,395,56),()=>
            {
                if(!CanConfigureDeck){ShowMenu();return;}
                string reason;
                bool success=replace?game.SavedDecks.TrySave(civilization,plan.Name,game.SelectedDeck,true,out reason):
                    game.SavedDecks.TryDelete(civilization,plan.Name,out reason);
                if(success)Back();
                else error.text=reason;
            });
        }
    }
}
