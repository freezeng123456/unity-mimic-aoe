using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        static readonly string[] MetricNames={"ARMED UNITS","WORKERS","EARNED RESOURCES","POPULATION","SHIPMENTS","KILLS"};
        static readonly string[] MetricHints={
            "Living armed troops and warships, including garrisons.",
            "Living workers, including those in shelters.",
            "Gathered, passive and trade income. Excludes starting stock and shipments.",
            "Population in use. Excludes queued units.",
            "Shipments sent from the home city.",
            "Enemy kills credited to this player."
        };
        static string BattleTime(float time)
        {
            int s=Mathf.RoundToInt(time);
            return (s/60).ToString("00")+":"+(s%60).ToString("00");
        }

        void CloseBattleResult()
        {
            if(game.IsWatching){ResultVisible=false;CloseModal();}
            else if(game.IsLan)game.LeaveLan();
            else game.ReturnToMenu();
        }
        public void ShowResult()
        {
            var w=game.World;
            if(w?.IsMatchEnded!=true)return;
            ResultVisible=true;
            var samples=w.BattleHistory();
            int seats=w.Players.Length;
            float header=152+seats*38,footer=header+368;
            string verdict=game.IsWatching?"BATTLE RECORD":w.Winner==-2?"DRAW":w.IsPlayerWinner(game.LocalPlayerSlot)?"VICTORY":"DEFEAT";
            var box=Modal(verdict,footer+82,CloseBattleResult);
            string reason=w.MapObjective.mode!="elimination"&&w.MapObjective.reason!=""?w.MapObjective.reason:"Elimination or resignation";
            if(w.HasScenario&&!string.IsNullOrEmpty(w.ScenarioState?.reason))reason=w.ScenarioState.reason;

            Text Caption(string title,float x,float y,float width,int size,Color shade,TextAnchor anchor=TextAnchor.MiddleCenter)
            {
                var label=Label(box,title,new Rect(x,y,width,29),size,shade);
                label.alignment=anchor;label.resizeTextForBestFit=true;
                label.resizeTextMinSize=12;label.resizeTextMaxSize=size;
                label.verticalOverflow=VerticalWrapMode.Truncate;
                return label;
            }
            Caption(reason+" · "+BattleTime(w.Time),38,75,789,18,muted,TextAnchor.MiddleLeft);
            Caption("PLAYER / TEAM",48,111,270,15,gold,TextAnchor.MiddleLeft);
            Caption("AGE",322,111,66,15,gold);
            Caption("KILLS / LOSSES",395,111,147,15,gold);
            Caption("SHIPMENTS",548,111,115,15,gold);
            var metricLabel=Caption(MetricNames[0],665,111,166,15,gold);
            var rows=new Text[seats,4];
            for(int i=0;i<seats;i++)
            {
                var p=w.Players[i];float y=144+i*38;
                var tone=BattleHistoryGraph.Seat(i);
                PassiveEconomyPanel(box,"Player pennant",new Rect(37,y+3,4,23),tone);
                string name="P"+(i+1)+" / "+(p.team+1)+" · "+game.Rules.Civ(p.civilization).name;
                Caption(name+(p.resigned?" · RESIGNED":p.eliminated?" · ELIMINATED":""),
                    49,y,261,17,tone,TextAnchor.MiddleLeft);
                rows[i,0]=Caption("",322,y,66,18,ink);
                rows[i,1]=Caption("",395,y,147,18,ink);
                rows[i,2]=Caption("",548,y,115,18,ink);
                rows[i,3]=Caption("",665,y,166,19,tone);
            }

            var graphFrame=PassiveEconomyPanel(box,"Battle lines",new Rect(29,header+49,812,231),new Color(.018f,.044f,.057f,.84f));
            Gilt(graphFrame,true);
            var graph=Rect(box,"Battle history",new Rect(103,header+70,702,171)).gameObject.AddComponent<BattleHistoryGraph>();
            var yTicks=new Text[5];
            for(int t=0;t<=4;t++)
            {
                yTicks[t]=Caption("",34,header+226.5f-t*42.75f,58,14,muted,TextAnchor.MiddleRight);
                if(w.Time>=4||t==0)
                    Caption(BattleTime(w.Time*t/4),72+t*175.5f,header+245,62,14,muted);
            }
            var clock=Caption("",35,header+286,85,20,gold,TextAnchor.MiddleLeft);
            Caption("Drag to inspect. Gold marks an age advance.",124,header+286,439,16,muted,TextAnchor.MiddleLeft);
            var hint=Caption("",35,header+318,796,16,muted,TextAnchor.MiddleLeft);
            Button review=null;
            if(game.CanReviewBattleAt(w.Time))
                review=Button(box,"REVIEW FROM 10s EARLIER",new Rect(570,header+285,268,39),()=>
                {
                    game.ReviewBattleAt(samples[graph.Cursor].time);
                    if(game.IsWatching){ResultVisible=false;CloseModal();}
                });
            BattleMetric metric=BattleMetric.Army;
            graph.SetData(samples,seats,index=>
            {
                clock.text=BattleTime(samples[index].time);
                if(review!=null)review.interactable=game.CanReviewBattleAt(samples[index].time);
                for(int i=0;i<seats;i++)
                {
                    var row=samples[index+i];
                    rows[i,0].text=row.age.ToString();
                    rows[i,1].text=row.kills+" / "+row.losses;
                    rows[i,2].text=row.shipments.ToString();
                    rows[i,3].text=BattleHistoryGraph.Value(row,metric).ToString();
                }
            });
            var buttons=new Button[MetricNames.Length];
            void SetColumn(int column)
            {
                metric=(BattleMetric)column;
                graph.Show(metric);
                metricLabel.text=MetricNames[column];hint.text=MetricHints[column];
                for(int t=0;t<5;t++)yTicks[t].text=(graph.Ceiling*t/4).ToString();
                for(int i=0;i<buttons.Length;i++)
                {
                    buttons[i].GetComponent<Image>().color=i==column?new Color(.54f,.28f,.11f,.95f):new Color(.09f,.15f,.19f,.56f);
                    buttons[i].GetComponentInChildren<Text>().color=i==column?gold:ink;
                }
            }
            for(int i=0;i<MetricNames.Length;i++)
            {
                int index=i;
                var tab=Button(box,MetricNames[i],new Rect(29+i*136,header,132,40),()=>SetColumn(index));
                var title=tab.GetComponentInChildren<Text>();
                title.alignment=TextAnchor.MiddleCenter;title.resizeTextForBestFit=true;
                title.resizeTextMinSize=10;title.resizeTextMaxSize=15;
                title.verticalOverflow=VerticalWrapMode.Truncate;
                buttons[i]=tab;
            }
            SetColumn(0);
            if(game.IsLan)Button(box,"LEAVE MATCH",new Rect(29,footer,812,54),CloseBattleResult);
            else
            {
                Button(box,game.IsWatching?"BACK TO VIEW":"PLAY AGAIN",new Rect(29,footer,398,54),
                    ()=>{if(game.IsWatching)CloseBattleResult();else game.StartMatch();});
                Button(box,game.IsScenarioPlaytest?"RETURN TO EDITOR":"MAIN MENU",new Rect(441,footer,400,54),()=>game.ReturnToMenu());
            }
        }
    }
}
