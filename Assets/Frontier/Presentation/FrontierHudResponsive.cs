using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        Font cjkFont;
        RectTransform actionViewport;
        ScrollRect actionScroll;
        Vector2 previousCanvasSize;
        Vector2 CanvasSize
        {
            get{float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f)*(game.Options?.uiScale??1);return new Vector2(Screen.width,Screen.height)/Mathf.Max(.01f,scale);}
        }
        const int ActionColumns=6;
        public void ApplyPreferences()
        {
            if(canvas==null)return;
            string language=game.Options?.language??FrontierLocale.English;
            if(interfaceLanguage!=language)
            {
                interfaceLanguage=language;
                foreach(var label in root.GetComponentsInChildren<FrontierInterfaceText>(true))
                    label.SetLanguage(language);
            }
            canvas.GetComponent<CanvasScaler>().referenceResolution=new Vector2(1600,900)/(game.Options?.uiScale??1);
            previousCanvasSize=CanvasSize;MarkUiLayoutDirty();InvalidateActions();
            if(menuPanel!=null)LayoutMenu();if(gamePanel!=null)LayoutGame();
            if(modal!=null)foreach(Transform child in modal)if(child is RectTransform rt&&rt!=modalTooltip)CenterModal(rt,rt.sizeDelta.y);
        }
        void UpdateResponsiveLayout()
        {if((CanvasSize-previousCanvasSize).sqrMagnitude>.5f)ApplyPreferences();}
        void CenterModal(RectTransform box,float height)
        {
            var size=CanvasSize;float fit=Mathf.Min(1,(size.x-40)/870,(size.y-35)/height);
            box.anchorMin=box.anchorMax=box.pivot=new Vector2(.5f,.5f);box.anchoredPosition=Vector2.zero;box.sizeDelta=new Vector2(870,height);box.localScale=Vector3.one*fit;
        }
        void CreateActionViewport(Transform bottom)
        {
            commandFrame=Panel(bottom,"Command tray",new Rect(333,0,325,176),Color.clear);

            actionViewport=Rect(commandFrame,"Context action viewport",new Rect(7,12,307,151));
            commandOverflow=Label(commandFrame,"▾",new Rect(313,147,12,18),12,gold);commandOverflow.gameObject.SetActive(false);
            actionViewport.gameObject.AddComponent<RectMask2D>();
            actionScroll=actionViewport.gameObject.AddComponent<ScrollRect>();actionScroll.horizontal=false;actionScroll.vertical=true;
            actionScroll.movementType=ScrollRect.MovementType.Clamped;actionScroll.scrollSensitivity=30;actionScroll.viewport=actionViewport;
            actionPanel=Rect(actionViewport,"Context actions",new Rect(0,0,307,151));actionScroll.content=(RectTransform)actionPanel;
        }
        void ResizeActionContent(int count)
        {
            // Only content changes should resize the mask. Per-frame layout can
            // interrupt a scroll gesture or undo an accessibility adjustment.
            int rows=Mathf.Max(1,Mathf.CeilToInt(count/(float)ActionColumns));
            float width=(Mathf.Clamp(count,1,ActionColumns)-1)*CommandPitch+CommandSize;
            float height=(rows-1)*CommandPitch+CommandSize;
            Position(actionViewport,7,12,width,Mathf.Min(rows-1,2)*CommandPitch+CommandSize);
            if(actionPanel is RectTransform rt)rt.sizeDelta=new Vector2(width,height);
            if(commandOverflow!=null)commandOverflow.gameObject.SetActive(rows>3);
        }
        static void Position(RectTransform rt,float x,float y,float width,float height)
        {rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(width,height);}
        void LayoutGame()
        {
            var size=CanvasSize;float width=size.x;
            LayoutBattleEconomy(width);
            LayoutProductionOverview(width);
            var bottom=(RectTransform)gamePanel.Find("Orders and economy");bottom.anchorMin=Vector2.zero;bottom.anchorMax=new Vector2(1,0);bottom.pivot=Vector2.zero;bottom.anchoredPosition=new Vector2(10,10);bottom.sizeDelta=new Vector2(-20,208);
            LayoutFieldChart(size);
            LayoutCompactSelection(width);
            Position(commandFrame,333,0,325,176);ResizeActionContent(commandCount);
            LayoutCaptionRail(width);
            var cameraHelp=gamePanel.Find("Camera help").GetComponent<Text>();
            cameraHelp.gameObject.SetActive(false);
            LayoutBattleTooltip(width);
            LayoutReplayHud(width);
            if(guideLabel!=null&&portClock==null)
            {
                float guideWidth=Mathf.Min(710,width*.57f);((RectTransform)guideLabel.transform.parent).sizeDelta=new Vector2(guideWidth,116);guideLabel.rectTransform.sizeDelta=new Vector2(guideWidth-25,96);
            }
            LayoutBattleConsole(width);

        }
        RectTransform fieldFeedback;
        void LayoutBattleConsole(float width)
        {
            if(battleSelectionConsole==null)return;
            var selected=game.Controls.FirstSelected;
            bool visible=selected!=null;
            // Short inspection and research palettes need only their occupied columns.
            int columns=Mathf.Clamp(commandCount,1,ActionColumns);
            float panelWidth=658-(ActionColumns-columns)*CommandPitch;
            // Grow the queue above the console. A second click at the same point
            // must keep training the same unit after the first job is enqueued.
            int jobs=visible&&selected.owner==game.LocalPlayerSlot&&selected.def.id!=World.Torp?Mathf.Min(6,selected.queue.Count):0;
            queueStrip.gameObject.SetActive(jobs>0);
            if(jobs>0)Position(queueStrip,0,-42,11+50*jobs,40);
            bool tray=selectionRoster.gameObject.activeSelf&&!InlineGroups;
            float height=!visible?0:tray||commandCount>2*ActionColumns?180:128;
            Position(battleSelectionConsole,width-20-panelWidth,208-height,panelWidth,height);
            commandFrame.gameObject.SetActive(visible);
            battleSelectionConsole.gameObject.SetActive(visible);
            if(attackLamp!=null)attackLamp.SetActive(game.Controls.AttackMode);
            if(patrolLamp!=null)patrolLamp.SetActive(game.Controls.PatrolMode);
            bool feedback=!string.IsNullOrEmpty(notice.text)&&!game.QuietNotice;
            fieldFeedback.gameObject.SetActive(contextLineVisible||feedback);
            if(fieldFeedback.gameObject.activeSelf)
            {
                var line=feedback?notice:orders;
                float span=Mathf.Clamp(Mathf.Ceil(line.preferredWidth)+30,136,658);
                Position(line.rectTransform,14,1,span-28,34);
                Position(fieldFeedback,width-20-span,208-height-40-(jobs>0?42:0),span,36);
            }
        }

        void LayoutMenu()
        {
            if(game.ScenarioEditorOpen&&menuPanel.name=="Scenario workshop"){LayoutScenarioEditor069();return;}
            if(menuPanel.Find("Main menu composition") is not RectTransform composition)return;
            var size=CanvasSize;
            float fit=Mathf.Max(.1f,Mathf.Min(1.1f,(size.x-48)/MenuDesignWidth,(size.y-40)/MenuDesignHeight));
            composition.localScale=Vector3.one*fit;
            LayoutMenuTitles(composition);
            var painting=menuPanel.Find("Painted frontier map")?.GetComponent<RawImage>();
            if(painting!=null && painting.texture!=null)
            {
                float ratio=size.x*painting.texture.height/(size.y*painting.texture.width);
                painting.uvRect=ratio>1 ? new Rect(0,(1-1/ratio)*.88f,1,1/ratio)
                    : new Rect((1-ratio)*.84f,0,ratio,1);
            }
        }
    }
}
