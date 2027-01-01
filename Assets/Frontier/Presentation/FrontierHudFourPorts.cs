using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        Text portClock,portInstruction;
        int lastPortSecond;

        void AddPortsOrders()
        {
            var strip=Panel(gamePanel,"Route orders",new Rect(19,191,462,124),new Color(.038f,.065f,.095f,.84f));
            strip.GetComponent<Image>().raycastTarget=false;
            MenuLine(strip,new Rect(0,0,2,123),MenuBrass);
            MenuLozenge(strip,17,18,6,MenuBrass);
            guideLabel=Label(strip,"",new Rect(31,2,339,31),18,MenuBrass);
            guideLabel.alignment=TextAnchor.MiddleLeft;
            portClock=Label(strip,"",new Rect(378,2,70,31),17,MenuText,false);
            portClock.alignment=TextAnchor.MiddleRight;
            portInstruction=Label(strip,"",new Rect(15,34,432,46),16,MenuText);
            portInstruction.alignment=TextAnchor.UpperLeft;
            portInstruction.verticalOverflow=VerticalWrapMode.Truncate;
            portInstruction.resizeTextForBestFit=true;
            portInstruction.resizeTextMinSize=13;
            portInstruction.resizeTextMaxSize=16;
            void Link(int column,string label,System.Action action)
            {
                var rect=new Rect(3+column*153,85,150,38);
                var button=Button(strip,label,rect,action);
                DressCommand(button,rect);
                button.GetComponentInChildren<FrontierInterfaceText>().alignment=TextAnchor.MiddleCenter;
            }
            Link(0,"SELECT PARTY",SelectPortsParty);
            Link(1,"FIND OBJECTIVE",()=>game.Controls.Focus(game.Guided.ObjectivePoint));
            Link(2,"MISSION BRIEFING",ShowGuidedBriefing);
            lastPortSecond=-1;
            RefreshPortsOrders(game.Guided);
        }

        void SelectPortsParty()
        {
            if(game.Guided==null)return;
            bool any=false;
            foreach(int id in game.Guided.SuggestedActors)
            {
                var actor=game.World.Get(id);
                if(actor==null||!actor.Alive||actor.owner!=0||actor.garrisonedIn!=0||!game.World.IsVisible(0,actor))continue;
                if(!any)game.Controls.CancelTargetMode();
                game.Controls.Select(actor,any);
                if(!any)game.Controls.Focus(actor.position);
                any=true;
            }
            if(!any)game.Controls.Focus(game.Guided.ObjectivePoint);
        }

        void RefreshPortsOrders(GuidedPlaySession s)
        {
            int seconds=Mathf.Max(0,Mathf.CeilToInt(s.Definition.TimeLimit-s.World.Time));
            if(lastPortSecond!=seconds)
            {
                lastPortSecond=seconds;
                portClock.text=$"{seconds/60:00}:{seconds%60:00}";
                portClock.color=seconds<=60?new Color(1f,.63f,.37f):MenuText;
            }
            if(guideRevision==s.Revision)return;
            guideRevision=s.Revision;
            for(int i=0;i<s.Checklist.Count;i++)
            {
                var task=s.Checklist[i];
                if(!task.Current)continue;
                string count=task.Required>1?$"    {task.Progress:0}/{task.Required:0}":"";
                guideLabel.text=$"{i+1}/{s.Checklist.Count}    {FrontierLocale.Translate(interfaceLanguage,s.Stage.Title)}{count}";
                portInstruction.text=s.Stage.Instruction;
                return;
            }
            guideLabel.text=s.Definition.Title;
            portInstruction.text=s.Reason;
        }
    }
}
