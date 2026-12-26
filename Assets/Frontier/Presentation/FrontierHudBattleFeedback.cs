using UnityEngine;
using UnityEngine.UI;
using System.Linq;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private RectTransform battleTooltip;
        private string displayedBattleHelp;
        private RectTransform modalTooltip;
        private Text modalTooltipText;

        // Accessibility captions stay in one quiet rail above the HUD.
        private static string BattleAudioCaptions(string text)
        {
            var lines=text.Split('\n');
            return string.Join(" · ",System.Array.FindAll(lines,line=>!line.StartsWith("[Hint] ",System.StringComparison.Ordinal)).Distinct())
                .Replace("[","").Replace("]","");
        }

        private void BuildBattleTooltip()
        {
            // The map exists now. Extend its bezel out over the old four-pixel rim
            // without scaling, masking or intercepting the interactive map.
            var bezel=Rect(minimapRect,"Chart bezel",new Rect(-4,-4,minimapRect.sizeDelta.x+8,minimapRect.sizeDelta.y+8));
            Gilt(bezel);
            battleTooltip=Panel(gamePanel,"Tooltips",new Rect(1130,220,450,85),BattleEnamel,true);
            battleTooltip.GetComponent<Image>().raycastTarget=false;
            Gilt(battleTooltip,true);
            help=Label(battleTooltip,"",new Rect(14,11,422,63),15,ink);
            help.font=cjkFont??font;
            help.verticalOverflow=VerticalWrapMode.Truncate;
            displayedBattleHelp=null;
            battleTooltip.gameObject.SetActive(false);
        }

        private void LayoutBattleTooltip(float width)
        {
            if(battleTooltip==null)return;
            float boxWidth=Mathf.Min(450,width-40);
            float height=Mathf.Clamp(help.preferredHeight+24,60,240);
            battleTooltip.anchoredPosition=new Vector2(width-boxWidth-20,220);
            battleTooltip.sizeDelta=new Vector2(boxWidth,height);
            Position(help.rectTransform,14,11,boxWidth-28,height-22);
        }

        private void RefreshBattleFeedback()
        {
            RefreshModalTooltip();
            if(notice!=null)
                notice.enabled=!string.IsNullOrEmpty(notice.text)&&!game.QuietNotice;
            if(orders!=null)orders.enabled=contextLineVisible&&!notice.enabled;
            LayoutBattleConsole(CanvasSize.x);
            if(captionRail!=null)captionRail.gameObject.SetActive(!string.IsNullOrEmpty(captionLabel.text)&&!ModalVisible);
            if(battleTooltip==null)return;
            if(displayedBattleHelp!=Help)
            {
                displayedBattleHelp=Help;
                help.text=EmphasizeTooltipTitle(Help);
                LayoutBattleTooltip(CanvasSize.x);
            }
            battleTooltip.gameObject.SetActive(!string.IsNullOrEmpty(Help)&&!ModalVisible);
            if(battleTooltip.gameObject.activeSelf)battleTooltip.SetAsLastSibling();
        }

        private void LayoutCaptionRail(float width)
        {
            if(captionRail==null)return;
            float railWidth=Mathf.Clamp(width-900,280,520);
            captionLabel.rectTransform.sizeDelta=new Vector2(railWidth-24,70);
            float height=Mathf.Clamp(captionLabel.preferredHeight+14,30,68);
            captionRail.anchorMin=captionRail.anchorMax=captionRail.pivot=Vector2.zero;
            captionRail.anchoredPosition=new Vector2((width-railWidth)*.5f,224);
            captionRail.sizeDelta=new Vector2(railWidth,height);
            Position(captionLabel.rectTransform,12,7,railWidth-24,height-14);
        }

        private void RefreshModalTooltip()
        {
            if(RefreshHomeCityCardDetails())
            {if(modalTooltip!=null)modalTooltip.gameObject.SetActive(false);return;}
            bool visible=ModalVisible&&!string.IsNullOrEmpty(Help);
            if(!visible){if(modalTooltip!=null)modalTooltip.gameObject.SetActive(false);return;}
            if(modalTooltip==null||modalTooltip.parent!=modal)
            {
                // A passive overlay cannot change any interactive hit target.
                // Preserve pending layout state so hovering does not delay a click.
                bool layoutWasDirty=uiLayoutDirty;int layoutFrame=uiLayoutFrame;
                modalTooltip=Panel(modal,"Card tooltip",new Rect(0,0,420,100),BattleEnamel,true);
                modalTooltip.GetComponent<Image>().raycastTarget=false;
                Gilt(modalTooltip,true);
                modalTooltipText=Label(modalTooltip,"",new Rect(14,11,392,78),15,ink);
                modalTooltipText.font=cjkFont??font;modalTooltipText.raycastTarget=false;
                modalTooltipText.verticalOverflow=VerticalWrapMode.Truncate;
                uiLayoutDirty=layoutWasDirty;uiLayoutFrame=layoutFrame;
            }
            modalTooltipText.text=EmphasizeTooltipTitle(Help);
            var size=CanvasSize;float width=Mathf.Min(420,size.x-24);
            modalTooltipText.rectTransform.sizeDelta=new Vector2(width-28,300);
            float height=Mathf.Clamp(modalTooltipText.preferredHeight+24,60,Mathf.Min(360,size.y-24));
            var pointer=UnityEngine.InputSystem.Mouse.current?.position.ReadValue()??new Vector2(Screen.width*.5f,Screen.height*.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root,pointer,null,out var point);
            point-=((RectTransform)root).rect.min;
            float x=point.x+18,y=point.y+22;
            if(x+width>size.x-12)x=point.x-width-18;
            if(y+height>size.y-12)y=point.y-height-22;
            modalTooltip.anchoredPosition=new Vector2(Mathf.Clamp(x,12,size.x-width-12),Mathf.Clamp(y,12,size.y-height-12));
            modalTooltip.sizeDelta=new Vector2(width,height);
            Position(modalTooltipText.rectTransform,14,11,width-28,height-22);
            modalTooltip.gameObject.SetActive(true);modalTooltip.SetAsLastSibling();
        }

        private static string EmphasizeTooltipTitle(string text)
        {
            int newline=text.IndexOf('\n');
            if(newline<=0||newline>80)return text;
            return "<b><color=#EAC685>"+text.Substring(0,newline)+"</color></b>"+text.Substring(newline);
        }
    }
}
