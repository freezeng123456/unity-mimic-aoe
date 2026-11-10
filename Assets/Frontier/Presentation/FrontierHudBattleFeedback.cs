using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private RectTransform battleTooltip;
        private string displayedBattleHelp;

        // Command confirmations already appear in the event toast. Audio captions stay visible.
        private static string BattleAudioCaptions(string text)
        {
            var lines=text.Split('\n');
            return string.Join("\n",System.Array.FindAll(lines,line=>!line.StartsWith("[Hint] ",System.StringComparison.Ordinal)));
        }

        private void BuildBattleTooltip()
        {
            battleTooltip=Panel(gamePanel,"Tooltips",new Rect(1130,220,450,85),new Color(.075f,.067f,.048f,.97f),true);
            battleTooltip.GetComponent<Image>().raycastTarget=false;
            var outline=battleTooltip.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color(.52f,.43f,.25f,.8f);outline.effectDistance=new Vector2(1,-1);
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
            if(notice!=null)
                notice.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(notice.text));
            if(battleTooltip==null)return;
            if(displayedBattleHelp!=Help)
            {
                displayedBattleHelp=Help;
                help.text=Help;
                LayoutBattleTooltip(CanvasSize.x);
            }
            battleTooltip.gameObject.SetActive(!string.IsNullOrEmpty(Help)&&!ModalVisible);
            if(battleTooltip.gameObject.activeSelf)battleTooltip.SetAsLastSibling();
        }
    }
}
