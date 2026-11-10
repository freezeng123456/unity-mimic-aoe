using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud : MonoBehaviour
    {
        private GameController game;
        private Canvas canvas;
        private Transform root,gamePanel,menuPanel,modal;
        private Transform actionPanel,queuePanel;
        private RectTransform minimapRect;
        private Text resources,selection,details,notice,help,orders,clockLabel,homeTransit,homeTitle,objectiveLabel;
        public string ResourceSummary => resources != null ? resources.text : "";
        public string OrderSummary=>orders!=null?orders.text:"";
        public int ResourceSummaryFrame { get; private set; } = -1;
        public float ResourceSummaryTime { get; private set; }
        public string ResourceSummaryMatchId { get; private set; } = "";
        private readonly List<Button> homeButtons=new List<Button>();
        private readonly List<CardDef> homeCards=new List<CardDef>();
        private readonly List<string> homeReasons=new List<string>();
        private Image dragBox;
        private Font font;
        private int actionKey,actionEntity=-1;
        private readonly List<int> actionSelection=new List<int>();
        private bool batchTraining,lastShift;
        private bool traceInput,uiLayoutDirty;
        private int uiLayoutFrame=-1;
        private UiPointerDispatcher uiPointer;
        private float refreshAt;
        private readonly List<RaycastResult> hits=new List<RaycastResult>();
        private PointerEventData hoverPointer;
        private EventSystem hoverEventSystem;
        private struct ResourceDisplay
        {
            public Cost amount;public float xp,threshold;public int used,reserved,capacity,age,shipments,export,influence;
            public bool Same(ResourceDisplay b)=>amount.food==b.amount.food&&amount.wood==b.amount.wood&&amount.coin==b.amount.coin&&xp==b.xp&&threshold==b.threshold&&used==b.used&&reserved==b.reserved&&capacity==b.capacity&&age==b.age&&shipments==b.shipments&&export==b.export&&influence==b.influence;
        }
        private ResourceDisplay lastResources;
        private Text lastResourceLabel,lastClockLabel;
        private int lastClockSeconds=-1,lastIdle=-1,lastCeasefireSeconds=-1;
        private Text lastObjectiveLabel;
        private World lastObjectiveWorld;
        private float lastObjectiveTime=-1;
        private int lastObjectiveEvents=-1,lastObjectiveWinner=-3,lastObjectivePlayer=-1;
        private void RaycastHover(Vector2 pointer)
        {
            hits.Clear();var current=EventSystem.current;if(current==null)return;
            if(hoverPointer==null||hoverEventSystem!=current){hoverEventSystem=current;hoverPointer=new PointerEventData(current);}
            hoverPointer.Reset();hoverPointer.position=pointer;current.RaycastAll(hoverPointer,hits);
        }
        internal bool PendingInputLayout=>uiLayoutDirty;
        internal bool InputLayoutReady=>!uiLayoutDirty||Time.frameCount>uiLayoutFrame;
        private void MarkUiLayoutDirty(){uiLayoutDirty=true;uiLayoutFrame=Time.frameCount;}
        public bool ModalVisible=>modal!=null&&modal.gameObject.activeSelf;
        public bool ResultVisible {get;private set;}
        public string Help="";
        private readonly Color background=new Color(.065f,.104f,.12f,.98f),panelColor=new Color(.105f,.16f,.17f,.97f),gold=new Color(.82f,.72f,.43f),ink=new Color(.88f,.9f,.81f),muted=new Color(.58f,.68f,.65f);
        public void Initialize(GameController controller)
        {
            game=controller;traceInput=Array.IndexOf(Environment.GetCommandLineArgs(),"-frontierInputTrace")>=0;font=Resources.Load<Font>("Fonts/NotoSans-Regular");cjkFont=Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            var c=new GameObject("Frontier Native UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));c.transform.SetParent(transform,false);
            canvas=c.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10;root=c.transform;
            var scaler=c.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            if(EventSystem.current==null){var es=new GameObject("Frontier EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));es.transform.SetParent(transform);}
            var uiModule=EventSystem.current.GetComponent<InputSystemUIInputModule>();
            // Keep native UGUI hover/navigation; discrete clicks come from the
            // same ordered input stream as world commands, with edge positions.
            if(uiModule!=null){uiModule.leftClick=null;uiModule.rightClick=null;uiModule.middleClick=null;}
            uiPointer=new UiPointerDispatcher(EventSystem.current,traceInput);
            var drag=Panel(root,"Selection rectangle",new Rect(0,0,0,0),new Color(.6f,.8f,.56f,.12f));drag.GetComponent<Image>().raycastTarget=false;dragBox=drag.GetComponent<Image>();dragBox.gameObject.SetActive(false);
            var outline=drag.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.8f,.94f,.6f);outline.effectDistance=new Vector2(1,-1);ApplyPreferences();
        }
        public void InvalidateActions(){actionKey=int.MinValue;refreshAt=0;}
        // Selection and completed HUD actions are ordered with native input,
        // not with the next HUD Update. Keep an already-held same-context
        // gesture stable; subsequent gestures wait for new graphics to render.
        internal void EnsureActionContextCurrent()
        {
            if(game.InMenu||game.World==null||actionPanel==null)return;
            var controls=game.Controls;
            controls.PruneInvisibleSelection();
            var selected=controls.FirstSelected;int id=selected?.id??0;
            bool changed=id!=actionEntity||actionSelection.Count!=controls.Selected.Count;
            if(!changed)for(int i=0;i<actionSelection.Count;i++)if(actionSelection[i]!=controls.Selected[i]){changed=true;break;}
            int key=CurrentActionKey(selected);
            if(!changed&&(key==actionKey||(uiPointer?.IsPressed??false)))return;
            if(changed)uiPointer?.CancelWithin(actionPanel,queuePanel);
            actionEntity=id;actionSelection.Clear();actionSelection.AddRange(controls.Selected);
            actionKey=key;refreshAt=Time.unscaledTime+1;
            RebuildActions(selected);
            if(traceInput)Debug.LogFormat(LogType.Log,LogOption.NoStacktrace,null,"FRONTIER_UI context entity={0} count={1} world={2:F3} frame={3}",id,actionSelection.Count,game.World.Time,Time.frameCount);
        }
        private int CurrentActionKey(EntityState selected)
        {
            var p=game.World.Players[game.ObserverPlayer];int key=(selected?.id??0)*10000+p.age*100+p.technologies.Count*10+(selected?.queue.Count??0);
            // Orders can change through world input or the fixed-step scheduler,
            // without a HUD callback. Refresh scouting controls at that boundary.
            foreach(int id in game.Controls.Selected)
            {
                var actor=game.World.Get(id);if(actor==null||!actor.Alive)continue;
                int state=(actor.stealth?1:0)+(actor.stealthReadyAt>game.World.Time?2:0)+
                    (actor.orders.Count>0&&actor.orders.Peek().kind==OrderKind.Scout?4:0)+(actor.autoHeal?8:0);
                unchecked{key=key*31+state;}
            }
            // Arrival and release change the Ungarrison count and availability.
            // The existing pointer-capture guard still defers same-context rebuilds.
            key=unchecked((((key*397+(selected?.occupants.Count??0))*31+(selected?.shielded==true?1:0))*31+(selected?.autoRecruitPaused==true?1:0))*31+(selected?.factoryMode?.GetHashCode()??0));
            key=unchecked((key*31+(int)p.politicalPhase)*31+(selected?.def.id?.GetHashCode()??0));
            if(selected?.def.id=="trade_post")
            {
                var world=game.World;
                key=unchecked(((key*31+world.TradeRouteTier)*31+(world.TradeRouteUpgradePost?.id??0))*31+(int)selected.tradeMode);
            }
            if(selected?.def.id=="explorer"&&p.civilization==World.Portuguese)
                key=unchecked((key*31+(game.World.SpyglassCooldownRemaining(p.id)>0?1:0))*31+(game.Controls.SpyglassMode?1:0));
            if(World.IsShrine(selected?.def.id))key=unchecked(key*31+(int)game.World.ShrineOutputResource(selected));
            if(selected?.def.id==World.GreatBuddha)
                key=unchecked(key*31+(game.World.InformersReason(p.id,selected)==""?1:0));
            if(selected?.def.id==World.Daimyo)
                key=unchecked(key*31+(game.World.LandShipmentDaimyo(p.id)?.id??0));
            if(selected?.def.id==World.PorcelainTower)
                key=unchecked(key*31+(int)selected.tradeMode);
            if(selected?.def.id==World.SummerPalace)
                key=unchecked(key*31+(World.SummerPalaceBannerPaused(selected)?1:0));
            if(selected?.def.id==World.HausaUniversity)
                key=unchecked(key*31+(selected.hausaUniversityXp?1:0));
            if(selected?.def.id==World.MountainMonastery)
                key=unchecked((key*31+selected.monasteryMode)*31+(game.World.MonasteryMine(selected)?.Alive==true?1:0));
            return unchecked((key*31+(game.CanSubmitOrders?1:0))*31+(game.Controls.HealMode?1:0));
        }
        private RectTransform Rect(Transform parent,string name,Rect r,bool bottom=false)
        {
            MarkUiLayoutDirty();var go=new GameObject(name,typeof(RectTransform));var t=(RectTransform)go.transform;t.SetParent(parent,false);t.anchorMin=t.anchorMax=bottom?Vector2.zero:new Vector2(0,1);t.pivot=bottom?Vector2.zero:new Vector2(0,1);t.anchoredPosition=new Vector2(r.x,bottom?r.y:-r.y);t.sizeDelta=new Vector2(r.width,r.height);return t;
        }
        private RectTransform Panel(Transform parent,string name,Rect r,Color color,bool bottom=false)
        {var t=Rect(parent,name,r,bottom);var image=t.gameObject.AddComponent<Image>();image.color=color;return t;}
        private Text Label(Transform parent,string text,Rect r,int size=16,Color? color=null)
        {
            var t=Rect(parent,text.Length>30?text.Substring(0,30):text,r);var label=t.gameObject.AddComponent<Text>();label.font=font;foreach(char ch in text)if(ch>='\u2e80'){label.font=cjkFont??font;break;}label.fontSize=size;label.color=color??ink;label.text=text;label.raycastTarget=false;label.supportRichText=true;label.verticalOverflow=VerticalWrapMode.Overflow;return label;
        }
        private Button Button(Transform parent,string text,Rect r,Action click,string tooltip="",bool enabled=true)
        {
            var t=Panel(parent,text,r,new Color(.16f,.25f,.26f));var button=t.gameObject.AddComponent<Button>();button.interactable=enabled;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.35f,1.28f,.95f);colors.pressedColor=gold;colors.disabledColor=new Color(.45f,.51f,.5f);button.colors=colors;
            var label=Label(t,text,new Rect(10,8,r.width-20,r.height-12),15);label.alignment=TextAnchor.MiddleLeft;
            if(traceInput){var trace=t.gameObject.AddComponent<FrontierUiTrace>();trace.game=game;}
            button.onClick.AddListener(()=>
            {
                if(traceInput)Debug.LogFormat(LogType.Log,LogOption.NoStacktrace,null,"FRONTIER_UI action={0} world={1:F3} frame={2}",t.name.Replace('\n',' '),game.World?.Time??0,Time.frameCount);
                // UGUI owns this complete pointer gesture. Ordinary HUD actions
                // must not swallow the next distinct world click. Preserve the
                // transition barrier for buttons inside a modal, before click
                // can close it or replace the match. Pause/placement also guard
                // their own entry points.
                if(ModalVisible)game.Controls?.SuppressWorldInput(false);
                click();
            });var hover=t.gameObject.AddComponent<FrontierHover>();hover.hud=this;hover.message=tooltip;
            return button;
        }
        private void Fill(Transform transform)
        {var t=(RectTransform)transform;t.anchorMin=Vector2.zero;t.anchorMax=Vector2.one;t.offsetMin=t.offsetMax=Vector2.zero;}
        public void ShowMenu()
        {
            if(game.ScenarioEditorOpen&&!game.IsLan){ShowScenarioEditor();return;}
            if(game.IsLan){ShowLanLobby();return;}
            CloseModal();ResultVisible=false;if(gamePanel!=null)Destroy(gamePanel.gameObject);if(menuPanel!=null)Destroy(menuPanel.gameObject);
            menuPanel=Panel(root,"Main menu",new Rect(0,0,1600,900),background);Fill(menuPanel);
            Label(menuPanel,"FRONTIER\nRECKONING",new Rect(95,100,960,170),66,gold);
            Label(menuPanel,"A LAND OF CHOICES",new Rect(100,294,750,40),23,muted);
            Label(menuPanel,"Build an economy. Advance your age. Call for support.\nLead your army across the frontier.",new Rect(100,350,800,90),23);
            var configuration=Panel(menuPanel,"Skirmish configuration",new Rect(980,85,510,710),panelColor);
            Label(configuration,"LOCAL SKIRMISH",new Rect(28,25,450,40),26,gold);
            Button(configuration,"YOU: "+game.Rules.Civ(game.PlayerCivilization).name,new Rect(28,82,454,48),()=>ShowCivilizations(false,0),"Choose an economy, military roster and age progression.");
            Button(configuration,"AI: "+game.Rules.Civ(game.OpponentCivilization).name,new Rect(28,138,454,48),()=>ShowCivilizations(true,0));
            Button(configuration,"ERA LIMIT: "+game.AgeLimit+" / "+game.Rules.ages.Length,new Rect(28,194,454,48),()=>{game.AgeLimit=game.AgeLimit==3?game.Rules.ages.Length:3;ShowMenu();});
            var difficulty=game.Rules.Difficulty(game.OpponentDifficulty);
            Button(configuration,"AI DIFFICULTY: "+(difficulty?.name?.ToUpperInvariant()??"INVALID"),new Rect(28,250,454,48),()=>{game.CycleDifficulty();ShowMenu();},difficulty?.description??game.DifficultyReason);
            Label(configuration,difficulty?.description??game.DifficultyReason,new Rect(28,308,450,55),17,muted);
            Button(configuration,"MAP: "+game.MapName,new Rect(28,367,454,44),()=>{game.CycleMap();ShowMenu();},"Choose authored maps or seeded rivers, straits, highlands and caravan plains. MAP, SEED & OBJECTIVES shows a preview and mission rules.");
            var civilizationSummary=Label(configuration,"SEED "+game.MatchSeed+" · "+game.Rules.Civ(game.PlayerCivilization).description,new Rect(28,418,450,96),17,muted);
            civilizationSummary.gameObject.name="Civilization summary";
            civilizationSummary.resizeTextForBestFit=true;civilizationSummary.resizeTextMinSize=14;civilizationSummary.resizeTextMaxSize=17;
            civilizationSummary.horizontalOverflow=HorizontalWrapMode.Wrap;civilizationSummary.verticalOverflow=VerticalWrapMode.Truncate;
            Button(configuration,"PRESET: "+game.DeckPreset.ToUpperInvariant(),new Rect(28,520,165,48),()=>{string[] presets={"economy","military","technology"};game.DeckPreset=presets[(Array.IndexOf(presets,game.DeckPreset)+1)%presets.Length];game.ResetDeckPreset();ShowMenu();},"Economy, military and technology plans use different cards. Edit any preset before play.");
            Button(configuration,"EDIT DECK "+game.SelectedDeck.Count+"/"+game.Rules.deckCapacity,new Rect(201,520,139,48),()=>ShowDeckEditor(0));
            Button(configuration,"SAVED DECKS",new Rect(348,520,134,48),()=>ShowSavedDecks(0,true),"Save and choose named shipment decks for this civilization.");
            if(game.SelectedObjective==World.IndependenceMode)
                DeckPlanLabel(configuration,"Independence · Deck reserved for shipment modes",new Rect(28,568,454,16),12,muted);
            else if(!string.IsNullOrEmpty(game.SelectedSavedDeckName))
                DeckPlanLabel(configuration,"Next match: "+game.SelectedSavedDeckName,new Rect(28,568,454,16),12,muted);
            string deckReason=DeckLibrary.Validate(game.Rules,game.PlayerCivilization,game.SelectedDeck);if(deckReason=="")deckReason=game.DifficultyReason;if(deckReason=="")deckReason=game.RosterReason;
            Button(configuration,"BEGIN SKIRMISH",new Rect(28,584,454,58),()=>{game.Autoplay=false;game.StartMatch();},deckReason,deckReason=="");
            Button(configuration,"QUIT",new Rect(28,654,454,44),()=>Application.Quit());
            Button(menuPanel,"LOAD SAVED MATCH",new Rect(100,586,430,52),()=>ShowSaveSlots(false),"Continue a local match, including AI and production progress.");
            Button(menuPanel,"MAP, SEED & OBJECTIVES",new Rect(544,586,430,52),ShowMapOptions,"Preview terrain, enter a seed and choose a map objective.");
            AddExpansionMenu(menuPanel);
            Button(menuPanel,"SCENARIO WORKSHOP",new Rect(544,525,208,52),()=>game.OpenScenarioEditor(),"Paint terrain, shape rivers, place armies and build original missions.");
            Label(menuPanel,"FIVE-ERA FRONTIER",new Rect(100,700,840,35),23,gold);
            Label(menuPanel,game.Rules.civs.Length+" civilizations · "+string.Join(" · ",Array.ConvertAll(game.Rules.civs,civ=>civ.name))+"\nManors · Banks · Trade · Workshops · Shrines · Banner Armies · Rivers · Docks\nIndependent project. Not affiliated with Age of Empires or its publishers.",new Rect(100,748,880,110),18,muted);ApplyPreferences();
        }
        private void ShowCivilizations(bool opponent,int page)
        {
            var civs=game.Rules.civs;int pages=Mathf.Max(1,Mathf.CeilToInt(civs.Length/4f));page=Mathf.Clamp(page,0,pages-1);
            var box=Modal(opponent?"CHOOSE OPPONENT CIVILIZATION":"CHOOSE YOUR CIVILIZATION",650);
            Label(box,"Each civilization has its own economy, units, cards and age choices.",new Rect(25,75,820,45),18,muted);
            for(int i=0;i<4&&page*4+i<civs.Length;i++)
            {
                var civ=civs[page*4+i];bool chosen=civ.id==(opponent?game.OpponentCivilization:game.PlayerCivilization);
                Button(box,(chosen?"[SELECTED] ":"")+civ.name.ToUpperInvariant()+"\n\n"+civ.description,new Rect(25+(i%2)*414,135+(i/2)*198,400,184),()=>{game.SetRosterCivilization(opponent?1:0,civ.id);ShowMenu();},civ.description);
            }
            Button(box,"PREVIOUS",new Rect(25,560,210,55),()=>ShowCivilizations(opponent,page-1),"",page>0);
            Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(255,560,210,55),()=>ShowCivilizations(opponent,page+1),"",page+1<pages);
        }
        private void ShowDeckEditor(int page)
        {
            if(!CanConfigureDeck){ShowMenu();return;}
            var cards=DeckLibrary.Available(game.Rules,game.PlayerCivilization);int pages=Mathf.CeilToInt(cards.Count/8f);page=Mathf.Clamp(page,0,pages-1);
            var box=Modal("DECK · "+game.SelectedDeck.Count+"/"+game.Rules.deckCapacity,690);
            deckSetupBack=ShowMenu;
            string name=game.SelectedSavedDeckName;
            string draft=string.IsNullOrEmpty(name)?"Current draft":"Saved deck: "+name;
            DeckPlanLabel(box,draft+" · Edit cards for the next match",new Rect(25,65,820,28),18,muted);
            Label(box,DeckLibrary.Validate(game.Rules,game.PlayerCivilization,game.SelectedDeck),new Rect(25,100,820,35),18,gold);
            for(int i=0;i<8&&page*8+i<cards.Count;i++)
            {var c=cards[page*8+i];bool chosen=game.SelectedDeck.Contains(c.id);Button(box,(chosen?"[IN DECK] ":"[ADD] ")+c.name+" · AGE "+c.age+"\n"+CardSummary(c),new Rect(25+(i%2)*414,145+(i/2)*112,400,100),()=>{if(CanConfigureDeck)game.ToggleDeckCard(c.id);ShowDeckEditor(page);},c.description);}
            Button(box,"PREVIOUS",new Rect(25,610,190,52),()=>ShowDeckEditor(page-1),"",page>0);
            Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(230,610,190,52),()=>ShowDeckEditor(page+1),"",page+1<pages);
            Button(box,"SAVED DECKS",new Rect(435,610,180,52),()=>ShowSavedDecks(page,false),"Save your draft or choose a named deck.");
            Button(box,"DONE",new Rect(630,610,210,52),()=>{CloseModal();ShowMenu();});
        }
        public void ShowGame()
        {
            batchTraining=false;lastShift=false;CloseModal();ResultVisible=false;if(menuPanel!=null){Destroy(menuPanel.gameObject);menuPanel=null;}if(gamePanel!=null)Destroy(gamePanel.gameObject);
            gamePanel=Rect(root,"Skirmish HUD",new Rect(0,0,1600,900));Fill(gamePanel);
            var top=Panel(gamePanel,"Resource and age bar",new Rect(0,0,1600,64),background);
            Label(top,"FR",new Rect(16,14,52,40),27,gold);
            resources=Label(top,"",new Rect(83,14,1160,40),22);
            clockLabel=Label(top,"",new Rect(1190,19,180,30),17,muted);
            if(!game.World.IndependenceActive)
                Button(top,"HOME CITY  [H]",new Rect(1352,10,162,43),ShowHomeCity,"Spend earned shipment opportunities.");
            Button(top,"II",new Rect(1525,10,57,43),()=>game.TogglePause(),"Pause [Esc]");
            var bottom=Panel(gamePanel,"Orders and economy",new Rect(10,10,1580,208),background,true);
            var mini=Rect(bottom,"Interactive minimap",new Rect(12,13,181,181));var image=mini.gameObject.AddComponent<RawImage>();image.texture=game.View.Minimap;minimapRect=mini;
            AddRaidAlertHud090();
            selection=Label(bottom,"",new Rect(213,14,530,30),23,gold);
            details=Label(bottom,"",new Rect(213,50,515,90),15);
            queuePanel=Rect(bottom,"Production queue",new Rect(213,145,530,48));
            CreateActionViewport(bottom);
            orders=Label(gamePanel,"",new Rect(22,82,610,32),17,gold);
            if(game.World.MapObjective?.mode==World.RegicideMode||game.World.IndependenceActive)
                Panel(gamePanel,"Objective status background",new Rect(14,115,525,55),panelColor).GetComponent<Image>().raycastTarget=false;
            objectiveLabel=Label(gamePanel,"",new Rect(22,122,770,74),17,gold);objectiveLabel.raycastTarget=false;
            if(game.World.HasScenario)objectiveLabel.font=cjkFont??font;
            AddTradeMonopolyHud();
            var cameraHelp=Label(gamePanel,"",new Rect(840,80,735,54),15,muted);cameraHelp.gameObject.name="Camera help";
            var messagePanel=Panel(gamePanel,"Events",new Rect(222,226,1100,38),new Color(.07f,.12f,.13f,.87f),true);messagePanel.GetComponent<Image>().raycastTarget=false;
            notice=Label(messagePanel,"",new Rect(12,8,1070,27),17,gold);
            var helpPanel=Rect(gamePanel,"Tooltips",new Rect(222,269,1110,75),true);help=Label(helpPanel,"",new Rect(0,0,1110,72),17);
            AddGuidedHud();AddReplayHud();AddLanHud();actionEntity=-1;actionSelection.Clear();InvalidateActions();ApplyPreferences();
        }
        internal bool NeedsUiLayoutAt(Vector2 point)
        {
            if(InputLayoutReady)return false;
            Canvas.ForceUpdateCanvases();
            if(TryMinimapPoint(point,out _))return false;
            // Graphic.depth may still be -1 before its first render. Use only
            // rectangle coverage to retain UI edges, not to choose a click target.
            var graphics=GraphicRegistry.GetGraphicsForCanvas(canvas);
            // UGUI's IndexedSet implements indexing but not GetEnumerator.
            for(int i=0;i<graphics.Count;i++)
            {var graphic=graphics[i];if(graphic!=null&&graphic.isActiveAndEnabled&&graphic.raycastTarget&&RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform,point))return true;}
            return false;
        }
        public bool ProcessUiPointer(Vector2 point,bool down)
        {if(uiLayoutDirty&&InputLayoutReady){Canvas.ForceUpdateCanvases();uiLayoutDirty=false;}if(down&&TryMinimapPoint(point,out _))return false;return uiPointer?.Process(point,down)??false;}
        public void CancelUiPointer()=>uiPointer?.Cancel();
        public bool BlocksWorldInput(Vector2 pointer)
        {
            if(game.InMenu||ModalVisible||(game.IsLan?game.LocalMenuPaused:!game.IsWatching&&game.IsPaused)||ResultVisible)return true;
            RaycastHover(pointer);return hits.Count>0;
        }
        public bool BlocksCameraEdgePan(Vector2 pointer)
        {
            if(game.InMenu||ModalVisible||(game.IsLan?game.LocalMenuPaused:!game.IsWatching&&game.IsPaused)||ResultVisible||TryMinimapPoint(pointer,out _))return true;
            RaycastHover(pointer);
            // Passive HUD panels may touch a whole screen edge. Only controls
            // and the minimap own hover; otherwise top/bottom panning is lost.
            foreach(var hit in hits)if(hit.gameObject.GetComponentInParent<Button>()!=null)return true;
            return false;
        }
        public bool TryMinimapPoint(Vector2 pointer,out Vector2 point)
        {
            point=default;
            if(game.InMenu||ModalVisible||(game.IsLan?game.LocalMenuPaused:!game.IsWatching&&game.IsPaused)||ResultVisible||minimapRect==null||!RectTransformUtility.RectangleContainsScreenPoint(minimapRect,pointer))return false;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(minimapRect,pointer,null,out var local))return false;
            var rect=minimapRect.rect;point=new Vector2(Mathf.InverseLerp(rect.xMin,rect.xMax,local.x)*128,Mathf.InverseLerp(rect.yMin,rect.yMax,local.y)*128);return true;
        }
        private void Update()
        {
            UpdateScenarioEditor069();CaptureBinding();UpdateResponsiveLayout();RefreshReplayHud();RefreshLanHud();RefreshMarket073();uiPointer?.Move(UnityEngine.InputSystem.Mouse.current?.position.ReadValue()??Vector2.zero);
            if(game.InMenu||game.World==null||gamePanel==null)return;
            RefreshRaidAlertHud090();
            RefreshProgressionHud();
            EnsureActionContextCurrent();
            var w=game.World;var p=w.Players[game.ObserverPlayer];int idle=0;foreach(var e in w.Entities)if(e.Alive&&e.owner==game.ObserverPlayer&&e.Worker&&e.garrisonedIn==0&&e.orders.Count==0)idle++;
            var display=new ResourceDisplay{amount=p.resources,xp=p.xp,threshold=w.ShipmentXpThreshold(p.id),used=p.usedPopulation,reserved=p.reservedPopulation,capacity=p.populationCap,age=p.age,shipments=p.shipmentTokens,export=p.civilization==World.Japanese?Mathf.FloorToInt(p.export):-1,influence=World.UsesInfluence(p.civilization)?Mathf.FloorToInt(p.influence):-1};
            if(lastResourceLabel!=resources||!display.Same(lastResources))
            {
                string gap=display.export>=0||display.influence>=0?"   ":"     ";
                resources.text=$"FOOD  {p.resources.food:0}{gap}WOOD  {p.resources.wood:0}{gap}COIN  {p.resources.coin:0}";
                if(display.export>=0)resources.text+=$"{gap}EXPORT  {display.export}";
                if(display.influence>=0)resources.text+=$"{gap}INFLUENCE  {display.influence}";
                resources.text+=$"{gap}POP  {p.usedPopulation}+{p.reservedPopulation}/{p.populationCap}{gap}AGE  {p.age}";
                if(!w.IndependenceActive)resources.text+=$"{gap}XP  {p.xp:0}/{display.threshold:0}{gap}SHIP  {p.shipmentTokens}";
                lastResources=display;lastResourceLabel=resources;
            }
            ResourceSummaryFrame=Time.frameCount;ResourceSummaryTime=w.Time;ResourceSummaryMatchId=game.MatchId;
            UpdateHomeCity();
            RefreshConsulate109();
            RefreshDojo112();
            RefreshBannerArmies113();
            RefreshMeijiMenus111();
            RefreshObjectiveSummary(w);
            UpdateExpansionPanels();
            int ceasefireSeconds=Mathf.CeilToInt(w.CeasefireRemainingSeconds);
            if(lastClockLabel!=clockLabel||lastClockSeconds!=(int)w.Time||lastIdle!=idle||lastCeasefireSeconds!=ceasefireSeconds)
            {
                clockLabel.text=ceasefireSeconds>0?$"CEASEFIRE {ceasefireSeconds}s":$"{(int)w.Time/60:00}:{(int)w.Time%60:00}   IDLE {idle}";
                clockLabel.color=ceasefireSeconds>0?gold:muted;
                lastClockLabel=clockLabel;lastClockSeconds=(int)w.Time;lastIdle=idle;lastCeasefireSeconds=ceasefireSeconds;
            }
            RefreshOrderSummary079(game.Controls.CaptureBuildPlacementPreview079());
            notice.text=game.Notice;
            help.text=Help;
            var selected=game.Controls.FirstSelected;
            details.resizeTextForBestFit=selected?.Healer==true||World.IsShrine(selected?.def.id)||selected?.ageWonderAge>0||selected?.def.id==World.Daimyo||selected?.def.id==World.Consulate||selected?.def.id==World.Dojo||IsBannerSite113(selected?.def.id)||HasChineseWonderControls113(selected?.def.id)||selected?.def.id=="atakebune"||selected?.def.id=="fune";details.resizeTextMinSize=11;details.resizeTextMaxSize=15;
            if(selected==null){selection.text="THE FRONTIER AWAITS";details.text=game.Autoplay||game.IsWatching?"Select objects to inspect them.\nMove the camera to follow the match.\nObservation keeps army orders read-only.":"Select units or drag a selection box.\nRight click to move, gather, build or attack.\nShift queues orders · Ctrl+0–9 saves groups.";}
            else
            {
                string selectedName=ObjectName(w,selected);
                selection.text=game.Controls.Selected.Count>1?game.Controls.Selected.Count+" SELECTED  ·  "+selectedName:selectedName.ToUpperInvariant();
                details.text=$"HP {selected.hp:0}/{w.MaxHp(selected):0}     ATK {w.Attack(selected):0}     RANGE {(selected.forceMelee?1.4f:selected.def.range):0.#}     POP {selected.def.population}\n{MovementStatus084(selected)}  ·  Orders {selected.orders.Count}";
                if(selected.Healer&&selected.owner==game.ObserverPlayer)details.text+="\n"+HealingSummary076(selected);
                if(selected.def.canStealth&&selected.owner==game.ObserverPlayer)details.text+="\nStealth: "+(selected.stealth?(selected.revealedUntil>w.Time?"REVEALED · "+(selected.revealedUntil-w.Time).ToString("0.0")+"s":"ACTIVE · detector proximity can reveal you"):"OFF")+" · Vision "+selected.def.vision;
                if(selected.def.transportShip)
                {
                    var cargo=TransportCargoSummary079(selected);
                    if(cargo!="")details.text+="\n"+cargo;
                    if(selected.def.fishingBoat)details.text+="\nRight click a fish school to gather food.";
                }
                else if(selected.def.id=="atakebune")details.text+="\nTrains infantry that land on a nearby clear shore.";
                else if(selected.owner==game.ObserverPlayer&&selected.def.id=="town"&&w.AutoRecruitInterval(game.ObserverPlayer)>0)details.text+="\n"+AutoRecruitSummary(selected);
                else if(selected.def.id=="caravan")details.text+="\n"+CaravanSummary(selected);
                else if((selected.def.id=="trade_post"||selected.def.id=="trade_socket")&&w.SocketAt(selected.position)!=null)
                    details.text+="\n"+TradeSiteSummary(w,selected);
                else if(selected.def.id=="workshop")details.text+=$"\nArtisans in place: {w.AssignedArtisans(selected)} · Prefabs: {p.prefabCharges}";
                else if(selected.def.id==World.Torp&&selected.owner==game.ObserverPlayer)details.text+="\n"+TorpSummary106(w,selected);
                else if(selected.owner==game.ObserverPlayer&&selected.def.id=="town"&&w.PendingAgeWonder(game.ObserverPlayer) is EntityState wonder)
                    details.text+=$"\n{wonder.def.name} · Age {wonder.ageWonderAge} at completion\nConstruction {wonder.construction:P0}";
                else if(selected.owner==game.ObserverPlayer&&selected.ageWonderAge>0&&!selected.Complete)
                    details.text+=$"\nConstruction {selected.construction:P0} · Advances to Age {selected.ageWonderAge} when complete.\nRight click with settlers to assist.";
                else if(World.IsShrine(selected.def.id)&&selected.owner==game.ObserverPlayer)details.text+="\n"+ShrineSummary107(w,selected);
                else if(selected.def.id==World.GreatBuddha&&selected.owner==game.ObserverPlayer&&selected.Complete)details.text+="\n"+InformersSummary108(w,p.id);
                else if(selected.def.id==World.Daimyo&&selected.owner==game.ObserverPlayer)details.text+="\n"+DaimyoSummary108(w,selected);
                else if(selected.def.id==World.Consulate&&selected.owner==game.ObserverPlayer&&selected.Complete)details.text+="\n"+ConsulateSummary109(w,selected);
                else if(selected.def.id==World.Dojo&&selected.owner==game.ObserverPlayer&&selected.Complete)details.text+="\n"+DojoSummary112(w,selected);
                else if(IsBannerSite113(selected.def.id)&&selected.owner==game.ObserverPlayer&&selected.Complete)details.text+="\n"+BannerSiteSummary113(w,selected);
                else if(HasChineseWonderControls113(selected.def.id)&&selected.owner==game.ObserverPlayer&&selected.Complete)details.text+="\n"+ChineseWonderSummary113(w,selected);
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&IndianSummary117(w,selected) is string indianDetails)
                    details.text+="\n"+indianDetails;
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&HausaSummary121(w,selected) is string hausaDetails)
                    details.text+="\n"+hausaDetails;
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&EthiopianSummary122(w,selected) is string ethiopianDetails)
                    details.text+="\n"+ethiopianDetails;
                else if(selected.def.id=="factory")details.text+="\nProduction: "+selected.factoryMode.ToUpperInvariant()+" · "+selected.factoryElapsed.ToString("0.0")+"s";
                else if(selected.def.shieldAbility)details.text+="\nShield: "+(selected.shieldReadyAt>w.Time?"CHANGING STANCE · "+(selected.shieldReadyAt-w.Time).ToString("0.0")+"s":selected.shielded?"BRACED · movement folds shield":"FOLDED · mobile");
                else if(selected.def.resource!=ResourceKind.None)details.text+=$"\n{selected.def.resource}: {(World.Sustainable(selected)?"sustainable":selected.remaining.ToString("0"))}  ·  {selected.def.gatherRate:0.##}/s per settler";
                else if(selected.def.garrisonAttackLimit>0)details.text+=$"\nSheltered {selected.occupants.Count}/{selected.def.garrison} · Firing settlers {w.GarrisonFirepowerCount(selected)}/{selected.def.garrisonAttackLimit}";
                else if(!selected.Healer)details.text+="\n"+ObjectDescription(w,selected,w.LandmarkDescription(game.ObserverPlayer,selected));
                if(selected.owner==game.ObserverPlayer&&selected.def.kind==EntityKind.Building&&!World.IsShrine(selected.def.id)&&selected.def.id!=World.Consulate&&selected.ageWonderAge==0)
                    details.text+="\nRally: "+(selected.rallyTarget==0?"move to flag":"gather "+selected.rallyResource+" near resource flag");
                else if(selected.owner==game.ObserverPlayer&&w.CanRallyFromPathfinder(selected))
                    details.text+=p.civilization=="spanish"?"\nWar Dog rally: move to flag":"\nEnvoy rally: move to flag";
                else if(selected.owner==game.ObserverPlayer&&selected.def.id=="explorer"&&p.civilization==World.Portuguese)
                {
                    float wait=w.SpyglassCooldownRemaining(p.id);
                    details.text+="\nSpyglass: "+(wait>0?Mathf.CeilToInt(wait)+"s cooldown":selected.garrisonedIn==0?"READY":"Requires an unsheltered Pathfinder");
                }
            }
            if(lastShift!=game.Controls.Shift){lastShift=game.Controls.Shift;InvalidateActions();}
            int key=CurrentActionKey(selected);
            if((key!=actionKey||Time.unscaledTime>refreshAt)&&!(uiPointer?.IsPressed??false)&&!(UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed??false)){actionKey=key;refreshAt=Time.unscaledTime+1;RebuildActions(selected);}
            if(game.Controls.Dragging)
            {
                dragBox.gameObject.SetActive(true);dragBox.transform.SetAsLastSibling();var a=game.Controls.DragStart/canvas.scaleFactor;var b=game.Controls.DragEnd/canvas.scaleFactor;
                var t=dragBox.rectTransform;t.anchorMin=t.anchorMax=Vector2.zero;t.pivot=Vector2.zero;t.anchoredPosition=Vector2.Min(a,b);t.sizeDelta=new Vector2(Mathf.Abs(a.x-b.x),Mathf.Abs(a.y-b.y));
            }
            else dragBox.gameObject.SetActive(false);
        }
        private void ClearChildren(Transform parent){MarkUiLayoutDirty();for(int i=parent.childCount-1;i>=0;i--){var child=parent.GetChild(i).gameObject;child.SetActive(false);Destroy(child);}}
        private void RebuildActions(EntityState e)
        {
            ClearChildren(actionPanel);ClearChildren(queuePanel);if(e==null)return;RebuildQueue(e);int n=0;
            Action<string,Action,string,bool> add=(title,click,tooltip,enabled)=>{int i=n++;int columns=ActionColumns;float step=ActionWidth/columns;Button(actionPanel,DynamicBindingLabel(title),new Rect((i%columns)*step,(i/columns)*57,step-7,50),click,tooltip,enabled);ResizeActionContent(n);};
            if(game.IsWatching||game.Autoplay||game.IsLan&&!game.CanSubmitOrders){add("DETAILS",()=>ShowObjectDetails(e),"Inspect attributes without issuing orders.",true);add("FOCUS",()=>game.Controls.Focus(e.position),"Center the viewing camera.",true);if(e.def.transportShip)add("PASSENGERS",()=>ShowTransportCargo(e),"Inspect the current passengers.",true);return;}
            if(e.def.id=="trade_socket"&&game.World.NeutralAt(e.id)!=null){add("SETTLEMENT",()=>ShowNeutralSettlement(e.id),"Negotiate a paid treaty, recruit allies and research their technology.",true);add("DETAILS",()=>ShowObjectDetails(e),"Read settlement attributes.",true);return;}
            if(e.owner!=game.LocalPlayerSlot){add("DETAILS",()=>ShowObjectDetails(e),"Read attributes, resistances and counters.",true);return;}
            if(e.def.kind==EntityKind.Unit)
            {
                add("ATTACK MOVE [A]",()=>game.Controls.BeginAttackMove(),"Selected armed units attack enemies encountered while travelling.",game.Controls.HasCombatSelection);
                add("STOP [S]",()=>game.Controls.IssueOrder(OrderKind.Stop,Vector2.zero),"Stop orders. Attack cooldown continues.",true);
                add("HOLD [J]",()=>game.Controls.IssueOrder(OrderKind.Hold,Vector2.zero),"Defend this position without chasing.",true);
                if(e.def.id=="covered_wagon")add("DEPLOY TOWN CENTER",()=>game.Controls.BeginBuild("town"),
                    "Choose a clear site in current vision. The wagon is consumed when the Town Center is founded, with no resource cost.",game.World.CanConstruct(e,"town"));
                else if(e.def.id==World.DojoRickshaw)add("DEPLOY DOJO [B]",()=>game.Controls.BeginBuild(World.Dojo),
                    "Choose a clear site in current vision. The rickshaw becomes the Dojo foundation.",game.World.CanConstruct(e,World.Dojo));
                else if(e.Worker||(e.def.constructs?.Length??0)>0)add("BUILD [B]",ShowBuildMenu,"Choose a building this unit can construct. Shift placement queues construction.",true);
                if(e.def.id=="factory_wagon")add("BUILD FACTORY",()=>game.Controls.BeginBuild("factory"),"Place an industrial factory in current vision. This wagon is consumed when the foundation is placed.",true);
                add("FOCUS [F]",()=>game.Controls.Focus(e.position),"Center the camera on selection.",true);
                if(!e.Worker&&e.def.meleeDamage>0&&e.def.range>2)add(e.forceMelee?"RANGED MODE":"MELEE MODE",()=>{SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.ToggleMode,actors=game.Controls.Selected.ToArray()});},"Switch the selected unit's preferred combat mode.",true);
            }
            if(e.def.kind==EntityKind.Building)
            {
                if(!e.Complete){add("CANCEL BUILD",()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.CancelBuilding,actors=new[]{e.id}}),"Refund 75% of the original construction cost.",true);return;}
                bool supportsBatch=false;
                var world=game.World;int player=game.LocalPlayerSlot;
                foreach(var d in game.Rules.entities)if(e.def.id!="factory"&&d.kind==EntityKind.Unit&&world.EntityAvailable(player,d))
                {
                    int trainingAge=world.MinimumTrainingAge(player,d,e.def.id);
                    if(trainingAge==int.MaxValue)continue;
                    // Automatic Ottoman settlers use their own visible timer and
                    // toggle. A second paid train button would misstate their economy.
                    if((d.tags&Tags.Villager)!=0&&world.AutoRecruitSeconds(player)>0)continue;
                    supportsBatch|=world.TrainingBatchSize(player,d.id)==1&&world.TrainingBatchLimit(player,d)>1;
                    var unit=d;int count=TrainingCount(unit);
                    var producer=TrainingProducer(e,unit,count);string reason=world.ProductionReason(player,producer,unit.id,false,count);
                    int influence=world.InfluenceCost(d.id)*count;
                    string cost=influence>0?$"{influence:0} INFLUENCE":ShortCost(world.UnitCost(player,d)*count);
                    add(d.name+(count>1?" ×"+count:"")+"\n"+cost,()=>{
                        int requested=TrainingCount(unit);var chosen=TrainingProducer(e,unit,requested);
                        SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Train,actors=new[]{chosen.id},item=unit.id,count=requested});InvalidateActions();
                    },ModeDescription(world,d,d.description)+"\nAge "+trainingAge+" · "+count+" unit(s), "+(count*d.population)+" population, "+world.TrainingDuration(player,d)+"s."+
                        (world.IndependenceActive?"\n":"\n"+(count*d.trainXp).ToString("0.#")+" base XP on completed training. ")+reason,reason=="");
                }
                if(supportsBatch)add(batchTraining?"TRAIN: BATCH":"TRAIN: SINGLE",()=>{batchTraining=!batchTraining;InvalidateActions();},"Choose one unit or the allowed batch per click. Shift also requests a batch. Costs and population are paid for the whole batch.",true);
                if(e.def.id=="factory")foreach(string mode in new[]{"food","wood","coin","artillery"})
                {
                    string chosen=mode;add((e.factoryMode==mode?"[ACTIVE] ":"")+mode.ToUpperInvariant(),()=>{SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.FactoryMode,actors=new[]{e.id},item=chosen});InvalidateActions();},"Produce resources or civilization artillery. Changing modes resets artillery progress. Research pauses production.",true);
                }
                if(World.IsShrine(e.def.id))foreach(var mode in new[]{ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin})
                {
                    add((world.ShrineOutputResource(e)==mode?"[ACTIVE] ":"")+mode.ToString().ToUpperInvariant(),()=>{
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.TradeMode,actors=new[]{e.id},index=(int)mode});
                        InvalidateActions();
                    },"Generate "+mode.ToString().ToLowerInvariant()+" from this shrine. Nearby animals increase its output.",true);
                }
                if(e.def.id==World.GreatBuddha)AddInformersAction108(e,add);
                if(e.def.id==World.Dojo)AddDojoActions112(e,add);
                if(e.def.id is World.HausaUniversity or World.HausaMarket)AddHausaActions121(e,add);
                if(e.def.id==World.MountainMonastery)AddMonasteryActions122(e,add);
                if(IsBannerSite113(e.def.id))AddBannerActions113(e,add);
                if(HasChineseWonderControls113(e.def.id))AddChineseWonderActions113(e,add);
                if(e.def.id==World.TowerOfVictory)
                {
                    string reason=world.InspirationReason(player,e);
                    add("INSPIRATION",()=>SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.IndianInspiration,actors=new[]{e.id}}),
                        IndianSummary117(world,e)+(reason==""?"":" · "+reason),game.CanSubmitOrders&&reason=="");
                }
                if(e.def.id==World.TajMahal)
                {
                    string reason=world.CeasefireReason(player,e);
                    add("CEASEFIRE",()=>{
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.IndianCeasefire,actors=new[]{e.id}});
                        InvalidateActions();
                    },CeasefireSummary118(world,player)+(reason==""?"":" · "+reason),game.CanSubmitOrders&&reason=="");
                }
                if(e.def.id==World.Consulate)
                {
                    bool restored=world.HasMeijiRestoration(player);
                    add(restored?"MEIJI GOVERNMENT":"DIPLOMATIC RELATIONS",()=>ShowConsulate109(e.id),
                        restored?"Spend Export to commission Gatling guns or research Imperial Meiji Army.":
                            "Spend Export to negotiate a relation, request contingents and fund research. Only one relation provides benefits at a time.",game.CanSubmitOrders);
                }
                if(e.def.id=="trade_post")AddTradePostActions(e,add);
                if(e.def.id=="market")add("RESOURCE EXCHANGE",()=>ShowMarket073(e),"Buy or sell food and wood for coin. Quotes change after each lot and are shared by your markets.",game.CanSubmitOrders);
                if(e.def.id=="town")add("ADVANCE AGE",ShowAgeChoices,(world.UsesWonderAges(player)?"Choose a wonder and place its foundation. ":"Queue the next age with a governor reward. ")+world.AgeReason(player,e),world.AgeReason(player,e)=="");
                if(e.def.id=="town"&&!world.IndependenceActive&&world.RevolutionDefinition(player)!=null)
                    add(game.World.Players[game.LocalPlayerSlot].politicalPhase==PoliticalPhase.Empire?"REVOLUTION":"CIVILIAN GOVERNMENT",()=>ShowRevolution071(e),"Review the paid age IV commitment and civilian rebuilding.",true);
                if(e.def.id=="town"&&world.AutoRecruitInterval(player)>0)
                {
                    bool volunteers=world.AutoRecruitUnit(player)?.id==World.BrazilVolunteer;
                    string title=volunteers?"AUTO VOLUNTEERS":"AUTO SETTLERS";
                    string tip=volunteers?"Each completed town center must have population space and safe exits for its volunteers. Toggle to pause or resume muster."
                        :"Free recruitment at each town center. Toggle to pause or resume. Worker limit, housing, safe exits and mosque technologies still apply.";
                    add(title+(e.autoRecruitPaused?": OFF":": ON"),()=>{
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.ToggleRecruitment,actors=new[]{e.id}});InvalidateActions();
                    },tip,true);
                }
                if(e.def.id=="workshop")add("MANUFACTURE",()=>ShowManufacture(e,0),"Assign settlers by right-clicking this workshop. Orders need artisans physically working here.",true);
                if(Array.Exists(game.Rules.techs,t=>world.ResearchBuilding(t)==e.def.id&&(string.IsNullOrEmpty(t.civilization)||t.civilization==world.Players[player].civilization)))add("TECHNOLOGIES",()=>ShowTechnologies(e,0),"Research upgrades for current and future units.",true);
                if(e.def.garrison>0)add("UNGARRISON "+e.occupants.Count,()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Ungarrison,actors=new[]{e.id}}),"Release sheltered units at a safe exit.",e.occupants.Count>0);
                if(!world.IndependenceActive)add("HOME CITY [H]",ShowHomeCity,"Request a shipment from your chosen deck.",true);
                add("DEMOLISH",()=>{var box=Modal("DEMOLISH "+e.def.name.ToUpperInvariant(),300);Label(box,"Remove this building and release its footprint. No refund.",new Rect(25,85,800,60),20);Button(box,"DEMOLISH BUILDING",new Rect(25,175,397,70),()=>{SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Demolish,actors=new[]{e.id}},box,r=>{if(r.accepted)CloseModal();});});Button(box,"KEEP BUILDING",new Rect(443,175,397,70),CloseModal);},"Destroy this completed building without refund.",true);
            }
            // Common squad controls keep their slots when the leading unit dies
            // and another soldier type becomes the first selected object.
            if(e.def.kind==EntityKind.Unit)n=5;
            add("DETAILS",()=>ShowObjectDetails(e),"Read attributes, resistances and counters.",true);
            add("GROUPS",ShowGroups,"Save and recall selected objects. Ctrl / Command + number also saves.",true);
            if(e.def.id==World.Daimyo)AddDaimyoActions108(e,add);
            if(e.def.id=="atakebune")add("RECRUIT INFANTRY",()=>ShowMobileRecruitment(e),
                "Pay for Japanese infantry. Move beside a clear shore to land them when training is complete.",e.Complete&&e.garrisonedIn==0);
            bool ordinaryLandSelection=e.def.kind==EntityKind.Unit&&!e.def.waterborne&&
                (e.def.id!=World.RegentDefinition||game.Controls.HasOrdinaryLandUnitSelection());
            if(ordinaryLandSelection)add("GARRISON [G]",()=>game.Controls.BeginGarrison(),"Choose a completed friendly shelter, including a damaged one. Capacity is checked on arrival.",true);
            if(e.Worker||e.def.repairArtillery)add("REPAIR [R]",()=>game.Controls.BeginRepair(),e.Worker?"Choose a damaged friendly building. Use this to repair a workshop instead of manufacturing.":"Choose damaged friendly artillery to repair.",true);
            if(e.Worker&&e.def.meleeDamage>0&&e.def.range>2)add(e.forceMelee?"RANGED MODE":"MELEE MODE",()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.ToggleMode,actors=game.Controls.Selected.ToArray()}),"Switch the selected worker's preferred combat mode.",true);
            if(e.def.transportShip){add("UNLOAD",()=>game.Controls.BeginDisembark(),"Choose a reachable open land shore. The ship sails to a water berth before passengers disembark.",e.occupants.Count>0);add("PASSENGERS",()=>ShowTransportCargo(e),"Read passengers and population capacity.",true);}
            if(e.def.waterborne)add("HARBOR REPAIR",()=>game.Controls.BeginDockRepair(),"Choose your completed harbor. Ship approaches its berth; health is restored only after wood and coin payment.",e.hp<game.World.MaxHp(e));
            if(e.def.kind==EntityKind.Unit&&!e.def.waterborne)add("BOARD SHIP",()=>game.Controls.BeginEmbark(),"Choose your troop transport. Units and ship approach a reachable loading shore.",true);
            if(e.def.id=="caravan")add("TRADE ROUTE",()=>ShowCaravanRoutes(e,0),"Choose a completed waystation. The cart loads paid cargo at a nearby town and earns coin only on arrival. Move / Stop abandons cargo without refund.",true);
            if(e.def.shieldAbility)add(e.shielded?"FOLD SHIELD":"BRACE SHIELD",()=>{SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.ToggleShield,actors=game.Controls.Selected.ToArray()});InvalidateActions();},"Changing stance takes 2 seconds. Bracing protects against ranged fire and prevents movement; moving or pursuing an attack folds the shield first.",game.World.Time>=e.shieldReadyAt);
            if(ordinaryLandSelection)add("DISBAND",ShowDisband071,
                game.World.IndependenceActive?"Dismiss selected land units to release population. No refund.":"Dismiss selected land units to release population. No refund or combat XP.",e.garrisonedIn==0);
            AddScoutingActions075(e,add);
            AddHealingActions076(e,add);
        }
        private static string TradeSiteSummary(World world,EntityState site)
        {
            int tier=world.TradeRouteTier;
            string route=tier==0?"Caravan":World.TradeRouteUpgradeFor(tier).name;
            string summary="Trade route: "+route;
            if(tier>0)summary+=" · "+World.TradeRouteUpgradeFor(tier).speedMultiplier.ToString("0.0#")+"× speed";
            var producer=world.TradeRouteUpgradePost;
            if(producer!=null)
            {
                int jobIndex=producer.queue.FindIndex(job=>job.kind=="TradeUpgrade");
                if(jobIndex>=0)
                {
                    var job=producer.queue[jobIndex];
                    summary+=" · "+job.item+(jobIndex>0?" queued":" in "+Mathf.CeilToInt(Mathf.Max(0,job.duration-job.elapsed))+"s");
                }
            }
            return site.def.id=="trade_post"?summary+"\nDelivery: "+world.TradeDeliveryName(site.tradeMode)
                :summary+"\nBuild a trading post here to collect deliveries.";
        }

        private void AddTradePostActions(EntityState post,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            var socket=world.SocketAt(post.position);
            if(socket!=null&&world.TradeRouteTier<2)
            {
                int nextTier=world.TradeRouteTier+1;
                var upgrade=World.TradeRouteUpgradeFor(nextTier);
                string reason=world.TradeRouteUpgradeReason(player,post,nextTier);
                string tooltip="Age "+upgrade.age+" · "+upgrade.seconds+"s. The route carries "+upgrade.speedMultiplier.ToString("0.0#")+
                    "× as fast as the original caravan. Every trading post benefits, including opponents.";
                if(nextTier==1)tooltip+=world.IndependenceActive?" Unlocks single-resource deliveries for everyone.":" Unlocks food, wood and coin deliveries for everyone.";
                if(reason!="")tooltip+="\n"+reason;
                add(upgrade.name.ToUpperInvariant()+"\n"+ShortCost(upgrade.cost),()=>{
                    SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.UpgradeTradeRoute,actors=new[]{post.id},index=nextTier});
                    InvalidateActions();
                },tooltip,reason=="");
            }
            if(socket!=null&&world.NeutralAt(socket.id)!=null)
                add("SETTLEMENT",()=>ShowNeutralSettlement(socket.id),"Negotiate, recruit allies or research their settlement technology.",true);
            for(int mode=0;mode<4;mode++)
            {
                int chosen=mode;
                string label=world.TradeDeliveryName((ResourceKind)mode);
                bool enabled=mode==0||world.CanSelectTradeResources(player);
                string tooltip=enabled?"Choose the reward paid when the caravan reaches this site."
                    :world.IndependenceActive?"Requires Stagecoach on the route.":"Requires Stagecoach on the route or Cargo Ledgers for your civilization.";
                add((mode==(int)post.tradeMode?"[ACTIVE] ":"")+label,()=>{
                    SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.TradeMode,actors=new[]{post.id},index=chosen});
                    InvalidateActions();
                },tooltip,enabled);
            }
        }

        private void RebuildQueue(EntityState e)
        {
            // The Torp queue only tracks automatic garden placement retries.
            if(e.owner!=game.LocalPlayerSlot||e.def.id==World.Torp)return;
            for(int i=0;i<e.queue.Count&&i<6;i++)
            {
                var job=e.queue[i];long queueIdentity=game.IsLan?game.LanQueueId(e.id,i):0;
                bool exportOrder=job.kind==World.ConsulateContingentJob||job.kind==World.MeijiRestorationJob||job.kind==World.MeijiImperialJob||
                    job.kind==World.ConsulateResearchJob;
                bool automatic=e.def.id==World.Dojo||e.def.id==World.SummerPalace||job.kind==World.ClanOfferingJob;
                var output=game.World.MeijiOutputDefinition(e.owner,game.Rules.Entity(job.item));
                var banner=World.GetBannerArmy(job.item);
                string name=exportOrder?ConsulateJobName111(game.World,job)??job.item:
                    job.kind=="Age"?"Age "+job.item:job.kind=="Revolution"?game.World.RevolutionDefinition(e.owner)?.name??job.item:banner?.name??output?.name??game.Rules.Tech(job.item)?.name??Array.Find(game.Rules.manufactureRecipes,r=>r.id==job.item)?.name??job.item;
                string caption=name;
                if(job.kind=="Age"&&int.TryParse(job.item,out int age))
                {
                    string choiceName=game.World.AgeChoiceName(e.owner,age,job.choice);
                    if(!string.IsNullOrEmpty(choiceName)){caption=choiceName;name+=" · "+choiceName;}
                }
                string remaining=Mathf.Max(0,job.duration-job.elapsed).ToString("0")+"s";
                var queueButton=Button(queuePanel,name+(job.count>1?" ×"+job.count:"")+"\n"+remaining,new Rect(i*86,0,80,47),()=>{
                    // Production can finish while this pointer gesture is held.
                    // Follow the clicked job if it moved forward in the queue;
                    // a completed job must never cancel its successor.
                    int index=game.IsLan?game.LanQueuePosition(e.id,queueIdentity):e.queue.IndexOf(job);
                    if(index>=0)SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.CancelQueue,actors=new[]{e.id},index=index},expectedQueueId:queueIdentity);
                    else game.Notify("This production order has already finished");
                    InvalidateActions();
                },name+(banner==null?"":" · "+BannerComposition113(game.World,banner.id))+" · "+remaining+(exportOrder?" remaining. Export order paid.":
                    automatic?" remaining. Automatic recruitment.":" remaining. Click to cancel this unfinished order and refund its paid cost."),
                    game.CanSubmitOrders&&!exportOrder&&!automatic);
                var title=queueButton.GetComponentInChildren<Text>();title.text=caption+(job.count>1?" ×"+job.count:"");
                Position((RectTransform)title.transform,6,3,68,26);title.alignment=TextAnchor.MiddleCenter;
                title.resizeTextForBestFit=true;title.resizeTextMinSize=9;title.resizeTextMaxSize=12;
                title.horizontalOverflow=HorizontalWrapMode.Wrap;title.verticalOverflow=VerticalWrapMode.Truncate;
                var clock=Label(queueButton.transform,remaining,new Rect(6,29,68,18),12);clock.alignment=TextAnchor.MiddleCenter;
                clock.verticalOverflow=VerticalWrapMode.Truncate;
            }
        }
        private int TrainingCount(EntityDef unit)
        {
            var world=game.World;int player=game.LocalPlayerSlot;
            return batchTraining||game.Controls.Shift?world.TrainingBatchLimit(player,unit):world.TrainingBatchSize(player,unit.id);
        }
        private EntityState TrainingProducer(EntityState fallback,EntityDef unit,int count)
        {
            EntityState best=fallback;bool ready=game.World.ProductionReason(game.LocalPlayerSlot,best,unit.id,false,count)=="";
            foreach(int id in game.Controls.Selected)
            {
                var other=game.World.Get(id);if(other==null||!other.Alive||!other.Complete||other.owner!=game.LocalPlayerSlot||other.def.id!=fallback.def.id)continue;
                bool available=game.World.ProductionReason(game.LocalPlayerSlot,other,unit.id,false,count)=="";
                if(available&&!ready||available==ready&&other.queue.Count<best.queue.Count){best=other;ready=available;}
            }
            return best;
        }
        private string ShortCost(Cost c){string text="";if(c.food>0)text+=c.food+"F ";if(c.wood>0)text+=c.wood+"W ";if(c.coin>0)text+=c.coin+"C";return text.Trim();}
        private void RefreshObjectiveSummary(World world)
        {
            if(objectiveLabel==null)return;
            if(world.MapObjective?.mode==World.TradeMonopolyMode){RefreshTradeMonopolyHud(world);return;}
            // A terminal tick can stop the clock within the same displayed
            // second. Events also invalidate immediate commands/goal changes;
            // world and label identity handle cold loads and rebuilt panels.
            if(lastObjectiveLabel==objectiveLabel&&ReferenceEquals(lastObjectiveWorld,world)&&lastObjectiveTime==world.Time&&
                lastObjectiveEvents==world.Events.Count&&lastObjectiveWinner==world.Winner&&lastObjectivePlayer==game.ObserverPlayer)return;
            objectiveLabel.text=ObjectiveSummary();lastObjectiveLabel=objectiveLabel;lastObjectiveWorld=world;
            lastObjectiveTime=world.Time;lastObjectiveEvents=world.Events.Count;lastObjectiveWinner=world.Winner;lastObjectivePlayer=game.ObserverPlayer;
        }
        private Transform Modal(string title,float height=640,Action onClose=null)
        {
            // Results may open before this component's next Update. Their
            // background objective summary must show this very terminal state.
            if(!game.InMenu&&game.World!=null)RefreshObjectiveSummary(game.World);
            CloseModal();var dim=Panel(root,"Modal dim",new Rect(0,0,1600,900),new Color(.025f,.05f,.06f,.78f));Fill(dim);modal=dim;
            var box=Panel(dim,title,new Rect(365,95,870,height),background);CenterModal(box,height);Label(box,title,new Rect(25,22,740,40),29,gold);Button(box,"X",new Rect(798,15,48,43),()=>{if(onClose!=null)onClose();else{CloseModal();if(game.InMenu)ShowMenu();}});return box;
        }
        public void CloseModal(){modalGeneration++;briefingChecklist=null;briefingOptional=null;deckSetupBack=null;CloseLanModal();CloseMarket073();CloseConsulate109();CloseDojo112();CloseBannerArmies113();mobileRecruitmentBox111=null;ageChoicesBox111=null;replayLibraryVisible=false;waitingBinding=PlayerAction.None;bindingPrompt=null;neutralModalSite=-1;neutralModalSignature="";MarkUiLayoutDirty();homeTransit=null;homeTitle=null;homeDestination108=null;homeButtons.Clear();homeCards.Clear();homeReasons.Clear();if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;}Help="";}
        public void ShowBuildMenu()=>ShowBuildMenuPage(0);
        private void ShowBuildMenuPage(int page)
        {
            if(!game.CanSubmitOrders)return;
            game.Controls.CancelTargetMode();
            var world=game.World;int player=game.LocalPlayerSlot;
            bool CanBuildWithSelection(string id)=>game.Controls.Selected.Exists(key=>
            {
                var actor=world.Get(key);return actor!=null&&actor.owner==player&&world.CanConstruct(actor,id);
            });
            bool builder=CanBuildWithSelection("trade_post"),wagon=game.Controls.Selected.Exists(id=>{var actor=world.Get(id);return actor!=null&&actor.Alive&&actor.owner==player&&actor.garrisonedIn==0&&actor.def.id=="factory_wagon";});
            bool coveredWagon=game.Controls.Selected.Exists(id=>{var actor=world.Get(id);return actor?.def.id=="covered_wagon"&&actor.owner==player&&world.CanConstruct(actor,"town");});
            bool dojoRickshaw=CanBuildWithSelection(World.Dojo);
            if(game.Controls.FirstSelected==null||(!builder&&!wagon&&!coveredWagon&&!dojoRickshaw)){game.Notify("Select settlers, an Envoy or a construction wagon before opening the building menu");return;}
            if(coveredWagon&&!builder&&!wagon){game.Controls.BeginBuild("town");return;}
            if(dojoRickshaw&&!builder&&!wagon&&!coveredWagon){game.Controls.BeginBuild(World.Dojo);return;}
            var buildings=Array.FindAll(game.Rules.entities,d=>d.kind==EntityKind.Building&&world.EntityAvailable(player,d)&&
                (d.id!="dock"||world.Layout.HasWater)&&(d.id=="factory"&&wagon||CanBuildWithSelection(d.id)));
            int featuredCount=0;
            foreach(string id in new[]{World.Torp,World.Shrine,World.Consulate,World.Dojo,World.ChineseVillage,World.WarAcademy,World.ChineseCastle})
            {
                int index=Array.FindIndex(buildings,definition=>definition.id==id);
                if(index<0)continue;
                var featured=buildings[index];
                if(index>featuredCount)Array.Copy(buildings,featuredCount,buildings,featuredCount+1,index-featuredCount);
                buildings[featuredCount++]=featured;
            }
            const int pageSize=12;
            int pages=Mathf.Max(1,Mathf.CeilToInt(buildings.Length/(float)pageSize));page=Mathf.Clamp(page,0,pages-1);
            var box=Modal("CONSTRUCTION",pages>1?675:640);var p=world.Players[player];
            for(int i=0;i<pageSize&&page*pageSize+i<buildings.Length;i++)
            {
                var def=buildings[page*pageSize+i];int age=world.UnitAge(player,def);
                bool deploy=def.id=="town"&&coveredWagon;
                string label=deploy?"DEPLOY TOWN CENTER\nCovered Wagon · no resource cost":
                    def.id==World.Dojo?"DEPLOY DOJO\nDojo Rickshaw · no resource cost":
                    def.name+"  ·  "+ShortCost(world.EntityCost(player,def))+"\nAge "+age+"  ·  "+def.time+"s";
                Button(box,label,new Rect(25+(i%3)*275,90+(i/3)*133,265,117),()=>{CloseModal();game.Controls.BeginBuild(def.id);},ModeDescription(world,def,def.description),p.age>=age);
            }
            if(pages<=1)return;
            Button(box,"PREVIOUS",new Rect(25,620,200,36),()=>ShowBuildMenuPage(page-1),"",page>0);
            Label(box,$"PAGE {page+1} / {pages}",new Rect(376,627,125,30),17,muted);
            Button(box,"NEXT",new Rect(650,620,200,36),()=>ShowBuildMenuPage(page+1),"",page+1<pages);
        }
        public void ShowGroups()
        {
            var box=Modal("CONTROL GROUPS",620);
            Label(box,"Save selection with Ctrl / Command + 0–9; recall with 0–9.\nUse these buttons for the same commands.",new Rect(25,70,800,60),17,muted);
            for(int i=0;i<10;i++)
            {
                int group=i;int column=i%2,row=i/2;int count=game.Controls.GroupCount(group);
                Button(box,"SAVE "+group,new Rect(25+column*414,145+row*83,125,64),()=>{game.Controls.SaveGroup(group);CloseModal();},"Replace this group with current selection.",game.Controls.Selected.Count>0);
                Button(box,"RECALL "+group+" · "+count+" objects",new Rect(157+column*414,145+row*83,265,64),()=>{game.Controls.RecallGroup(group);CloseModal();},"Select living members and center the camera.",count>0);
            }
        }
        public void ShowHomeCity(){ShowHomeCityPage(0);}
        private void ShowHomeCityPage(int page)
        {
            if(game.World==null)return;
            if(game.World.IndependenceActive){game.Notify("Home City shipments are disabled in Independence");return;}
            var p=game.World.Players[game.ObserverPlayer];var cards=game.World.ActiveShipmentCards(game.ObserverPlayer);page=Mathf.Clamp(page,0,Mathf.Max(0,(cards.Count-1)/8));homePoliticalPhase071=p.politicalPhase;homeMeiji111=game.World.HasMeijiRestoration(p.id);
            homeCrateMultiplier112=game.World.ConsulateCrateMultiplier(p.id);
            var box=Modal(HomeCityName(p),690);homeTitle=box.GetComponentInChildren<Text>();
            string xpTip=p.civilization switch
            {
                "spanish"=>"Spain earns shipments at a lower XP threshold.",
                "german"=>"Germany needs 10% more XP. Age II–V shipments include Uhlans.",
                "swedish"=>"Send Torp upgrades or reinforce with Caroleans and Leather Cannons.",
                "japanese"=>homeMeiji111?"Meiji government earns half the usual XP.":"Send shrine upgrades or reinforcements from Edo.",
                World.Chinese=>"Send supplies, specialists and upgrades for your banner armies from Beijing.",
                World.Indian=>"Most Delhi land shipments include one settler below the settler limit. The entire shipment waits for housing or a clear landing.",
                World.Russian=>"Send supplies, infantry and raiders from Saint Petersburg.",
                World.Hausa=>"Send livestock and reinforcements from Kano. Save Influence for Palace recruits.",
                World.Ethiopian=>"Send supplies and reinforcements from Gondar. Mines fund alliances and Palace recruits.",
                World.Lakota=>"Send hunters, riders and bison through the Great Council. Teepees support nearby hunts.",
                _=>"XP comes from real match events."
            };
            Label(box,cards.Count+"-card "+(p.politicalPhase==PoliticalPhase.Empire?"opening":"revolution")+" deck · "+xpTip+"\n"+(p.politicalPhase==PoliticalPhase.Empire?"Shipments travel in sequence.":"Blocked troops wait; supply crates can continue their transit.")+" Collect your crates.",new Rect(25,70,825,60),17,muted);
            if(p.civilization==World.Japanese)
                homeDestination108=Label(box,LandShipmentDestination108(game.World,p.id),new Rect(25,115,825,25),17,gold);
            for(int i=0;i<8&&page*8+i<cards.Count;i++)
            {
                var card=game.Rules.Card(cards[page*8+i]);string reason=game.World.ShipmentReason(game.ObserverPlayer,card.id);bool available=game.CanSubmitOrders&&reason=="";
                int uses=game.World.ShipmentUsesRemaining(game.ObserverPlayer,card);
                string state=uses==int.MaxValue?"REPEATABLE":uses==0?"SENT":uses+" REMAINING";
                string summary=HomeCityCardSummary(card);
                var cardButton=Button(box,$"{card.name.ToUpperInvariant()}  ·  AGE {card.age}\n{summary}\n{state}  ·  {card.travel:0}s base transit",new Rect(25+(i%2)*414,145+(i/2)*112,400,101),()=>{SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Ship,item=card.id},box,r=>ShowHomeCityPage(page));},summary+"\n"+reason,available);homeButtons.Add(cardButton);homeCards.Add(card);homeReasons.Add(reason);
            }
            Button(box,"PREV",new Rect(25,660,130,25),()=>ShowHomeCityPage(page-1),"",page>0);
            Button(box,"NEXT "+(page+1)+"/"+Mathf.CeilToInt(cards.Count/8f),new Rect(175,660,190,25),()=>ShowHomeCityPage(page+1),"",(page+1)*8<cards.Count);
            string queue="";foreach(var s in p.shipments)queue+=ShipmentEta109(game.World,p.id,s)+"    ";
            homeTransit=Label(box,p.shipments.Count==0?"No shipments in transit.":"IN TRANSIT  "+queue,new Rect(25,610,820,60),17,gold);
        }
        private string TechSummary(TechDef t)
        {
            if(t==null)return "";var parts=new List<string>();
            if(t.id=="cargo_ledgers")parts.Add("choose resources; per visit +"+((game.Rules.landmarks.tradeUpgradeMultiplier-1)*100).ToString("0")+"%");
            if(t.attack!=0)parts.Add("attack +"+(t.attack*100).ToString("0")+"%");
            if(t.health!=0)parts.Add("health +"+(t.health*100).ToString("0")+"%");
            if(t.gather!=0)parts.Add((t.resource==ResourceKind.None?"gather":t.resource+" gather")+" +"+(t.gather*100).ToString("0")+"%");
            if(t.bankLimit!=0)parts.Add("bank limit +"+t.bankLimit);
            if(t.bankIncome!=0)parts.Add("bank income +"+(t.bankIncome*100).ToString("0")+"%");
            if(t.speed!=0)parts.Add("speed +"+(t.speed*100).ToString("0")+"%");
            if(t.caravanProfit!=0)parts.Add("caravan profit +"+(t.caravanProfit*100).ToString("0")+"%");
            if(t.manufactureSpeed!=0)parts.Add("manufacture +"+(t.manufactureSpeed*100).ToString("0")+"%");
            if(t.factoryIncome!=0)parts.Add("factory "+(t.resource==ResourceKind.None?"income":t.resource.ToString().ToLowerInvariant())+" +"+(t.factoryIncome*100).ToString("0")+"%");
            if(t.factoryArtillerySpeed!=0)parts.Add("factory artillery production +"+(t.factoryArtillerySpeed*100).ToString("0")+"%");
            if(t.buildSpeed!=0)parts.Add("construction +"+(t.buildSpeed*100).ToString("0")+"%");
            if(t.healing!=0)parts.Add("healing +"+(t.healing*100).ToString("0")+"%");
            if(t.healerTrainSpeed!=0)parts.Add("medical training +"+(t.healerTrainSpeed*100).ToString("0")+"%");
            if(t.trainSpeed!=0)parts.Add("training +"+(t.trainSpeed*100).ToString("0")+"%");
            if(t.villagerLimit!=0)parts.Add("settler limit +"+t.villagerLimit);
            if(t.autoVillagerSpeed!=0)parts.Add("automatic settlers +"+(t.autoVillagerSpeed*100).ToString("0")+"% speed");
            return string.Join(", ",parts);
        }
        private string CardSummary(CardDef card)
        {
            string price=card.coinCost>0?"  ·  "+card.coinCost+" coin":"";
            var unit=game.Rules.Entity(card.unit);if(unit!=null)return card.count+" × "+unit.name+"  ·  "+(card.count*unit.population)+" population"+price;
            var tech=game.Rules.Tech(card.tech);
            if(tech!=null)
            {
                string effect=TechSummary(tech);
                if(string.IsNullOrEmpty(effect))return tech.description+price;
                string units=tech.units!=null&&tech.units.Length>0?
                    string.Join(", ",Array.ConvertAll(tech.units,id=>game.Rules.Entity(id)?.name??id))+": ":"";
                return units+effect+price;
            }
            return "Collect crates: "+ShortCost(card.crates)+price;
        }
        private string HomeCityCardSummary(CardDef card)
        {
            int escorts=game.World.ShipmentEscortCount(game.ObserverPlayer,card);
            string summary=CardSummary(card);
            var original=game.Rules.Entity(card.unit);
            var output=game.World.MeijiOutputDefinition(game.ObserverPlayer,original);
            if(output!=original&&output!=null)
                summary=card.count+" × "+output.name+" · "+(card.count*output.population)+" population"+
                    (card.coinCost>0?" · "+card.coinCost+" coin":"");
            if(homeCrateMultiplier112>1&&string.IsNullOrEmpty(card.unit)&&string.IsNullOrEmpty(card.tech))
                summary="Collect crates: "+ShortCost(card.crates*homeCrateMultiplier112)+
                    (card.coinCost>0?" · "+card.coinCost+" coin":"");
            return escorts>0?summary+"\n+"+escorts+" Uhlans escort  ·  "+game.World.ShipmentPopulation(game.ObserverPlayer,card)+" population total":summary;
        }
        private static string ObjectName(World world,EntityState entity)=>
            world.IndependenceActive&&entity.def.id=="treasure_xp"?"Supply Cache":DetailedEnvironment.ResourceName(entity,world.MapId);
        private static string HomeCityName(PlayerState player)=>player.civilization switch
        {
            "spanish"=>"HOME CITY · SEVILLE",
            "german"=>"HOME CITY · BERLIN",
            "swedish"=>"HOME CITY · STOCKHOLM",
            "japanese"=>"HOME CITY · EDO",
            World.Chinese=>"HOME CITY · BEIJING",
            World.Indian=>"HOME CITY · DELHI",
            World.Russian=>"HOME CITY · SAINT PETERSBURG",
            World.Hausa=>"HOME CITY · KANO",
            World.Ethiopian=>"HOME CITY · GONDAR",
            World.Lakota=>"HOME CITY · GREAT COUNCIL",
            _=>"HOME CITY"
        };
        private static string IndianSummary117(World world,EntityState entity)=>entity.def.id switch
        {
            World.KarniMata=>$"Settlers gather {World.KarniGatherBonus:P0} faster within {World.KarniGatherRadius:0} on the same bank.",
            World.SacredField=>$"Sacred Cows graze within {World.SacredFieldRadius:0} to earn {World.SacredCowXpPerSecond:0.##} XP/s each.",
            World.SacredCow=>$"Grazing experience {world.SacredCowXpRate(entity):0.##} XP/s. Move near a completed Sacred Field.",
            World.SepoyMansabdar=>$"Nearby Sepoys gain {World.MansabdarAttackBonus:P0} attack within {World.MansabdarRadius:0}.",
            World.TajMahal=>CeasefireSummary118(world,entity.owner),
            World.TowerOfVictory=>world.InspirationRemaining(entity)>0?$"Inspiration active · {world.InspirationRemaining(entity):0.0}s":
                world.InspirationCooldownRemaining(entity)>0?$"Inspiration recharges in {world.InspirationCooldownRemaining(entity):0.0}s":
                $"Land army gains {World.InspirationAttackBonus:P0} attack for {World.InspirationDuration:0}s.",
            _=>null
        };
        private static string CeasefireSummary118(World world,int player)
        {
            if(world.CeasefireActive)return $"Rival attacks suspended for {world.CeasefireRemainingSeconds:0.0}s.";
            float cooldown=world.CeasefireCooldownRemaining(player);
            if(cooldown>0)return $"Ceasefire recharges in {cooldown:0.0}s.";
            return $"Rivals cease fire for {World.CeasefireDuration:0}s. Your army moves {World.CeasefireSpeedPenalty:P0} slower.";
        }
        private static string TorpSummary106(World world,EntityState torp)
        {
            if(!torp.Complete)return "Housing and gathering begin when construction finishes.";
            var rates=world.TorpIncomeRates(torp);
            if(rates.food+rates.wood+rates.coin<=0)return $"Housing +{torp.def.capacity} · No resources in range";
            return $"Housing +{torp.def.capacity} · Nearby output per second\n{rates.food:0.##} food  ·  {rates.wood:0.##} wood  ·  {rates.coin:0.##} coin";
        }
        private static string ShrineSummary107(World world,EntityState shrine)
        {
            if(!shrine.Complete)return "Housing and income begin when construction finishes.";
            int animals=world.ShrineAnimalCount(shrine);
            return $"Housing +{shrine.def.capacity} · Animals nearby {animals}\n{world.ShrineIncomeRate(shrine):0.##} {world.ShrineOutputResource(shrine).ToString().ToLowerInvariant()} per second";
        }
        private static string ObjectDescription(World world,EntityState entity,string original)
        {
            if(entity.def.id=="church"&&entity.owner>=0&&world.Players[entity.owner].civilization=="spanish")
                return "Train mounted Missionaries and research healing improvements.";
            if(entity.def.id=="dock"&&entity.owner>=0&&world.Players[entity.owner].civilization==World.Japanese)
                return "Build Fune to fish and ferry troops, Atakebune to land new infantry, and Tekkousen for shore bombardment. Ships repair at a paid berth.";
            return ModeDescription(world,entity.def,original);
        }
        private static string ModeDescription(World world,EntityDef definition,string original)
        {
            if(!world.IndependenceActive)return original;
            return definition.id switch
            {
                "spahi"=>"Ottoman heavy melee cavalry recruited at the Fort.",
                "factory"=>"Build with settlers in Age IV. Choose food, wood, coin or your civilization's industrial artillery.",
                _=>original,
            };
        }
        private void ShowObjectDetails(EntityState entity)
        {
            var d=entity.def;var w=game.World;var box=Modal(ObjectName(w,entity).ToUpperInvariant()+" · DETAILS",610);
            string description=ObjectDescription(w,entity,w.IndependenceActive?w.LandmarkDescription(game.ObserverPlayer,entity):d.description);
            string text=description+"\n\nTags: "+d.tags+"\n";
            if(d.id==World.Torp&&entity.owner==game.ObserverPlayer)text+=TorpSummary106(w,entity)+"\n";
            if(World.IsShrine(entity.def.id)&&entity.owner==game.ObserverPlayer)text+=ShrineSummary107(w,entity)+"\n";
            if(d.id==World.GreatBuddha&&entity.owner==game.ObserverPlayer&&entity.Complete)text+=InformersSummary108(w,entity.owner)+"\n";
            if(d.id==World.Daimyo&&entity.owner==game.ObserverPlayer)text+=DaimyoSummary108(w,entity)+"\n";
            if(d.id==World.Consulate&&entity.owner==game.ObserverPlayer&&entity.Complete)text+=ConsulateSummary109(w,entity)+"\n";
            if(d.id==World.Dojo&&entity.owner==game.ObserverPlayer&&entity.Complete)text+=DojoSummary112(w,entity)+"\n";
            if(IsBannerSite113(d.id)&&entity.owner==game.ObserverPlayer&&entity.Complete)text+=BannerSiteSummary113(w,entity)+"\n";
            if(HasChineseWonderControls113(d.id)&&entity.owner==game.ObserverPlayer&&entity.Complete)text+=ChineseWonderSummary113(w,entity)+"\n";
            if(entity.owner==game.ObserverPlayer&&entity.Complete&&IndianSummary117(w,entity) is string indianDetails)text+=indianDetails+"\n";
            text+=$"Health {entity.hp:0}/{w.MaxHp(entity):0}    Preferred attack {w.Attack(entity):0.#}    Base siege {d.siegeDamage:0.#}\n";
            text+=$"Range {(entity.forceMelee?1.4f:d.range):0.#}    Minimum {d.minRange:0.#}    Attack interval {d.period:0.#}s    Preparation {d.windup:0.##}s\n";
            text+=$"Speed {w.Speed(entity):0.#}    Vision {d.vision:0.#}    Population {d.population}\n";
            if(entity.Healer)text+="Healing: "+w.HealRate(entity).ToString("0.#")+" HP/s · range "+w.HealRange(entity).ToString("0.#")+" · one healer per patient, combat recovery required.\n";
            if(!w.IndependenceActive)
                text+=$"Experience: build {d.buildXp:0.#} / paid training {d.trainXp:0.#} / enemy kill {d.killXp:0.#}\n";
            text+=$"Resistance: melee {d.meleeResist*100:0}% / ranged {d.rangedResist*100:0}% / siege {d.siegeResist*100:0}%\n\n";
            text+="Target bonuses (highest matching bonus applies):\n";foreach(var bonus in d.bonuses)text+=bonus.tags+" ×"+bonus.multiplier.ToString("0.##")+"    ";
            if(d.bonuses.Length==0)text+="None";
            if(d.meleeBonuses.Length>0){text+="\nMelee-only bonuses: ";foreach(var bonus in d.meleeBonuses)text+=bonus.tags+" ×"+bonus.multiplier.ToString("0.##")+"    ";}
            float area=w.MeleeAreaRadius(entity);
            if(area>0)text+="\nMelee area radius: "+area.ToString("0.##");
            else if(d.id==World.Brahmin)text+="\nStomp unlocks in Age II.";
            text+="\n\nCost: "+(entity.owner>=0?w.UnitCost(entity.owner,d).ToString():d.cost.ToString())+"    Time "+d.time+"s    Age "+(entity.owner>=0?w.UnitAge(entity.owner,d):d.age);
            if(entity.owner==game.ObserverPlayer){text+="\nActive matching upgrades: ";foreach(var id in w.Players[entity.owner].technologies){var t=game.Rules.Tech(id);if((t.units==null||t.units.Length==0||Array.IndexOf(t.units,d.id)>=0)&&(t.tags==Tags.None||(t.tags&d.tags)!=0))text+=t.name+" ("+TechSummary(t)+")  ";}}
            Label(box,text,new Rect(25,90,815,485),18);
        }
        private void UpdateHomeCity()
        {
            if(homeTransit==null||game.World==null)return;var p=game.World.Players[game.ObserverPlayer];
            if(homePoliticalPhase071!=p.politicalPhase||homeMeiji111!=game.World.HasMeijiRestoration(p.id)||
                homeCrateMultiplier112!=game.World.ConsulateCrateMultiplier(p.id)){ShowHomeCityPage(0);return;}
            homeTitle.text=HomeCityName(p)+"  ·  "+p.shipmentTokens+" OPPORTUNITIES"+(game.IsWatching?" · READ-ONLY":"");
            if(homeDestination108!=null)homeDestination108.text=LandShipmentDestination108(game.World,p.id);
            for(int i=0;i<homeButtons.Count;i++)
            {
                var c=homeCards[i];string reason=game.World.ShipmentReason(game.ObserverPlayer,c.id);
                homeButtons[i].interactable=game.CanSubmitOrders&&reason=="";
                if(reason==homeReasons[i])continue;
                homeReasons[i]=reason;
                homeButtons[i].GetComponent<FrontierHover>().SetMessage(HomeCityCardSummary(c)+"\n"+reason);
            }
            string queue="";foreach(var s in p.shipments)queue+=ShipmentEta109(game.World,p.id,s)+"  ";
            foreach(var reward in p.rewards)queue+="Governor: "+reward.waiting+"  ";
            homeTransit.text=queue==""?"No shipments in transit.":"IN TRANSIT  "+queue;
        }
        private void ShowTechnologies(EntityState producer,int page)
        {
            var world=game.World;var p=world.Players[game.LocalPlayerSlot];
            var list=new List<TechDef>();foreach(var t in game.Rules.techs)if(world.ResearchBuilding(t)==producer.def.id&&(!t.requiresRevolution||p.politicalPhase!=PoliticalPhase.Empire)&&(string.IsNullOrEmpty(t.civilization)||t.civilization==p.civilization))list.Add(t);
            list.Sort((a,b)=>a.age!=b.age?a.age.CompareTo(b.age):string.CompareOrdinal(a.id,b.id));
            var box=Modal(producer.def.name.ToUpperInvariant()+" · TECHNOLOGIES",690);
            for(int i=0;i<8&&page*8+i<list.Count;i++)
            {
                var t=list[page*8+i];string reason=game.World.ProductionReason(game.LocalPlayerSlot,producer,t.id,true);
                string description=world.IndependenceActive&&t.id=="ottoman_spahi_horses"?"Fort-trained Spahi gain 15% base health.":t.description;
                int influence=world.InfluenceCost(t.id);
                string price=influence>0?influence+" INFLUENCE":ShortCost(world.ResearchCost(t));
                Button(box,t.name+" · AGE "+t.age+"\n"+TechSummary(t)+"\n"+price+" · "+t.time+"s\n"+reason,new Rect(25+(i%2)*414,90+(i/2)*125,400,115),()=>{SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Research,actors=new[]{producer.id},item=t.id},box,r=>{var current=game.World.Get(producer.id);if(current!=null)ShowTechnologies(current,page);});},description,reason=="");
            }
            Button(box,"PREVIOUS",new Rect(25,615,220,55),()=>ShowTechnologies(producer,page-1),"",page>0);
            Button(box,"NEXT",new Rect(265,615,220,55),()=>ShowTechnologies(producer,page+1),"",(page+1)*8<list.Count);
        }
        public void ShowAgeChoices()
        {
            var e=game.Controls.FirstSelected;if(e==null||e.def.id!="town")return;
            var world=game.World;int player=game.LocalPlayerSlot;
            var p=world.Players[player];var a=game.Rules.Age(p.age+1);if(a==null||p.age>=world.MaxAge)return;
            var choices=world.AgeChoices(player,a.age);var box=Modal("ADVANCE TO AGE "+a.age,Mathf.Max(430,195+choices.Count*139));
            ageChoicesBox111=box;ageChoicesMeiji111=world.HasMeijiRestoration(player);
            ageChoicesCrateMultiplier112=world.ConsulateCrateMultiplier(player);
            bool wonder=world.UsesWonderAges(player);
            Label(box,a.cost+(wonder?"  ·  Paid when the wonder is placed":"  ·  Paid when queued at the town center"),new Rect(25,83,800,40),22);
            string unavailable=world.AgeReason(player,e);
            for(int i=0;i<choices.Count;i++)
            {
                var choice=choices[i];var rewards=new List<string>();if(choice.crates.food+choice.crates.wood+choice.crates.coin>0)
                    rewards.Add("Crates: "+ShortCost(choice.crates*ageChoicesCrateMultiplier112));
                var troopReward=world.MeijiOutputDefinition(player,game.Rules.Entity(choice.unit));
                if(choice.count>0&&world.EntityAvailable(player,troopReward))rewards.Add(choice.count+" × "+troopReward.name);
                var technology=game.Rules.Tech(choice.tech);
                if(technology!=null)
                {
                    string effect=TechSummary(technology);
                    if(string.IsNullOrEmpty(effect))effect=technology.description;
                    rewards.Add(string.IsNullOrEmpty(effect)?technology.name:technology.name+" · "+effect);
                }
                string training="";
                if(!string.IsNullOrEmpty(choice.tech)&&game.Rules.productionCharters!=null)
                    foreach(var charter in game.Rules.productionCharters)
                    {
                        if(charter==null||charter.technology!=choice.tech)continue;
                        var unit=game.Rules.Entity(charter.unit);var producer=game.Rules.Entity(charter.producer);
                        if(unit==null||producer==null)continue;
                        training+="\n<color=#D1B86E>Train "+unit.name+" at "+producer.name+" from Age "+charter.age+"</color>";
                    }
                string duration=world.AgeAdvanceSeconds(choice).ToString("0.#")+"s";
                string rewardSummary=rewards.Count==0&&training.Length==0?"No bonus reward":string.Join(" · ",rewards);
                Button(box,choice.name.ToUpperInvariant()+"  ·  "+(wonder?"PLACE WONDER":duration)+"\n"+choice.description+"\n"+rewardSummary+training,
                    new Rect(25,145+i*139,815,128),()=>{
                        if(wonder){CloseModal();game.Controls.BeginAgeWonder(e.id,choice);}
                        else SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.AdvanceAge,actors=new[]{e.id},choice=choice.id},box,r=>{if(r.accepted)CloseModal();});
                    },
                    (wonder?"Place the foundation in sight. Nearby available settlers are assigned automatically. ":"Advances in "+duration+". ")+(rewards.Count>0||training.Length>0?"Rewards apply when the age completes. ":"No bonus reward. ")+unavailable,unavailable=="");
            }
        }
        // WorldView also passes its exact outline snapshot after camera/input
        // updates, so edge-pan cannot leave the displayed reason a frame behind.
        public void RefreshOrderSummary079(BuildPlacementPreview079 placement)
        {
            if(orders==null)return;orders.fontSize=placement.Active?14:17;
            orders.text=placement.Active?placement.Label:DynamicBindingLabel(game.Controls.SpyglassMode?"SPYGLASS — CHOOSE A WORLD OR MINIMAP POINT":game.Controls.EnvoyRallyMode?"PATHFINDER RALLY — CHOOSE TERRAIN":game.Controls.EmbarkMode?"BOARD — CHOOSE YOUR TROOP TRANSPORT":game.Controls.DisembarkMode?"UNLOAD — CHOOSE AN OPEN LAND SHORE":game.Controls.DockRepairMode?"HARBOR REPAIR — CHOOSE YOUR COMPLETED DOCK":game.Controls.HealMode?"HEAL — CHOOSE A WOUNDED FRIENDLY / ALLIED UNIT":game.Controls.RepairMode?"REPAIR [R] — CHOOSE A DAMAGED FRIENDLY TARGET":game.Controls.GarrisonMode?"GARRISON [G] — CHOOSE A FRIENDLY SHELTER":game.Controls.AttackMode?"ATTACK MOVE — CHOOSE DESTINATION":"[V] Idle settler     [T] Town center     [M] Military     [B] Build");
            if(placement.Active&&placement.BuildingId==World.Torp)
                orders.text+="\nWithin the ring, the Torp gathers from reachable berries, trees and mines.";
            if(placement.Active&&placement.BuildingId==World.Shrine)
                orders.text+="\nLiving animals within the ring increase shrine income.";
            if(placement.Active&&placement.BuildingId==World.Dojo)
                orders.text+="\nThe rickshaw becomes the Dojo foundation.";
            if(placement.Active&&game.Controls.WonderPlacement)
                orders.text+="\nSettlers build the wonder to advance. Right click / Esc cancels placement.";
            if(game.Controls.TrySpyglassAimPoint(out _,out string spyglassReason)&&spyglassReason!="")
                orders.text+="\n"+spyglassReason;
            bool choosingTarget=game.Controls.SpyglassMode||game.Controls.EnvoyRallyMode||game.Controls.EmbarkMode||game.Controls.DisembarkMode||game.Controls.DockRepairMode||game.Controls.HealMode||game.Controls.RepairMode||game.Controls.GarrisonMode||game.Controls.AttackMode;
            orders.resizeTextForBestFit=false;orders.horizontalOverflow=HorizontalWrapMode.Wrap;orders.verticalOverflow=VerticalWrapMode.Overflow;
            if(!placement.Active&&!choosingTarget&&TryMovementFeedback084(game.Controls.FirstSelected,out string movement,out _))
            {
                orders.text=movement;orders.fontSize=14;orders.resizeTextForBestFit=true;orders.resizeTextMinSize=11;orders.resizeTextMaxSize=14;orders.verticalOverflow=VerticalWrapMode.Truncate;
            }
            if(game.IsWatching||game.Autoplay)orders.text=game.Autoplay?"AI OBSERVATION · camera and selection · army orders are controlled by AI":"WATCHING · camera and selection · recorded orders are read-only";
        }
        private string CaravanSummary(EntityState cart)
        {
            if(cart.routeLeg==0)return "No trade route · choose TRADE ROUTE to begin";
            string leg=cart.routeLeg==1?"Travelling to town / loading":cart.routeLeg==2?"Paid cargo outbound":"Returning to town";
            return leg+" · Cargo paid: "+(cart.cargoPaid.food+cart.cargoPaid.wood+cart.cargoPaid.coin>0?ShortCost(cart.cargoPaid):"none");
        }
        private string AutoRecruitSummary(EntityState town)
        {
            var w=game.World;var unit=w.AutoRecruitUnit(town.owner);
            float seconds=w.AutoRecruitInterval(town.owner);string reason=w.AutoRecruitReason(town);
            string time=Mathf.Min(town.autoRecruitElapsed,seconds).ToString("0.0")+"/"+seconds.ToString("0.0")+"s";
            if(unit?.id==World.BrazilVolunteer)return "Volunteers ×"+w.AutoRecruitBatch(town.owner)+": "+time+"\n"+(reason==""?"Mustering automatically":reason);
            int workers=0;foreach(var e in w.Entities)if(e.Alive&&e.owner==town.owner&&e.Worker)workers++;
            return "Free settlers: "+time+" · Workers "+workers+"/"+w.WorkerLimit(town.owner)+"\n"+(reason==""?"Recruiting automatically":reason);
        }
        private void ShowCaravanRoutes(EntityState cart,int page)
        {
            var stations=new List<EntityState>();foreach(var e in game.World.Entities)if(e.Alive&&e.Complete&&e.owner==game.LocalPlayerSlot&&e.def.id=="waystation")stations.Add(e);
            int pages=Mathf.Max(1,Mathf.CeilToInt(stations.Count/6f));page=Mathf.Clamp(page,0,pages-1);
            var box=Modal("CARAVAN · TRADE ROUTES",660);
            Label(box,CaravanSummary(cart)+"\nCargo is paid at the nearest town. Coin is earned at the waystation.\nProtect the cart: destruction or a manual Move / Stop loses its cargo.",new Rect(25,74,815,100),18,muted);
            if(stations.Count==0)Label(box,"Build and finish a Waystation to open a trade route.",new Rect(25,205,810,70),21,gold);
            for(int i=0;i<6&&page*6+i<stations.Count;i++)
            {
                var station=stations[page*6+i];string reason=game.World.CaravanRouteReason(game.LocalPlayerSlot,cart,station);
                Button(box,station.def.name+" #"+station.id+"  ("+station.position.x.ToString("0")+", "+station.position.y.ToString("0")+")\n"+(reason==""?"Start automatic round trips":reason),new Rect(25+(i%2)*414,195+(i/2)*119,400,105),()=>{SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.TradeRoute,actors=new[]{cart.id},target=station.id},box,r=>{if(r.accepted)CloseModal();});},"New routes abandon previously paid cargo. The route must connect distinct, sufficiently separated endpoints.",reason=="");
            }
            Button(box,"PREVIOUS",new Rect(25,583,200,52),()=>ShowCaravanRoutes(cart,page-1),"",page>0);
            Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(245,583,200,52),()=>ShowCaravanRoutes(cart,page+1),"",page+1<pages);
        }
        private void ShowManufacture(EntityState workshop,int page)
        {
            var recipes=game.Rules.manufactureRecipes;int pages=Mathf.Max(1,Mathf.CeilToInt(recipes.Length/6f));page=Mathf.Clamp(page,0,pages-1);
            var box=Modal("WORKSHOP · MANUFACTURE",660);
            Label(box,"Artisans in place: "+game.World.AssignedArtisans(workshop)+" · Available prefabs: "+game.World.Players[game.LocalPlayerSlot].prefabCharges+"\nRight-click this workshop with settlers to assign artisans. Artisans stop gathering.\nProduction waits without workers. REPAIR [R] repairs a damaged workshop.\nResearch Standard Jigs in TECHNOLOGIES before ordering prefabs.",new Rect(25,74,815,100),18,muted);
            for(int i=0;i<6&&page*6+i<recipes.Length;i++)
            {
                var recipe=recipes[page*6+i];string reason=game.World.ManufactureReason(game.LocalPlayerSlot,workshop,recipe.id);
                if(reason=="Requires "+recipe.requires)reason="Requires "+(game.Rules.Tech(recipe.requires)?.name??recipe.requires);
                Button(box,recipe.name+" · "+ShortCost(recipe.cost)+"\n"+recipe.time+"s · "+recipe.prefabs+" prefab(s)\n"+(reason==""?recipe.description:reason),new Rect(25+(i%2)*414,195+(i/2)*119,400,108),()=>{SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Manufacture,actors=new[]{workshop.id},item=recipe.id},box,r=>{var current=game.World.Get(workshop.id);if(current!=null)ShowManufacture(current,page);});},recipe.description,reason=="");
            }
            Button(box,"PREVIOUS",new Rect(25,583,200,52),()=>ShowManufacture(workshop,page-1),"",page>0);
            Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(245,583,200,52),()=>ShowManufacture(workshop,page+1),"",page+1<pages);
        }
        public void ShowPause(bool paused)
        {
            if(game.IsLan){if(paused)ShowLanPause();else CloseModal();return;}
            if(game.IsWatching){if(paused)ShowReplayOptions();else CloseModal();return;}
            if(!paused){CloseModal();return;}var box=Modal("MATCH PAUSED",700,()=>game.TogglePause());
            string reason=game.PausedForFocusLoss?"Paused when you left the game window. Resume when ready.":"Simulation time is stopped. The cursor is free.";
            Label(box,reason,new Rect(25,83,800,50),20);
            Button(box,"RESUME",new Rect(25,150,397,65),()=>game.TogglePause());Button(box,"RESTART",new Rect(443,150,397,65),()=>game.RetryCurrentMatch());
            Button(box,game.Muted?"SOUND: OFF":"SOUND: ON",new Rect(25,240,397,65),()=>{game.Muted=!game.Muted;ShowPause(true);});Button(box,"RESIGN",new Rect(443,240,397,65),()=>{CloseModal();game.Resign();});
            Button(box,game.EnvironmentSoundEnabled?"ENVIRONMENT: ON":"ENVIRONMENT: OFF",new Rect(25,330,397,65),()=>{game.EnvironmentSoundEnabled=!game.EnvironmentSoundEnabled;ShowPause(true);},"Enable or disable environmental sounds. SOUND controls all audio.");
            Button(box,game.MusicEnabled?"MUSIC: ON":"MUSIC: OFF",new Rect(443,330,397,65),()=>{game.MusicEnabled=!game.MusicEnabled;ShowPause(true);},"Enable or disable music. SOUND controls all audio.");
            Button(box,"SAVE MATCH",new Rect(25,421,397,65),()=>ShowSaveSlots(true));Button(box,"LOAD MATCH",new Rect(443,421,397,65),()=>ShowSaveSlots(false));
            Button(box,game.IsScenarioPlaytest?"RETURN TO EDITOR":"RETURN TO MENU",new Rect(25,511,397,65),()=>game.ReturnToMenu());Button(box,"SETTINGS",new Rect(443,511,397,65),()=>ShowSettings());
            Button(box,"SAVE REPLAY",new Rect(25,601,397,65),()=>game.SaveReplayAsync());Button(box,"RECORDING LIBRARY",new Rect(443,601,397,65),ShowReplayLibrary);
        }
        public void ShowSaveSlots(bool saving)
        {
            if(game.IsLan){game.Notify("Match checkpoints are unavailable during LAN play");return;}
            void Back(){if(game.InMenu){CloseModal();game.Hud.ShowMenu();}else game.Hud.ShowPause(true);}
            var box=Modal(saving?"SAVE MATCH":"LOAD MATCH",510,Back);
            Label(box,saving?"Choose a slot. Saving to an occupied slot replaces that checkpoint.":"Choose a checkpoint. The loaded match starts paused.",new Rect(25,80,800,55),18,muted);
            for(int i=1;i<=3;i++)
            {
                int slot=i;bool exists=System.IO.File.Exists(MatchSaveStore.SlotPath(game.SaveDirectory,slot));
                bool legacy=!saving&&exists&&game.IsLegacyMatchCandidate(slot);
                string title=legacy?"SLOT "+slot+" · OLD CHECKPOINT · COPY REQUIRED":game.SaveSlotLabel(slot);
                Button(box,title,new Rect(25,145+(slot-1)*90,815,70),()=>{if(saving){game.SaveMatch(slot);ShowSaveSlots(true);}else if(legacy)ShowLegacySaveCopy(slot);else game.LoadMatch(slot);},"",saving||exists);
            }
            Button(box,"BACK",new Rect(25,425,815,60),Back);
        }
        private void ShowLegacySaveCopy(int sourceSlot,string error="")
        {
            var box=Modal("COPY OLD CHECKPOINT",570,()=>ShowSaveSlots(false));
            Label(box,"Slot "+sourceSlot+" uses an earlier rules version. Copy it to an empty slot to use the new game rules.\nThe original stays in slot "+sourceSlot+"; the game will validate both versions before copying.\nChallenges, authored scenarios and replays require their original version.",new Rect(25,80,815,75),18,muted);
            for(int i=1;i<=3;i++)
            {
                int destination=i;bool available=destination!=sourceSlot&&!System.IO.File.Exists(MatchSaveStore.SlotPath(game.SaveDirectory,destination));
                string title=destination==sourceSlot?"SLOT "+destination+" · ORIGINAL":available?"COPY TO SLOT "+destination+" · EMPTY":"SLOT "+destination+" · OCCUPIED";
                Button(box,title,new Rect(25,170+(destination-1)*78,815,64),()=>{if(game.CopyLegacyMatch(sourceSlot,destination))ShowSaveSlots(false);else ShowLegacySaveCopy(sourceSlot,game.Notice);},"",available);
            }
            if(!string.IsNullOrEmpty(error))
            {
                var failure=Label(box,error,new Rect(25,406,815,55),18,gold);
                failure.gameObject.name="Checkpoint copy error";failure.resizeTextForBestFit=true;
                failure.resizeTextMinSize=13;failure.resizeTextMaxSize=18;
            }
            Button(box,"BACK",new Rect(25,485,815,60),()=>ShowSaveSlots(false));
        }
        public void ShowResult()
        {
            ResultVisible=true;var w=game.World;var box=Modal(w.Winner==-2?"DRAW":w.IsPlayerWinner(game.LocalPlayerSlot)?"VICTORY":"DEFEAT",610);
            string resultReason=w.MapObjective.mode!="elimination"&&w.MapObjective.reason!=""?w.MapObjective.reason:"Elimination or resignation";
            if(w.HasScenario){string authoredReason=w.ScenarioState?.reason;if(!string.IsNullOrEmpty(authoredReason))resultReason=authoredReason;}
            Label(box,resultReason+" · "+((int)w.Time/60)+"m "+((int)w.Time%60)+"s\nStatistics below are accumulated from this match's simulation.",new Rect(25,84,825,65),19,muted);
            AddRosterResult(box,w);
            if(game.IsLan)Button(box,"LEAVE MATCH",new Rect(25,514,815,64),()=>game.LeaveLan());
            else {Button(box,"PLAY AGAIN",new Rect(25,514,397,64),()=>game.StartMatch());Button(box,game.IsScenarioPlaytest?"RETURN TO EDITOR":"MAIN MENU",new Rect(443,514,397,64),()=>game.ReturnToMenu());}
        }
    }
    public sealed class FrontierHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        public FrontierHud hud;public string message;private bool hovering;
        public void OnPointerEnter(PointerEventData data){hovering=true;hud.Help=message;}
        public void OnPointerExit(PointerEventData data){hovering=false;hud.Help="";}
        internal void SetMessage(string value){if(hovering&&hud.Help==message)hud.Help=value;message=value;}
        private void OnDisable(){if(hovering&&hud!=null&&hud.Help==message)hud.Help="";}
    }
    public sealed class FrontierUiTrace : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerClickHandler
    {
        public GameController game;
        private void Record(string phase,PointerEventData e)
        {Debug.LogFormat(LogType.Log,LogOption.NoStacktrace,null,"FRONTIER_UI {0} object={1} p={2} press={3} over={4} world={5:F3} frame={6}",phase,name.Replace('\n',' '),e.position,e.pointerPress?.name.Replace('\n',' '),e.pointerCurrentRaycast.gameObject?.name.Replace('\n',' '),game.World?.Time??0,Time.frameCount);}
        public void OnPointerDown(PointerEventData e)=>Record("down",e);
        public void OnPointerUp(PointerEventData e)=>Record("up",e);
        public void OnPointerClick(PointerEventData e)=>Record("click",e);
    }

}
