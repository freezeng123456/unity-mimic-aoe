using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private const float MenuDesignWidth=1440;
        private const float MenuDesignHeight=800;
        private static readonly Color MenuBrass=new Color(.91f,.77f,.49f);
        private static readonly Color MenuText=new Color(.94f,.91f,.82f);
        private static readonly Color MenuSoftText=new Color(.69f,.77f,.74f);
        private static readonly Color MenuStroke=new Color(.46f,.58f,.51f,.46f);
        private static Texture2D menuLandscape;

        private void BuildMainMenu(Transform parent)
        {
            var landscape=Rect(parent,"Painted frontier map",new Rect());
            Fill(landscape);
            var backdrop=landscape.gameObject.AddComponent<RawImage>();
            backdrop.texture=MainMenuLandscape();
            backdrop.raycastTarget=false;

            var composition=Rect(parent,"Main menu composition",new Rect(0,0,MenuDesignWidth,MenuDesignHeight));
            composition.anchorMin=composition.anchorMax=composition.pivot=new Vector2(.5f,.5f);
            composition.anchoredPosition=Vector2.zero;

            MenuCaption(composition,"INDEPENDENT REAL-TIME STRATEGY",new Rect(35,46,770,30));
            MenuLine(composition,new Rect(35,88,90,2),MenuBrass);
            MenuTitle(composition,"FRONTIER",new Rect(29,99,806,107),78,MenuText);
            MenuTitle(composition,"RECKONING",new Rect(26,184,830,122),105,MenuBrass);
            Label(composition,"Build an economy, advance through five eras\nand command your army across the frontier.",
                new Rect(36,322,760,72),23,MenuText);
            Label(composition,$"{game.Rules.civs.Length} CIVILIZATIONS     /     {game.Rules.ages.Length} ERAS     /     {game.Rules.deckCapacity}-CARD DECKS",
                new Rect(36,406,800,28),14,MenuSoftText);

            MenuCaption(composition,"CAMPAIGNS & PRACTICE",new Rect(35,464,760,22));
            MenuLine(composition,new Rect(260,475,553,1),MenuStroke);
            MenuButton(composition,"GUIDED LESSONS",new Rect(35,496,250,50),()=>ShowGuidedLibrary(GuidedPlayKind.Lesson));
            MenuButton(composition,"RIVER CAMPAIGN",new Rect(299,496,250,50),()=>ShowGuidedLibrary(GuidedPlayKind.Campaign));
            MenuButton(composition,"HISTORICAL BATTLES",new Rect(563,496,250,50),()=>ShowGuidedLibrary(GuidedPlayKind.HistoricalBattle),
                "Play original retreat and siege scenarios based on historical battles.");
            MenuButton(composition,"CLASSIC CIVILIZATIONS",new Rect(35,557,250,50),ShowClassicCivilizations,
                "Practice economy and military control with four classic civilizations.");
            MenuButton(composition,"SCENARIO WORKSHOP",new Rect(299,557,250,50),()=>game.OpenScenarioEditor(),
                "Paint terrain, shape rivers, place armies and build original missions.");
            MenuButton(composition,"MAP, SEED & OBJECTIVES",new Rect(563,557,250,50),ShowMapOptions,
                "Preview terrain, enter a seed and choose a map objective.");

            MenuCaption(composition,"CONTINUE & CONNECT",new Rect(35,635,760,22));
            MenuLine(composition,new Rect(236,646,577,1),MenuStroke);
            MenuButton(composition,"LOAD SAVED MATCH",new Rect(35,665,250,50),()=>ShowSaveSlots(false),
                "Continue a local match, including AI and production progress.");
            MenuButton(composition,"RECORDING LIBRARY",new Rect(299,665,250,50),ShowReplayLibrary);
            MenuButton(composition,"LAN CO-OP",new Rect(563,665,250,50),ShowLanOptions);
            MenuButton(composition,"SETTINGS",new Rect(35,742,160,38),ShowSettings);
            Label(composition,"Frontier Reckoning · Independent RTS",new Rect(217,752,600,24),13,MenuSoftText);
            BuildSkirmishCard(composition);
        }

        private void BuildSkirmishCard(Transform parent)
        {
            var setup=Panel(parent,"Skirmish configuration",new Rect(895,16,510,766),new Color(.048f,.10f,.109f,.97f));
            setup.GetComponent<Image>().raycastTarget=false;
            MenuLine(setup,new Rect(0,0,510,2),MenuBrass);
            MenuLine(setup,new Rect(0,2,1,764),MenuStroke);
            MenuLine(setup,new Rect(509,2,1,764),MenuStroke);
            MenuLine(setup,new Rect(0,765,510,1),MenuStroke);

            MenuCaption(setup,"MATCH SETUP",new Rect(27,23,456,25));
            MenuTitle(setup,"LOCAL SKIRMISH",new Rect(26,48,458,45),33,MenuText);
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
            label.fontStyle=FontStyle.Bold;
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
            surface.color=primary?MenuBrass:new Color(.135f,.23f,.232f,.91f);
            var colors=button.colors;
            colors.normalColor=Color.white;colors.highlightedColor=new Color(1.22f,1.16f,1.05f);
            colors.selectedColor=new Color(1.12f,1.1f,1.02f);colors.pressedColor=new Color(.78f,.8f,.8f);
            colors.disabledColor=new Color(.45f,.51f,.5f,.82f);colors.fadeDuration=.09f;
            button.colors=colors;
            var label=button.GetComponentInChildren<Text>();
            Position(label.rectTransform,primary?10:13,4,bounds.width-(primary?20:24),bounds.height-8);
            label.alignment=primary?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.color=primary?new Color(.045f,.10f,.104f):MenuText;
            label.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=primary?23:16;
            MenuLine(button.transform,new Rect(0,0,primary?bounds.width:2,primary?1:bounds.height),
                primary?new Color(1f,.90f,.66f):new Color(.48f,.65f,.59f,.68f));
        }

        private static Texture2D MainMenuLandscape()
        {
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
