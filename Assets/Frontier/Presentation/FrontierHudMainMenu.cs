using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private const float MenuDesignWidth=1440;
        private const float MenuDesignHeight=800;
        private static readonly Color MenuBrass=new Color(.95f,.77f,.45f);
        private static readonly Color MenuText=new Color(.94f,.91f,.82f);
        private static readonly Color MenuSoftText=new Color(.78f,.79f,.76f);
        private static readonly Color MenuStroke=new Color(.54f,.45f,.30f,.32f);
        private static Texture2D menuLandscape;
        private bool skirmishSetupOpen;
        private Font menuTitleFont;
        private static Font displaySong;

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
            backdrop.texture=skirmishSetupOpen?MainMenuLandscape():Resources.Load<Texture2D>("Interface332/Headland");backdrop.raycastTarget=false;
            menuTitleFont=Resources.Load<Font>("Interface183/Cinzel-Regular")??font;
            var composition=Rect(parent,"Main menu composition",new Rect(0,0,MenuDesignWidth,MenuDesignHeight));
            composition.anchorMin=composition.anchorMax=composition.pivot=new Vector2(.5f,.5f);
            composition.anchoredPosition=Vector2.zero;
            if(skirmishSetupOpen){BuildSkirmishSetup(composition);return;}

            // Fade the illustration behind the lettering without cropping it
            // into a separate panel. The composition also works at 4:3.
            var shade=Rect(composition,"Harbor shade",new Rect(-1600,-1200,2110,3200));
            shade.gameObject.AddComponent<HarborShade>().raycastTarget=false;
            var rail=Rect(composition,"Main menu rail",new Rect(0,0,356,800));
            Engraving(rail,"Compass",new Rect(99,0,158,63));
            var first=MenuTitle(rail,"FRONTIER",new Rect(52,30,250,54),41,MenuText);
            var last=MenuTitle(rail,"RECKONING",new Rect(52,79,250,44),33,MenuBrass);
            if(backdrop.texture!=null)
            {
                // Keep light under the shaded menu rail and outside the input path.
                var light=Rect(landscape,"Harbor light",new Rect());
                Fill(light);
                light.gameObject.AddComponent<HarborLight>().Bind(this,backdrop,first,last);
            }
            TitleRule(rail,0,166,356);
            MenuLozenge(rail,178,166,7,MenuBrass);
            int row=0;
            void Entry(string key,string caption,Action action)
            {
                float top=188+row*42+(row>=5?19:0)+(row>=8?19:0);
                if(row==5 || row==8)TitleRule(rail,71,top-10,214);
                var button=MenuButton(rail,key,new Rect(8,top,340,41),action);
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
            MenuButton(rail,"QUIT",new Rect(8,702,340,40),()=>Application.Quit());
            Label(rail,$"v{Application.version} · {GameController.ClientBuild}",new Rect(0,758,356,28),14,MenuSoftText).alignment=TextAnchor.MiddleCenter;
        }

        private void BuildSkirmishSetup(Transform parent)
        {
            var setup=Panel(parent,"Skirmish configuration",new Rect(18,16,1404,766),background);
            setup.GetComponent<Image>().raycastTarget=false;
            BindCover(setup);
            var vista=Engraving(setup,"Headland",new Rect(18,16,1368,75));
            vista.uvRect=new Rect(.035f,.567f,.93f,.094f);
            vista.color=new Color(.81f,.84f,.87f,.52f);
            Engraving(setup,"Compass",new Rect(634,21,136,55));
            MenuTitle(setup,"Skirmish",new Rect(78,19,506,64),36,MenuText);
            TitleRule(setup,25,92,1354);
            MenuButton(setup,game.SkirmishModeLabel+" / ROSTER",new Rect(45,99,640,44),ShowRoster,selector:true);
            MenuButton(setup,$"ERA LIMIT: {game.AgeLimit} / {game.Rules.ages.Length}",new Rect(705,99,230,44),
                ()=>{game.AgeLimit=game.AgeLimit==3?game.Rules.ages.Length:3;ShowMenu();},selector:true);
            MenuButton(setup,game.SelectedTeamResources?"TEAM RESOURCES: ON":"TEAM RESOURCES: OFF",new Rect(970,99,380,44),
                ()=>{game.SelectedTeamResources=!game.SelectedTeamResources;ShowMenu();},
                "Allies share food, wood and coin. Population and special currencies remain individual.",selector:true);

            Insignia(setup,new Rect(48,171,160,160),game.PlayerCivilization);
            MenuCaption(setup,"PLAYER",new Rect(232,169,400,24));
            MenuButton(setup,"YOU: "+game.Rules.Civ(game.PlayerCivilization).name,new Rect(226,204,658,48),
                ()=>ShowCivilizations(false,0),selector:true);
            var summary=Label(setup,TraditionLocation(game.PlayerCivilization)+"\n"+game.Rules.Civ(game.PlayerCivilization).description,new Rect(232,261,660,92),16,MenuSoftText);
            summary.gameObject.name="Civilization summary";
            summary.resizeTextForBestFit=true;summary.resizeTextMinSize=14;summary.resizeTextMaxSize=16;
            summary.horizontalOverflow=HorizontalWrapMode.Wrap;summary.verticalOverflow=VerticalWrapMode.Truncate;

            Insignia(setup,new Rect(48,369,160,160),game.OpponentCivilization);
            MenuCaption(setup,"OPPONENT",new Rect(232,367,400,24));
            MenuButton(setup,"AI: "+game.Rules.Civ(game.OpponentCivilization).name,new Rect(226,402,658,48),
                ()=>ShowCivilizations(true,0),selector:true);
            var difficulty=game.Rules.Difficulty(game.OpponentDifficulty);
            MenuButton(setup,"AI DIFFICULTY: "+(difficulty?.name?.ToUpperInvariant()??"INVALID"),new Rect(226,462,658,44),
                ()=>{game.CycleDifficulty();ShowMenu();},difficulty?.description??game.DifficultyReason,selector:true);

            var authored=game.SelectedScenario;
            var preview=authored==null?new World(game.Rules,game.MatchSeed,game.RosterCivilizations(),game.RosterTeams(),game.AgeLimit,game.SelectedMap):
                new World(game.Rules,authored,game.RosterCivilizations(),game.RosterTeams(),game.AgeLimit);
            var map=Rect(setup,"Setup terrain preview",new Rect(980,166,360,360)).gameObject.AddComponent<RawImage>();
            Gilt(map.rectTransform);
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

            TitleRule(setup,35,552,860);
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

        private static readonly string[] Emblems=
        {
            "coast","river","france","ottoman","wayfarer","highland","portuguese","spanish","german",
            "swedish","japanese","chinese","indian","russia","hausa","ethiopia","inca","haudenosaunee",
            "aztec","italian","malta","lakota","usa","mexico","denmark","poland"
        };

        void Insignia(Transform parent,Rect bounds,string civilization)
        {
            int index=Array.IndexOf(Emblems,civilization);
            if(index<0)index=26; // Reserve the anchor for unassigned seats.
            int sheet=index/9,column=index%3,row=index/3%3;
            // Each hand-painted sheet has its own spacing and rim diameter.
            var center=sheet==0?new Vector2(216+405*column,212+402*row):
                sheet==1?new Vector2(209+415*column,208+408*row):new Vector2(219+404*column,210+398*row);
            float radius=sheet==0?194:sheet==1?191:187;
            var seal=Rect(parent,"Enamel seal",bounds).gameObject.AddComponent<EnamelSeal>();
            seal.raycastTarget=false;
            seal.texture=Resources.Load<Texture2D>("Interface332/Insignia"+sheet);
            seal.uvRect=new Rect((center.x-radius)/1254f,1-(center.y+radius)/1254f,2*radius/1254f,2*radius/1254f);
            var shadow=seal.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0,0,0,.63f);
            shadow.effectDistance=new Vector2(1,-3);
        }

        void DescribeCivilization(Button entry,CivDef civ,bool chosen)
        {
            var label=entry.GetComponentInChildren<FrontierInterfaceText>();
            label.text=(chosen?"[SELECTED] ":"")+civ.name.ToUpperInvariant();
            Position(label.rectTransform,126,19,260,43);
            label.color=gold;label.fontSize=22;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=15;label.resizeTextMaxSize=22;
            label.verticalOverflow=VerticalWrapMode.Truncate;
            Insignia(entry.transform,new Rect(14,40,99,99),civ.id);
            var details=Label(entry.transform,civ.description,new Rect(126,64,259,112),16,MenuText);
            details.resizeTextForBestFit=true;details.resizeTextMinSize=12;details.resizeTextMaxSize=16;
            details.verticalOverflow=VerticalWrapMode.Truncate;
            if(chosen)
            {
                entry.image.color=new Color(.43f,.17f,.10f,.74f);
                Gilt((RectTransform)entry.transform,true);
            }
        }

        private void MenuCaption(Transform parent,string text,Rect bounds)
        {
            var label=Label(parent,text,bounds,14,MenuBrass);
            label.fontStyle=FontStyle.Bold;
        }

        private TitleLeaf MenuTitle(Transform parent,string text,Rect bounds,int size,Color color)
        {
            var label=Label(parent,text,bounds,size,color);
            label.SetLatinFont(menuTitleFont??font);
            label.fontStyle=FontStyle.Normal;
            label.alignment=TextAnchor.MiddleCenter;
            var leaf=label.gameObject.AddComponent<TitleLeaf>();
            var relief=label.gameObject.AddComponent<Shadow>();
            relief.effectColor=new Color(.13f,.05f,.01f,.97f);relief.effectDistance=new Vector2(1.5f,-2);
            return leaf;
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
            first.fontSize=cn?66:42;
            last.fontSize=cn?66:35;
            if(cn && (Application.platform==RuntimePlatform.OSXPlayer||Application.platform==RuntimePlatform.OSXEditor))
            {
                if(displaySong==null)
                    displaySong=Font.CreateDynamicFontFromOSFont("Songti SC",66);
                if(displaySong!=null&&displaySong.HasCharacter('烽')&&displaySong.HasCharacter('纪')&&displaySong.HasCharacter('岸')&&displaySong.HasCharacter('元'))
                    first.font=last.font=displaySong;
            }
            Position(first.rectTransform,cn?31:0,cn?64:63,cn?154:356,cn?93:55);
            Position(last.rectTransform,cn?171:0,cn?64:108,cn?154:356,cn?93:48);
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
            if(!navigation)DressCommand(button,bounds,primary);
            var label=button.GetComponentInChildren<FrontierInterfaceText>();
            Position(label.rectTransform,primary?10:13,4,bounds.width-(primary?20:24),bounds.height-8);
            label.alignment=primary?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.color=primary?new Color(.98f,.89f,.68f):MenuText;
            string caption=System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(title.ToLowerInvariant());
            if(title.StartsWith("AI",StringComparison.Ordinal))caption="AI"+caption.Substring(2);
            label.text=title=="LAN CO-OP"?"LAN multiplayer":caption;
            label.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;
            if(navigation)
            {
                surface.color=Color.clear;
                label.SetLatinFont(menuTitleFont??font);
                label.fontSize=22;
                label.alignment=TextAnchor.MiddleCenter;
                label.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.82f);
                var ribbon=Mount((RectTransform)button.transform,Metalwork.Style.Ribbon);
                ribbon.transform.SetAsFirstSibling();
                button.targetGraphic=ribbon;
                var colors=button.colors;
                colors.normalColor=new Color(1,1,1,title=="SKIRMISH"?.72f:0);
                colors.highlightedColor=Color.white;
                colors.selectedColor=new Color(1,1,1,.67f);
                colors.pressedColor=new Color(.73f,.7f,.65f);
                colors.fadeDuration=.14f;
                button.colors=colors;
                ribbon.canvasRenderer.SetColor(colors.normalColor);
            }
            label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=primary?23:navigation?22:18;
            if(selector)
            {
                label.rectTransform.sizeDelta-=new Vector2(20,0);
                var arrow=Label(button.transform,"›",new Rect(bounds.width-27,4,17,bounds.height-8),20,MenuBrass);
                arrow.alignment=TextAnchor.MiddleCenter;
            }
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

    internal sealed class EnamelSeal : RawImage
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds=rectTransform.rect;
            mesh.AddVert(bounds.center,color,uvRect.center);
            const int steps=64;
            for(int i=0;i<steps;i++)
            {
                float angle=i*(2*Mathf.PI/steps);
                Vector2 ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.5f;
                mesh.AddVert(bounds.center+Vector2.Scale(bounds.size,ray),color,uvRect.center+Vector2.Scale(uvRect.size,ray));
                mesh.AddTriangle(0,(i+1)%steps+1,i+1);
            }
        }
    }

    // Coordinates are in the uncropped 800 x 450 design view of Headland.
    // The reflection breaks at each ship, pier and headland in the painting.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HarborLight : MaskableGraphic
    {
        static readonly Vector2[] Water={
            new Vector2(502,163),new Vector2(497,168),new Vector2(506,171),
            new Vector2(491,176),new Vector2(502,180),new Vector2(493,184),
            new Vector2(480,200),new Vector2(468,204),new Vector2(478,207),
            new Vector2(464,212),new Vector2(473,217),new Vector2(467,222),
            new Vector2(477,240),new Vector2(463,244),new Vector2(471,248),
            new Vector2(462,252),new Vector2(469,256),new Vector2(456,261),
            new Vector2(449,310),new Vector2(440,315),new Vector2(450,318)
        };
        FrontierHud hud;
        RawImage painting;
        TitleLeaf first,last;
        float elapsed;
        int tick;
        Vector2 origin,scale;

        public void Bind(FrontierHud owner,RawImage image,TitleLeaf a,TitleLeaf b)
        {
            raycastTarget=false;
            hud=owner;painting=image;first=a;last=b;
        }

        void Update()
        {
            if(hud==null||hud.ModalVisible)return;
            elapsed+=Mathf.Min(Time.unscaledDeltaTime,.1f);
            int frame=(int)(elapsed*30);
            if(tick==frame)return;
            tick=frame;
            SetVerticesDirty();
            // A brief shared reflection every thirteen seconds, in rail coordinates.
            float x=Mathf.Repeat(elapsed,13)*155-126;
            first.Glint(x);last.Glint(x);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(painting==null)return;
            var uv=painting.uvRect;
            if(uv.width<=0||uv.height<=0)return;
            var r=rectTransform.rect;
            scale=new Vector2(r.width/(800*uv.width),r.height/(450*uv.height));
            origin=new Vector2(r.xMin-800*uv.x*scale.x,r.yMax+450*(1-uv.yMax)*scale.y);
            for(int i=0;i<Water.Length;i++)
            {
                var p=Water[i];
                float phase=i*2.4f+elapsed*(1.8f+.37f*(i%5));
                float crest=.5f+.5f*Mathf.Sin(phase);
                float intensity=crest*crest;
                float width=(3.2f+1.35f*(i%4))*(.65f+.6f*crest);
                p.x+=1.55f*Mathf.Cos(phase*.63f);
                p.y+=.52f*Mathf.Sin(phase*.74f);
                Glow(mesh,p,width*1.6f,2.3f,new Color(1,.78f,.32f,.28f*intensity));
                Glow(mesh,p,width,.82f,new Color(1,.98f,.76f,.89f*intensity));
            }

            // A few windborne cinders rise through the foreground, then cool.
            for(int i=0;i<7;i++)
            {
                float t=Mathf.Repeat(elapsed/(5.4f+.47f*i)+i*.618f,1);
                float heat=Mathf.Sin(Mathf.PI*t);
                float drift=t*8+i*5.2f;
                var p=new Vector2(289+i*47-27*t+4*Mathf.Sin(drift),455-(67+i%3*19)*t+2*Mathf.Cos(drift));
                float radius=.7f+(i%3)*.19f;
                Glow(mesh,p,3*radius,3*radius,new Color(1,.43f,.12f,.23f*heat));
                Glow(mesh,p,radius,radius*1.3f,new Color(1,.83f-.3f*t,.32f,.86f*heat));
            }
        }

        void Glow(VertexHelper mesh,Vector2 at,float w,float h,Color light)
        {
            if(light.a<.01f)return;
            Vector2 p=origin+new Vector2(at.x*scale.x,-at.y*scale.y);
            int k=mesh.currentVertCount;
            mesh.AddVert(p,light,Vector2.zero);
            light.a=0;
            mesh.AddVert(p+Vector2.left*(w*scale.x),light,Vector2.zero);
            mesh.AddVert(p+Vector2.up*(h*scale.y),light,Vector2.zero);
            mesh.AddVert(p+Vector2.right*(w*scale.x),light,Vector2.zero);
            mesh.AddVert(p+Vector2.down*(h*scale.y),light,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k,k+2,k+3);
            mesh.AddTriangle(k,k+3,k+4);mesh.AddTriangle(k,k+4,k+1);
        }
    }

    internal sealed class TitleLeaf : BaseMeshEffect
    {
        float glint=-126;
        public void Glint(float x)
        {
            if(x>470 && glint>470)return;
            glint=x;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if(!IsActive())return;
            var rect=graphic.rectTransform.rect;
            UIVertex vertex=default;
            for(int i=0;i<mesh.currentVertCount;i++)
            {
                mesh.PopulateUIVertex(ref vertex,i);
                float t=Mathf.InverseLerp(rect.yMin+rect.height*.16f,rect.yMax,vertex.position.y);
                Color gold=Color.Lerp(new Color(.78f,.47f,.18f),new Color(1,.98f,.80f),t);
                float x=graphic.rectTransform.anchoredPosition.x+vertex.position.x-vertex.position.y*.28f;
                float shine=Mathf.SmoothStep(0,1,1-Mathf.Abs(x-glint)/70);
                vertex.color=Color.Lerp(gold,new Color(1,.98f,.78f),.42f*shine);
                mesh.SetUIVertex(vertex,i);
            }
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
                float opacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.49f,1,t));
                Color32 low=new Color(.013f,.031f,.049f,.92f*opacity);
                Color32 high=new Color(.022f,.044f,.066f,.84f*opacity);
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
