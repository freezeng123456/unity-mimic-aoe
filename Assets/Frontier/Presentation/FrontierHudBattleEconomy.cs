using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private sealed class EconomyChip
        {
            public RectTransform root,track,used,reserved;
            public Text title,value;
            public BattleEconomyIcon icon;
            public FrontierHover hover;
            public float width;
        }

        private static readonly Color BattleEnamel=new Color(.027f,.066f,.102f,.965f);
        private static readonly Color EconomyGold=new Color(.90f,.75f,.45f);
        private static readonly Color EconomySilver=new Color(.72f,.79f,.80f);
        private static readonly Color EconomyDanger=new Color(1,.59f,.42f);
        private RectTransform battleEconomyRail,battleStatusRail,battleStatusBackdrop;
        private EconomyChip battleFood,battleWood,battleCoin,battleSpecial,battlePopulation,battleAge,battleExperience,battleClock,battleIdle;
        private Button battleHomeButton,battlePauseButton,battleAllyAidButton;
        private Text battleHomeLabel,battleShipCount;
        private string battleResourceSummary="";
        private RectTransform lastResourceRail;
        private static readonly string[] BattleAgeNames={"—","I","II","III","IV","V"};

        private void BuildBattleEconomy()
        {
            var top=Panel(gamePanel,"Match status",new Rect(0,0,1600,44),Color.clear);
            top.GetComponent<Image>().raycastTarget=false;

            battleEconomyRail=Rect(top,"Economy readouts",new Rect(14,4,751,36));
            battleFood=CreateEconomyChip(battleEconomyRail,"FOOD",96,BattleEconomyIcon.Glyph.Food,new Color(.89f,.70f,.38f));
            battleWood=CreateEconomyChip(battleEconomyRail,"WOOD",96,BattleEconomyIcon.Glyph.Wood,new Color(.63f,.78f,.54f));
            battleCoin=CreateEconomyChip(battleEconomyRail,"COIN",96,BattleEconomyIcon.Glyph.Coin,new Color(.94f,.79f,.43f));
            if(game.World?.SharedTeamResources==true)
            {
                battleFood.hover.SetMessage("Food shared by your team");
                battleWood.hover.SetMessage("Wood shared by your team");
                battleCoin.hover.SetMessage("Coin shared by your team");
            }
            battleSpecial=CreateEconomyChip(battleEconomyRail,"INFLUENCE",105,BattleEconomyIcon.Glyph.Influence,new Color(.79f,.67f,.88f));
            string civilization=game.World.Players[game.ObserverPlayer].civilization;
            battleSpecial.root.gameObject.SetActive(civilization==World.Japanese||World.UsesInfluence(civilization));
            battlePopulation=CreateEconomyChip(battleEconomyRail,"POPULATION",116,BattleEconomyIcon.Glyph.Population,EconomySilver,bar:true);
            battleAge=CreateEconomyChip(battleEconomyRail,"AGE",62,BattleEconomyIcon.Glyph.Age,EconomyGold);
            battleExperience=CreateEconomyChip(battleEconomyRail,"EXPERIENCE",120,BattleEconomyIcon.Glyph.Experience,EconomyGold,bar:true);
            battleExperience.root.gameObject.SetActive(!game.World.IndependenceActive);

            battleStatusRail=Rect(top,"Match readouts and controls",new Rect(1224,4,362,36));
            battleStatusBackdrop=PassiveEconomyPanel(battleStatusRail,"Status strip",new Rect(-8,-2,460,40),BattleEnamel);
            Gilt(battleStatusBackdrop,true);
            battleAge.value.color=EconomyGold;
            battleAge.root.SetParent(battleStatusRail,false);
            battleClock=CreateEconomyChip(battleStatusRail,"MATCH TIME",100,BattleEconomyIcon.Glyph.None,EconomySilver);
            clockLabel=battleClock.value;
            battleIdle=CreateEconomyChip(battleStatusRail,"IDLE",52,BattleEconomyIcon.Glyph.None,EconomySilver);
            battleHomeButton=null;battleHomeLabel=null;battleShipCount=null;
            if(!game.World.IndependenceActive)
            {
                battleHomeButton=Button(battleStatusRail,"HOME CITY [H]",new Rect(0,1,148,34),ShowHomeCity,"Spend earned shipment opportunities.");
                battleHomeLabel=battleHomeButton.GetComponentInChildren<Text>();
                Position(battleHomeLabel.rectTransform,4,0,108,34);
                battleHomeLabel.fontStyle=FontStyle.Bold;
                battleHomeLabel.resizeTextForBestFit=true;battleHomeLabel.resizeTextMinSize=10;battleHomeLabel.resizeTextMaxSize=13;
                var badge=Rect(battleHomeButton.transform,"Shipments",new Rect(116,0,28,34));
                var title=Label(badge,"SHIP",new Rect(0,0,28,12),8,EconomyGold);
                title.alignment=TextAnchor.MiddleCenter;title.fontStyle=FontStyle.Bold;
                battleShipCount=Label(badge,"0",new Rect(0,11,28,22),17);
                battleShipCount.alignment=TextAnchor.MiddleCenter;battleShipCount.fontStyle=FontStyle.Bold;
                battleShipCount.resizeTextForBestFit=true;battleShipCount.resizeTextMinSize=10;battleShipCount.resizeTextMaxSize=17;
            }
            battleAllyAidButton=null;
            if(HasEligibleAidAlly())
                battleAllyAidButton=Button(battleStatusRail,"ALLY AID",new Rect(0,1,81,34),()=>ShowAllyAid(),"Coordinate assistance with allies.");
            battlePauseButton=Button(battleStatusRail,"II",new Rect(0,1,32,34),()=>game.TogglePause(),"Pause [Esc]");
            var pauseLabel=battlePauseButton.GetComponentInChildren<Text>();
            Position(pauseLabel.rectTransform,0,0,32,34);
            pauseLabel.alignment=TextAnchor.MiddleCenter;pauseLabel.fontStyle=FontStyle.Bold;pauseLabel.fontSize=18;
            foreach(var button in new[]{battleHomeButton,battleAllyAidButton,battlePauseButton})
            {
                if(button==null)continue;
                button.GetComponent<Image>().color=Color.white;
                var colors=button.colors;
                colors.normalColor=Color.clear;colors.highlightedColor=new Color(.90f,.75f,.45f,.12f);
                colors.pressedColor=new Color(.90f,.75f,.45f,.24f);colors.selectedColor=colors.highlightedColor;
                button.colors=colors;
            }
            battleResourceSummary="";
        }

        private EconomyChip CreateEconomyChip(Transform parent,string title,float width,BattleEconomyIcon.Glyph glyph,Color accent,bool bar=false)
        {
            var card=Panel(parent,title+" readout",new Rect(0,0,width,36),Color.clear);
            var hover=card.gameObject.AddComponent<FrontierHover>();
            hover.hud=this;hover.message=title;
            BattleEconomyIcon icon=null;
            bool hasIcon=glyph!=BattleEconomyIcon.Glyph.None;
            float left=hasIcon?30:4;
            if(hasIcon)
            {
                icon=Rect(card,"Economy pictogram",new Rect(2,7,22,22)).gameObject.AddComponent<BattleEconomyIcon>();
                icon.raycastTarget=false;
                icon.SetGlyph(glyph,accent);
            }
            var caption=Label(card,title,new Rect(left,0,width-left-2,13),10,accent);
            // Short Latin captions leave space for queued population and long XP totals.
            if(bar)caption.FormatAfterTranslation(text=>text=="POPULATION"?"POP":text=="EXPERIENCE"?"XP":text);
            caption.fontStyle=FontStyle.Bold;
            caption.gameObject.SetActive(!hasIcon);
            var value=Label(card,"",new Rect(left,hasIcon?2:12,width-left-2,hasIcon?30:23),hasIcon?18:16);
            value.alignment=TextAnchor.MiddleLeft;
            value.fontStyle=FontStyle.Bold;
            value.verticalOverflow=VerticalWrapMode.Truncate;
            value.resizeTextForBestFit=true;value.resizeTextMinSize=10;value.resizeTextMaxSize=hasIcon?18:16;
            var result=new EconomyChip{root=card,width=width,title=caption,value=value,icon=icon,hover=hover};
            if(bar)
            {
                result.track=PassiveEconomyPanel(card,"Progress track",new Rect(left,32,width-left-2,2),new Color(.19f,.25f,.29f));
                result.used=PassiveEconomyPanel(result.track,"Progress fill",new Rect(0,0,0,2),accent);
                if(title=="POPULATION")
                    result.reserved=PassiveEconomyPanel(result.track,"Reserved capacity",new Rect(0,0,0,2),EconomyGold);
            }
            return result;
        }

        private RectTransform PassiveEconomyPanel(Transform parent,string label,Rect bounds,Color color)
        {
            var panel=Panel(parent,label,bounds,color);
            panel.GetComponent<Image>().raycastTarget=false;
            return panel;
        }

        private void DockBattleEconomy(Transform tactical)
        {
            tactical.GetComponent<Image>().color=BattleEnamel;
            Gilt((RectTransform)tactical,true);
            battleEconomyRail.SetParent(tactical,false);
            foreach(var chip in new[]{battleFood,battleWood,battleCoin,battleSpecial,battlePopulation,battleExperience})
            {
                chip.title.gameObject.SetActive(true);
                chip.title.alignment=TextAnchor.MiddleLeft;
                chip.title.resizeTextForBestFit=true;
                chip.title.resizeTextMinSize=10;chip.title.resizeTextMaxSize=12;
                chip.title.fontStyle=FontStyle.Normal;
                chip.value.alignment=TextAnchor.MiddleRight;
                chip.value.fontSize=17;chip.value.resizeTextMaxSize=17;
            }
            foreach(var chip in new[]{battleClock,battleIdle})
                MenuLine(chip.root,new Rect(-6,8,1,20),MenuStroke);
            MenuLine(battlePauseButton.transform,new Rect(-6,7,1,20),MenuStroke);
        }

        private void LayoutBattleEconomy(float width)
        {
            if(battleEconomyRail==null)return;
            int rows=4+(battleSpecial.root.gameObject.activeSelf?1:0)+(battleExperience.root.gameObject.activeSelf?1:0);
            float pitch=Mathf.Floor(174f/rows);
            float row=0;
            foreach(var chip in new[]{battleFood,battleWood,battleCoin,battleSpecial,battlePopulation,battleExperience})
            {
                if(!chip.root.gameObject.activeSelf)continue;
                float center=Mathf.Floor(pitch*.5f);
                float labelWidth=chip.track==null?59:34;
                Position(chip.root,0,row,166,pitch);
                Position(chip.icon.rectTransform,1,center-12,23,23);
                Position(chip.title.rectTransform,28,center-11,labelWidth,21);
                Position(chip.value.rectTransform,28+labelWidth,center-13,134-labelWidth,24);
                if(chip.track!=null)Position(chip.track,28,center+10,134,2);
                row+=pitch;
            }
            battleEconomyRail.localScale=Vector3.one;
            Position(battleEconomyRail,208,12,166,row);
            float x=0;
            foreach(var chip in new[]{battleAge,battleClock,battleIdle})
            {
                Position(chip.root,x,0,chip.width,36);
                x+=chip.width+10;
            }
            if(battleHomeButton!=null)
            {
                battleHomeLabel.text="HOME CITY ["+game.Settings.BindingLabel(PlayerAction.HomeCity)+"]";
                Position((RectTransform)battleHomeButton.transform,x,1,148,34);x+=158;
            }
            if(battleAllyAidButton!=null)
            {
                Position((RectTransform)battleAllyAidButton.transform,x,1,81,34);x+=91;
            }
            Position((RectTransform)battlePauseButton.transform,x,1,32,34);x+=32;
            float fit=Mathf.Min(1,(width-28)/(x+16));
            battleStatusRail.localScale=Vector3.one*fit;
            Position(battleStatusRail,width-14-x*fit,4,x,36);
            Position(battleStatusBackdrop,-8,-2,x+16,40);
            lastResourceRail=null;
        }

        private void RefreshBattleEconomy(ResourceDisplay display,bool independence)
        {
            if(lastResourceRail==battleEconomyRail&&display.Same(lastResources))return;
            string gap=display.export>=0||display.influence>=0?"   ":"     ";
            string food=display.amount.food.ToString("0"),wood=display.amount.wood.ToString("0"),coin=display.amount.coin.ToString("0");
            battleFood.value.text=food;battleWood.value.text=wood;battleCoin.value.text=coin;
            battleResourceSummary=$"FOOD  {food}{gap}WOOD  {wood}{gap}COIN  {coin}";
            if(display.export>=0)battleResourceSummary+=$"{gap}EXPORT  {display.export}";
            if(display.influence>=0)battleResourceSummary+=$"{gap}INFLUENCE  {display.influence}";
            bool showSpecial=display.export>=0||display.influence>=0;
            if(showSpecial!=battleSpecial.root.gameObject.activeSelf)
            {
                battleSpecial.root.gameObject.SetActive(showSpecial);
                LayoutBattleEconomy(CanvasSize.x);
            }
            if(showSpecial)
            {
                bool export=display.export>=0;
                var accent=export?new Color(.59f,.83f,.83f):new Color(.79f,.67f,.88f);
                battleSpecial.title.text=export?"EXPORT":"INFLUENCE";
                battleSpecial.hover.SetMessage(battleSpecial.title.text);
                battleSpecial.title.color=accent;
                battleSpecial.icon.SetGlyph(export?BattleEconomyIcon.Glyph.Export:BattleEconomyIcon.Glyph.Influence,accent);
                battleSpecial.value.text=(export?display.export:display.influence).ToString();
            }

            string population=$"{display.used}+{display.reserved}/{display.capacity}";
            battlePopulation.value.text=population;
            bool full=display.used+display.reserved>=display.capacity;
            battlePopulation.value.color=full?EconomyDanger:ink;
            SetEconomyBar(battlePopulation,display.used/(float)Mathf.Max(1,display.capacity),display.reserved/(float)Mathf.Max(1,display.capacity));
            battleAge.value.text=display.age>=0&&display.age<BattleAgeNames.Length?BattleAgeNames[display.age]:display.age.ToString();
            battleResourceSummary+=$"{gap}POP  {population}{gap}AGE  {display.age}";
            if(!independence)
            {
                string xp=$"{display.xp:0}/{display.threshold:0}";
                battleExperience.value.text=xp;
                SetEconomyBar(battleExperience,display.threshold>0?display.xp/display.threshold:0);
                battleShipCount.text=display.shipments.ToString();
                battleShipCount.color=display.shipments>0?EconomyGold:muted;
                battleResourceSummary+=$"{gap}XP  {xp}{gap}SHIP  {display.shipments}";
            }
            lastResources=display;lastResourceRail=battleEconomyRail;
        }

        private static void SetEconomyBar(EconomyChip chip,float used,float reserved=0)
        {
            float width=chip.track.rect.width,filled=width*Mathf.Clamp01(used);
            Position(chip.used,0,0,filled,2);
            if(chip.reserved!=null)Position(chip.reserved,filled,0,Mathf.Min(width-filled,width*Mathf.Clamp01(reserved)),2);
        }

        private void RefreshBattleClock(int seconds,int idle,int ceasefire)
        {
            battleClock.title.text=ceasefire>0?"Ceasefire":game.Autoplay?"Spectating":game.IsWatching?"Replay":"Time";
            if(lastClockLabel==clockLabel&&lastClockSeconds==seconds&&lastIdle==idle&&lastCeasefireSeconds==ceasefire)return;
            battleClock.hover.SetMessage(battleClock.title.text);
            battleClock.title.color=ceasefire>0?EconomyGold:EconomySilver;
            clockLabel.text=ceasefire>0?$"{ceasefire}s":$"{seconds/60:00}:{seconds%60:00}";
            clockLabel.color=ceasefire>0?EconomyGold:ink;
            battleIdle.value.text=idle.ToString();
            battleIdle.value.color=idle>0?EconomyGold:muted;
            lastClockLabel=clockLabel;lastClockSeconds=seconds;lastIdle=idle;lastCeasefireSeconds=ceasefire;
        }
    }

    // Small vector shapes stay sharp when the UI scale changes.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BattleEconomyIcon : MaskableGraphic
    {
        public enum Glyph { None, Food, Wood, Coin, Influence, Export, Population, Age, Experience }
        private Glyph glyph;
        private Vector2 origin;
        private Vector2 scale;

        public void SetGlyph(Glyph next,Color tint)
        {
            if(glyph!=next){glyph=next;SetVerticesDirty();}
            if(color!=tint)color=tint;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=GetPixelAdjustedRect();
            origin=rect.min;scale=rect.size/24f;
            switch(glyph)
            {
                case Glyph.Food:
                    Stroke(mesh,12,3,12,20,1.6f);
                    for(int i=0;i<3;i++)
                    {
                        float y=7+4*i;
                        Stroke(mesh,12,y,6,y+4,2.8f);
                        Stroke(mesh,12,y+1,18,y+5,2.8f);
                    }
                    break;
                case Glyph.Wood:
                    for(int i=0;i<3;i++)
                    {
                        float x=i==1?2:5,y=4+6*i;
                        Stroke(mesh,x,y,x+13,y+2,4);
                        Disk(mesh,x+13,y+2,2.6f);
                        Disk(mesh,x+13,y+2,1.35f,.38f);
                    }
                    break;
                case Glyph.Coin:
                    Disk(mesh,12,11,10,.5f);
                    Ring(mesh,12,12,9.6f,1.7f);
                    Disk(mesh,12,12,6.8f);
                    Stroke(mesh,12,7.8f,12,16.2f,1.8f,.46f);
                    Stroke(mesh,9,12,15,12,1.8f,.46f);
                    break;
                case Glyph.Influence:
                    Disk(mesh,12,12,4);
                    for(int i=0;i<8;i++)
                    {
                        float angle=i*Mathf.PI/4;
                        var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                        var from=new Vector2(12,12)+direction*6;
                        var to=new Vector2(12,12)+direction*10;
                        Stroke(mesh,from.x,from.y,to.x,to.y,1.6f);
                    }
                    break;
                case Glyph.Export:
                    Stroke(mesh,3,16,20,16,1.8f);Stroke(mesh,16,20,20,16,1.8f);Stroke(mesh,16,12,20,16,1.8f);
                    Stroke(mesh,21,8,4,8,1.8f);Stroke(mesh,8,12,4,8,1.8f);Stroke(mesh,8,4,4,8,1.8f);
                    break;
                case Glyph.Population:
                    Disk(mesh,7,17,3);Disk(mesh,17,17,3);
                    Stroke(mesh,3,6,3,9,2);Stroke(mesh,3,9,7,11,2);Stroke(mesh,7,11,11,9,2);Stroke(mesh,11,9,11,6,2);
                    Stroke(mesh,13,6,13,9,2);Stroke(mesh,13,9,17,11,2);Stroke(mesh,17,11,21,9,2);Stroke(mesh,21,9,21,6,2);
                    break;
                case Glyph.Age:
                    Stroke(mesh,4,5,20,5,2);Stroke(mesh,4,19,20,19,2);
                    Stroke(mesh,7,7,7,17,2);Stroke(mesh,12,7,12,17,2);Stroke(mesh,17,7,17,17,2);
                    break;
                case Glyph.Experience:
                    for(int i=0;i<10;i++)
                    {
                        float a=(.5f+i*.2f)*Mathf.PI,b=a+Mathf.PI*.2f;
                        float r=i%2==0?10:4,s=i%2==0?4:10;
                        int first=mesh.currentVertCount;
                        Vertex(mesh,new Vector2(12,12));
                        Vertex(mesh,new Vector2(12+Mathf.Cos(a)*r,12+Mathf.Sin(a)*r));
                        Vertex(mesh,new Vector2(12+Mathf.Cos(b)*s,12+Mathf.Sin(b)*s));
                        mesh.AddTriangle(first,first+1,first+2);
                    }
                    break;
            }
        }

        private void Stroke(VertexHelper mesh,float x,float y,float toX,float toY,float width,float shade=1)
        {
            var from=new Vector2(x,y);var to=new Vector2(toX,toY);
            var delta=to-from;
            var normal=new Vector2(-delta.y,delta.x).normalized*(width*.5f);
            Quad(mesh,from-normal,to-normal,to+normal,from+normal,shade);
        }

        private void Disk(VertexHelper mesh,float x,float y,float radius,float shade=1)
        {
            var center=new Vector2(x,y);
            const int segments=12;
            int first=mesh.currentVertCount;
            Vertex(mesh,center,shade);
            for(int i=0;i<segments;i++)
            {
                float angle=i*2*Mathf.PI/segments;
                Vertex(mesh,center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,shade);
            }
            for(int i=0;i<segments;i++)mesh.AddTriangle(first,first+1+i,first+1+(i+1)%segments);
        }

        private void Ring(VertexHelper mesh,float x,float y,float radius,float width)
        {
            var center=new Vector2(x,y);
            const int segments=16;
            for(int i=0;i<segments;i++)
            {
                float a=i*2*Mathf.PI/segments,b=(i+1)*2*Mathf.PI/segments;
                var start=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var end=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Quad(mesh,center+start*radius,center+end*radius,center+end*(radius-width),center+start*(radius-width));
            }
        }

        private void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float shade=1)
        {
            int first=mesh.currentVertCount;
            Vertex(mesh,a,shade);Vertex(mesh,b,shade);Vertex(mesh,c,shade);Vertex(mesh,d,shade);
            mesh.AddTriangle(first,first+1,first+2);
            mesh.AddTriangle(first,first+2,first+3);
        }

        private void Vertex(VertexHelper mesh,Vector2 point,float shade=1)
        {
            var tint=color*(shade*(.80f+point.y*.017f));
            tint.a=color.a;
            mesh.AddVert(origin+Vector2.Scale(point,scale),tint,Vector2.zero);
        }
    }
}
