using System;
using System.Linq;
using UnityEngine;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private bool HasRevolutionDeckPreview()
        {
            string civilization=game.PlayerCivilization;
            return Array.Exists(game.Rules.revolutions,route=>route.civilization==civilization)||
                civilization==World.Mexico&&game.Rules.regionalRevolts.Length>0;
        }

        private void ShowRevolutionDecks(int editorPage)
        {
            if(!CanConfigureDeck){ShowMenu();return;}
            string civilization=game.PlayerCivilization;
            var permanent=Array.FindAll(game.Rules.revolutions,route=>route.civilization==civilization);
            var regional=civilization==World.Mexico?game.Rules.regionalRevolts:Array.Empty<RegionalRevoltDef>();
            int rows=(permanent.Length+regional.Length+1)/2;
            float footer=105+rows*69;
            void Back()=>ShowDeckEditor(editorPage);
            var box=Modal("REVOLUTION DECKS",footer+75,Back);
            deckSetupBack=Back;

            int slot=0;
            foreach(var route in permanent.OrderBy(World.RevolutionAge).ThenBy(route=>route.name,StringComparer.Ordinal))
                Add(route.name,World.RevolutionAge(route),route.cost,route.description,route.cards,false);
            foreach(var route in regional.OrderBy(route=>route.age).ThenBy(route=>route.name,StringComparer.Ordinal))
                Add(route.name,route.age,route.cost,route.description,route.cards,true);
            Button(box,"BACK TO DECK",new Rect(25,footer,243,52),Back);

            void Add(string name,int age,Cost cost,string description,string[] cards,bool reversible)
            {
                string side=reversible?"Regional revolt":"Permanent revolution";
                Button(box,name.ToUpperInvariant()+" · AGE "+age+"\n"+side,new Rect(25+slot%2*414,83+slot/2*69,400,60),
                    ()=>ShowRevolutionDeck(editorPage,name,age,cost,description,cards,reversible),description);
                slot++;
            }
        }

        private void ShowRevolutionDeck(int editorPage,string name,int age,Cost cost,string description,string[] ids,bool reversible)
        {
            if(!CanConfigureDeck){ShowMenu();return;}
            var cards=ids.Select(game.Rules.Card).Where(card=>card!=null).OrderBy(card=>card.age)
                .ThenBy(card=>card.name,StringComparer.Ordinal).ToArray();
            float footer=156+(cards.Length+1)/2*105;
            void Back()=>ShowRevolutionDecks(editorPage);
            var box=Modal(name.ToUpperInvariant()+" · REVOLUTION DECK",footer+73,Back);
            deckSetupBack=Back;
            DeckPlanLabel(box,"AGE "+age+" · "+ShortCost(cost)+" · "+(reversible?"Regional revolt":"Permanent revolution"),
                new Rect(25,73,815,24),18,gold);
            DeckPlanLabel(box,description,new Rect(25,101,815,49),16,muted);
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                var bounds=new Rect(25+i%2*414,156+i/2*105,400,94);
                var plate=Panel(box,"Preview "+card.id,bounds,new Color(.15f,.13f,.09f,.95f));
                DeckPlanLabel(plate,card.name,new Rect(13,10,374,24),17,gold);
                DeckPlanLabel(plate,CardSummary(card),new Rect(13,39,374,43),14,ink);
                var hover=plate.gameObject.AddComponent<FrontierHover>();
                hover.hud=this;
                hover.message=card.name+" · AGE "+card.age+"\n"+card.description+
                    "\n"+(card.repeatable?"Repeatable":"One shipment")+" · "+card.travel.ToString("0")+"s"+ShipmentPriceSuffix(card);
            }
            Button(box,"BACK TO REVOLUTIONS",new Rect(25,footer,243,52),Back);
        }
    }
}
