using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private const float MenuDesignWidth=1440;
        private const float MenuDesignHeight=800;
        private static readonly Color MenuBrass=new Color(.79f,.66f,.43f);
        private static readonly Color MenuText=new Color(.94f,.91f,.82f);
        private static readonly Color MenuSoftText=new Color(.72f,.68f,.59f);
        private static readonly Color MenuStroke=new Color(.54f,.45f,.30f,.32f);
        private static Texture2D menuLandscape;
        private bool skirmishSetupOpen;
        private Font menuTitleFont;

        public void ShowMainMenu()
        {
            skirmishSetupOpen=false;
            ShowMenu();
        }

        public void ShowSkirmishSetup()
        {
            skirmishSetupOpen=true;
            ShowMenu();
        }

        private void BuildMainMenu(Transform parent)
        {
            var landscape=Rect(parent,"Painted frontier map",new Rect());
            Fill(landscape);
            var backdrop=landscape.gameObject.AddComponent<RawImage>();
            backdrop.texture=MainMenuLandscape();backdrop.raycastTarget=false;
            menuTitleFont=Resources.Load<Font>("Interface183/Cinzel-Regular")??font;
            var composition=Rect(parent,"Main menu composition",new Rect(0,0,MenuDesignWidth,MenuDesignHeight));
            composition.anchorMin=composition.anchorMax=composition.pivot=new Vector2(.5f,.5f);
            composition.anchoredPosition=Vector2.zero;
            if(skirmishSetupOpen){BuildSkirmishSetup(composition);return;}

            // Fade the illustration behind the lettering without cropping it
            // into a separate panel. The composition also works at 4:3.
            var shade=Rect(composition,"Harbor shade",new Rect(-1600,-1200,2110,3200));
            shade.gameObject.AddComponent<HarborShade>().raycastTarget=false;
            var rail=Rect(composition,"Main menu rail",new Rect(0,0,324,800));
            MenuTitle(rail,"FRONTIER",new Rect(52,30,250,54),41,MenuText);
            MenuTitle(rail,"RECKONING",new Rect(52,79,250,44),33,MenuBrass);
            MenuLine(rail,new Rect(53,137,85,1),MenuBrass);
            MenuLine(rail,new Rect(160,137,85,1),MenuBrass);
            MenuLozenge(rail,149,137,8,MenuBrass);
            int row=0;
            void Entry(string key,string caption,Action action)
            {
                float top=157+row*44+(row>=5?18:0)+(row>=8?18:0);
                if(row==5 || row==8)MenuLine(rail,new Rect(54,top-13,155,1),MenuStroke);
                var button=MenuButton(rail,key,new Rect(39,top,282,39),action);
                var label=button.GetComponentInChildren<FrontierInterfaceText>();
                label.text=caption;
                if(row==0)label.color=new Color(1f,.87f,.56f);
                row++;
            }
            Entry("SKIRMISH","Skirmish",ShowSkirmishSetup);
            Entry("RIVER CAMPAIGN","Campaign",()=>ShowGuidedLibrary(GuidedPlayKind.Campaign));
            Entry("HISTORICAL BATTLES","Historical battles",()=>ShowGuidedLibrary(GuidedPlayKind.HistoricalBattle));
            Entry("GUIDED LESSONS","Learn to play",()=>ShowGuidedLibrary(GuidedPlayKind.Lesson));
            Entry("CLASSIC CIVILIZATIONS","Civilization practice",ShowClassicCivilizations);
            Entry("LOAD SAVED MATCH","Load game",()=>ShowSaveSlots(false));
            Entry("RECORDING LIBRARY","Recordings",ShowReplayLibrary);
            Entry("LAN CO-OP","Multiplayer",ShowLanOptions);
            Entry("SCENARIO WORKSHOP","Scenario workshop",()=>game.OpenScenarioEditor());
            Entry("MAP, SEED & OBJECTIVES","Maps and objectives",ShowMapOptions);
            Entry("SETTINGS","Options",ShowSettings);
            MenuButton(rail,"QUIT",new Rect(39,699,260,39),()=>Application.Quit());
            Label(rail,$"v{Application.version} · {GameController.ClientBuild}",new Rect(53,755,235,28),14,MenuSoftText);
        }

        private void BuildSkirmishSetup(Transform parent)
        {
            var setup=Panel(parent,"Skirmish configuration",new Rect(18,16,1404,766),new Color(.07f,.05f,.03f,.99f));
            setup.GetComponent<Image>().raycastTarget=false;
            MenuTitle(setup,"Skirmish",new Rect(42,29,860,52),38,MenuText);
            MenuButton(setup,game.SkirmishModeLabel+" / ROSTER",new Rect(45,99,640,44),ShowRoster,selector:true);
            MenuButton(setup,$"ERA LIMIT: {game.AgeLimit} / {game.Rules.ages.Length}",new Rect(705,99,230,44),
                ()=>{game.AgeLimit=game.AgeLimit==3?game.Rules.ages.Length:3;ShowMenu();},selector:true);
            MenuButton(setup,game.SelectedTeamResources?"TEAM RESOURCES: ON":"TEAM RESOURCES: OFF",new Rect(970,99,380,44),
                ()=>{game.SelectedTeamResources=!game.SelectedTeamResources;ShowMenu();},
                "Allies share food, wood and coin. Population and special currencies remain individual.",selector:true);

            AddSetupPortrait(setup,new Rect(48,174,128,128),game.PlayerCivilization,0);
            MenuCaption(setup,"PLAYER",new Rect(194,169,400,24));
            MenuButton(setup,"YOU: "+game.Rules.Civ(game.PlayerCivilization).name,new Rect(190,204,440,48),
                ()=>ShowCivilizations(false,0),selector:true);
            var summary=Label(setup,game.Rules.Civ(game.PlayerCivilization).description+"\n"+TraditionLocation(game.PlayerCivilization),new Rect(194,267,470,77),16,MenuSoftText);
            summary.gameObject.name="Civilization summary";
            summary.resizeTextForBestFit=true;summary.resizeTextMinSize=13;summary.resizeTextMaxSize=16;
            summary.horizontalOverflow=HorizontalWrapMode.Wrap;summary.verticalOverflow=VerticalWrapMode.Truncate;

            AddSetupPortrait(setup,new Rect(48,372,128,128),game.OpponentCivilization,1);
            MenuCaption(setup,"OPPONENT",new Rect(194,367,400,24));
            MenuButton(setup,"AI: "+game.Rules.Civ(game.OpponentCivilization).name,new Rect(190,402,440,48),
                ()=>ShowCivilizations(true,0),selector:true);
            var difficulty=game.Rules.Difficulty(game.OpponentDifficulty);
            MenuButton(setup,"AI DIFFICULTY: "+(difficulty?.name?.ToUpperInvariant()??"INVALID"),new Rect(190,462,440,44),
                ()=>{game.CycleDifficulty();ShowMenu();},difficulty?.description??game.DifficultyReason,selector:true);

            var authored=game.SelectedScenario;
            var preview=authored==null?new World(game.Rules,game.MatchSeed,game.RosterCivilizations(),game.RosterTeams(),game.AgeLimit,game.SelectedMap):
                new World(game.Rules,authored,game.RosterCivilizations(),game.RosterTeams(),game.AgeLimit);
            var map=Rect(setup,"Setup terrain preview",new Rect(980,166,360,360)).gameObject.AddComponent<RawImage>();
            bool commerce=World.TryCommerceLeagueRule(game.SelectedObjective,out var leagueRule);
            map.texture=RenderMapPreview(preview,game.SelectedObjective==World.TradeMonopolyMode||game.SelectedObjective==World.IndependenceMode||commerce,
                !preview.HasScenario&&(World.IsTreatyMode(game.SelectedObjective)||commerce));map.raycastTarget=false;
            var mapButton=MenuButton(setup,"MAP: "+game.MapName,new Rect(970,539,380,44),()=>{game.CycleMap();ShowMenu();},World.RegionalTradeRule(preview.MapId),selector:true);
            if(authored!=null)
                mapButton.GetComponentInChildren<FrontierInterfaceText>().SetLiteral(
                    FrontierLocale.Translate(interfaceLanguage,"Map: ")+authored.name);
            string mapSummary="Seed "+game.MatchSeed+(commerce?" · "+CommerceRuleLabel(leagueRule):"");
            Label(setup,mapSummary,new Rect(980,593,360,24),14,MenuSoftText);
            MenuButton(setup,"MAP, SEED & OBJECTIVES",new Rect(970,627,380,44),ShowMapOptions);

            MenuLine(setup,new Rect(48,555,780,1),MenuStroke);
            MenuCaption(setup,"HOME CITY DECK",new Rect(50,573,740,24));
            MenuButton(setup,"PRESET: "+game.DeckPreset.ToUpperInvariant(),new Rect(45,611,206,46),()=>
            {
                string[] presets={"economy","military","technology"};
                game.DeckPreset=presets[(Array.IndexOf(presets,game.DeckPreset)+1)%presets.Length];
                game.ResetDeckPreset();ShowMenu();
            },selector:true);
            MenuButton(setup,"EDIT DECK "+game.SelectedDeck.Count+"/"+game.Rules.deckCapacity,new Rect(265,611,230,46),()=>ShowDeckEditor(0));
            MenuButton(setup,"SAVED DECKS",new Rect(510,611,220,46),()=>ShowSavedDecks(0,true));
            if(!string.IsNullOrEmpty(game.SelectedSavedDeckName))
                DeckPlanLabel(setup,FrontierLocale.Translate(interfaceLanguage,"Next match: ")+game.SelectedSavedDeckName,
                    new Rect(50,671,700,20),13,MenuSoftText,translate:false);
            string reason=DeckLibrary.Validate(game.Rules,game.PlayerCivilization,game.SelectedDeck);
            if(reason=="")reason=game.DifficultyReason;
            if(reason=="")reason=game.RosterReason;
            MenuButton(setup,"BEGIN SKIRMISH",new Rect(970,695,380,54),()=>{game.Autoplay=false;game.StartMatch();},reason,reason=="",true);
            MenuButton(setup,"MAIN MENU",new Rect(45,695,220,54),ShowMainMenu);
        }

        private void AddSetupPortrait(Transform parent,Rect bounds,string civilization,int player)
        {
            var frame=Panel(parent,"Civilization model frame",bounds,new Color(.09f,.07f,.04f));
            frame.GetComponent<Image>().raycastTarget=false;
            var fallback=Label(frame,"",new Rect(10,10,bounds.width-20,bounds.height-20),18,MenuText);
            var portrait=AddEntityPortrait(frame,new Rect(12,12,bounds.width-24,bounds.height-24),fallback);
            portrait.Bind(game.Rules.Entity(game.Rules.Civ(civilization).workerUnit),civilization,1,player,game.SelectedMap,true);
        }

        private void MenuCaption(Transform parent,string text,Rect bounds)
        {
            var label=Label(parent,text,bounds,14,MenuBrass);
            label.fontStyle=FontStyle.Bold;
        }

        private void MenuTitle(Transform parent,string text,Rect bounds,int size,Color color)
        {
            var label=Label(parent,text,bounds,size,color);
            label.SetLatinFont(menuTitleFont??font);
            label.fontStyle=FontStyle.Normal;
        }

        private void MenuLozenge(Transform parent,float x,float y,float size,Color color)
        {
            var jewel=Panel(parent,"Brass inlay",new Rect(x,y,size,size),color);
            jewel.GetComponent<Image>().raycastTarget=false;
            jewel.pivot=Vector2.one*.5f;
            jewel.localRotation=Quaternion.Euler(0,0,45);
        }

        private void LayoutMenuTitles(RectTransform composition)
        {
            var rail=composition.Find("Main menu rail");
            if(rail==null)return;
            bool cn=interfaceLanguage==FrontierLocale.SimplifiedChinese;
            var first=rail.Find("FRONTIER").GetComponent<Text>();
            var last=rail.Find("RECKONING").GetComponent<Text>();
            first.fontSize=cn?49:41;
            last.fontSize=cn?49:33;
            Position(first.rectTransform,52,cn?56:30,cn?101:250,cn?65:54);
            Position(last.rectTransform,cn?151:52,cn?56:79,cn?107:250,cn?65:44);
        }

        private void MenuLine(Transform parent,Rect bounds,Color color)
        {
            Panel(parent,"Decorative rule",bounds,color).GetComponent<Image>().raycastTarget=false;
        }

        private Button MenuButton(Transform parent,string title,Rect bounds,Action action,string hint="",bool enabled=true,bool primary=false,bool selector=false)
        {
            var button=Button(parent,title,bounds,action,hint,enabled);
            var surface=button.GetComponent<Image>();
            button.targetGraphic=surface;
            bool navigation=parent.name=="Main menu rail";
            surface.color=surface.sprite!=null?(primary?new Color(1f,.94f,.76f):Color.white):
                primary?new Color(.38f,.28f,.13f,.96f):new Color(.10f,.075f,.046f,.96f);
            var colors=button.colors;
            colors.normalColor=Color.white;colors.highlightedColor=new Color(1.22f,1.16f,1.05f);
            colors.selectedColor=new Color(1.12f,1.1f,1.02f);colors.pressedColor=new Color(.78f,.8f,.8f);
            colors.disabledColor=new Color(.46f,.43f,.37f,.82f);colors.fadeDuration=.12f;
            button.colors=colors;
            var label=button.GetComponentInChildren<FrontierInterfaceText>();
            Position(label.rectTransform,primary?10:13,4,bounds.width-(primary?20:24),bounds.height-8);
            label.alignment=primary?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.color=primary?new Color(.98f,.89f,.68f):MenuText;
            string caption=System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(title.ToLowerInvariant());
            if(title.StartsWith("AI",StringComparison.Ordinal))caption="AI"+caption.Substring(2);
            label.text=title=="LAN CO-OP"?"LAN co-op":caption;
            label.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;
            if(navigation)
            {
                // The empty hit area remains generous. Only the type changes
                // colour on hover, so rows do not form a stack of boxes.
                surface.color=Color.clear;
                label.SetLatinFont(menuTitleFont??font);
                label.fontSize=20;
                label.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.68f);
                button.targetGraphic=label;
                colors.highlightedColor=new Color(1.22f,.93f,.58f);
                colors.pressedColor=new Color(.85f,.69f,.40f);
                colors.selectedColor=new Color(1,.95f,.77f);
                button.colors=colors;
            }
            label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=primary?23:navigation?20:17;
            if(selector)
            {
                label.rectTransform.sizeDelta-=new Vector2(20,0);
                var arrow=Label(button.transform,"›",new Rect(bounds.width-27,4,17,bounds.height-8),20,MenuBrass);
                arrow.alignment=TextAnchor.MiddleCenter;
            }
            if(!navigation&&surface.sprite==null)MenuLine(button.transform,new Rect(0,bounds.height-1,bounds.width,1),MenuStroke);
            return button;
        }

        private static Texture2D MainMenuLandscape()
        {
            if(menuLandscape!=null)return menuLandscape;
            menuLandscape=Resources.Load<Texture2D>("Interface183/RiverHarbor");
            if(menuLandscape!=null)return menuLandscape;
            const int width=768,height=432;
            menuLandscape=new Texture2D(width,height,TextureFormat.RGBA32,false)
                {name="Frontier cartography",hideFlags=HideFlags.DontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[width*height];
            var deep=new Color(.032f,.078f,.09f);
            var land=new Color(.19f,.31f,.30f);
            var river=new Color(.24f,.46f,.44f);
            var contour=new Color(.50f,.63f,.51f);
            float Stroke(float distance,float inner,float outer)
                =>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(inner,outer,distance));
            for(int y=0;y<height;y++)
            {
                float v=(y+.5f)/height;
                float current=.56f+.09f*Mathf.Sin(v*8.4f+.7f)+.036f*Mathf.Sin(v*21f);
                for(int x=0;x<width;x++)
                {
                    float u=(x+.5f)/width;
                    float heightField=.65f*Mathf.PerlinNoise(4+u*3.6f,2+v*3.1f)
                        +.25f*Mathf.PerlinNoise(11+u*8.6f,5+v*8.1f)
                        +.10f*Mathf.PerlinNoise(17+u*21f,6+v*17f);
                    float light=Mathf.Clamp01(.18f+heightField*.72f+v*.19f);
                    float artWeight=Mathf.SmoothStep(.23f,1,Mathf.InverseLerp(.05f,.53f,u))*Mathf.SmoothStep(.3f,1,v);
                    var color=Color.Lerp(deep,land,light*artWeight);
                    float line=Mathf.Abs(Mathf.Repeat(heightField*18,1)-.5f);
                    color=Color.Lerp(color,contour,Stroke(line,.016f,.055f)*artWeight*.26f);
                    float channel=Mathf.Abs(u-current);
                    float water=Stroke(channel,.011f,.023f);
                    color=Color.Lerp(color,river,water*artWeight*.58f);
                    float bank=Stroke(Mathf.Abs(channel-.022f),.0005f,.003f);
                    color=Color.Lerp(color,contour,bank*artWeight*.18f);
                    float grid=Mathf.Min(Mathf.Abs(Mathf.Repeat(u*12,1)-.5f),Mathf.Abs(Mathf.Repeat(v*7,1)-.5f));
                    color=Color.Lerp(color,contour,Stroke(grid,.006f,.017f)*artWeight*.10f);
                    pixels[x+y*width]=color;
                }
            }
            menuLandscape.SetPixels32(pixels);
            menuLandscape.Apply(false,true);
            return menuLandscape;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HarborShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            for(int i=-1;i<=16;i++)
            {
                float t=Mathf.Max(0,i/16f);
                float x=i<0?r.xMin:r.xMax-510+510*t;
                float opacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1,t));
                Color32 low=new Color(.062f,.050f,.04f,.94f*opacity);
                Color32 high=new Color(.058f,.065f,.071f,.88f*opacity);
                int k=mesh.currentVertCount;
                mesh.AddVert(new Vector3(x,r.yMin),low,Vector2.zero);
                mesh.AddVert(new Vector3(x,r.yMax),high,Vector2.up);
                if(k==0)continue;
                mesh.AddTriangle(k-2,k-1,k+1);
                mesh.AddTriangle(k-2,k+1,k);
            }
        }
    }
}
