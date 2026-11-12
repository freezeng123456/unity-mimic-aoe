using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private sealed class HomeCityCardVisual131
        {
            public Button button;
            public Text state;
            public Image stateBand;
            public Outline border;
            public EntityPortraitBinding portrait;
            public EntityDef unit;
            public int portraitAge=-1;
            public bool portraitAvailable;
        }

        private readonly List<HomeCityCardVisual131> homeCardVisuals131=new List<HomeCityCardVisual131>();
        private bool homeBritishRangers;
        private static readonly Color HomeReady131=new Color(.72f,.81f,.46f);
        private static readonly Color HomeTransit131=new Color(.47f,.75f,.84f);

        private void AddHomeCityCard131(Transform box,CardDef card,int index,int rows)
        {
            float height=Mathf.Min(86,(454-(rows-1)*6)/(float)rows);
            float y=145+(index/5)*(height+6);
            string reason=game.World.ShipmentReason(game.ObserverPlayer,card.id);
            string name=game.World.ShipmentName(game.ObserverPlayer,card);
            var button=Button(box,name.ToUpperInvariant()+"  ·  AGE "+card.age+"\n"+HomeCityCardSummary(card),
                new Rect(25+(index%5)*166,y,157,height),
                ()=>SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Ship,item=card.id},box,r=>ShowHomeCityPage(0)),
                HomeCityCardTooltip131(card,reason),game.CanSubmitOrders&&reason=="");
            // Keep the semantic button name for automation; the face uses concise labels.
            button.GetComponentInChildren<Text>().enabled=false;
            button.image.color=new Color(.18f,.20f,.17f);
            var border=button.gameObject.AddComponent<Outline>();border.effectDistance=new Vector2(1,-1);
            border.useGraphicAlpha=false;
            var age=Panel(button.transform,"Shipment age",new Rect(6,5,26,21),new Color(.34f,.29f,.17f));
            age.GetComponent<Image>().raycastTarget=false;
            var ageText=Label(age,HomeCityAge131(card.age),new Rect(0,0,26,21),13,gold);ageText.alignment=TextAnchor.MiddleCenter;
            var title=Label(button.transform,name,new Rect(38,4,113,29),12,ink);
            title.alignment=TextAnchor.MiddleLeft;title.resizeTextForBestFit=true;title.resizeTextMinSize=10;title.resizeTextMaxSize=12;
            title.verticalOverflow=VerticalWrapMode.Truncate;
            float bodyHeight=height-48;
            var original=game.Rules.Entity(card.unit);
            var unit=game.World.ModernizedOutputDefinition(game.ObserverPlayer,original);
            var visual=new HomeCityCardVisual131{button=button,border=border,unit=unit};
            if(unit!=null)
            {
                var fallback=Rect(button.transform,"Shipment unit",new Rect(13,34,31,31)).gameObject.AddComponent<BattleCommandIcon>();
                fallback.Symbol=CommandSymbol(unit.name+"\n");fallback.color=gold;fallback.raycastTarget=false;
                visual.portrait=AddEntityPortrait(button.transform,new Rect(3,27,55,Mathf.Max(31,bodyHeight+6)),fallback);
            }
            else AddHomeCityCardSymbol131(button.transform,card);
            var effect=Label(button.transform,HomeCityCardEffect131(card,unit),new Rect(60,33,91,Mathf.Max(22,bodyHeight)),12,gold);
            effect.alignment=TextAnchor.MiddleLeft;effect.resizeTextForBestFit=true;effect.resizeTextMinSize=10;effect.resizeTextMaxSize=12;
            effect.verticalOverflow=VerticalWrapMode.Truncate;
            var band=Panel(button.transform,"Shipment state",new Rect(1,height-16,155,15),new Color(.11f,.14f,.12f));
            visual.stateBand=band.GetComponent<Image>();visual.stateBand.raycastTarget=false;
            visual.state=Label(band,"",new Rect(4,0,147,15),10,muted);visual.state.alignment=TextAnchor.MiddleCenter;
            visual.state.verticalOverflow=VerticalWrapMode.Truncate;
            homeButtons.Add(button);homeCards.Add(card);homeReasons.Add(reason);homeCardVisuals131.Add(visual);
            RefreshHomeCityCard131(index,card,reason);
        }

        private static string HomeCityAge131(int age)=>age switch{1=>"I",2=>"II",3=>"III",4=>"IV",5=>"V",_=>age.ToString()};

        private string HomeCityCardEffect131(CardDef card,EntityDef unit)
        {
            if(unit!=null)return "×"+card.count+" "+unit.name;
            var tech=game.Rules.Tech(card.tech);
            if(tech!=null)
            {
                string effect=TechSummary(tech,homeBritishRangers);
                if(string.IsNullOrEmpty(effect))effect=tech.description;
                return effect;
            }
            return ShortCost(card.crates*homeCrateMultiplier112);
        }

        private void AddHomeCityCardSymbol131(Transform parent,CardDef card)
        {
            var tech=game.Rules.Tech(card.tech);
            if(tech==null)
            {
                var crates=card.crates;
                var symbol=Rect(parent,"Shipment resource",new Rect(13,34,31,31)).gameObject.AddComponent<BattleEconomyIcon>();
                symbol.raycastTarget=false;
                symbol.SetGlyph(crates.food>=crates.wood&&crates.food>=crates.coin?BattleEconomyIcon.Glyph.Food:
                    crates.wood>=crates.coin?BattleEconomyIcon.Glyph.Wood:BattleEconomyIcon.Glyph.Coin,gold);
                return;
            }
            var glyph=ResearchSymbol(tech);
            var icon=Rect(parent,"Shipment upgrade",new Rect(13,34,31,31)).gameObject.AddComponent<BattleCommandIcon>();
            icon.Symbol=glyph;icon.color=gold;icon.raycastTarget=false;
        }

        private string HomeCityCardTooltip131(CardDef card,string reason)
        {
            int uses=game.World.ShipmentUsesRemaining(game.ObserverPlayer,card);
            string text=game.World.ShipmentName(game.ObserverPlayer,card)+" · AGE "+HomeCityAge131(card.age)+"\n"+HomeCityCardSummary(card);
            var tech=game.Rules.Tech(card.tech);
            if(tech!=null&&!(homeBritishRangers&&(card.id==World.SiegeArcheryCard||card.id=="card_coast_yeomen"))&&
                !string.IsNullOrEmpty(tech.description)&&!text.Contains(tech.description))text+="\n"+tech.description;
            text+="\n"+(uses==int.MaxValue?"Repeatable":uses==0?"All uses sent":uses+" use(s) remaining")+" · "+card.travel.ToString("0")+"s base transit";
            text+="\nCost: 1 shipment opportunity"+(card.coinCost>0?" + "+card.coinCost+" coin":"");
            foreach(var shipment in game.World.Players[game.ObserverPlayer].shipments)
                if(shipment.card==card.id){text+="\nIn transit"+(shipment.waiting!=""?": "+shipment.waiting:"");break;}
            text+="\n"+(game.IsWatching?"Watching this player's deck":reason!=""?reason:"Click to send this shipment");
            return text;
        }

        private void RefreshHomeCityCard131(int index,CardDef card,string reason)
        {
            var visual=homeCardVisuals131[index];var player=game.World.Players[game.ObserverPlayer];
            bool available=game.CanSubmitOrders&&reason=="";
            bool transit=false;foreach(var shipment in player.shipments)if(shipment.card==card.id){transit=true;break;}
            int uses=game.World.ShipmentUsesRemaining(player.id,card);
            string state=transit?(available?"IN TRANSIT · READY":"IN TRANSIT"):uses==0?"SENT":available?"READY":
                card.age>player.age?"LOCKED · AGE "+HomeCityAge131(card.age):player.shipmentTokens<=0?"LOCKED · EARN XP":"LOCKED";
            if(available&&card.coinCost>0&&!transit)state+=" · "+card.coinCost+" C";
            if(available&&uses==int.MaxValue&&!transit)state+=" · REPEATABLE";
            visual.state.text=state;
            var tint=transit?HomeTransit131:available?HomeReady131:uses==0?muted:gold;
            visual.state.color=tint;visual.border.effectColor=new Color(tint.r,tint.g,tint.b,(available||transit) ? .8f : .35f);
            visual.stateBand.color=available?new Color(.16f,.22f,.12f):new Color(.10f,.13f,.13f);
            bool portraitAvailable=available||transit;
            if(visual.portrait!=null&&(visual.portraitAge!=player.age||visual.portraitAvailable!=portraitAvailable))
            {
                BindEntityPortrait(visual.portrait,visual.unit,player.id,available||transit);
                visual.portraitAge=player.age;visual.portraitAvailable=portraitAvailable;
            }
            string tooltip=HomeCityCardTooltip131(card,reason);
            var hover=visual.button.GetComponent<FrontierHover>();if(hover.message!=tooltip)hover.SetMessage(tooltip);
        }
    }
}
