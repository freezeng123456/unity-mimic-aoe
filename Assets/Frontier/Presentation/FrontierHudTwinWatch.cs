using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        void ShowTwinWatch(bool fromLan)
        {
            void Back(){if(fromLan)ShowLanOptions();else ShowGuidedLibrary(true);}
            var box=Modal("TWIN WATCH",478,Back);
            var art=Rect(box,"The crossing",new Rect(29,80,258,258)).gameObject.AddComponent<RawImage>();
            CivilizationArt.Paint(art,null,"twin_watch");art.raycastTarget=false;Gilt(art.rectTransform);
            Insignia(box,new Rect(77,275,83,83),"coast");
            Insignia(box,new Rect(159,275,83,83),"france");
            Label(box,"COOPERATIVE DEFENSE",new Rect(314,82,510,35),22,gold);
            var brief=Label(box,"Keep both towns for 6 minutes or destroy both enemy towns.\nFour waves cross the river. Losing either original town ends the defense.\nKeep 3 allied units on a clear bridge for 20 seconds. Use Hold to prevent pursuit. Each ally gets 400 wood at the south bridge or 350 coin at the north.",
                new Rect(314,127,516,193),18,ink);
            brief.resizeTextForBestFit=true;brief.resizeTextMinSize=14;brief.resizeTextMaxSize=18;
            brief.verticalOverflow=VerticalWrapMode.Truncate;
            var address=Label(box,"Your partner joins through LAN using your address and port.",new Rect(314,318,515,51),15,muted);
            address.resizeTextForBestFit=true;address.resizeTextMinSize=12;address.resizeTextMaxSize=15;
            Button(box,"PLAY WITH AI",new Rect(25,392,273,58),()=>game.StartTwinWatch(false));
            Button(box,"HOST THIS BATTLE",new Rect(310,392,316,58),()=>
            {
                if(int.TryParse(lanPortText,out int value)&&value>0&&value<=65535)game.StartTwinWatch(true,value);
                else {ShowLanOptions();game.Notify("Choose a port between 1 and 65535");}
            });
            Button(box,"BACK",new Rect(638,392,202,58),Back);
        }

        string TwinWatchSummary(World w,ScenarioObjectiveState[] states)
        {
            bool cn=interfaceLanguage==FrontierLocale.SimplifiedChinese;
            int left=Mathf.Max(0,Mathf.CeilToInt(TwinWatch.Duration-w.Time));
            int next=TwinWatch.NextWave(w.Time);
            string watch=cn?"双烽守渡":"Twin Watch";
            if(w.IsMatchEnded)return watch+"  ·  "+(w.IsPlayerWinner(0)?cn?"防守成功":"Held":cn?"城镇失守":"Overrun");
            string bridge(int index)=>states[index].status=="completed"?(cn?"已送达":"Supplied"):$"{(int)states[index].progress}/20s";
            string warning=next>0?(cn?"下波进攻 ":"Next wave ")+Mathf.CeilToInt(next-w.Time)+"s":(cn?"最后一波":"Final wave");
            return $"{watch}  ·  {left/60}:{left%60:00}  ·  {warning}\n"+
                (cn?"南桥  木材 +400":"South  +400 wood")+"  "+bridge(1)+"    ·    "+
                (cn?"北桥  钱币 +350":"North  +350 coin")+"  "+bridge(2);
        }
    }
}
