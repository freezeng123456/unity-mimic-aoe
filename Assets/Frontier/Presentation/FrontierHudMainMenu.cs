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
        private static Texture2D menuShade;
        private Font menuTitleFont;

        private void BuildMainMenu(Transform parent)
        {
            var landscape=Rect(parent,"Painted frontier map",new Rect());
            Fill(landscape);
            var backdrop=landscape.gameObject.AddComponent<RawImage>();
            backdrop.texture=MainMenuLandscape();
            backdrop.raycastTarget=false;
            var shade=Rect(parent,"Landscape shade",new Rect());Fill(shade);
            var shadeImage=shade.gameObject.AddComponent<RawImage>();shadeImage.raycastTarget=false;
            if(menuShade==null)
            {
                menuShade=new Texture2D(64,1,TextureFormat.RGBA32,false){name="Menu readability gradient",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp};
                for(int x=0;x<64;x++)
                    menuShade.SetPixel(x,0,new Color(.025f,.018f,.012f,Mathf.Lerp(.91f,.12f,Mathf.SmoothStep(0,1,x/63f))));
                menuShade.Apply(false,true);
            }
            shadeImage.texture=menuShade;
            menuTitleFont=Resources.Load<Font>("Interface183/Cinzel-Regular")??font;

            var composition=Rect(parent,"Main menu composition",new Rect(0,0,MenuDesignWidth,MenuDesignHeight));
            composition.anchorMin=composition.anchorMax=composition.pivot=new Vector2(.5f,.5f);
            composition.anchoredPosition=Vector2.zero;

            MenuTitle(composition,"FRONTIER",new Rect(51,74,780,83),64,MenuText);
            MenuTitle(composition,"RECKONING",new Rect(47,144,800,108),86,MenuBrass);
            MenuLine(composition,new Rect(57,274,610,1),MenuStroke);

            MenuButton(composition,"RIVER CAMPAIGN",new Rect(55,322,338,50),()=>ShowGuidedLibrary(GuidedPlayKind.Campaign));
            MenuButton(composition,"HISTORICAL BATTLES",new Rect(55,384,338,50),()=>ShowGuidedLibrary(GuidedPlayKind.HistoricalBattle),
                "Play original retreat and siege scenarios based on historical battles.");
            MenuButton(composition,"GUIDED LESSONS",new Rect(55,446,338,50),()=>ShowGuidedLibrary(GuidedPlayKind.Lesson));
            MenuButton(composition,"CLASSIC CIVILIZATIONS",new Rect(55,508,338,50),ShowClassicCivilizations,
                "Practice economy and military control with four classic civilizations.");
            MenuButton(composition,"LAN CO-OP",new Rect(419,322,338,50),ShowLanOptions);
            MenuButton(composition,"RECORDING LIBRARY",new Rect(419,384,338,50),ShowReplayLibrary);
            MenuButton(composition,"SCENARIO WORKSHOP",new Rect(419,446,338,50),()=>game.OpenScenarioEditor(),
                "Paint terrain, shape rivers, place armies and build original missions.");
            MenuButton(composition,"MAP, SEED & OBJECTIVES",new Rect(419,508,338,50),ShowMapOptions,
                "Preview terrain, enter a seed and choose a map objective.");
            MenuLine(composition,new Rect(57,597,700,1),MenuStroke);
            MenuButton(composition,"LOAD SAVED MATCH",new Rect(55,623,338,50),()=>ShowSaveSlots(false),
                "Continue a local match, including AI and production progress.");
            MenuButton(composition,"SETTINGS",new Rect(419,623,338,50),ShowSettings);
            BuildSkirmishCard(composition);
        }

        private void BuildSkirmishCard(Transform parent)
        {
            var setup=Panel(parent,"Skirmish configuration",new Rect(895,16,510,766),new Color(.055f,.043f,.029f,.93f));
            setup.GetComponent<Image>().raycastTarget=false;
            MenuLine(setup,new Rect(0,0,510,2),MenuBrass);
            MenuLine(setup,new Rect(0,2,1,764),MenuStroke);
            MenuLine(setup,new Rect(509,2,1,764),MenuStroke);
            MenuLine(setup,new Rect(0,765,510,1),MenuStroke);

            MenuTitle(setup,"Skirmish",new Rect(26,35,458,49),35,MenuText);
            MenuButton(setup,"YOU: "+game.Rules.Civ(game.PlayerCivilization).name,new Rect(27,100,222,50),
                ()=>ShowCivilizations(false,0),"Choose an economy, military roster and age progression.");
            MenuButton(setup,"AI: "+game.Rules.Civ(game.OpponentCivilization).name,new Rect(261,100,222,50),
                ()=>ShowCivilizations(true,0));
            var difficulty=game.Rules.Difficulty(game.OpponentDifficulty);
            string description=difficulty?.description??game.DifficultyReason;
            MenuButton(setup,"AI DIFFICULTY: "+(difficulty?.name?.ToUpperInvariant()??"INVALID"),new Rect(27,160,276,48),
                ()=>{game.CycleDifficulty();ShowMenu();},description);
            MenuButton(setup,$"ERA LIMIT: {game.AgeLimit} / {game.Rules.ages.Length}",new Rect(315,160,168,48),
                ()=>{game.AgeLimit=game.AgeLimit==3?game.Rules.ages.Length:3;ShowMenu();});
            var difficultyNote=Label(setup,description,new Rect(28,218,453,40),15,MenuSoftText);
            difficultyNote.resizeTextForBestFit=true;difficultyNote.resizeTextMinSize=13;difficultyNote.resizeTextMaxSize=15;
            difficultyNote.verticalOverflow=VerticalWrapMode.Truncate;
            MenuButton(setup,game.SkirmishModeLabel+" / ROSTER",new Rect(27,264,456,44),ShowRoster);

            MenuLine(setup,new Rect(27,324,456,1),MenuStroke);
            MenuButton(setup,"MAP: "+game.MapName,new Rect(27,342,456,48),()=>{game.CycleMap();ShowMenu();},
                "Cycle authored and seeded maps. MAP, SEED & OBJECTIVES has terrain and mission rules.");
            var summary=Label(setup,"SEED "+game.MatchSeed+" · "+game.Rules.Civ(game.PlayerCivilization).description,
                new Rect(28,401,452,96),17,MenuSoftText);
            summary.gameObject.name="Civilization summary";
            summary.resizeTextForBestFit=true;summary.resizeTextMinSize=14;summary.resizeTextMaxSize=17;
            summary.horizontalOverflow=HorizontalWrapMode.Wrap;summary.verticalOverflow=VerticalWrapMode.Truncate;

            MenuCaption(setup,"HOME CITY DECK",new Rect(27,505,456,24));
            MenuButton(setup,"PRESET: "+game.DeckPreset.ToUpperInvariant(),new Rect(27,536,158,46),()=>
            {
                string[] presets={"economy","military","technology"};
                game.DeckPreset=presets[(Array.IndexOf(presets,game.DeckPreset)+1)%presets.Length];
                game.ResetDeckPreset();ShowMenu();
            },"Economy, military and technology plans use different cards. Edit any preset before play.");
            MenuButton(setup,"EDIT DECK "+game.SelectedDeck.Count+"/"+game.Rules.deckCapacity,new Rect(194,536,146,46),
                ()=>ShowDeckEditor(0));
            MenuButton(setup,"SAVED DECKS",new Rect(349,536,134,46),()=>ShowSavedDecks(0,true),
                "Save and choose named shipment decks for this civilization.");
            if(game.SelectedObjective==World.IndependenceMode)
                DeckPlanLabel(setup,"Independence · Deck reserved for shipment modes",new Rect(27,591,456,18),12,MenuSoftText);
            else if(!string.IsNullOrEmpty(game.SelectedSavedDeckName))
                DeckPlanLabel(setup,"Next match: "+game.SelectedSavedDeckName,new Rect(27,591,456,18),12,MenuSoftText);
            string reason=DeckLibrary.Validate(game.Rules,game.PlayerCivilization,game.SelectedDeck);
            if(reason=="")reason=game.DifficultyReason;
            if(reason=="")reason=game.RosterReason;
            MenuButton(setup,"BEGIN SKIRMISH",new Rect(27,619,456,67),()=>{game.Autoplay=false;game.StartMatch();},
                reason,reason=="",true);
            MenuButton(setup,"QUIT",new Rect(27,706,456,36),()=>Application.Quit());
        }

        private void MenuCaption(Transform parent,string text,Rect bounds)
        {
            var label=Label(parent,text,bounds,14,MenuBrass);
            label.fontStyle=FontStyle.Bold;
        }

        private void MenuTitle(Transform parent,string text,Rect bounds,int size,Color color)
        {
            var label=Label(parent,text,bounds,size,color);
            label.font=menuTitleFont??font;
            label.fontStyle=FontStyle.Normal;
        }

        private void MenuLine(Transform parent,Rect bounds,Color color)
        {
            Panel(parent,"Decorative rule",bounds,color).GetComponent<Image>().raycastTarget=false;
        }

        private void MenuButton(Transform parent,string title,Rect bounds,Action action,string hint="",bool enabled=true,bool primary=false)
        {
            var button=Button(parent,title,bounds,action,hint,enabled);
            var surface=button.GetComponent<Image>();
            button.targetGraphic=surface;
            bool navigation=parent.name=="Main menu composition";
            surface.color=primary?new Color(.38f,.28f,.13f,.96f):new Color(.10f,.075f,.046f,navigation?.38f:.76f);
            var colors=button.colors;
            colors.normalColor=Color.white;colors.highlightedColor=new Color(1.22f,1.16f,1.05f);
            colors.selectedColor=new Color(1.12f,1.1f,1.02f);colors.pressedColor=new Color(.78f,.8f,.8f);
            colors.disabledColor=new Color(.46f,.43f,.37f,.82f);colors.fadeDuration=.12f;
            button.colors=colors;
            var label=button.GetComponentInChildren<Text>();
            Position(label.rectTransform,primary?10:13,4,bounds.width-(primary?20:24),bounds.height-8);
            label.alignment=primary?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.color=primary?new Color(.98f,.89f,.68f):MenuText;
            label.text=System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(title.ToLowerInvariant());
            if(title.StartsWith("AI",StringComparison.Ordinal))label.text="AI"+label.text.Substring(2);
            if(title=="LAN CO-OP")label.text="LAN co-op";
            label.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;
            if(navigation)label.font=menuTitleFont??font;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=primary?23:navigation?21:16;
            MenuLine(button.transform,new Rect(0,bounds.height-1,bounds.width,1),
                primary?new Color(.77f,.64f,.39f,.9f):MenuStroke);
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
}
