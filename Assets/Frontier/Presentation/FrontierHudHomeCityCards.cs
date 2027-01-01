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
            public RawImage artwork;
            public Text quantity;
            public EntityDef unit;
            public int portraitAge=-1;
            public bool portraitAvailable;
        }

        private readonly List<HomeCityCardVisual131> homeCardVisuals131=new List<HomeCityCardVisual131>();
        private bool homeBritishRangers,homeNizam,homeTopcu,homePortugueseOrdenanca,homeMercenaryLoyalty,homeLoyalWarriors;
        private int homeFederalAge;
        private RectTransform homeCardDetails,homePort;
        private Text homeCardDetailsTitle,homeCardDetailsBody;
        private string displayedHomeCardDetails;
        private static readonly Color HomeReady131=new Color(.72f,.81f,.46f);
        private static readonly Color HomeTransit131=new Color(.47f,.75f,.84f);

        private void AddHomeCityCard131(Transform box,CardDef card,int index,int rows)
        {
            float height=Mathf.Min(86,(454-(rows-1)*6)/(float)rows);
            float y=145+(index/5)*(height+6);
            string reason=game.World.ShipmentReason(game.ObserverPlayer,card.id);
            string name=game.World.ShipmentName(game.ObserverPlayer,card);
            var button=Button(box,name.ToUpperInvariant()+"  ·  AGE "+card.age+"\n"+HomeCityCardSummary(card),
                new Rect(25+(index%5)*(height+6),y,height,height),
                ()=>SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Ship,item=card.id},box,r=>ShowHomeCityPage(0)),
                HomeCityCardTooltip131(card,reason),game.CanSubmitOrders&&reason=="");
            // Keep the semantic button name for automation; the face uses concise labels.
            button.GetComponentInChildren<Text>().enabled=false;
            button.image.color=new Color(.18f,.20f,.17f);
            var border=button.gameObject.AddComponent<Outline>();border.effectDistance=new Vector2(1,-1);
            border.useGraphicAlpha=false;
            float artSize=Mathf.Max(16,height-6);
            var artBounds=new Rect(3,3,artSize,artSize);
            var age=Panel(button.transform,"Shipment age",new Rect(6,5,20,17),new Color(.055f,.045f,.025f,.9f));
            age.GetComponent<Image>().raycastTarget=false;
            var ageText=Label(age,HomeCityAge131(card.age),new Rect(0,0,20,17),11,gold);ageText.alignment=TextAnchor.MiddleCenter;
            var unit=game.World.ShipmentUnit(game.ObserverPlayer,card);
            var visual=new HomeCityCardVisual131{button=button,border=border,unit=unit};
            if(unit!=null)
            {
                var fallback=Rect(button.transform,"Shipment unit",artBounds).gameObject.AddComponent<BattleCommandIcon>();
                fallback.Symbol=CommandSymbol(unit.name+"\n");fallback.color=gold;fallback.raycastTarget=false;
                visual.portrait=AddEntityPortrait(button.transform,artBounds,fallback);
            }
            else
            {
                var study=game.Rules.Tech(card.tech);
                if(study!=null)visual.artwork=PaintStudy(button.transform,artBounds,study,true);
                if(visual.artwork==null)visual.artwork=AddHomeCityCardSymbol131(button.transform,card,artBounds);
            }
            age.SetAsLastSibling();
            bool resource=unit==null&&game.Rules.Tech(card.tech)==null&&
                (card.crates.food>0||card.crates.wood>0||card.crates.coin>0);
            int tokens=World.ShipmentInfluenceTokens(card.id);
            if(unit!=null||resource||tokens>0)
            {
                string amount=tokens>0?tokens.ToString():World.PairedFleetSteamer(card.id)!=null?"2 SHIPS":
                    card.id==World.TimbuktuUniversityCard?"×2":
                    unit!=null?"×"+(World.IsPaidMercenaryShipment(card)?World.MercenaryShipmentCount(card):HomeCityCargoCount(card)):
                    ShortCost(card.crates*homeCrateMultiplier112);
                visual.quantity=Label(button.transform,amount,new Rect(4,height-22,height-8,18),15,ink);
                visual.quantity.fontStyle=FontStyle.Bold;visual.quantity.alignment=TextAnchor.LowerRight;
                visual.quantity.resizeTextForBestFit=true;visual.quantity.resizeTextMinSize=9;visual.quantity.resizeTextMaxSize=15;
                var shadow=visual.quantity.gameObject.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(1,-1);
            }
            else
            {
                // Shared technology pictograms still need a name until each has
                // distinct artwork. Unit and supply images use quantity corners.
                var title=Label(button.transform,name,new Rect(4,height-39,height-8,22),10,ink);
                title.alignment=TextAnchor.MiddleCenter;title.resizeTextForBestFit=true;title.resizeTextMinSize=8;title.resizeTextMaxSize=10;
                title.verticalOverflow=VerticalWrapMode.Truncate;
            }
            var band=Panel(button.transform,"Shipment state",new Rect(1,height-16,height-2,15),new Color(.11f,.14f,.12f));
            visual.stateBand=band.GetComponent<Image>();visual.stateBand.raycastTarget=false;
            visual.state=Label(band,"",new Rect(2,0,height-6,15),9,muted);visual.state.alignment=TextAnchor.MiddleCenter;
            visual.state.resizeTextForBestFit=true;visual.state.resizeTextMinSize=7;visual.state.resizeTextMaxSize=9;
            visual.state.verticalOverflow=VerticalWrapMode.Truncate;
            homeButtons.Add(button);homeCards.Add(card);homeReasons.Add(reason);homeCardVisuals131.Add(visual);
            RefreshHomeCityCard131(index,card,reason);
        }

        private static string HomeCityAge131(int age)=>age switch{1=>"I",2=>"II",3=>"III",4=>"IV",5=>"V",_=>age.ToString()};

        private RawImage AddHomeCityCardSymbol131(Transform parent,CardDef card,Rect bounds)
        {
            float glyphSize=Mathf.Min(40,bounds.width);
            var glyphBounds=new Rect(bounds.center.x-glyphSize*.5f,bounds.center.y-glyphSize*.5f,glyphSize,glyphSize);
            var tech=game.Rules.Tech(card.tech);
            if(tech==null)
            {
                var crates=card.crates;
                var texture=DeliveryPainting(crates);
                if(texture!=null)
                {
                    var image=Rect(parent,"Shipment resource artwork",bounds).gameObject.AddComponent<RawImage>();
                    image.texture=texture;image.raycastTarget=false;
                    return image;
                }
                var symbol=Rect(parent,"Shipment resource",glyphBounds).gameObject.AddComponent<BattleEconomyIcon>();
                symbol.raycastTarget=false;
                symbol.SetGlyph(World.ShipmentInfluenceTokens(card.id)>0?BattleEconomyIcon.Glyph.Influence:
                    crates.food>=crates.wood&&crates.food>=crates.coin?BattleEconomyIcon.Glyph.Food:
                    crates.wood>=crates.coin?BattleEconomyIcon.Glyph.Wood:BattleEconomyIcon.Glyph.Coin,gold);
                return null;
            }
            var glyph=ResearchSymbol(tech);
            glyphBounds.y=bounds.y+5;
            var icon=Rect(parent,"Shipment upgrade",glyphBounds).gameObject.AddComponent<BattleCommandIcon>();
            icon.Symbol=glyph;icon.color=gold;icon.raycastTarget=false;
            return null;
        }

        private string HomeCityCardTooltip131(CardDef card,string reason)
        {
            int uses=game.World.ShipmentUsesRemaining(game.ObserverPlayer,card);
            string text=game.World.ShipmentName(game.ObserverPlayer,card)+" · AGE "+HomeCityAge131(card.age)+"\n"+HomeCityCardSummary(card);
            if(card.folwarkBonusCap>0)
                text+="\n+1 per completed Folwark, up to "+card.folwarkBonusCap+". Cargo is fixed at dispatch.";
            var state=game.Rules.Tech(card.statehood);
            if(state!=null)text+="\nUnlocked by "+state.name;
            bool upgradedArchers=homeBritishRangers&&(card.id==World.SiegeArcheryCard||card.id=="card_coast_yeomen");
            var tech=game.Rules.Tech(card.tech);
            var originalUnit=game.Rules.Entity(card.unit);
            bool cargoChanged=originalUnit!=game.World.ShipmentUnit(game.ObserverPlayer,card)||
                originalUnit==null&&tech==null&&homeCrateMultiplier112!=1;
            if((card.musterCap>0||!upgradedArchers&&!cargoChanged)&&!string.IsNullOrEmpty(card.description)&&!text.Contains(card.description))
                text+="\n"+card.description;
            if(tech!=null&&!upgradedArchers&&!string.IsNullOrEmpty(tech.description)&&!text.Contains(tech.description))
                text+="\n"+tech.description;
            text+="\n"+(uses==int.MaxValue?"Repeatable":uses==0?"All uses sent":uses+" use(s) remaining")+" · "+(card.travel/game.World.ShipmentTravelRate(game.ObserverPlayer)).ToString("0")+"s transit";
            if(game.World.ExpeditionRushActive)text+=" · Field Works Wagon included";
            if(game.World.HausaShipmentCattle(game.ObserverPlayer))text+="\n+ 1 Zebu Cattle on land";
            if(game.World.HausaShipmentBuilder(game.ObserverPlayer))text+="\nNew orders include a Hausa Builder.";
            if(game.World.BerberaFishingBonus(game.ObserverPlayer))text+="\nNew orders include 1 fishing boat at a completed harbor.";
            text+="\nCost: 1 shipment opportunity"+ShipmentPriceSuffix(card," + ");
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
            var price=game.World.ShipmentPrice(player.id,card);
            int influence=game.World.ShipmentInfluencePrice(player.id,card.id);
            bool paid=influence>0||!price.Equals(default(Cost));
            if(available&&paid&&!transit)state+=" · "+(influence>0?influence+" Influence":ShortCost(price));
            if(available&&uses==int.MaxValue&&!transit)state+=" · REPEATABLE";
            visual.state.text=state;
            // The header already shows the shared shipment opportunity count.
            // Individual cards still explain age locks, costs and transit.
            bool sharedXpLock=!transit&&uses>0&&card.age<=player.age&&player.shipmentTokens<=0;
            bool ordinaryReady=available&&!transit&&!paid&&uses!=int.MaxValue;
            visual.stateBand.gameObject.SetActive(!sharedXpLock&&!ordinaryReady);
            if(visual.quantity!=null)
            {
                if(card.musterCap>0||card.folwarkBonusCap>0||card.id is World.SpanishReconquistaCard or World.TexasSettlementCard)
                {
                    int cargo=HomeCityCargoCount(card);
                    visual.quantity.text=cargo>0?"×"+cargo:"";
                }
                float size=((RectTransform)visual.button.transform).sizeDelta.y;
                Position(visual.quantity.rectTransform,4,size-(visual.stateBand.gameObject.activeSelf?36:22),size-8,18);
            }
            var tint=transit?HomeTransit131:available?HomeReady131:uses==0?muted:gold;
            visual.state.color=tint;visual.border.effectColor=new Color(tint.r,tint.g,tint.b,(available||transit) ? .8f : .35f);
            visual.stateBand.color=available?new Color(.16f,.22f,.12f):new Color(.10f,.13f,.13f);
            bool portraitAvailable=available||transit;
            if(visual.artwork!=null)visual.artwork.color=portraitAvailable?Color.white:new Color(.46f,.44f,.40f,1);
            if(visual.portrait!=null&&(visual.portraitAge!=player.age||visual.portraitAvailable!=portraitAvailable))
            {
                BindEntityPortrait(visual.portrait,visual.unit,player.id,available||transit);
                visual.portraitAge=player.age;visual.portraitAvailable=portraitAvailable;
            }
            string tooltip=HomeCityCardTooltip131(card,reason);
            var hover=visual.button.GetComponent<FrontierHover>();if(hover.message!=tooltip)hover.SetMessage(tooltip);
        }

        private void BuildHomeCityCardDetails(Transform box)
        {
            homeCardDetails=Rect(box,"Home city card details",new Rect(515,145,330,370));
            homePort=Rect(homeCardDetails,"Home port",new Rect(0,0,330,370));
            cityPainting=Rect(homePort,"City painting",new Rect(3,0,324,324)).gameObject.AddComponent<RawImage>();
            cityPainting.raycastTarget=false;
            Gilt(cityPainting.rectTransform);
            var player=game.World.Players[game.ObserverPlayer];
            Insignia(homePort,new Rect(249,246,72,72),player.civilization);
            cityPlateKey=-1;
            for(int i=0;i<3;i++)
            {
                var plate=(CityPlate)i;
                var button=Button(homePort,"City plate "+plate,new Rect(i*111,334,108,36),()=>
                {
                    if(game.CityCollection.Select(player.civilization,plate))
                    {
                        RefreshCityPlates(player);
                        if(!game.CityCollection.CanSave)game.Notify("City art will last this session only");
                    }
                });
                var label=button.GetComponentInChildren<Text>();
                Position(label.rectTransform,2,2,104,32);
                label.alignment=TextAnchor.MiddleCenter;label.fontSize=15;
                label.resizeTextForBestFit=true;label.resizeTextMinSize=11;label.resizeTextMaxSize=15;
                cityPlates[i]=button;cityPlateTitles[i]=label;
            }
            displayedHomeCardDetails=null;
            homeCardDetailsTitle=Label(homeCardDetails,"",new Rect(0,0,330,58),22,gold);
            homeCardDetailsTitle.resizeTextForBestFit=true;homeCardDetailsTitle.resizeTextMinSize=16;homeCardDetailsTitle.resizeTextMaxSize=22;
            homeCardDetailsTitle.verticalOverflow=VerticalWrapMode.Truncate;
            homeCardDetailsBody=Label(homeCardDetails,"",new Rect(0,66,330,304),14,ink);
            homeCardDetailsBody.resizeTextForBestFit=true;homeCardDetailsBody.resizeTextMinSize=11;homeCardDetailsBody.resizeTextMaxSize=14;
            homeCardDetailsBody.verticalOverflow=VerticalWrapMode.Truncate;
        }

        readonly Button[] cityPlates=new Button[3];
        readonly Text[] cityPlateTitles=new Text[3];
        RawImage cityPainting;
        int cityPlateKey;

        void RefreshCityPlates(PlayerState player)
        {
            string civ=player.civilization;
            var gallery=game.CityCollection;
            var current=gallery.Selected(civ);
            bool trade=gallery.Owns(civ,CityPlate.Trade),guard=gallery.Owns(civ,CityPlate.Guard);
            int key=(int)current+(trade?4:0)+(guard?8:0);
            if(key==cityPlateKey)return;
            cityPlateKey=key;
            string subject=current switch
            {
                CityPlate.Trade=>"port",
                CityPlate.Guard=>game.Rules.Card("muster_"+civ)?.unit,
                _=>"town"
            };
            if(!CivilizationArt.Paint(cityPainting,civ,subject))CivilizationArt.Paint(cityPainting,civ,"town");
            for(int i=0;i<3;i++)
            {
                bool selected=i==(int)current;
                bool unlocked=i==0||(i==1?trade:guard);
                cityPlateTitles[i].text=i==0?"Old Town":i==1?(trade?"Market Day":"3 arrivals"):(guard?"Honor Guard":"1 victory");
                cityPlateTitles[i].color=selected?gold:unlocked?ink:muted;
                cityPlates[i].interactable=unlocked&&!game.IsWatching&&!game.Autoplay;
                cityPlates[i].image.color=selected?new Color(.52f,.16f,.06f,.94f):new Color(.13f,.2f,.27f,.52f);
            }
        }

        private bool RefreshHomeCityCardDetails()
        {
            if(homeCardDetails==null||!homeCardDetails.gameObject.activeInHierarchy)return false;
            if(displayedHomeCardDetails==Help)return true;
            displayedHomeCardDetails=Help;
            homePort.gameObject.SetActive(string.IsNullOrEmpty(Help));
            int newline=Help.IndexOf('\n');
            homeCardDetailsTitle.text=newline<0?Help:Help.Substring(0,newline);
            homeCardDetailsBody.text=newline<0?"":Help.Substring(newline+1);
            return true;
        }
    }
}
