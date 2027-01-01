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
        private Text selection,details,notice,help,orders,clockLabel,homeTransit,homeTitle,objectiveLabel;
        private string interfaceLanguage=FrontierLocale.English;
        public string ResourceSummary => battleEconomyRail != null ? battleResourceSummary : "";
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
        private Text lastClockLabel;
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
        private RectTransform captionRail,tacticalConsole,battleSelectionConsole;
        private bool contextLineVisible;
        private readonly Color background=new Color(.042f,.072f,.104f,.99f),panelColor=new Color(.082f,.13f,.17f,.96f),gold=new Color(.94f,.79f,.51f),ink=new Color(.95f,.93f,.86f),muted=new Color(.76f,.78f,.77f);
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
            RefreshSelectionRoster();
            var selected=controls.FirstSelected;int id=selected?.id??0;
            bool changed=id!=actionEntity||actionSelection.Count!=controls.Selected.Count;
            if(!changed)for(int i=0;i<actionSelection.Count;i++)if(actionSelection[i]!=controls.Selected[i]){changed=true;break;}
            int key=CurrentActionKey(selected);
            if(!changed&&(key==actionKey||(uiPointer?.IsPressed??false)))return;
            if(changed){uiPointer?.CancelWithin(actionPanel,queuePanel);constructionPaletteOpen=false;researchPaletteOpen=false;}
            actionEntity=id;actionSelection.Clear();actionSelection.AddRange(controls.Selected);
            actionKey=key;refreshAt=Time.unscaledTime+1;
            RebuildActions(selected);
            RefreshCompactSelection(selected);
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
                if(game.World.CanSprintRavine(actor,game.LocalPlayerSlot))state+=16;
                if(actor.def.waterborne&&game.World.CanScout(actor))state+=32;
                if(game.World.CanUseFullSteam(game.LocalPlayerSlot,actor))state+=64;
                unchecked{key=key*31+state;}
            }
            // Arrival and release change the Ungarrison count and availability.
            // The existing pointer-capture guard still defers same-context rebuilds.
            key=unchecked((((key*397+(selected?.occupants.Count??0))*31+(selected?.shielded==true?1:0))*31+(selected?.autoRecruitPaused==true?1:0))*31+(selected?.factoryMode?.GetHashCode()??0));
            key=unchecked((key*31+(int)p.politicalPhase)*31+(selected?.def.id?.GetHashCode()??0));
            if(selected?.def.id=="town"&&selected.owner==game.LocalPlayerSlot)
            {
                var explorer=game.World.DownedExplorer(p.id);
                if(explorer!=null)
                    key=unchecked((key*31+explorer.id)*31+game.World.ExplorerRansomReason(p.id,selected,explorer).GetHashCode());
            }
            if(p.civilization==World.Mexico)key=unchecked(key*31+(p.regionalRevolt?.GetHashCode()??0));
            if(World.IsPalisadeGate(selected?.def.id))
                key=unchecked((key*31+(selected.palisadeGateOpen?1:0))*31+(int)selected.palisadeGatePolicy);
            if(World.IsPalisadeWall(selected?.def.id)&&selected.owner==game.LocalPlayerSlot)
                key=unchecked(key*31+(game.World.PalisadeGateConversionReason(p.id,selected)==""?1:0));
            if(selected?.def.id==World.PolishFolwark)key=unchecked(key*31+(int)selected.folwarkCharter);
            if(selected?.def.id is World.PolishSejm or World.IncaHouse)key=unchecked(key*31+(int)selected.tradeMode);
            if(World.UsesInfluence(p.civilization))key=unchecked(key*31+(int)p.influence);
            if(selected?.def.id==World.NativeEmbassy)
                foreach(var treaty in game.World.NeutralAllies)
                    key=unchecked(key*31+(game.World.ActiveEmbassyTreaty(p.id,treaty)?treaty.site:0));
            if(selected?.def.id=="trade_post")
            {
                var world=game.World;
                key=unchecked((((key*31+world.TradeRouteTier)*31+(world.TradeRouteUpgradePost?.id??0))*31+(int)selected.tradeMode)*31+
                    (world.HasPortugueseRoadCharter(p.id)?1:0));
            }
            if(selected?.def.id=="explorer"&&p.civilization==World.Portuguese)
                key=unchecked((key*31+(game.World.SpyglassCooldownRemaining(p.id)>0?1:0))*31+(game.Controls.SpyglassMode?1:0));
            if(selected?.def.id==World.MexicanSurveyor)
                key=unchecked((key*31+(game.Controls.BearFlagMode?1:0))*31+game.World.BearFlagReason(p.id,selected).GetHashCode());
            if(World.TexasLevyProducer(selected?.def.id)&&selected.owner==game.LocalPlayerSlot&&game.World.HasTexasRevolt(p.id))
                key=unchecked(key*31+Mathf.CeilToInt(game.World.TexasLevyCooldownRemaining(p.id)));
            if(selected?.def.id==World.TexasGeneral)
            {
                key=unchecked((key*31+(game.Controls.TexasFlagMode?1:0))*31+game.World.TexasFlagReason(p.id,selected).GetHashCode());
                key=unchecked(key*31+Mathf.CeilToInt(game.World.TexasSaberCooldownRemaining(selected)));
            }
            if(World.IsShrine(selected?.def.id))key=unchecked(key*31+(int)game.World.ShrineOutputResource(selected));
            if(selected?.def.id==World.GreatBuddha)
                key=unchecked(key*31+(game.World.InformersReason(p.id,selected)==""?1:0));
            if(selected?.def.id==World.Daimyo)
                key=unchecked(key*31+(game.World.LandShipmentDaimyo(p.id)?.id??0));
            if(selected?.def.id==World.HaudRelay)
                key=unchecked((key*31+p.LandShipmentReceiverId)*31+(game.World.RelayShipmentReason(p.id,selected)==""?1:0));
            if(selected?.def.id is World.IncaTambo or World.IncaCourier)
                key=unchecked((key*31+p.LandShipmentReceiverId)*31+(game.World.IncaShipmentReceiverReason(p.id,selected)==""?1:0));
            if(selected?.def.id==World.PorcelainTower)
                key=unchecked(key*31+(int)selected.tradeMode);
            if(selected?.def.id==World.SummerPalace)
                key=unchecked(key*31+(World.SummerPalaceBannerPaused(selected)?1:0));
            if(selected?.def.id==World.HausaUniversity)
                key=unchecked(key*31+(selected.hausaUniversityXp?1:0));
            if(selected?.def.id==World.MountainMonastery)
                key=unchecked((key*31+selected.monasteryMode)*31+(game.World.MonasteryMine(selected)?.Alive==true?1:0));
            if(selected?.def.id==World.LakotaCommunityPlaza)
                key=unchecked(key*31+(int)selected.lakotaCeremony);
            if(selected?.def.id==World.IncaPriestess)
                key=unchecked((key*31+(game.Controls.IncaConvertMode?1:0))*31+(selected.incaConvertReadyAt>game.World.Time?1:0));
            if(selected?.def.id==World.IncaRunner)
                key=unchecked((key*31+(game.Controls.RidgeJavelinMode?1:0))*31+(selected.ridgeJavelinReadyAt>game.World.Time?1:0));
            if(selected?.def.id==World.FederalSloop)
                key=unchecked((key*31+(game.Controls.SloopBroadsideMode?1:0))*31+
                    game.World.SloopBroadsideReason(p.id,selected).GetHashCode());
            if(World.IsIronclad(selected?.def.id))
                key=unchecked((key*31+(game.Controls.IroncladBombardMode?1:0))*31+
                    (game.World.IroncladBombardCooldownRemaining(selected)>0?1:0));
            if(selected?.def.id==World.Galleass)
            {
                var world=game.World;
                key=unchecked(key*31+(game.Controls.GalleassRamMode?1:0));
                key=unchecked(key*31+world.GalleassAbilityReason(p.id,selected,false).GetHashCode());
                key=unchecked(key*31+world.GalleassAbilityReason(p.id,selected,true).GetHashCode());
            }
            return unchecked((key*31+(game.CanSubmitOrders?1:0))*31+(game.Controls.HealMode?1:0));
        }
        private RectTransform Rect(Transform parent,string name,Rect r,bool bottom=false)
        {
            MarkUiLayoutDirty();var go=new GameObject(name,typeof(RectTransform));var t=(RectTransform)go.transform;t.SetParent(parent,false);t.anchorMin=t.anchorMax=bottom?Vector2.zero:new Vector2(0,1);t.pivot=bottom?Vector2.zero:new Vector2(0,1);t.anchoredPosition=new Vector2(r.x,bottom?r.y:-r.y);t.sizeDelta=new Vector2(r.width,r.height);return t;
        }
        private RectTransform Panel(Transform parent,string name,Rect r,Color color,bool bottom=false)
        {var t=Rect(parent,name,r,bottom);var image=t.gameObject.AddComponent<Image>();image.color=color;return t;}
        private FrontierInterfaceText Label(Transform parent,string text,Rect r,int size=16,Color? color=null,bool translate=true)
        {
            var t=Rect(parent,text.Length>30?text.Substring(0,30):text,r);
            var label=t.gameObject.AddComponent<FrontierInterfaceText>();
            label.Bind(font,cjkFont,interfaceLanguage,translate);
            label.fontSize=size;label.color=color??ink;label.text=text;label.raycastTarget=false;
            label.supportRichText=true;label.verticalOverflow=VerticalWrapMode.Overflow;
            return label;
        }
        private Button Button(Transform parent,string text,Rect r,Action click,string tooltip="",bool enabled=true)
        {
            var t=Panel(parent,text,r,new Color(.20f,.16f,.105f));var button=t.gameObject.AddComponent<Button>();button.interactable=enabled;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.35f,1.28f,.95f);colors.pressedColor=gold;colors.disabledColor=new Color(.45f,.42f,.35f);button.colors=colors;
            var label=Label(t,text,new Rect(10,8,r.width-20,r.height-12),15);label.alignment=TextAnchor.MiddleLeft;
            if(modal!=null && parent.IsChildOf(modal) && r.width>=82 && !(parent.name=="PLAYER SETTINGS" && r.y==78))
                DressCommand(button,r,text=="CONTINUE"||text=="RESUME"||text=="DONE"||text=="SAVE SETTINGS"||text=="START");
            if(traceInput){var trace=t.gameObject.AddComponent<FrontierUiTrace>();trace.game=game;}
            button.onClick.AddListener(()=>
            {
                if(traceInput)Debug.LogFormat(LogType.Log,LogOption.NoStacktrace,null,"FRONTIER_UI action={0} world={1:F3} frame={2}",text.Replace('\n',' '),game.World?.Time??0,Time.frameCount);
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
            CloseModal();ResultVisible=false;if(gamePanel!=null){gamePanel.gameObject.SetActive(false);Destroy(gamePanel.gameObject);}if(menuPanel!=null)Destroy(menuPanel.gameObject);
            menuPanel=Panel(root,"Main menu",new Rect(0,0,1600,900),background);Fill(menuPanel);
            BuildMainMenu(menuPanel);ApplyPreferences();
        }
        private void ShowCivilizations(bool opponent,int page)
        {
            var civs=game.Rules.civs;int pages=Mathf.Max(1,Mathf.CeilToInt(civs.Length/4f));page=Mathf.Clamp(page,0,pages-1);
            int height=civs.Length-page*4<=2?452:650;
            var box=Modal(opponent?"CHOOSE OPPONENT CIVILIZATION":"CHOOSE YOUR CIVILIZATION",height);
            Label(box,"Each civilization has its own economy, units, cards and age choices.",new Rect(25,75,820,45),18,muted);
            for(int i=0;i<4&&page*4+i<civs.Length;i++)
            {
                var civ=civs[page*4+i];bool chosen=civ.id==(opponent?game.OpponentCivilization:game.PlayerCivilization);
                var entry=Button(box,(chosen?"[SELECTED] ":"")+civ.name.ToUpperInvariant()+"\n\n"+civ.description,new Rect(25+(i%2)*414,135+(i/2)*198,400,184),()=>{game.SetRosterCivilization(opponent?1:0,civ.id);ShowMenu();},TraditionLocation(civ.id)+"\n"+World.TraditionFor(civ.id).description);
                DescribeCivilization(entry,civ,chosen);
            }
            Button(box,"PREVIOUS",new Rect(25,height-90,210,55),()=>ShowCivilizations(opponent,page-1),"",page>0);
            Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(255,height-90,210,55),()=>ShowCivilizations(opponent,page+1),"",page+1<pages);
        }
        private void ShowDeckEditor(int page)
        {
            if(!CanConfigureDeck){ShowMenu();return;}
            var cards=DeckLibrary.Available(game.Rules,game.PlayerCivilization);int pages=Mathf.CeilToInt(cards.Count/8f);page=Mathf.Clamp(page,0,pages-1);
            var box=Modal("DECK · "+game.SelectedDeck.Count+"/"+game.Rules.deckCapacity,690);
            deckSetupBack=ShowMenu;
            string name=game.SelectedSavedDeckName;
            string draft=string.IsNullOrEmpty(name)?FrontierLocale.Translate(interfaceLanguage,"Current draft"):
                FrontierLocale.Translate(interfaceLanguage,"Saved deck: ")+name;
            bool revolutionPreview=HasRevolutionDeckPreview();
            DeckPlanLabel(box,draft+" · "+FrontierLocale.Translate(interfaceLanguage,"Edit cards for the next match"),
                new Rect(25,65,revolutionPreview?575:820,28),18,muted,translate:false);
            if(revolutionPreview)
                Button(box,"REVOLUTION DECKS",new Rect(616,64,224,34),()=>ShowRevolutionDecks(page),
                    "Browse this civilization's revolution cards before the match.");
            Label(box,DeckLibrary.Validate(game.Rules,game.PlayerCivilization,game.SelectedDeck),new Rect(25,100,820,35),18,gold);
            for(int i=0;i<8&&page*8+i<cards.Count;i++)
            {
                var c=cards[page*8+i];
                bool chosen=game.SelectedDeck.Contains(c.id);
                var card=Button(box,(chosen?"[IN DECK] ":"[ADD] ")+c.name+" · AGE "+c.age+"\n"+CardSummary(c),
                    new Rect(25+(i%2)*414,145+(i/2)*112,400,100),
                    ()=>{if(CanConfigureDeck)game.ToggleDeckCard(c.id);ShowDeckEditor(page);},c.description);
                IllustrateDecision(card,c.age,game.Rules.Entity(c.unit),c.crates,game.Rules.Tech(c.tech),false,chosen);
            }
            Button(box,"PREVIOUS",new Rect(25,610,190,52),()=>ShowDeckEditor(page-1),"",page>0);
            Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(230,610,190,52),()=>ShowDeckEditor(page+1),"",page+1<pages);
            Button(box,"SAVED DECKS",new Rect(435,610,180,52),()=>ShowSavedDecks(page,false),"Save your draft or choose a named deck.");
            Button(box,"DONE",new Rect(630,610,210,52),()=>{CloseModal();ShowMenu();});
            FinishDecisionSheet(box);
        }
        public void ShowGame()
        {
            portraits?.Clear();batchTraining=false;lastShift=false;constructionPaletteOpen=false;researchPaletteOpen=false;CloseModal();ResultVisible=false;if(menuPanel!=null){menuPanel.gameObject.SetActive(false);Destroy(menuPanel.gameObject);menuPanel=null;}if(gamePanel!=null){gamePanel.gameObject.SetActive(false);Destroy(gamePanel.gameObject);}
            gamePanel=Rect(root,"Skirmish HUD",new Rect(0,0,1600,900));Fill(gamePanel);
            BuildBattleEconomy();
            BuildProductionOverview();
            var bottom=Panel(gamePanel,"Orders and economy",new Rect(10,10,1580,208),Color.clear,true);
            bottom.GetComponent<Image>().raycastTarget=false;
            var mini=BuildFieldChart(bottom);
            AddRaidAlertHud090();
            battleSelectionConsole=Panel(bottom,"Selection and commands",new Rect(922,8,658,200),new Color(.055f,.052f,.038f,.97f));
            BuildCompactSelection(battleSelectionConsole);
            CreateActionViewport(battleSelectionConsole);
            fieldFeedback=Panel(bottom,"Field orders",new Rect(0,0,658,32),BattleEnamel);
            fieldFeedback.GetComponent<Image>().raycastTarget=false;
            Gilt(fieldFeedback,true);
            orders=Label(fieldFeedback,"",new Rect(14,1,630,30),14,ink);
            orders.verticalOverflow=VerticalWrapMode.Truncate;
            if(game.World.MapObjective?.mode==World.RegicideMode||game.World.IndependenceActive)
                Panel(gamePanel,"Objective status background",new Rect(14,115,525,55),panelColor).GetComponent<Image>().raycastTarget=false;
            objectiveLabel=Label(gamePanel,"",new Rect(22,122,770,74),17,gold);objectiveLabel.raycastTarget=false;
            if(game.World.HasScenario)objectiveLabel.font=cjkFont??font;
            AddTradeMonopolyHud();
            AddCommerceChallengesHud();
            var cameraHelp=Label(gamePanel,"",new Rect(840,80,735,54),15,muted);cameraHelp.gameObject.name="Camera help";
            notice=Label(fieldFeedback,"",new Rect(14,1,630,30),14,gold);
            orders.alignment=notice.alignment=TextAnchor.MiddleCenter;
            notice.gameObject.name="Command feedback";
            notice.verticalOverflow=VerticalWrapMode.Truncate;
            BuildBattleTooltip();
            var mapHover=mini.gameObject.AddComponent<FrontierHover>();mapHover.hud=this;
            mapHover.message="MINIMAP\nLeft-click to view · Right-click to move\nIn Attack Move mode, click to choose the destination.\nOption / Alt + arrows to orbit · Option / Alt + 0 to reset";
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
            UpdateScenarioEditor069();CaptureBinding();UpdateResponsiveLayout();RefreshReplayHud();RefreshLanHud();RefreshMarket073();RefreshCommerceContracts();RefreshCommerceChallenges();uiPointer?.Move(UnityEngine.InputSystem.Mouse.current?.position.ReadValue()??Vector2.zero);
            if(game.InMenu||game.World==null||gamePanel==null)return;
            RefreshRaidAlertHud090();
            RefreshProgressionHud();
            EnsureActionContextCurrent();
            var w=game.World;var p=w.Players[game.ObserverPlayer];int idle=0;foreach(var e in w.Entities)if(e.Alive&&e.owner==game.ObserverPlayer&&e.Worker&&e.garrisonedIn==0&&e.orders.Count==0)idle++;
            var display=new ResourceDisplay{amount=p.resources,xp=p.xp,threshold=w.ShipmentXpThreshold(p.id),used=p.usedPopulation,reserved=p.reservedPopulation,capacity=p.populationCap,age=p.age,shipments=p.shipmentTokens,export=World.UsesExport(p.civilization)?Mathf.FloorToInt(p.export):-1,influence=World.UsesInfluence(p.civilization)?Mathf.FloorToInt(p.influence):-1};
            RefreshBattleEconomy(display,w.IndependenceActive);
            ResourceSummaryFrame=Time.frameCount;ResourceSummaryTime=w.Time;ResourceSummaryMatchId=game.MatchId;
            UpdateHomeCity();
            RefreshConsulate109();
            RefreshDojo112();
            RefreshBannerArmies113();
            RefreshMeijiMenus111();
            RefreshObjectiveSummary(w);
            UpdateExpansionPanels();
            RefreshBattleClock((int)w.Time,idle,Mathf.CeilToInt(w.CeasefireRemainingSeconds));
            RefreshProductionOverview();
            RefreshOrderSummary079(game.Controls.CaptureBuildPlacementPreview079());
            notice.text=game.Notice;
            RefreshBattleFeedback();
            var selected=game.Controls.FirstSelected;
            details.resizeTextForBestFit=selected?.Healer==true||World.IsShrine(selected?.def.id)||selected?.ageWonderAge>0||selected?.def.id==World.Daimyo||selected?.def.id==World.Consulate||selected?.def.id==World.Dojo||IsBannerSite113(selected?.def.id)||HasChineseWonderControls113(selected?.def.id)||selected?.def.id=="atakebune"||selected?.def.id=="fune";details.resizeTextMinSize=11;details.resizeTextMaxSize=15;
            string selectedDetails;
            if(selected==null){selection.text="THE FRONTIER AWAITS";selectedDetails=game.Autoplay||game.IsWatching?"Select objects to inspect them.\nMove the camera to follow the match.\nObservation keeps army orders read-only.":"Select units or drag a selection box.\nRight click to move, gather, build or attack.\nShift queues orders · Ctrl+0–9 saves groups.";}
            else
            {
                string selectedName=ObjectName(w,selected);
                selection.text=game.Controls.Selected.Count>1?game.Controls.Selected.Count+" SELECTED  ·  "+selectedName:selectedName.ToUpperInvariant();
                selectedDetails=$"HP {selected.hp:0}/{w.MaxHp(selected):0}     ATK {w.Attack(selected):0}     RANGE {w.WeaponRange(selected):0.#}     POP {w.PopulationCost(selected.owner,selected.def)}\n{MovementStatus084(selected)}  ·  Orders {selected.orders.Count}";
                if(selected.Healer&&selected.owner==game.ObserverPlayer)selectedDetails+="\n"+HealingSummary076(selected);
                if(selected.def.canStealth&&selected.owner==game.ObserverPlayer)selectedDetails+="\nStealth: "+(selected.stealth?(selected.revealedUntil>w.Time?"REVEALED · "+(selected.revealedUntil-w.Time).ToString("0.0")+"s":"ACTIVE · detector proximity can reveal you"):"OFF")+" · Vision "+selected.def.vision;
                if(selected.def.transportShip)
                {
                    var cargo=TransportCargoSummary079(selected);
                    if(cargo!="")selectedDetails+="\n"+cargo;
                    if(selected.def.fishingBoat)selectedDetails+="\nRight click wild fish or your fish trap to gather food.";
                }
                else if(selected.def.id=="atakebune")selectedDetails+="\nTrains infantry that land on a nearby clear shore.";
                else if(selected.owner==game.ObserverPlayer&&selected.def.id=="town"&&w.AutoRecruitInterval(game.ObserverPlayer)>0)selectedDetails+="\n"+AutoRecruitSummary(selected);
                else if(selected.def.id=="caravan")selectedDetails+="\n"+CaravanSummary(selected);
                else if((selected.def.id=="trade_post"||selected.def.id=="trade_socket")&&w.SocketAt(selected.position)!=null)
                {
                    selectedDetails+="\n"+TradeSiteSummary(w,selected);
                    if(selected.owner==game.ObserverPlayer&&selected.def.id=="trade_post"&&w.PolishCharteredTrade(selected))
                        selectedDetails+=" · Bastion +30%";
                }
                else if(selected.def.id=="workshop")selectedDetails+=$"\nArtisans in place: {w.AssignedArtisans(selected)} · Prefabs: {p.prefabCharges}";
                else if(selected.def.id==World.Torp&&selected.owner==game.ObserverPlayer)selectedDetails+="\n"+TorpSummary106(w,selected);
                else if(selected.def.id==World.AztecChinampa&&selected.owner==game.ObserverPlayer)
                    selectedDetails+=w.ChinampaIrrigated(selected.position)?"\nIrrigated · +30% farming yield":
                        w.ChinampaTerrainFactor(selected.position,selected.owner)>1?"\nDry raised beds · +25% farming yield":"\nDry raised beds · standard farming yield";
                else if(World.IsEdibleLivestock(selected.def.id))
                {
                    float rate=w.LivestockFatteningRate(selected);
                    float matureFood=World.LivestockMatureFood(selected.def.id);
                    selectedDetails=selected.owner<0?"Unclaimed · Approach with a land unit":
                        selected.livestockHarvesting?$"{selected.remaining:0} food left · Gathering":
                        $"{selected.remaining:0}/{matureFood:0} food"+
                            (rate>0?$" · +{rate:0.##}/s":selected.remaining>=matureFood?" · Mature":"");
                    if(selected.def.id==World.FulaniGoat&&selected.owner==game.LocalPlayerSlot&&!selected.livestockHarvesting)
                        selectedDetails+=$"\n{w.HausaCattleInfluenceRate(selected):0.##} Influence/s · "+
                            $"{w.HausaCattleSaleValue(selected,true)}W or {w.HausaCattleSaleValue(selected,false)}C";
                }
                else if(selected.def.id==World.PolishFolwark&&selected.owner==game.ObserverPlayer)
                    selectedDetails+="\n"+selected.folwarkCharter+" charter";
                else if(selected.def.id==World.PolishPig&&selected.owner==game.ObserverPlayer)
                    selectedDetails+=$"\n{selected.polishPigFedSeconds/World.PolishPigMaturity:P0} grown · {World.PolishPigFood(selected)} food";
                else if(selected.def.id==World.PolishSejm&&selected.owner==game.ObserverPlayer&&selected.Complete)
                    selectedDetails+=$"\n{World.SejmResource(selected)} · {w.SejmPolicyRate(selected.owner):0.##} / second";
                else if(selected.def.id==World.DanishCustomsHouse&&selected.owner==game.ObserverPlayer)
                    selectedDetails+=w.TraditionSite(selected.owner)!=null?"\nCargo inspection · Active":
                        "\n"+w.DanishDutyPerArrival(selected.owner).ToString("0")+" coin per rival delivery";
                else if(selected.def.id==World.MexicanHacienda&&selected.owner==game.ObserverPlayer)
                {
                    selectedDetails+=w.TraditionSite(selected.owner)==selected?
                        "\n"+w.TraditionStatus(selected,out _):"\n"+w.MexicanHaciendaFoodRate(selected).ToString("0.##")+" food / second";
                    if(w.HasTexasFortifiedHaciendas(selected.owner))
                        selectedDetails+=$"\n{w.GarrisonFirepowerCount(selected)}/{selected.def.garrison} firing crew · {w.Attack(selected):0} land attack";
                }
                else if(selected.def.id==World.IncaRaft&&selected.owner==game.ObserverPlayer)
                    selectedDetails+=$"\n{w.RangedRange(selected):0.#} range · Right-click fish to net them or an enemy to fire";
                else if(selected.def.id==World.HaudRelay&&selected.owner==game.ObserverPlayer)
                {
                    string reason=w.RelayShipmentReason(p.id,selected);
                    selectedDetails+="\n"+(w.LandShipmentRelay(p.id)==selected?
                        (p.technologies.Contains(World.RelayCouriers)?"Receiving land shipments · +25% transit speed":"Receiving land shipments"):
                        reason==""?"Longhouse connected · Ready for land shipments":reason);
                }
                else if(selected.owner==game.ObserverPlayer&&selected.def.id=="town"&&w.PendingAgeWonder(game.ObserverPlayer) is EntityState wonder)
                    selectedDetails+=$"\n{wonder.def.name} · Age {wonder.ageWonderAge} at completion\nConstruction {wonder.construction:P0}";
                else if(selected.owner==game.ObserverPlayer&&selected.ageWonderAge>0&&!selected.Complete)
                    selectedDetails+=$"\nConstruction {selected.construction:P0} · Advances to Age {selected.ageWonderAge} when complete.\nRight click with settlers to assist.";
                else if(World.IsShrine(selected.def.id)&&selected.owner==game.ObserverPlayer)selectedDetails+="\n"+ShrineSummary107(w,selected);
                else if(selected.def.id==World.GreatBuddha&&selected.owner==game.ObserverPlayer&&selected.Complete)selectedDetails+="\n"+InformersSummary108(w,p.id);
                else if(selected.def.id==World.Daimyo&&selected.owner==game.ObserverPlayer)selectedDetails+="\n"+DaimyoSummary108(w,selected);
                else if(selected.def.id==World.Consulate&&selected.owner==game.ObserverPlayer&&selected.Complete)selectedDetails+="\n"+ConsulateSummary109(w,selected);
                else if(selected.def.id==World.Dojo&&selected.owner==game.ObserverPlayer&&selected.Complete)selectedDetails+="\n"+DojoSummary112(w,selected);
                else if(IsBannerSite113(selected.def.id)&&selected.owner==game.ObserverPlayer&&selected.Complete)selectedDetails+="\n"+BannerSiteSummary113(w,selected);
                else if(HasChineseWonderControls113(selected.def.id)&&selected.owner==game.ObserverPlayer&&selected.Complete)selectedDetails+="\n"+ChineseWonderSummary113(w,selected);
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&IndianSummary117(w,selected) is string indianDetails)
                    selectedDetails+="\n"+indianDetails;
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&HausaSummary121(w,selected) is string hausaDetails)
                    selectedDetails+="\n"+hausaDetails;
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&LakotaEconomySummary(w,selected) is string lakotaDetails)
                    selectedDetails+="\n"+lakotaDetails;
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&EthiopianSummary122(w,selected) is string ethiopianDetails)
                    selectedDetails+="\n"+ethiopianDetails;
                else if(selected.def.id=="factory")selectedDetails+="\nProduction: "+selected.factoryMode.ToUpperInvariant()+" · "+selected.factoryElapsed.ToString("0.0")+"s";
                else if(selected.def.shieldAbility)selectedDetails+="\nShield: "+(selected.shieldReadyAt>w.Time?"CHANGING STANCE · "+(selected.shieldReadyAt-w.Time).ToString("0.0")+"s":selected.shielded?"BRACED · movement folds shield":"FOLDED · mobile");
                else if(selected.def.resource!=ResourceKind.None)selectedDetails+=$"\n{selected.def.resource}: {(World.Sustainable(selected)?"sustainable":selected.remaining.ToString("0"))}  ·  {selected.def.gatherRate:0.##}/s per settler";
                else if(selected.owner==game.ObserverPlayer&&selected.Complete&&World.IsIncaMilitaryShelter(selected.def.id))
                    selectedDetails+="\n"+IncaFortificationDetails(w,selected);
                else if(selected.owner==game.ObserverPlayer&&selected.def.garrisonAttackLimit>0)
                {
                    string crew=selected.def.garrisonAttackTags==Tags.Infantry?"infantry":"settlers";
                    selectedDetails+=$"\nSheltered {selected.occupants.Count}/{selected.def.garrison} · Firing {crew} {w.GarrisonFirepowerCount(selected)}/{selected.def.garrisonAttackLimit}";
                }
                else if(!selected.Healer)selectedDetails+="\n"+ObjectDescription(w,selected,w.LandmarkDescription(game.ObserverPlayer,selected));
                if(selected.owner==game.ObserverPlayer&&selected.def.kind==EntityKind.Building&&!World.IsShrine(selected.def.id)&&selected.def.id!=World.Consulate&&selected.ageWonderAge==0)
                    selectedDetails+="\nRally: "+(selected.rallyTarget==0?"move to flag":"gather "+selected.rallyResource+" near resource flag");
                else if(selected.owner==game.ObserverPlayer&&w.CanRallyFromPathfinder(selected))
                    selectedDetails+=p.civilization=="spanish"?"\nWar Dog rally: move to flag":"\nEnvoy rally: move to flag";
                else if(selected.owner==game.ObserverPlayer&&selected.def.id=="explorer"&&p.civilization==World.Portuguese)
                {
                    float wait=w.SpyglassCooldownRemaining(p.id);
                    selectedDetails+="\nSpyglass: "+(wait>0?Mathf.CeilToInt(wait)+"s cooldown":selected.garrisonedIn==0?"READY":"Requires an unsheltered Pathfinder");
                }
                if(selected.owner==game.ObserverPlayer&&w.Players[selected.owner].age>=3)
                    selectedDetails+=TraditionUnitNote(w,selected);
                int defenders=selected.owner==game.ObserverPlayer?w.TexasAlamoDefenders(selected):0;
                if(defenders>0)selectedDetails+=$"\nThe Alamo · {defenders} defenders if destroyed";
            }
            RefreshCompactSelection(selected,selectedDetails);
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
            PopulateActions(e);
            // Keep the primary two rows at the same screen coordinates when a
            // specialist adds extra orders. Paged palettes retain reading order.
            if(commandCount<=2*ActionColumns||commandCount>3*ActionColumns||
                constructionPaletteOpen||researchPaletteOpen)return;
            foreach(RectTransform tile in actionPanel)
            {
                if(!tile.gameObject.activeSelf)continue;
                var at=tile.anchoredPosition;
                int row=Mathf.RoundToInt(-at.y/CommandPitch);
                tile.anchoredPosition=new Vector2(at.x,-((row+1)%3)*CommandPitch);
            }
        }

        private void PopulateActions(EntityState e)
        {
            commandCount=0;attackLamp=patrolLamp=null;
            ClearChildren(actionPanel);ClearChildren(queuePanel);commandFrame.gameObject.SetActive(e!=null);if(e==null)return;RebuildQueue(e);int n=0;
            Action<string,Action,string,bool> add=(title,click,tooltip,enabled)=>AddCompactCommand(n++,title,click,tooltip,enabled);
            if(game.IsWatching||game.Autoplay||game.IsLan&&!game.CanSubmitOrders){add("DETAILS",()=>ShowObjectDetails(e),"Inspect attributes without issuing orders.",true);add("FOCUS",()=>game.Controls.Focus(e.position),"Center the viewing camera.",true);if(e.def.transportShip)add("PASSENGERS",()=>ShowTransportCargo(e),"Inspect the current passengers.",true);return;}
            if(e.def.id=="trade_socket"&&game.World.NeutralAt(e.id)!=null){add("SETTLEMENT",()=>ShowNeutralSettlement(e.id),"Negotiate a paid treaty, recruit allies and research their technology.",true);add("DETAILS",()=>ShowObjectDetails(e),"Read settlement attributes.",true);return;}
            if(e.owner!=game.LocalPlayerSlot){add("DETAILS",()=>ShowObjectDetails(e),"Read attributes, resistances and counters.",true);return;}
            if(constructionPaletteOpen&&RebuildConstructionPalette())return;
            if(researchPaletteOpen&&RebuildResearchPalette(e))return;
            if(e.def.kind==EntityKind.Unit)
            {
                string attackHint="Selected armed units attack enemies encountered while travelling.";
                if(e.def.id==World.TexasGeneral)
                {
                    int recovery=Mathf.CeilToInt(game.World.TexasSaberCooldownRemaining(e));
                    attackHint+=recovery>0?" Saber Strike recharges in "+recovery+"s.":
                        " Saber Strike is ready for the next close-range hit against a unit.";
                }
                add("ATTACK MOVE [A]",()=>game.Controls.BeginAttackMove(),attackHint,game.Controls.HasCombatSelection);
                if(game.Controls.HasPatrolSelection)
                    add("PATROL [P]",game.Controls.BeginPatrol,"Patrol a loop and engage nearby threats. Shift-click adds waypoints.",true);
                add("STOP [S]",()=>game.Controls.IssueOrder(OrderKind.Stop,Vector2.zero),"Stop orders. Attack cooldown continues.",true);
                add("HOLD [J]",()=>game.Controls.IssueOrder(OrderKind.Hold,Vector2.zero),"Defend this position without chasing.",true);
                if(game.Controls.TryFireDiscipline(out var policy,out bool mixed))
                {
                    string title=mixed?"MIXED FIRE [X]":policy switch
                    {
                        FireDiscipline.Counter=>"COUNTER FIRE [X]",
                        FireDiscipline.ArtilleryFirst=>"GUNS FIRST [X]",
                        FireDiscipline.Silent=>"HOLD FIRE [X]",
                        _=>"FREE FIRE [X]"
                    };
                    string detail=mixed?"Set the whole group to free fire.":policy switch
                    {
                        FireDiscipline.Counter=>"Favour targets in range that take bonus damage. Next, target artillery first.",
                        FireDiscipline.ArtilleryFirst=>"Prioritise artillery in range. Next, hold fire.",
                        FireDiscipline.Silent=>"Stay silent until ordered to attack or attack move. Next, free fire.",
                        _=>"Engage nearby enemies. Next, favour targets your troops counter."
                    };
                    add(title,game.Controls.CycleFireDiscipline,detail,true);
                }
                if(game.Controls.HasFormationSelection)
                    add("FORMATION: "+game.Controls.Formation.ToString().ToUpperInvariant(),game.Controls.CycleFormation,
                        game.Controls.CanChooseNavalFormation?"Fleet options include Flank, Square and Ring. Ring keeps support ships on course during attack-move.":
                        game.World.FormationMarchEnabled?"Cycle Automatic, Line, Loose and Column. Formed groups match pace on open ground.":
                            "Cycle Automatic, Line, Loose and Column. Applies to move and attack-move destinations.",true);
                if(World.CaliforniaWagonProject(e.def.id) is string californiaProject)
                    add(californiaProject=="mine"?"OPEN GOLD MINE":"DEPLOY "+game.Rules.Entity(californiaProject).name.ToUpperInvariant(),
                        ()=>game.Controls.BeginBuildFromCommand(californiaProject),
                        californiaProject=="mine"?"Open a neutral seam with 5,000 coin on visible land.":
                            "The wagon travels to the site and provides construction materials.",
                        game.World.CanConstruct(e,californiaProject));
                else if(e.def.id=="covered_wagon")add("DEPLOY TOWN CENTER",()=>game.Controls.BeginBuild("town"),
                    "Choose a clear site in current vision. The wagon is consumed when the Town Center is founded, with no resource cost.",game.World.CanConstruct(e,"town"));
                else if(e.def.id==World.DojoRickshaw)add("DEPLOY DOJO [B]",()=>game.Controls.BeginBuild(World.Dojo),
                    "Choose a clear site in current vision. The rickshaw becomes the Dojo foundation.",game.World.CanConstruct(e,World.Dojo));
                else if(e.def.id==World.DockWagon)add("DEPLOY DOCK",()=>game.Controls.BeginBuildFromCommand("dock"),
                    "Choose a clear shore. The wagon deploys a free Dock at twice the normal build rate.",game.World.Layout.HasWater);
                else if(e.def.id==World.MountainMonasteryBuilder)
                    AddCompactCommand(n++,"DEPLOY MONASTERY",()=>game.Controls.BeginBuildFromCommand(World.MountainMonastery),
                        "Choose an unclaimed coin mine in sight. The builder founds a Mountain Monastery at no wood cost.",
                        game.World.CanConstruct(e,World.MountainMonastery),portraitEntity:game.Rules.Entity(World.MountainMonastery));
                else if(e.def.id is World.KingdomBuilder or World.SonghaiCampBuilder or World.HausaBuilder)
                {
                    foreach(string project in e.def.constructs)
                    {
                        var building=game.Rules.Entity(project);
                        if(e.def.id==World.HausaBuilder&&(!game.World.CanConstruct(e,project)||project=="dock"&&!game.World.Layout.HasWater))continue;
                        string limit=game.World.HausaCivicBuildingLimitReason(e.owner,project);
                        AddCompactCommand(n++,"DEPLOY "+building.name.ToUpperInvariant(),()=>game.Controls.BeginBuildFromCommand(project),
                            limit==""?"Choose a visible construction site. The builder provides the materials.":limit,
                            limit==""&&game.World.CanConstruct(e,project),portraitEntity:building);
                    }
                }
                else if(World.AllianceBuilderProject(e.def.id) is string allianceProject)
                {
                    var building=game.Rules.Entity(allianceProject);
                    string action=e.def.id switch
                    {
                        World.AkanProspector=>"OPEN GOLD MINE",
                        World.BerberSaltCamel=>"OPEN SALT MINE",
                        _=>"DEPLOY "+building.name.ToUpperInvariant()
                    };
                    AddCompactCommand(n++,action,()=>game.Controls.BeginBuildFromCommand(allianceProject),
                        e.def.id==World.AkanProspector?"Choose clear land in current vision. The new mine contains 5,000 coin.":
                            "Choose a visible construction site. The alliance builder covers the resource cost.",
                        game.World.CanConstruct(e,allianceProject),portraitEntity:building);
                }
                else if(e.def.id==World.PastureWagon)add("DEPLOY SHEEPFOLD",()=>game.Controls.BeginBuildFromCommand(World.Sheepfold),
                    "Place on clear land in current vision. The wagon becomes the foundation at no wood cost.",game.World.CanConstruct(e,World.Sheepfold));
                else if(e.def.id==World.BankWagon)
                    AddCompactCommand(n++,"DEPLOY BANK",()=>game.Controls.BeginBuildFromCommand("bank"),
                        "Choose a clear site in current vision. The Bank Wagon provides the construction materials.",game.World.CanConstruct(e,"bank"),
                        portraitEntity:game.Rules.Entity("bank"));
                else if(e.def.id==World.FieldWorksWagon)
                {
                    add("BUILD [B]",ShowBuildMenu,"Choose a building the wagon can deploy at no resource cost.",true);
                    foreach(string building in new[]{game.World.FieldWorksDefense(e.owner),"market"})
                    {
                        var definition=game.Rules.Entity(building);
                        AddCompactCommand(n++,"DEPLOY "+definition.name.ToUpperInvariant(),()=>game.Controls.BeginBuildFromCommand(building),
                            "The wagon travels to the site and provides the construction materials.",game.World.CanConstruct(e,building),
                            portraitEntity:definition);
                    }
                }
                else if(e.def.id==World.IncaRidgeworksTrain)add("DEPLOY RIDGE CITADEL [B]",()=>game.Controls.BeginBuildFromCommand(World.IncaRidgeCitadel),
                    "Choose a clear site in current vision. The pack train provides the materials and begins construction on arrival.",
                    game.World.CanConstruct(e,World.IncaRidgeCitadel));
                else if(e.def.fishingBoat&&game.Rules.Entity(World.FishTrap) is EntityDef trap)
                    add("FISH TRAP\n"+ShortCost(game.World.EntityCost(e.owner,trap)),()=>game.Controls.BeginBuildFromCommand(World.FishTrap),
                        "Build in clear water near your completed dock. Fishing vessels gather here once the trap is finished.",game.World.CanConstruct(e,World.FishTrap));
                else if(game.World.CanOpenConstruction(e))add("BUILD [B]",ShowBuildMenu,"Choose a building this unit can construct. Shift placement queues construction.",true);
                if(e.def.id=="factory_wagon")add("BUILD FACTORY",()=>game.Controls.BeginBuildFromCommand("factory"),"Place an industrial factory in current vision. This wagon is consumed when the foundation is placed.",true);
                add("FOCUS [F]",()=>game.Controls.Focus(e.position),"Center the camera on selection.",true);
                if(e.def.id!=World.NizamFusilier&&!e.Worker&&e.def.meleeDamage>0&&game.World.RangedRange(e)>2)add(e.forceMelee?"RANGED MODE":"MELEE MODE",()=>{SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.ToggleMode,actors=game.Controls.Selected.ToArray()});},"Switch the selected unit's preferred combat mode.",true);
            }
            if(e.def.kind==EntityKind.Building)
            {
                if(!e.Complete){add("CANCEL BUILD",()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.CancelBuilding,actors=new[]{e.id}}),"Refund 75% of the original construction cost.",true);return;}
                bool supportsBatch=false;
                var world=game.World;int player=game.LocalPlayerSlot;
                AddTraditionAction(e,player,ref n);
                foreach(var d in game.Rules.entities)if(e.def.id!="factory"&&d.kind==EntityKind.Unit&&world.EntityAvailable(player,d))
                {
                    int trainingAge=world.MinimumTrainingAge(player,d,e.def.id);
                    if(trainingAge==int.MaxValue)continue;
                    // Automatic Ottoman settlers use their own visible timer and
                    // toggle. A second paid train button would misstate their economy.
                    if((d.tags&Tags.Villager)!=0&&e.def.id!=World.MexicanHacienda&&world.AutoRecruitSeconds(player)>0)continue;
                    supportsBatch|=world.TrainingBatchSize(player,d.id)==1&&world.TrainingBatchLimit(player,d)>1;
                    var unit=d;int count=TrainingCount(unit);
                    var producer=TrainingProducer(e,unit,count);string reason=world.ProductionReason(player,producer,unit.id,false,count);
                    int influence=world.InfluenceCost(player,d.id)*count;
                    string cost=influence>0?$"{influence:0} INFLUENCE":ShortCost(world.UnitCost(player,d)*count);
                    AddCompactCommand(n++,(World.SpanishInfantryRankName(d,world.Players[player])??UnitDisplayName(d,world.Players[player].civilization))+(count>1?" ×"+count:"")+"\n"+cost,()=>{
                        int requested=TrainingCount(unit);var chosen=TrainingProducer(e,unit,requested);
                        SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Train,actors=new[]{chosen.id},item=unit.id,count=requested});InvalidateActions();
                    },ModeDescription(world,d,d.description)+"\nAge "+trainingAge+" · "+count+" unit(s), "+(count*d.population)+" population, "+world.TrainingSeconds(player,d,world.TrainingDuration(player,d)).ToString("0.#")+"s."+
                        (world.IndependenceActive?"\n":"\n"+(count*d.trainXp).ToString("0.#")+" base XP on completed training. ")+reason,reason=="",
                        portraitEntity:world.TrainingOutputDefinition(player,unit,e.def.id));
                }
                if(supportsBatch)add(batchTraining?"TRAIN: BATCH":"TRAIN: SINGLE",()=>{batchTraining=!batchTraining;InvalidateActions();},"Choose one unit or the allowed batch per click. Shift also requests a batch. Costs and population are paid for the whole batch.",true);
                if(e.def.id=="factory")foreach(string mode in new[]{"food","wood","coin","artillery"})
                {
                    string chosen=mode;
                    var artillery=chosen=="artillery"?world.FactoryArtilleryDefinition(player):null;
                    if(chosen=="artillery"&&artillery==null)continue;
                    string tip=artillery==null?"Produce "+chosen+". Research pauses production.":
                        artillery.name+" · "+world.FactoryArtillerySeconds(player).ToString("0.#")+"s · "+
                        world.PopulationCost(player,artillery)+" population. Switching modes resets progress.";
                    AddCompactCommand(n++,(e.factoryMode==mode?"[ACTIVE] ":"")+mode.ToUpperInvariant(),()=>{SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.FactoryMode,actors=new[]{e.id},item=chosen});InvalidateActions();},tip,true,portraitEntity:artillery);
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
                if(e.def.id==World.LakotaCommunityPlaza)AddLakotaCeremonyActions(e,add);
                if(e.def.id==World.IncaPlaza)
                {
                    void Rite(IncaCeremonyMode mode,string label,string hint)
                    {
                        int age=World.IncaCeremonyAge(mode);
                        bool unlocked=world.Players[player].age>=age;
                        add((e.incaCeremony==mode?"[ACTIVE] ":"")+label,()=>
                        {
                            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.IncaCeremony,actors=new[]{e.id},index=(int)mode});
                            InvalidateActions();
                        },hint+(unlocked?"":" Requires age "+age+"."),game.CanSubmitOrders&&unlocked);
                    }
                    Rite(IncaCeremonyMode.Timber,"TIMBER RITE","Gather wood at the court. Four llamas contribute as much as one settler.");
                    Rite(IncaCeremonyMode.Healers,"HEALERS' RITE","Welcome a Court Priestess. She can lead rites, heal allies or convert an enemy soldier.");
                    Rite(IncaCeremonyMode.Muster,"HIGHLAND MUSTER","Participants prepare Pass Guards. Each recruit needs housing and a clear exit.");
                    Rite(IncaCeremonyMode.StoneOath,"STONE OATH","Participants prepare Terrace Maulguards. Each recruit needs two population spaces and a clear exit.");
                    Rite(IncaCeremonyMode.Rest,"PAUSE RITE","Keep the participants at the court and pause its output.");
                }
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
                var civicOrder=world.CivicOrderFor(player);
                if(civicOrder!=null&&civicOrder.building==e.def.id)
                {
                    string reason=pendingResearch.Contains(ResearchPendingKey(civicOrder.id))?"Awaiting host confirmation":
                        world.ProductionReason(player,e,civicOrder.id,true);
                    string cost=ShortCost(world.ResearchCost(civicOrder,player));
                    AddCompactCommand(n++,civicOrder.name+"\n"+cost,()=>SubmitResearch(e.id,civicOrder.id),
                        cost+" · "+civicOrder.time+"s\n"+civicOrder.description+(reason==""?"":"\n"+reason),game.CanSubmitOrders&&reason=="",
                        portraitEntity:OrderPortrait(world,player,civicOrder));
                }
                if(e.def.id=="trade_post")AddTradePostActions(e,add);
                if(World.IsPalisadeWall(e.def.id))
                {
                    string reason=game.World.PalisadeGateConversionReason(e.owner,e);
                    add("BUILD GATE",()=>SubmitUiCommand(new GameCommand{player=e.owner,kind=CommandKind.ConvertPalisadeGate,
                        actors=new[]{e.id},index=(int)PalisadeGatePolicy.Automatic}),
                        reason==""?"Build a gate that opens for allies · "+ShortCost(World.PalisadeGateCost):reason,reason=="");
                }
                else if(World.IsPalisadeGate(e.def.id))
                {
                    bool automatic=e.palisadeGatePolicy==PalisadeGatePolicy.Automatic;
                    var policy=automatic?PalisadeGatePolicy.Locked:PalisadeGatePolicy.Automatic;
                    add(automatic?"LOCK GATE":"AUTO GATE",()=>SubmitUiCommand(new GameCommand
                        {player=e.owner,kind=CommandKind.SetPalisadeGatePolicy,actors=new[]{e.id},index=(int)policy}),
                        automatic?"Close the gate when the opening is clear.":"Open on approach for your team.",true);
                    if(e.palisadeGatePolicy==PalisadeGatePolicy.Manual)
                        add(e.palisadeGateOpen?"CLOSE GATE":"OPEN GATE",()=>SubmitUiCommand(new GameCommand
                            {player=e.owner,kind=CommandKind.TogglePalisadeGate,actors=new[]{e.id}}),
                            e.palisadeGateOpen?"Close the gate when the opening is clear.":"Units on both sides can pass while the gate is open.",true);
                }
                if(e.def.id=="market")
                {
                    add("RESOURCE EXCHANGE",()=>ShowMarket073(e),"Buy or sell food and wood for coin. Quotes change after each lot and are shared by your markets.",game.CanSubmitOrders);
                    if(game.World.CommerceLeagueActive)
                        add("SUPPLY CONTRACTS",()=>ShowCommerceContracts(e),"Fund contracts using surplus stock to score points in Commerce League.",game.CanSubmitOrders);
                }
                if(e.def.id=="town")
                {
                    var explorer=world.DownedExplorer(player);
                    if(explorer!=null)
                    {
                        string ransomReason=world.ExplorerRansomReason(player,e,explorer);
                        add("RANSOM EXPLORER\n"+ShortCost(World.ExplorerRansomCost),()=>{
                            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.RansomExplorer,actors=new[]{e.id},target=explorer.id});
                            InvalidateActions();
                        },(ransomReason==""?"Return "+explorer.def.name+" to this Town Center.":ransomReason+".")+
                            " Nearby allies can also rescue the explorer on safe ground.",ransomReason=="");
                    }
                    bool regional=world.MexicanRevolt(player)!=null;
                    string hint=regional?"Restore the Mexico City deck and enter the next age. ":
                        world.UsesWonderAges(player)?"Choose a wonder and place its foundation. ":
                        world.Players[player].civilization is World.UnitedStates or World.Mexico
                            ?"Admit a state and unlock its two shipments. ":"Queue the next age with a governor reward. ";
                    var reason=world.AgeReason(player,e);
                    add(regional?"REUNIFY":"ADVANCE AGE",ShowAgeChoices,hint+reason,reason=="");
                    if(MexicanRevoltMenuAvailable(world,player))
                        add("REGIONAL REVOLT",()=>ShowMexicanRevolts(e),"Choose a regional deck while staying in this age.",game.CanSubmitOrders);
                }
                if(e.def.id=="town"||World.TexasLevyProducer(e.def.id)&&world.HasTexasRevolt(player)||
                    World.SonghaiRaidProducer(e.def.id)&&world.HasSonghaiAlliance(player))
                foreach(var levy in world.TownLevyOptions(player))
                {
                    var unit=world.TownLevyUnit(player,levy.id);
                    string reason=world.ProductionReason(player,e,levy.id,research:true);
                    string levyName=unit.id==World.TexasMarine?"Levy Marines":levy.name;
                    int influence=world.InfluenceCost(player,levy.id);
                    string price=influence>0?influence+" INFLUENCE":ShortCost(world.ResearchCost(levy,player));
                    AddCompactCommand(n++,levyName+" ×"+levy.levyCount+"\n"+price,()=>{
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.Research,actors=new[]{e.id},item=levy.id});InvalidateActions();
                    },unit.name+" ×"+levy.levyCount+" · "+levy.time+"s · "+unit.description+" "+reason,reason=="",portraitEntity:unit);
                }
                if(e.def.id==World.IndependenceFort&&world.HasTexasFortDrill(player))
                    add("FORT MUSTER",()=>ShowTexasMuster(e),"Assign a company to muster between paid orders.",game.CanSubmitOrders);
                if(e.def.id=="town"&&!world.IndependenceActive&&world.RevolutionDefinition(player)!=null)
                    add(world.Players[player].civilization==World.Mexico?
                        world.HasTexasRevolt(player)?"TEXAS GOVERNMENT":world.HasCaliforniaRevolt(player)?"CALIFORNIA GOVERNMENT":"INDUSTRIAL REVOLT":
                        world.Players[player].politicalPhase==PoliticalPhase.Empire?"REVOLUTION":
                        world.RevolutionRetainsSettlers(player)?"REVOLUTION DETAILS":"CIVILIAN GOVERNMENT",
                        ()=>ShowRevolution071(e),world.RevolutionRetainsSettlers(player)?"Review Polish revolution routes.":
                            "Review the paid age IV commitment and civilian rebuilding.",true);
                if(e.def.id=="town"&&world.AutoRecruitInterval(player)>0)
                {
                    bool volunteers=world.AutoRecruitUnit(player)?.id==World.BrazilVolunteer;
                    string title=world.SchoolRecruiting(player)?"AUTO TROOPS":volunteers?"AUTO VOLUNTEERS":world.AutoRecruitUnit(player)?.id==World.Yoruk?"AUTO YÖRÜKS":"AUTO SETTLERS";
                    string tip=world.SchoolRecruiting(player)?World.TraditionFor("ottoman").description:volunteers?"Each completed town center must have population space and safe exits for its volunteers. Toggle to pause or resume muster."
                        :"Free recruitment at each town center. Toggle to pause or resume. Worker limit, housing, safe exits and mosque technologies still apply.";
                    add(title+(e.autoRecruitPaused?": OFF":": ON"),()=>{
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.ToggleRecruitment,actors=new[]{e.id}});InvalidateActions();
                    },tip,true);
                }
                if(e.def.id=="workshop")add("MANUFACTURE",()=>ShowManufacture(e,0),"Assign settlers by right-clicking this workshop. Orders need artisans physically working here.",true);
                if(e.def.id==World.IncaTambo)AddIncaDeliveryAction(e,add);
                if(e.def.id==World.HaudRelay&&!world.IndependenceActive)
                {
                    bool selected=world.Players[player].LandShipmentReceiverId==e.id;
                    string reason=world.RelayShipmentReason(player,e);
                    add(selected?"RESET LAND DROP-OFF":"RECEIVE LAND SHIPMENTS",()=>
                    {
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.SetShipmentReceiver,
                            actors=new[]{e.id},index=selected?0:1});
                        InvalidateActions();
                    },"Arriving land shipments use this relay while its Longhouse link stands. "+reason,selected||reason=="");
                }
                if(e.def.id==World.PolishFolwark)
                    foreach(var charter in new[]{FolwarkCharter.Grain,FolwarkCharter.Remount,FolwarkCharter.Pasture})
                    {
                        string reason=world.FolwarkCharterReason(player,e,charter);
                        string label=charter.ToString().ToUpperInvariant()+" CHARTER";
                        string effect=charter switch
                        {
                            FolwarkCharter.Grain=>"Workers gather 35% faster here.",
                            FolwarkCharter.Remount=>"Trains Border Horse cavalry. Workers gather 25% slower here.",
                            _=>"Raises Manor Pigs. Workers gather 15% slower here."
                        };
                        add(label+"\n"+ShortCost(World.FolwarkCharterCost),()=>
                        {
                            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.FolwarkCharter,
                                actors=new[]{e.id},index=(int)charter});
                            InvalidateActions();
                        },effect+" "+reason,reason=="");
                    }
                if(e.def.id==World.PolishSejm)
                    foreach(var policy in new[]{ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin})
                    {
                        bool active=World.SejmResource(e)==policy;
                        add((active?"[ACTIVE] ":"")+policy.ToString().ToUpperInvariant(),()=>
                        {
                            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.TradeMode,actors=new[]{e.id},index=(int)policy});
                            InvalidateActions();
                        },"Direct assembly income to this resource.",!active);
                    }
                if(e.def.id==World.IncaHouse)
                {
                    var owner=world.Players[player];
                    if(!owner.technologies.Contains(World.IncaTerraceFestival))
                    {
                        var festival=world.Rules.Tech(World.IncaTerraceFestival);
                        string reason=world.ProductionReason(player,e,festival.id,true);
                        add("TERRACE FESTIVAL\n"+ShortCost(world.ResearchCost(festival,player)),()=>
                            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.Research,actors=new[]{e.id},item=festival.id}),
                            festival.description+(reason==""?"":"\n"+reason),reason=="");
                    }
                    if(owner.technologies.Contains(World.IncaTimberWorkshops))
                        foreach(var resource in new[]{ResourceKind.Food,ResourceKind.Wood})
                            add("SUPPLY "+resource.ToString().ToUpperInvariant(),()=>
                                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.TradeMode,actors=new[]{e.id},index=(int)resource}),
                                "Set the resource supplied by this house.",World.IncaHouseResource(e)!=resource);
                }
                if(e.def.id==World.DanishCustomsHouse)
                    foreach(string order in new[]{World.DanishTimberOrder,World.DanishGrainOrder})
                    {
                        string name=order==World.DanishTimberOrder?"ORDER TIMBER":"ORDER GRAIN";
                        int age=world.Players[player].age;
                        string reason=world.DanishRequisitionReason(player,e,order);
                        add(name+"\n"+ShortCost(World.DanishRequisitionCost(age)),()=>
                            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.DanishRequisition,
                                actors=new[]{e.id},item=order}),
                            ShortCost(World.DanishRequisitionCrates(order,age))+" arrives after "+World.DanishSupplySeconds+"s. "+reason,
                            game.CanSubmitOrders&&reason=="");
                    }
                if(e.def.id==World.NativeEmbassy)
                    foreach(var treaty in world.NeutralAllies)
                        if(world.ActiveEmbassyTreaty(player,treaty))
                            add("ALLIES · "+world.NeutralDefinition(treaty.id).name,()=>ShowNeutralSettlement(treaty.site,e.id),
                                "Recruit this treaty's allies at this embassy.",true);
                if(e.def.id==World.ItalianLoggia)
                    foreach(var contract in World.ItalianContracts)
                    {
                        string reason=world.ItalianContractReason(player,e,contract);
                        string delivery=ShortCost(contract.Delivery)+" in "+contract.Seconds+"s";
                        string premium=ShortCost(contract.TradePostBonus)+" extra if a completed Trading Post is owned on delivery.";
                        add(contract.Name+"\n"+ShortCost(contract.Cost),()=>
                        {
                            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.ItalianTradeContract,
                                actors=new[]{e.id},item=contract.Id});
                            InvalidateActions();
                        },delivery+" · "+premium+(reason==""?"":"\n"+reason),reason=="");
                    }
                if(ResearchChoices(e).Count>0)add("TECHNOLOGIES",()=>ShowTechnologies(e,0),
                    e.def.id=="town"&&world.MaxAge>=3?"Choose an economic or military path at age III. It grows stronger in IV and V.":
                    "Research upgrades for current and future units.",true);
                if(e.def.garrison>0)add((e.def.id==World.LakotaCommunityPlaza?"RETURN VILLAGERS ":e.def.id==World.IncaPlaza?"RETURN PARTICIPANTS ":"UNGARRISON ")+e.occupants.Count,()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Ungarrison,actors=new[]{e.id}}),"Release occupants at a safe exit.",e.occupants.Count>0);
                if(!world.IndependenceActive)AddCompactCommand(n++,"HOME CITY [H]",ShowHomeCity,
                    "Request a shipment from your chosen deck.",true,portraitEntity:game.Rules.Entity("town"));
                add("DEMOLISH",()=>{var box=Modal("DEMOLISH "+e.def.name.ToUpperInvariant(),300);Label(box,"Remove this building and release its footprint. No refund.",new Rect(25,85,800,60),20);Button(box,"DEMOLISH BUILDING",new Rect(25,175,397,70),()=>{SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.Demolish,actors=new[]{e.id}},box,r=>{if(r.accepted)CloseModal();});});Button(box,"KEEP BUILDING",new Rect(443,175,397,70),CloseModal);},"Destroy this completed building without refund.",true);
            }
            // Keep squad controls stable without covering commands already added
            // by a unit with several deployment or movement options.
            // A combat selection can gain or lose Formation and Melee Mode
            // when the lead unit changes. Include the discipline tile in that allowance.
            if(e.def.kind==EntityKind.Unit)n=Mathf.Max(n,!e.Worker&&game.Controls.HasCombatSelection?8:5);
            add("DETAILS",()=>ShowObjectDetails(e),"Read attributes, resistances and counters.",true);
            add("GROUPS",ShowGroups,"Save and recall selected objects. Ctrl / Command + number also saves.",true);
            if(e.def.id==World.Daimyo)AddDaimyoActions108(e,add);
            if(e.def.id==World.IncaCourier)AddIncaDeliveryAction(e,add);
            if(e.def.id==World.TexasGeneral)
            {
                string reason=game.World.TexasFlagReason(e.owner,e);
                add(game.Controls.TexasFlagMode?"CANCEL FLAG":"PLANT INSPIRING FLAG",()=>game.Controls.BeginTexasFlag(e.id),
                    "Allied troops attack 10% harder. Nearby construction and military training are faster. "+reason,
                    game.CanSubmitOrders&&(game.Controls.TexasFlagMode||reason==""));
            }
            if(e.def.id==World.MexicanSurveyor&&game.World.HasBearFlag(e.owner))
            {
                string reason=game.World.BearFlagReason(e.owner,e);
                add(game.Controls.BearFlagMode?"CANCEL BEAR FLAG":"PLANT BEAR FLAG",
                    ()=>game.Controls.BeginBearFlag(e.id),
                    "Six grizzlies accompany the standard. Allies nearby attack, build and train faster. "+reason,
                    game.CanSubmitOrders&&(game.Controls.BearFlagMode||reason==""));
            }
            if(e.def.id==World.PolishPig)
                add("PROCESS PIG",()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.ProcessPolishPig,
                    actors=new[]{e.id}}),"Creates a food crate at a nearby Pasture Folwark. Feeding raises the yield.",
                    game.World.PolishPigPasture(e)!=null);
            if(e.def.id=="atakebune")add("RECRUIT INFANTRY",()=>ShowMobileRecruitment(e),
                "Pay for Japanese infantry. Move beside a clear shore to land them when training is complete.",e.Complete&&e.garrisonedIn==0);
            if(World.IsTrainingTransport(e.def.id))add("RECRUIT TROOPS",()=>ShowMobileRecruitment(e),
                "Stop at a visible clear shore. The "+e.def.name+" stays anchored until its recruits land or their orders are cancelled.",e.Complete&&e.garrisonedIn==0);
            if(e.def.id==World.Galleass)
            {
                int player=game.LocalPlayerSlot;
                string ram=game.World.GalleassAbilityReason(player,e,false);
                string roundel=game.World.GalleassAbilityReason(player,e,true);
                string recharge=game.World.GalleassAbilityRecharge(player).ToString("0")+"s";
                add(game.Controls.GalleassRamMode?"CANCEL RAM":"RAM",()=>game.Controls.BeginGalleassRam(e.id),
                    FrontierLocale.Translate(interfaceLanguage,"Sail into contact with a hostile ship.")+" "+recharge+" "+FrontierLocale.Translate(interfaceLanguage,ram),
                    game.CanSubmitOrders&&(game.Controls.GalleassRamMode||ram==""));
                add("ROUNDEL",()=>SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.GalleassRoundel,
                    actors=new[]{e.id}}),FrontierLocale.Translate(interfaceLanguage,"Fire 16 shots around the ship.")+" "+recharge+" "+FrontierLocale.Translate(interfaceLanguage,roundel),
                    game.CanSubmitOrders&&roundel=="");
            }
            if(game.Controls.Selected.Exists(id=>World.IsSteamer(game.World.Get(id)?.def.id)))
                add("FULL STEAM",()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.FullSteam,
                    actors=game.Controls.Selected.ToArray()}),"Move 40% faster for 8s. Recharges in 40s. Ships stay anchored while recruiting.",
                    game.CanSubmitOrders&&game.Controls.Selected.Exists(id=>game.World.CanUseFullSteam(game.LocalPlayerSlot,game.World.Get(id))));
            if(e.def.id==World.FederalSloop)
            {
                string reason=game.World.SloopBroadsideReason(e.owner,e);
                add(game.Controls.SloopBroadsideMode?"CANCEL BROADSIDE":"BROADSIDE",()=>game.Controls.BeginSloopBroadside(e.id),
                    $"Fire three shots at a visible enemy ship or artillery unit within {World.SloopBroadsideRange:0} range. {World.SloopBroadsideCooldown:0}s recharge. "+reason,
                    game.CanSubmitOrders&&(game.Controls.SloopBroadsideMode||reason==""));
            }
            if(World.IsIronclad(e.def.id))
            {
                string reason=game.World.IroncladBombardReason(e.owner,e);
                add(game.Controls.IroncladBombardMode?"CANCEL BOMBARDMENT":"COASTAL BOMBARDMENT",()=>game.Controls.BeginIroncladBombardment(e.id),
                    $"Mark a visible enemy building within {World.IroncladBombardRange:0} range. {World.IroncladBombardCooldown:0}s recharge. "+reason,
                    game.CanSubmitOrders&&(game.Controls.IroncladBombardMode||reason==""));
            }
            bool ordinaryLandSelection=e.def.kind==EntityKind.Unit&&!e.def.waterborne&&
                (e.def.id!=World.RegentDefinition||game.Controls.HasOrdinaryLandUnitSelection());
            if(ordinaryLandSelection)add("GARRISON [G]",()=>game.Controls.BeginGarrison(),"Choose a completed friendly shelter, including a damaged one. Capacity is checked on arrival.",true);
            if(e.Worker||e.def.repairArtillery)add("REPAIR [R]",()=>game.Controls.BeginRepair(),e.Worker?"Choose a damaged friendly building. Use this to repair a workshop instead of manufacturing.":"Choose damaged friendly artillery to repair.",true);
            if(e.Worker&&e.def.meleeDamage>0&&game.World.RangedRange(e)>2)add(e.forceMelee?"RANGED MODE":"MELEE MODE",()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.ToggleMode,actors=game.Controls.Selected.ToArray()}),"Switch the selected worker's preferred combat mode.",true);
            if(e.def.transportShip){add("UNLOAD",()=>game.Controls.BeginDisembark(),"Choose a reachable open land shore. The ship sails to a water berth before passengers disembark.",e.occupants.Count>0&&!World.IsTrainingTransportRecruiting(e));add("PASSENGERS",()=>ShowTransportCargo(e),"Read passengers and population capacity.",true);}
            if(e.def.waterborne)add("HARBOR REPAIR",()=>game.Controls.BeginDockRepair(),"Choose your completed harbor. Ship approaches its berth; health is restored only after wood and coin payment.",e.hp<game.World.MaxHp(e)&&!World.IsTrainingTransportRecruiting(e));
            if(e.def.kind==EntityKind.Unit&&!e.def.waterborne)add("BOARD SHIP",()=>game.Controls.BeginEmbark(),"Choose your troop transport. Units and ship approach a reachable loading shore.",true);
            if(e.def.id=="caravan")add("TRADE ROUTE",()=>ShowCaravanRoutes(e,0),"Choose a completed waystation. The cart loads paid cargo at a nearby town and earns coin only on arrival. Move / Stop abandons cargo without refund.",true);
            if(e.def.shieldAbility)add(e.shielded?"FOLD SHIELD":"BRACE SHIELD",()=>{SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.ToggleShield,actors=game.Controls.Selected.ToArray()});InvalidateActions();},"Changing stance takes 2 seconds. Bracing protects against ranged fire and prevents movement; moving or pursuing an attack folds the shield first.",game.World.Time>=e.shieldReadyAt);
            if(ordinaryLandSelection)add("DISBAND",()=>ShowDisband071(false),
                game.World.IndependenceActive?"Dismiss selected land units to release population. No refund.":"Dismiss selected land units to release population. No refund or combat XP.",e.garrisonedIn==0);
            else if(World.DedicatedFishingBoat(e))add("RETIRE",()=>ShowDisband071(true),
                "Retire selected fishing boats to release population. No refund.",World.CanDisbandUnit(e,game.LocalPlayerSlot));
            if(e.def.id==World.NizamFusilier)AddNizamActions(e,add);
            AddScoutingActions075(e,add);
            AddHealingActions076(e,add);
            if(game.Controls.Selected.Exists(id=>game.World.Get(id)?.def.id==World.IncaRavineRunner))
                add("SPRINT",()=>SubmitUiCommand(new GameCommand{player=game.LocalPlayerSlot,kind=CommandKind.RavineSprint,
                    actors=game.Controls.Selected.ToArray()}),"Ravine Runners move faster for 4.5s. Recharges in 33s.",
                    game.Controls.Selected.Exists(id=>game.World.CanSprintRavine(game.World.Get(id),game.LocalPlayerSlot)));
            if(e.def.id==World.IncaPriestess)
                add(game.Controls.IncaConvertMode?"CANCEL CONVERT":"CONVERT",game.Controls.BeginIncaConversion,
                    "Choose an enemy soldier. Taking fire or losing range interrupts the rite. The recruit needs housing.",
                    game.World.CanUseIncaConversion(e)&&e.incaConvertReadyAt<=game.World.Time);
            if(e.def.id==World.IncaRunner)
            {
                string reason=game.World.RidgeJavelinReason(game.LocalPlayerSlot,e);
                add(game.Controls.RidgeJavelinMode?"CANCEL JAVELIN":"RIDGE JAVELIN",()=>game.Controls.BeginRidgeJavelin(e.id),
                    $"Throw at a hostile land unit. The javelin strikes the marked ground. {World.RidgeJavelinCooldown:0}s recharge. {reason}",
                    game.CanSubmitOrders&&(game.Controls.RidgeJavelinMode||reason==""));
            }
        }
        private void AddIncaDeliveryAction(EntityState receiver,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            if(world.IndependenceActive)return;
            bool selected=world.Players[player].LandShipmentReceiverId==receiver.id;
            string reason=world.IncaShipmentReceiverReason(player,receiver);
            add(selected?"RESET LAND DROP-OFF":"RECEIVE LAND SHIPMENTS",()=>
            {
                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.SetShipmentReceiver,
                    actors=new[]{receiver.id},index=selected?0:1});
                InvalidateActions();
            },selected?"Return land shipments to your home settlement.":
                "Land troops and supply crates arrive here while this delivery point is available. "+reason,selected||reason=="");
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
                var upgrade=world.TradeRouteUpgradeForPlayer(player,nextTier);
                bool chartered=world.HasPortugueseRoadCharter(player);
                string reason=world.TradeRouteUpgradeReason(player,post,nextTier);
                string terms=chartered?"Team road charter · no cost":"Age "+upgrade.age;
                string tooltip=terms+" · "+upgrade.seconds+"s. The route carries "+upgrade.speedMultiplier.ToString("0.0#")+
                    "× as fast as the original caravan. Every trading post benefits, including opponents.";
                if(nextTier==1)tooltip+=world.IndependenceActive?" Unlocks single-resource deliveries for everyone.":" Unlocks food, wood and coin deliveries for everyone.";
                if(reason!="")tooltip+="\n"+reason;
                add(upgrade.name.ToUpperInvariant()+"\n"+(chartered?"FREE":ShortCost(upgrade.cost)),()=>{
                    SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.UpgradeTradeRoute,actors=new[]{post.id},index=nextTier});
                    InvalidateActions();
                },tooltip,reason=="");
            }
            if(socket!=null&&world.NeutralAt(socket.id)!=null)
                add("SETTLEMENT",()=>ShowNeutralSettlement(socket.id),"Negotiate, recruit allies or research their settlement technology.",true);
            int modeCount=world.CanSelectTradeInfluence(player)?5:4;
            for(int mode=0;mode<modeCount;mode++)
            {
                int chosen=mode;
                string label=world.TradeDeliveryName((ResourceKind)mode);
                bool enabled=mode==0||(mode==(int)ResourceKind.Influence?world.CanSelectTradeInfluence(player):world.CanSelectTradeResources(player));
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
                var (name,caption,output,banner,remainingWork)=DescribeProduction(game.World,e,job);
                string remaining=remainingWork.ToString("0")+"s";
                var queueButton=Button(queuePanel,name+(job.count>1?" ×"+job.count:"")+"\n"+remaining,new Rect(i*50,0,45,31),()=>{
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
                title.enabled=false;
                queueButton.GetComponent<Image>().color=new Color(.19f,.16f,.105f);
                var icon=Rect(queueButton.transform,"Queued item",new Rect(3,6,16,16)).gameObject.AddComponent<BattleCommandIcon>();
                icon.raycastTarget=false;icon.Symbol=ProductionJobIcon(game.World,job,banner,CommandSymbol(name));icon.color=gold;
                if(output!=null)BindEntityPortrait(AddEntityPortrait(queueButton.transform,new Rect(1,4,20,20),icon),output,e.owner);
                var clock=Label(queueButton.transform,remaining,new Rect(20,3,23,22),10);
                clock.alignment=TextAnchor.MiddleCenter;
                clock.resizeTextForBestFit=true;
                clock.resizeTextMinSize=8;
                clock.resizeTextMaxSize=10;
                clock.verticalOverflow=VerticalWrapMode.Truncate;
                var progress=Panel(queueButton.transform,"Training progress",new Rect(0,29,45*Mathf.Clamp01(job.elapsed/Mathf.Max(.01f,job.duration)),2),gold);
                progress.GetComponent<Image>().raycastTarget=false;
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
            CloseModal();var dim=Panel(root,"Modal dim",new Rect(0,0,1600,900),new Color(.014f,.026f,.054f,.70f));Fill(dim);modal=dim;
            var box=Panel(dim,title,new Rect(365,95,870,height),background);CenterModal(box,height);
            BindCover(box);
            var heading=Label(box,title,new Rect(48,17,726,46),29,gold);
            heading.SetLatinFont(menuTitleFont??font);
            heading.alignment=TextAnchor.MiddleLeft;
            heading.resizeTextForBestFit=true;heading.resizeTextMinSize=16;heading.resizeTextMaxSize=29;
            heading.horizontalOverflow=HorizontalWrapMode.Wrap;heading.verticalOverflow=VerticalWrapMode.Truncate;
            TitleRule(box,20,67,830);
            var close=Button(box,"X",new Rect(777,18,48,43),()=>{if(onClose!=null)onClose();else{CloseModal();if(game.InMenu)ShowMenu();}});
            var cross=close.GetComponentInChildren<FrontierInterfaceText>();
            Position(cross.rectTransform,0,0,48,43);cross.alignment=TextAnchor.MiddleCenter;
            cross.SetLiteral("×");cross.color=gold;cross.fontSize=31;
            close.GetComponent<Image>().color=Color.clear;
            close.targetGraphic=cross;
            var colors=close.colors;
            colors.highlightedColor=new Color(1,.69f,.4f);
            colors.pressedColor=new Color(.82f,.44f,.28f);
            close.colors=colors;
            return box;
        }
        public void CloseModal(){modalGeneration++;briefingChecklist=null;briefingOptional=null;deckSetupBack=null;CloseLanModal();CloseMarket073();CloseCommercePanels();CloseConsulate109();CloseDojo112();CloseBannerArmies113();mobileRecruitmentBox111=null;ageChoicesBox111=null;replayLibraryVisible=false;waitingBinding=PlayerAction.None;bindingPrompt=null;neutralModalSite=-1;neutralModalEmbassy=0;neutralModalSignature="";MarkUiLayoutDirty();homeTransit=null;homeTitle=null;homeDestination108=null;homeButtons.Clear();homeCards.Clear();homeReasons.Clear();if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;}Help="";}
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
            var p=game.World.Players[game.ObserverPlayer];var cards=game.World.ActiveShipmentCards(game.ObserverPlayer);homePoliticalPhase071=p.politicalPhase;homeMeiji111=game.World.HasMeijiRestoration(p.id);
            homeFederalAge=p.civilization is World.UnitedStates or World.Mexico?p.age:0;
            homeMercenaryLoyalty=game.World.HasMercenaryLoyalty(p.id);
            homeLoyalWarriors=game.World.HasLoyalWarriors(p.id);
            homeRegionalRevolt=p.regionalRevolt;
            homeBritishRangers=game.World.HasBritishRangers(p.id);
            homePortugueseOrdenanca=game.World.HasPortugueseOrdenanca(p.id);
            homeNizam=game.World.HasNewOrderInfantry(p.id);homeTopcu=p.technologies.Contains(World.TopcuCorpsTechnology);
            cards.Sort((a,b)=>{var left=game.Rules.Card(a);var right=game.Rules.Card(b);int era=left.age.CompareTo(right.age);return era!=0?era:string.CompareOrdinal(game.World.ShipmentName(p.id,left),game.World.ShipmentName(p.id,right));});
            homeCrateMultiplier112=game.World.ConsulateCrateMultiplier(p.id);
            var box=Modal(ActiveHomeCityName(p),690);homeTitle=box.GetComponentInChildren<Text>();homeCardVisuals131.Clear();
            homeTitle.resizeTextForBestFit=true;homeTitle.resizeTextMinSize=19;homeTitle.resizeTextMaxSize=29;
            homeTitle.verticalOverflow=VerticalWrapMode.Truncate;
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
                World.Lakota=>"Send hunters, riders and bison through the Great Council. Community Plaza ceremonies put villagers to work for experience or training.",
                World.Haudenosaunee=>"Route troops and supplies to a linked Relay Storehouse.",
                World.UnitedStates=>"Admitting a state adds two shipments to this deck.",
                World.Denmark=>"A completed Customs House collects coin when a rival shipment arrives.",
                World.Mexico=>game.World.HasCaliforniaRevolt(p.id)?"Ranchos unlocks ranch work. Gold Rush restores automatic town settlers.":game.World.HasTexasRevolt(p.id)?"The Settlement Charter restores settlers. Texas Statehood opens the State Capitol.":game.World.MexicanRevolt(p.id)!=null?"Reunify to restore the Mexico City deck.":"Statehood adds two shipments to this deck.",
                _=>"Earn XP to request shipments."
            };
            var deckHelp=Label(box,xpTip+" Hover a card for details.",new Rect(25,70,825,42),14,muted);
            deckHelp.verticalOverflow=VerticalWrapMode.Truncate;
            if(p.civilization is World.Japanese or World.Haudenosaunee or World.Inca)
                homeDestination108=Label(box,LandShipmentDestination108(game.World,p.id),new Rect(25,115,825,25),17,gold);
            int rows=Mathf.Max(1,Mathf.CeilToInt(cards.Count/5f));
            game.RecordCityPlates();
            BuildHomeCityCardDetails(box);
            for(int i=0;i<cards.Count;i++)AddHomeCityCard131(box,game.Rules.Card(cards[i]),i,rows);
            homeTransit=Label(box,"",new Rect(515,540,330,130),14,gold);
            homeTransit.resizeTextForBestFit=true;homeTransit.resizeTextMinSize=11;homeTransit.resizeTextMaxSize=14;
            homeTransit.verticalOverflow=VerticalWrapMode.Truncate;
            UpdateHomeCity();
        }
        private string TechSummary(TechDef t,bool britishRangers=false)
        {
            if(t==null)return "";var parts=new List<string>();
            if(t.id==World.SiegeArcheryTechnology&&!britishRangers)return "fire arrows · siege range 22";
            if(t.id==World.ImperialMercenaryContract)return t.description;
            if(t.id=="cargo_ledgers")parts.Add("choose resources; per visit +"+((game.Rules.landmarks.tradeUpgradeMultiplier-1)*100).ToString("0")+"%");
            if(t.attack!=0)parts.Add("attack +"+(t.attack*100).ToString("0")+"%");
            if(t.rangedRange!=0)parts.Add("ranged reach "+t.rangedRange.ToString("+0.##;-0.##"));
            if(t.rangedBonusAddition!=0)parts.Add(t.rangedBonusTargets+" "+t.rangedBonusAddition.ToString("+0.##;-0.##")+"×");
            if(t.health!=0)parts.Add("health +"+(t.health*100).ToString("0")+"%");
            if(t.gather!=0)parts.Add((t.resource==ResourceKind.None?"gather":t.resource+" gather")+" +"+(t.gather*100).ToString("0")+"%");
            if(t.bankLimit!=0)parts.Add("bank limit +"+t.bankLimit);
            if(t.bankIncome!=0)parts.Add("bank income +"+(t.bankIncome*100).ToString("0")+"%");
            if(t.speed!=0)parts.Add("speed "+(t.speed*100).ToString("+0;-0")+"%");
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
            if(t.autoVillagerSecondsSaved>0)parts.Add("Yörük arrival −"+t.autoVillagerSecondsSaved.ToString("0.#")+"s");
            return string.Join(", ",parts);
        }
        private string ShipmentPriceSuffix(CardDef card,string separator=" · ")
        {
            int influence=game.InMenu||game.World==null?World.BaseShipmentInfluence(card.id):game.World.ShipmentInfluencePrice(game.ObserverPlayer,card.id);
            if(influence>0)return separator+influence+" Influence";
            var price=game.InMenu||game.World==null?World.ShipmentPrice(card):game.World.ShipmentPrice(game.ObserverPlayer,card);
            return price.Equals(default(Cost))?"":separator+(price.food==0&&price.wood==0?price.coin+" coin":ShortCost(price));
        }

        private string CardSummary(CardDef card)
        {
            string price=ShipmentPriceSuffix(card);
            int tokens=World.ShipmentInfluenceTokens(card.id);
            if(tokens>0)return "Collect tokens: "+tokens+" Influence";
            var unit=game.Rules.Entity(card.unit);
            if(card.id==World.TimbuktuUniversityCard)return "1 Griot + 1 University Builder · University limit +1";
            if(World.PairedFleetSteamer(card.id) is string secondShip)
                return "1 Ironclad + 1 Steamer · "+(unit.population+game.Rules.Entity(secondShip).population)+" population";
            if(unit!=null)
            {
                var companies=World.AdditionalMercenaryCargo(card.id);
                if(companies.Count>0)
                {
                    string manifest=card.count+" × "+unit.name;
                    int population=card.count*unit.population;
                    foreach(var (id,count) in companies)
                    {
                        var company=game.Rules.Entity(id);
                        manifest+=" + "+count+" × "+company.name;
                        population+=count*company.population;
                    }
                    return manifest+" · "+population+" population"+price;
                }
                if(card.id==World.SpanishReconquistaCard)return "Up to 10 Conquistadors · Recruitment Mission";
                if(card.id==World.TexasSettlementCard)return "Up to 24 settlers · Opens 70-coin settler training";
                if(card.id==World.MichoacanFishermen)return "Dock Wagon + fishing boats for shipments already sent";
                if(card.id==World.GulfOfMexico)return "1 Dock Wagon per teammate · Water survey";
                if(card.folwarkBonusCap>0)return card.count+"–"+(card.count+card.folwarkBonusCap)+" × "+unit.name+price;
                return card.count+" × "+unit.name+"  ·  "+(card.count*unit.population)+" population"+price;
            }
            var tech=game.Rules.Tech(card.tech);
            if(tech!=null)
            {
                string effect=TechSummary(tech);
                if(string.IsNullOrEmpty(effect))return tech.description+price;
                string units=tech.id==World.SiegeArcheryTechnology?"Longbowman: ":tech.units!=null&&tech.units.Length>0?
                    string.Join(", ",Array.ConvertAll(tech.units,id=>game.Rules.Entity(id)?.name??id))+": ":"";
                return units+effect+price;
            }
            return "Collect crates: "+ShortCost(card.crates)+price;
        }
        private int HomeCityCargoCount(CardDef card)
        {
            int player=game.ObserverPlayer;
            var world=game.World;
            if(card.musterCap<=0&&card.folwarkBonusCap<=0&&card.id is not (World.SpanishReconquistaCard or World.TexasSettlementCard or World.TexasGonzalesCard))return card.count;
            return world.ShipmentCargoCount(player,card,world.Players[player].shipments.Find(job=>job.card==card.id));
        }

        private string HomeCityCardSummary(CardDef card)
        {
            int escorts=game.World.ShipmentEscortCount(game.ObserverPlayer,card);
            string summary=CardSummary(card);
            string price=ShipmentPriceSuffix(card);
            var original=game.Rules.Entity(card.unit);
            var output=game.World.ShipmentUnit(game.ObserverPlayer,card);
            if(homeBritishRangers&&card.id==World.SiegeArcheryCard)summary="Rangers gain 15% base attack and health.";
            if(homeBritishRangers&&card.id=="card_coast_yeomen")summary="Rangers gain 4 range and +0.25× against Heavy Infantry.";
            if(output!=null&&(output!=original||card.musterCap>0||card.folwarkBonusCap>0||card.id==World.SpanishReconquistaCard||
                game.World.PopulationCost(game.ObserverPlayer,output)!=output.population))
            {
                int count=HomeCityCargoCount(card);
                summary=count+" × "+output.name+" · "+(count*game.World.PopulationCost(game.ObserverPlayer,output))+" population"+price;
            }
            if(homeCrateMultiplier112>1&&World.ShipmentInfluenceTokens(card.id)==0&&string.IsNullOrEmpty(card.unit)&&string.IsNullOrEmpty(card.tech))
                summary="Collect crates: "+ShortCost(card.crates*homeCrateMultiplier112)+price;
            if(card.id==World.SpanishReconquistaCard&&HomeCityCargoCount(card)==0)summary="Unlocks the Recruitment Mission";
            if(card.id==World.MichoacanFishermen)
            {
                int player=game.ObserverPlayer;
                var pending=game.World.Players[player].shipments.Find(job=>job.card==card.id);
                int boats=game.World.MichoacanBoatCount(player,pending);
                summary="1 Dock Wagon + "+boats+" fishing boat"+(boats==1?"":"s");
            }
            if(card.id==World.TexasSettlementCard)
                summary=HomeCityCargoCount(card)+" × "+output.name+" · Opens 70-coin settler training";
            if(card.id==World.TexasAlamoCard)
                summary="16 × "+output.name+" · Lost buildings and walls muster defenders";
            if(card.id==World.TexasGonzalesCard)
                summary=HomeCityCargoCount(card)+" × "+output.name+" · One per completed Town Center and Fort at arrival";
            if(card.paddockWagon)summary+="\n+ 1 Pasture Wagon";
            return escorts>0?summary+"\n+"+escorts+" Uhlans escort  ·  "+game.World.ShipmentPopulation(game.ObserverPlayer,card)+" population total":summary;
        }
        private static bool IsDutchMerchant(EntityDef definition,string civilization)=>
            definition?.id=="villager"&&civilization=="river";

        private static string UnitDisplayName(EntityDef definition,string civilization)=>
            IsDutchMerchant(definition,civilization)?"Merchant":definition?.name;

        private static string ObjectName(World world,EntityState entity)
        {
            if(world.IndependenceActive&&entity.def.id=="treasure_xp")return "Supply Cache";
            if(World.IsPalisade(entity.def.id)&&world.HasPalisadeMasonry(entity.owner))
                return World.IsPalisadeGate(entity.def.id)?"Stone Gate":"Stone Wall";
            string rank=entity.owner>=0?World.SpanishInfantryRankName(entity.def,world.Players[entity.owner]):null;
            if(rank!=null)return rank;
            if(entity.owner>=0&&IsDutchMerchant(entity.def,world.Players[entity.owner].civilization))
                return UnitDisplayName(entity.def,world.Players[entity.owner].civilization);
            return DetailedEnvironment.ResourceName(entity,world.MapId);
        }
        private string ActiveHomeCityName(PlayerState player)
        {
            if(game.World.MexicanRevolt(player.id) is RegionalRevoltDef regional)return regional.name.ToUpperInvariant();
            if(player.politicalPhase!=PoliticalPhase.Empire&&game.World.RevolutionDefinition(player.id) is RevolutionDef route&&player.civilization is World.Poland or World.Mexico)
                return player.civilization==World.Mexico||route.id==World.PolishWarsawDirectorate?
                    route.name.ToUpperInvariant():"WARSAW · "+route.name.ToUpperInvariant();
            return HomeCityName(player);
        }

        private static string HomeCityName(PlayerState player)=>player.civilization switch
        {
            "coast"=>"HOME CITY · LONDON",
            "river"=>"HOME CITY · AMSTERDAM",
            "france"=>"HOME CITY · PARIS",
            "ottoman"=>"HOME CITY · ISTANBUL",
            "wayfarer"=>"HOME CITY · AZURE GATE",
            "highland"=>"HOME CITY · HIGH PASS",
            "portuguese"=>"HOME CITY · LISBON",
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
            "malta"=>"HOME CITY · VALLETTA",
            World.Italian=>"HOME CITY · GENOA",
            World.Aztec=>"HOME CITY · TENOCHTITLAN",
            World.Haudenosaunee=>"HOME CITY · ONONDAGA",
            World.Inca=>"HOME CITY · CUSCO",
            World.UnitedStates=>"HOME CITY · PHILADELPHIA",
            World.Mexico=>"HOME CITY · MEXICO CITY",
            World.Denmark=>"HOME CITY · COPENHAGEN",
            World.Poland=>"HOME CITY · WARSAW",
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
            float export=world.PilgrimExport(shrine);
            if(export>0)return $"Housing +{shrine.def.capacity} · Animals nearby {animals}\nExport · {export:0.00}/s";
            return $"Housing +{shrine.def.capacity} · Animals nearby {animals}\n{world.ShrineIncomeRate(shrine):0.##} {world.ShrineOutputResource(shrine).ToString().ToLowerInvariant()} per second";
        }
        private static string ObjectDescription(World world,EntityState entity,string original)
        {
            if(entity.def.id=="church"&&entity.owner>=0&&world.Players[entity.owner].civilization=="spanish")
                return "Train mounted Missionaries and research healing improvements.";
            if(entity.def.id=="dock"&&entity.owner>=0&&world.Players[entity.owner].civilization==World.Japanese)
                return "Build Fune to fish and ferry troops, Atakebune to land new infantry, and Tekkousen for shore bombardment. Ships repair at a paid berth.";
            if(entity.def.id=="dock"&&entity.owner>=0&&world.Players[entity.owner].civilization=="river")
                return "Build the Fluyt from Age II. It carries land troops and trains infantry and cavalry at a visible clear shore.";
            if(entity.def.id=="dock"&&entity.owner>=0&&world.Players[entity.owner].civilization==World.Italian)
                return "Build the Age II Galleass to carry and recruit troops. Its ram pursues ships and its roundel covers all directions.";
            if(entity.def.id=="dock"&&entity.owner>=0&&World.IsGalleon(World.TrainingTransportFor(world.Players[entity.owner].civilization)))
                return world.Players[entity.owner].civilization==World.Mexico
                    ?"Receive Captured Galleons at a completed harbor, then recruit infantry or cavalry beside a visible clear shore."
                    :"Build the Age II Galleon to ferry an army and recruit infantry or cavalry beside a visible clear shore.";
            return ModeDescription(world,entity.def,original);
        }
        private static string ModeDescription(World world,EntityDef definition,string original)
        {
            if(definition.id=="fishing_boat"&&world.Rules.Entity(World.FishTrap)!=null)
                return "Gathers wild fish and builds nearshore fish traps.";
            if(!world.IndependenceActive)return original;
            return definition.id switch
            {
                "spahi"=>"Ottoman heavy melee cavalry recruited at the Fort.",
                "factory"=>"Choose food, wood, coin or industrial artillery. Factory wagons establish factories in standard matches.",
                _=>original,
            };
        }
        private void ShowObjectDetails(EntityState entity)
        {
            var d=entity.def;var w=game.World;var box=Modal(ObjectName(w,entity).ToUpperInvariant()+" · DETAILS",610);
            string description=ObjectDescription(w,entity,w.IndependenceActive||World.Treasure(entity)||d.id is "deer" or World.LakotaBison?w.LandmarkDescription(game.ObserverPlayer,entity):ModeDescription(w,d,d.description));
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
            text+=$"Range {w.WeaponRange(entity):0.#}    Minimum {d.minRange:0.#}    Attack interval {w.WeaponPeriod(entity,w.IsMeleeMode(entity)):0.#}s    Preparation {d.windup:0.##}s\n";
            if(w.HasSiegeArchery(entity))text+=$"Fire arrows · Siege range {w.SiegeRange(entity):0.#}\n";
            else if(d.siegeRange>0)text+=$"Siege range {w.SiegeRange(entity):0.#}\n";
            if(d.kind==EntityKind.Building&&w.IsSiegeBurning(entity))text+="Burning\n";
            if(w.HasGrenadeLaunchers(entity))text+="Hand mortar · Blast radius "+w.ProjectileSplash(entity).ToString("0.#")+"\n";
            text+=$"Speed {w.Speed(entity):0.#}    Vision {w.VisionRange(entity):0.#}    Population {w.PopulationCost(entity.owner,d)}\n";
            if(d.healthDecay>0)text+=$"Levy health decay {d.healthDecay*100:0.##}% per second to 1 HP\n";
            if(entity.Healer)text+="Healing: "+w.HealRate(entity).ToString("0.#")+" HP/s · range "+w.HealRange(entity).ToString("0.#")+" · one healer per patient, combat recovery required.\n";
            if(!w.IndependenceActive)
                text+=$"Experience: build {d.buildXp:0.#} / paid training {d.trainXp:0.#} / enemy kill {d.killXp:0.#}\n";
            text+=$"Resistance: melee {w.MeleeResistance(entity)*100:0}% / ranged {d.rangedResist*100:0}% / siege {d.siegeResist*100:0}%\n\n";
            if(d.id==World.NizamFusilier)text+=NizamStanceDescription(w,entity)+"\n";
            text+="Target bonuses (highest matching bonus applies):\n";foreach(var bonus in d.bonuses)text+=bonus.tags+" ×"+
                (bonus.multiplier+(d.damageKind==DamageKind.Ranged?w.RangedBonusAddition(entity,bonus.tags):0)).ToString("0.##")+"    ";
            if(d.bonuses.Length==0&&d.rangedBonuses.Length==0&&d.meleeBonuses.Length==0)text+="None";
            if(d.rangedBonuses.Length>0){text+="\nRanged-only bonuses: ";foreach(var bonus in d.rangedBonuses)text+=bonus.tags+" ×"+bonus.multiplier.ToString("0.##")+"    ";}
            if(d.meleeBonuses.Length>0){text+="\nMelee-only bonuses: ";foreach(var bonus in d.meleeBonuses)text+=bonus.tags+" ×"+bonus.multiplier.ToString("0.##")+"    ";}
            float area=w.MeleeAreaRadius(entity);
            if(area>0)text+="\nMelee area radius: "+area.ToString("0.##");
            else if(d.id==World.Brahmin)text+="\nStomp unlocks in Age II.";
            int influenceCost=entity.owner>=0?w.InfluenceCost(entity.owner,d.id):0;
            text+="\n\nCost: "+(influenceCost>0?influenceCost+" Influence":
                entity.owner>=0?w.UnitCost(entity.owner,d).ToString():d.cost.ToString())+"    Time "+d.time+"s    Age "+(entity.owner>=0?w.UnitAge(entity.owner,d):d.age);
            if(entity.owner==game.ObserverPlayer)
            {
                text+="\nActive matching upgrades: ";
                foreach(var id in w.Players[entity.owner].technologies)
                {
                    var t=game.Rules.Tech(id);
                    if(!w.UnitBenefitsFromTechnology(entity,t))continue;
                    bool ranger=d.id==World.BritishRanger;
                    string name=ranger&&id==World.SiegeArcheryTechnology?"Ranger Combat":
                        ranger&&id=="coast_yeomen"?"Baker Rifles":w.ResearchName(entity.owner,t);
                    text+=name+" ("+TechSummary(t,ranger)+")  ";
                }
            }
            Label(box,text,new Rect(25,90,815,485),18);
        }
        private void UpdateHomeCity()
        {
            if(homeTransit==null||game.World==null)return;var p=game.World.Players[game.ObserverPlayer];
            if(homeFederalAge!=(p.civilization is World.UnitedStates or World.Mexico?p.age:0)||homeRegionalRevolt!=p.regionalRevolt||
                homePoliticalPhase071!=p.politicalPhase||homeMeiji111!=game.World.HasMeijiRestoration(p.id)||
                homeBritishRangers!=game.World.HasBritishRangers(p.id)||homePortugueseOrdenanca!=game.World.HasPortugueseOrdenanca(p.id)||
                homeNizam!=game.World.HasNewOrderInfantry(p.id)||homeTopcu!=p.technologies.Contains(World.TopcuCorpsTechnology)||
                homeCrateMultiplier112!=game.World.ConsulateCrateMultiplier(p.id)||
                homeMercenaryLoyalty!=game.World.HasMercenaryLoyalty(p.id)||homeLoyalWarriors!=game.World.HasLoyalWarriors(p.id))
            {ShowHomeCityPage(0);return;}
            homeTitle.text=ActiveHomeCityName(p)+"  ·  "+p.shipmentTokens+" OPPORTUNITIES"+
                (game.World.IsShipmentBlockaded(p.id)?" · BLOCKADED":"")+(game.IsWatching?" · READ-ONLY":"");
            if(homeDestination108!=null)homeDestination108.text=LandShipmentDestination108(game.World,p.id);
            for(int i=0;i<homeButtons.Count;i++)
            {
                var c=homeCards[i];string reason=game.World.ShipmentReason(game.ObserverPlayer,c.id);
                homeButtons[i].interactable=game.CanSubmitOrders&&reason=="";
                homeReasons[i]=reason;
                RefreshHomeCityCard131(i,c,reason);
            }
            string queue="";foreach(var s in p.shipments)queue+="\n"+ShipmentEta109(game.World,p.id,s," · ");
            foreach(var reward in p.rewards)queue+="\n"+game.World.RewardSourceName(reward)+": "+reward.waiting;
            RefreshCityPlates(p);
            homeTransit.text=queue==""?"":"IN TRANSIT"+queue;
        }
        public void ShowAgeChoices()=>ShowAgeChoices(0);
        private void ShowAgeChoices(int page)
        {
            var e=game.Controls.FirstSelected;if(e==null||e.def.id!="town")return;
            var world=game.World;int player=game.LocalPlayerSlot;
            var p=world.Players[player];var a=game.Rules.Age(p.age+1);if(a==null||p.age>=world.MaxAge)return;
            var choices=world.AgeChoices(player,a.age);
            bool federal=(p.civilization is World.UnitedStates or World.Mexico)&&choices.Count==5;
            int pageSize=federal?5:4,spacing=federal?114:139;
            int pages=Mathf.Max(1,Mathf.CeilToInt(choices.Count/(float)pageSize));
            page=Mathf.Clamp(page,0,pages-1);
            int last=Mathf.Min(choices.Count,(page+1)*pageSize);
            int rows=pages>1?pageSize:choices.Count;
            var box=Modal((world.MexicanRevolt(player)!=null?"REUNIFY AT AGE ":"ADVANCE TO AGE ")+a.age,Mathf.Max(430,195+rows*spacing));
            ageChoicesBox111=box;ageChoicesMeiji111=world.HasMeijiRestoration(player);
            ageChoicesCrateMultiplier112=world.ConsulateCrateMultiplier(player);
            bool wonder=world.UsesWonderAges(player);
            ageChoicesTrastamaraArrivals=world.SpanishTrastamaraQuote(player,a.age);
            string payment=world.AgeCommitmentCost(player,a.age)+(wonder?"  ·  Paid when the wonder is placed":"  ·  Paid when queued at the town center");
            if(ageChoicesTrastamaraArrivals>0)
                payment=world.AgeCommitmentCost(player,a.age)+$" · Trastámara shipments: {ageChoicesTrastamaraArrivals}";
            Label(box,payment,new Rect(25,83,800,40),22);
            string unavailable=world.AgeReason(player,e);
            for(int i=page*pageSize;i<last;i++)
            {
                var choice=choices[i];var rewards=new List<string>();if(choice.crates.food+choice.crates.wood+choice.crates.coin>0)
                    rewards.Add("Crates: "+ShortCost(choice.crates*ageChoicesCrateMultiplier112));
                if(p.civilization==World.Inca)rewards.Add("1 free Road Courier");
                if(world.GrantsMonasteryBuilder(player))rewards.Add("1 free Mountain Monastery Builder");
                if(world.AkanEmbassyReward(choice))rewards.Add("1 Native Embassy Builder");
                int influence=World.AllianceInfluenceReward(choice.tech),experience=World.AllianceExperienceReward(choice.tech);
                if(influence>0)rewards.Add(influence+" Influence in collectible tokens");
                int books=World.MoroccanBookExperience(choice);
                if(books>0&&!world.IndependenceActive)rewards.Add(books+" XP in collectible books");
                else if(books==0&&experience>0)rewards.Add(experience+" XP");
                var troopReward=world.ModernizedOutputDefinition(player,game.Rules.Entity(choice.unit));
                if(choice.count>0&&world.AgeChoiceRewardAvailable(player,choice,troopReward))rewards.Add(choice.count+" × "+troopReward.name);
                var technology=game.Rules.Tech(choice.tech);
                if(technology!=null&&books==0&&!World.YorubaAllianceTech(choice.tech)&&p.civilization is not (World.UnitedStates or World.Mexico))
                {
                    string effect=TechSummary(technology);
                    if(string.IsNullOrEmpty(effect))effect=technology.description;
                    rewards.Add(string.IsNullOrEmpty(effect)?technology.name:technology.name+" · "+effect);
                }
                string training="";
                if(World.YorubaAllianceTech(choice.tech))
                    training="\n<color=#D1B86E>Oyo Legionaries and Eso Riders at Palace or Native Embassy</color>";
                else if((choice.tech is World.AkanCharter or World.HausaAkanAlliance)&&game.Rules.Tech(World.AkanGoldEconomy)!=null)
                    training="\n<color=#D1B86E>Train Ankobia at the Palace or Native Embassy</color>";
                else if((choice.tech is World.BerberCharter or World.HausaBerberAlliance)&&game.Rules.Tech(World.BerberKings)!=null)
                    training="\n<color=#D1B86E>Train Berber riders, Nomads and Salt Camels</color>";
                else if(!string.IsNullOrEmpty(choice.tech)&&game.Rules.productionCharters!=null)
                    foreach(var charter in game.Rules.productionCharters)
                    {
                        if(charter==null||charter.technology!=choice.tech)continue;
                        var unit=game.Rules.Entity(charter.unit);var producer=game.Rules.Entity(charter.producer);
                        if(unit==null||producer==null)continue;
                        training+="\n<color=#D1B86E>Train "+unit.name+" at "+producer.name+" from Age "+charter.age+"</color>";
                    }
                string duration=world.AgeAdvanceSeconds(player,choice).ToString("0.#")+"s";
                string rewardSummary=rewards.Count==0&&training.Length==0?"No bonus reward":string.Join(" · ",rewards);
                var offer=Button(box,choice.name.ToUpperInvariant()+"  ·  "+(wonder?"PLACE WONDER":duration)+"\n"+choice.description+"\n"+rewardSummary+training,
                    new Rect(25,145+(i%pageSize)*spacing,815,spacing-11),()=>{
                        if(wonder){CloseModal();game.Controls.BeginAgeWonder(e.id,choice);}
                        else SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.AdvanceAge,actors=new[]{e.id},choice=choice.id},box,r=>{if(r.accepted)CloseModal();});
                    },
                    (wonder?"Place the foundation in sight. Nearby available settlers are assigned automatically.":"Advances in "+duration+".")+"\n"+
                    (rewards.Count>0||training.Length>0?"Rewards apply when the age completes.":"No bonus reward.")+
                    (unavailable==""?"":"\n"+unavailable),unavailable=="");
                var subject=wonder?game.Rules.Entity(choice.wonder):
                    choice.count>0&&world.AgeChoiceRewardAvailable(player,choice,troopReward)?troopReward:null;
                if(!federal||!IllustrateState(offer,choice,duration,rewardSummary))
                    IllustrateDecision(offer,a.age,subject,choice.crates,technology,true);
            }
            if(pages>1)
            {
                int footer=145+pageSize*spacing;
                if(page>0)Button(box,"PREVIOUS ALLIANCES",new Rect(25,footer,240,34),()=>ShowAgeChoices(page-1));
                if(page+1<pages)Button(box,"MORE ALLIANCES",new Rect(600,footer,240,34),()=>ShowAgeChoices(page+1));
                Label(box,(page+1)+" / "+pages,new Rect(403,footer,90,34),18);
            }
            FinishDecisionSheet(box);
        }
        // WorldView also passes its exact outline snapshot after camera/input
        // updates, so edge-pan cannot leave the displayed reason a frame behind.
        public void RefreshOrderSummary079(BuildPlacementPreview079 placement)
        {
            if(orders==null)return;
            bool choosingTarget=game.Controls.SpyglassMode||game.Controls.EnvoyRallyMode||game.Controls.EmbarkMode||game.Controls.DisembarkMode||game.Controls.DockRepairMode||game.Controls.HealMode||game.Controls.IncaConvertMode||game.Controls.RidgeJavelinMode||game.Controls.GalleassRamMode||game.Controls.IroncladBombardMode||game.Controls.SloopBroadsideMode||game.Controls.FieldFlagMode||game.Controls.RepairMode||game.Controls.GarrisonMode||game.Controls.AttackMode||game.Controls.PatrolMode;
            contextLineVisible=!game.Autoplay&&!game.IsWatching&&(placement.Active||choosingTarget);
            string summary=placement.Active?placement.Label:DynamicBindingLabel(game.Controls.TexasFlagMode?"Inspiring Flag · Choose nearby clear land":game.Controls.BearFlagMode?"Bear Flag: choose nearby clear field ground.":game.Controls.SpyglassMode?"Spyglass · Choose position":game.Controls.EnvoyRallyMode?"Rally · Choose position":game.Controls.EmbarkMode?"Board · Choose transport":game.Controls.DisembarkMode?"Unload · Choose shore":game.Controls.DockRepairMode?"Harbor repair · Choose dock":game.Controls.HealMode?"Heal · Choose wounded ally":game.Controls.IncaConvertMode?"Convert · Choose enemy soldier":game.Controls.GalleassRamMode?"Ram · Choose enemy ship":game.Controls.IroncladBombardMode?"Bombardment · Choose enemy building":game.Controls.SloopBroadsideMode?"Broadside · Choose ship or artillery":game.Controls.RidgeJavelinMode?"Javelin · Choose enemy soldier":game.Controls.RepairMode?"Repair [R] · Choose target":game.Controls.GarrisonMode?"Garrison [G] · Choose shelter":game.Controls.AttackMode?"Attack move · Click destination":game.Controls.PatrolMode?"Patrol · Click finish / Shift-click add":"");
            if(!contextLineVisible)summary="";
            if(game.Controls.TrySpyglassAimPoint(out _,out string reason)&&reason!="")summary+="\n"+reason;
            orders.text=summary;
            orders.fontSize=13;orders.resizeTextForBestFit=false;
            orders.verticalOverflow=VerticalWrapMode.Truncate;
            orders.enabled=contextLineVisible;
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
            if(w.SchoolRecruiting(town.owner))return unit.name+" · "+time+"\n"+(reason==""?"Mustering automatically":reason);
            if(unit?.id==World.BrazilVolunteer)return "Volunteers ×"+w.AutoRecruitBatch(town.owner)+": "+time+"\n"+(reason==""?"Mustering automatically":reason);
            int workers=0;foreach(var e in w.Entities)if(e.Alive&&e.owner==town.owner&&e.Worker)workers++;
            return (unit?.id==World.Yoruk?"Free Yörüks: ":"Free settlers: ")+time+" · Workers "+workers+"/"+w.WorkerLimit(town.owner)+"\n"+(reason==""?"Recruiting automatically":reason);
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
            var plate=Engraving(box,"Headland",new Rect(33,91,329,433));
            plate.uvRect=new Rect(.557f,0,.43f,1);
            Gilt(plate.rectTransform);
            var detail=Label(box,reason,new Rect(37,536,325,60),16,muted);
            detail.alignment=TextAnchor.MiddleCenter;
            var resume=Button(box,"RESUME",new Rect(33,603,329,58),()=>game.TogglePause());
            resume.GetComponentInChildren<Text>().fontSize=21;
            int slot=0;
            void Item(string key,Action callback,string help="")
            {
                float y=87+slot*49+(slot>=4?18:0)+(slot>=8?18:0);
                if(slot==4||slot==8)TitleRule(box,401,y-11,423);
                var choice=Button(box,key,new Rect(401,y,423,44),callback,help);
                choice.image.color=new Color(.14f,.25f,.33f,.18f);
                var text=choice.GetComponentInChildren<Text>();text.fontSize=17;
                text.alignment=TextAnchor.MiddleCenter;
                slot++;
            }
            Item("SAVE MATCH",()=>ShowSaveSlots(true));
            Item("LOAD MATCH",()=>ShowSaveSlots(false));
            Item("SAVE REPLAY",()=>game.SaveReplayAsync());
            Item("RECORDING LIBRARY",ShowReplayLibrary);
            Item(game.Muted?"SOUND: OFF":"SOUND: ON",()=>{game.Muted=!game.Muted;ShowPause(true);});
            Item(game.EnvironmentSoundEnabled?"ENVIRONMENT: ON":"ENVIRONMENT: OFF",()=>{game.EnvironmentSoundEnabled=!game.EnvironmentSoundEnabled;ShowPause(true);},"Enable or disable environmental sounds. SOUND controls all audio.");
            Item(game.MusicEnabled?"MUSIC: ON":"MUSIC: OFF",()=>{game.MusicEnabled=!game.MusicEnabled;ShowPause(true);},"Enable or disable music. SOUND controls all audio.");
            Item("SETTINGS",ShowSettings);
            Item("RESTART",()=>game.RetryCurrentMatch());
            Item("RESIGN",()=>{CloseModal();game.Resign();});
            Item(game.IsScenarioPlaytest?"RETURN TO EDITOR":"RETURN TO MENU",()=>game.ReturnToMenu());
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
    }
    public sealed class FrontierHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        public FrontierHud hud;public string message;private bool hovering;
        internal bool Hovering=>hovering;
        public void OnPointerEnter(PointerEventData data){hovering=true;hud.Help=message;}
        public void OnPointerExit(PointerEventData data){hovering=false;hud.Help="";}
        internal void SetMessage(string value){if(hovering&&hud.Help==message)hud.Help=value;message=value;}
        private void OnDisable(){if(hovering&&hud!=null&&hud.Help==message)hud.Help="";hovering=false;}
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
