using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        const float ChartSide=254,LedgerWidth=188;
        RectTransform fieldLedger,fieldCrest;
        Text chartZoom,fieldNation;
        FrontierHover chartZoomHint;
        bool chartExpanded;
        int fieldObserver;

        RectTransform BuildFieldChart(RectTransform bottom)
        {
            chartExpanded=false;
            tacticalConsole=Panel(bottom,"Tactical console",new Rect(0,0,ChartSide,ChartSide),BattleEnamel);
            BindCover(tacticalConsole,true);
            minimapRect=Rect(tacticalConsole,"Interactive minimap",new Rect(10,10,ChartSide-20,ChartSide-20));
            minimapRect.gameObject.AddComponent<RawImage>().texture=game.View.Minimap;
            // Keep the frame outside the entire playable square, including all four corners.
            Gilt(Rect(tacticalConsole,"Chart bezel",new Rect(6,6,ChartSide-12,ChartSide-12)));
            fieldLedger=Panel(bottom,"Field ledger",new Rect(ChartSide,0,LedgerWidth,ChartSide-12),BattleEnamel);
            BindCover(fieldLedger,true);
            fieldCrest=Rect(fieldLedger,"Field colours",new Rect(10,6,36,36));
            fieldNation=Label(fieldLedger,"",new Rect(51,9,88,29),16,EconomyGold);
            fieldNation.alignment=TextAnchor.MiddleLeft;
            fieldNation.resizeTextForBestFit=true;
            fieldNation.resizeTextMinSize=10;fieldNation.resizeTextMaxSize=16;
            fieldNation.fontStyle=FontStyle.Bold;
            fieldObserver=-1;
            RefreshFieldColours();
            var zoom=Button(fieldLedger,"+",new Rect(143,8,33,32),ToggleChart);
            zoom.name="Chart scale";
            zoom.targetGraphic=zoom.GetComponent<Image>();
            zoom.image.color=new Color(.18f,.26f,.29f);
            Gilt((RectTransform)zoom.transform);
            chartZoomHint=zoom.GetComponent<FrontierHover>();
            chartZoom=zoom.GetComponentInChildren<Text>(true);
            Position(chartZoom.rectTransform,0,-2,33,33);
            chartZoom.color=EconomyGold;chartZoom.fontSize=25;chartZoom.fontStyle=FontStyle.Bold;chartZoom.alignment=TextAnchor.MiddleCenter;
            MenuLine(fieldLedger,new Rect(12,45,164,1),MenuStroke);
            DockBattleEconomy(fieldLedger);
            return minimapRect;
        }

        void RefreshFieldColours()
        {
            if(fieldObserver==game.ObserverPlayer)return;
            fieldObserver=game.ObserverPlayer;
            string civ=game.World.Players[fieldObserver].civilization;
            fieldNation.text=game.Rules.Civ(civ)?.name??civ;
            ClearChildren(fieldCrest);
            Insignia(fieldCrest,new Rect(0,0,36,36),civ);
        }

        void ToggleChart()
        {
            chartExpanded=!chartExpanded;
            MarkUiLayoutDirty();
            LayoutFieldChart(CanvasSize);
        }

        void LayoutFieldChart(Vector2 size)
        {
            // The minimap remains a single hit target. Scale its parent so raid markers,
            // world picking, drag and camera bounds always use the same transform.
            float side=chartExpanded?Mathf.Min(392,Mathf.Floor(size.y*.53f)):ChartSide;
            side=Mathf.Min(side,size.x-20-658-LedgerWidth-16);
            tacticalConsole.localScale=Vector3.one*(side/ChartSide);
            Position(tacticalConsole,0,208-side,ChartSide,ChartSide);
            Position(fieldLedger,side+2,208-242,LedgerWidth,242);
            ((RectTransform)raidAlertButton090.transform).anchoredPosition=new Vector2(16,side+16);
            chartZoom.text=chartExpanded?"−":"+";
            bool cn=interfaceLanguage==FrontierLocale.SimplifiedChinese;
            chartZoomHint.SetMessage(chartExpanded?(cn?"收起小地图":"Reduce minimap"):(cn?"放大小地图":"Enlarge minimap"));
        }
    }
}
