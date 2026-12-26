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
        float ActionWidth=>actionViewport!=null?actionViewport.sizeDelta.x:807;
        int ActionColumns=>Mathf.Clamp(Mathf.FloorToInt((ActionWidth+5)/CommandPitch),2,6);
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
            commandFrame=Panel(bottom,"Command tray",new Rect(342,0,316,164),Color.clear);

            actionViewport=Rect(commandFrame,"Context action viewport",new Rect(10,10,295,145));
            commandOverflow=Label(commandFrame,"▾",new Rect(300,141,14,18),12,gold);commandOverflow.gameObject.SetActive(false);
            actionViewport.gameObject.AddComponent<RectMask2D>();
            actionScroll=actionViewport.gameObject.AddComponent<ScrollRect>();actionScroll.horizontal=false;actionScroll.vertical=true;
            actionScroll.movementType=ScrollRect.MovementType.Clamped;actionScroll.scrollSensitivity=30;actionScroll.viewport=actionViewport;
            actionPanel=Rect(actionViewport,"Context actions",new Rect(0,0,295,145));actionScroll.content=(RectTransform)actionPanel;
        }
        void ResizeActionContent(int count)
        {
            float height=Mathf.Ceil(count/(float)ActionColumns)*CommandPitch-5;
            if(actionPanel is RectTransform rt)rt.sizeDelta=new Vector2(ActionWidth,Mathf.Max(actionViewport.rect.height,height));
            if(commandOverflow!=null)commandOverflow.gameObject.SetActive(height>actionViewport.rect.height);
        }
        static void Position(RectTransform rt,float x,float y,float width,float height)
        {rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(width,height);}
        void LayoutGame()
        {
            var size=CanvasSize;float width=size.x;
            LayoutBattleEconomy(width);
            LayoutProductionOverview(width);
            var bottom=(RectTransform)gamePanel.Find("Orders and economy");bottom.anchorMin=Vector2.zero;bottom.anchorMax=new Vector2(1,0);bottom.pivot=Vector2.zero;bottom.anchoredPosition=new Vector2(10,10);bottom.sizeDelta=new Vector2(-20,208);
            LayoutCompactSelection(width);
            Position(commandFrame,342,0,316,164);Position(actionViewport,10,10,295,145);ResizeActionContent(actionPanel.GetComponentsInChildren<Button>().Length);
            LayoutCaptionRail(width);
            var cameraHelp=gamePanel.Find("Camera help").GetComponent<Text>();
            cameraHelp.gameObject.SetActive(false);
            LayoutBattleTooltip(width);
            LayoutReplayHud(width);
            if(guideLabel!=null)
            {
                float guideWidth=Mathf.Min(710,width*.57f);((RectTransform)guideLabel.transform.parent).sizeDelta=new Vector2(guideWidth,116);guideLabel.rectTransform.sizeDelta=new Vector2(guideWidth-25,96);
            }
            LayoutBattleConsole(width);

        }
        void LayoutBattleConsole(float width)
        {
            if(battleSelectionConsole==null)return;
            bool selected=game.Controls.FirstSelected!=null;
            float fit=Mathf.Min(1,Mathf.Max(320,width-420)/658);
            float height=selected?200:32;
            battleSelectionConsole.localScale=Vector3.one*fit;
            Position(battleSelectionConsole,width-20-658*fit,208-height*fit,658,height);
            commandFrame.gameObject.SetActive(selected);
            Position(orders.rectTransform,12,selected?166:2,634,32);
            Position(notice.rectTransform,12,selected?166:2,634,32);
            bool feedback=!string.IsNullOrEmpty(notice.text)&&!game.QuietNotice;
            battleSelectionConsole.gameObject.SetActive(selected||contextLineVisible||feedback);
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
