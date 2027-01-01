using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        Text guideLabel,captionLabel,briefingChecklist;
        Button briefingOptional;
        float nextGuideRefresh;
        int guideRevision=-1,captionRevision=-1;
        void MissionPainting(Transform parent,Rect bounds,GuidedPlayDefinition mission)
        {
            if(FourPortsCampaign.Contains(mission.Id)||mission.Id is "campaign_supply" or "campaign_bridge" or "campaign_estuary")
            {
                var art=Rect(parent,"Chapter painting",bounds).gameObject.AddComponent<RawImage>();
                art.raycastTarget=false;
                if(CivilizationArt.Paint(art,null,mission.Id)){Gilt(art.rectTransform,true);return;}
                Destroy(art.gameObject);
            }
            Chronicle(parent,bounds,MissionIllustration(mission));
        }

        static int MissionIllustration(GuidedPlayDefinition mission)
        {
            switch(mission.Id)
            {
                case FourPortsCampaign.Sound: case "campaign_estuary": case RiverContent070.Convoy: case RiverContent070.Retreat:
                case "lesson_shipments": case "lesson_transport": case ClassicCivilizationTactics084.Dutch: return 0;
                case FourPortsCampaign.Pelts: case "campaign_supply": case "lesson_economy": case "lesson_allies":
                case ClassicCivilizationRoutes084.Dutch: case ClassicCivilizationTactics084.British: return 2;
                case FourPortsCampaign.Bridge: case RiverContent070.Scout: case HistoricalMonongahela119.Id: case "lesson_selection":
                case "lesson_targeting": case ClassicCivilizationRoutes084.French: case ClassicCivilizationTactics084.French: return 3;
                default:return 1;
            }
        }

        void MissionEntry(Transform box,int row,GuidedPlayDefinition mission,string key,bool unlocked=true)
        {
            // Preserve the original input identifier independently of the two visible lines.
            var entry=Button(box,key,new Rect(25,144+row*120,815,108),()=>game.StartGuided(mission.Id),mission.StartingSetupDescription,unlocked);
            var heading=entry.GetComponentInChildren<FrontierInterfaceText>();
            int split=key.IndexOf('\n');
            heading.text=key.Substring(0,split);
            Position(heading.rectTransform,118,9,682,36);
            heading.fontSize=22;heading.alignment=TextAnchor.MiddleLeft;
            heading.color=unlocked?gold:MenuSoftText;
            MissionPainting(entry.transform,new Rect(10,9,90,90),mission);
            var body=Label(entry.transform,key.Substring(split+1),new Rect(118,45,678,55),17,unlocked?MenuText:MenuSoftText);
            body.resizeTextForBestFit=true;body.resizeTextMinSize=14;body.resizeTextMaxSize=17;
            body.verticalOverflow=VerticalWrapMode.Truncate;
        }

        public void ShowClassicCivilizations()
        {
            if(game.IsLan){game.Notify("Leave LAN play before opening civilization practice");return;}
            var box=Modal("CLASSIC CIVILIZATIONS",720);
            Label(box,"四国正常开局发展与基础使用练习\n从时代 I 经营起步，完成付费生产、研究和指定攻击。",new Rect(25,76,820,55),18,muted);
            var routes=new[]{ClassicCivilizationRoutes084.British,ClassicCivilizationRoutes084.Dutch,ClassicCivilizationRoutes084.French,ClassicCivilizationRoutes084.Ottoman};
            var titles=new[]{"英国：庄园与长弓","荷兰：银行与轻骑兵","法国：猎民与胸甲骑兵","奥斯曼：自动招工与禁卫 / Abus 发展"};
            var descriptions=new[]{"庄园招工、长弓付费生产、老兵升级与指定攻击。","钱币村民、银行实际收入、Ruyter 生产升级与指定攻击。","新募猎民采集、胸甲骑兵生产升级与指定攻击。","自动招工、清真寺升级、禁卫军与 Abus 生产及分别指定攻击。"};
            for(int i=0;i<routes.Length;i++)
            {
                var d=GuidedPlayCatalog.Find(routes[i]);bool unlocked=game.Progress.IsUnlocked(d.Id);
                string status=game.Progress.IsCompleted(d.Id)?"[已完成] ":unlocked?"":"[未解锁] ";
                MissionEntry(box,i,d,status+titles[i]+"\n"+descriptions[i],unlocked);
            }
            Button(box,"战术遭遇 / 受控兵力",new Rect(25,648,535,48),ShowClassicTactics084,"独立受控时代与原始兵力，不替代正常发展路线。");
            Button(box,"BACK / 返回主菜单",new Rect(590,648,250,48),()=>{CloseModal();ShowMenu();});
        }
        public void ShowClassicTactics084()
        {
            if(game.IsLan){game.Notify("Leave LAN play before opening tactical encounters");return;}
            var box=Modal("四国战术遭遇 / 受控兵力",720);
            Label(box,"独立原创演习：固定时代、原始部队、两波敌军。\n真实移动与战斗验收；可保存、读档、失败重试。",new Rect(25,76,820,55),18,muted);
            int i=0;foreach(var d in ClassicCivilizationTactics084.Definitions())
            {
                string status=game.Progress.IsCompleted(d.Id)?"[已完成] ":"";
                MissionEntry(box,i++,d,status+d.Title+"\n"+d.Description);
            }
            Button(box,"发展练习 / 正常时代 I 开局",new Rect(25,648,535,48),ShowClassicCivilizations);
            Button(box,"BACK / 返回主菜单",new Rect(590,648,250,48),()=>{CloseModal();ShowMenu();});
        }
        public void ShowGuidedLibrary(bool campaign,int page=0)
            =>ShowGuidedLibrary(campaign?GuidedPlayKind.Campaign:GuidedPlayKind.Lesson,page);

        void ShowGuidedLibrary(GuidedPlayKind kind,int page=0,bool ports=false)
        {
            if(game.IsLan){game.Notify("Leave LAN play before opening guided missions");return;}
            var items=new System.Collections.Generic.List<GuidedPlayDefinition>();
            foreach(var d in GuidedPlayCatalog.Definitions)if(d.Kind==kind&&FourPortsCampaign.Contains(d.Id)==ports)items.Add(d);
            int pages=Mathf.Max(1,Mathf.CeilToInt(items.Count/4f));page=Mathf.Clamp(page,0,pages-1);
            string title,description;
            switch(kind)
            {
                case GuidedPlayKind.Campaign:
                    title=ports?"FOUR PORTS":"CAMPAIGNS & BATTLES";
                    description=ports?"Follow French hunters, British archers, Chinese envoys and Portuguese fishermen. Finish each chapter to unlock the next.":
                        "Choose a river campaign, a siege, or start a separate four-chapter trading expedition.";break;
                case GuidedPlayKind.HistoricalBattle:
                    title="HISTORICAL BATTLES";description="从两场历史交战出发，体验过河撤退和围攻堡垒。两关均可直接进入。";break;
                default:
                    title="GUIDED LESSONS";description="七项操作课程与四国付费发展路线。新路线从真实时代 I 经营起步。";break;
            }
            int rows=Mathf.Clamp(items.Count-page*4,1,4);
            int footer=168+120*rows;
            var box=Modal(title,footer+72);
            Label(box,description,new Rect(25,76,820,55),18,muted);
            for(int i=0;i<4&&page*4+i<items.Count;i++)
            {
                var d=items[page*4+i];bool unlocked=game.Progress.IsUnlocked(d.Id);
                var label=(game.Progress.IsCompleted(d.Id)?"[COMPLETED] ":unlocked?"":"[LOCKED] ")+d.Title+"\n"+d.Description;
                if(!unlocked)label+="\nRequires: "+GuidedPlayCatalog.Find(d.UnlockAfterId)?.Title;
                MissionEntry(box,i,d,label,unlocked);
            }
            bool campaigns=kind==GuidedPlayKind.Campaign&&!ports;
            if(pages>1)
            {
                Button(box,"PREVIOUS",new Rect(25,footer,campaigns?135:200,48),()=>ShowGuidedLibrary(kind,page-1),"",page>0);
                Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(campaigns?170:245,footer,campaigns?145:200,48),()=>ShowGuidedLibrary(kind,page+1),"",page+1<pages);
            }
            if(kind==GuidedPlayKind.Campaign&&ports)
                Button(box,"ALL CAMPAIGNS",new Rect(25,footer,240,48),()=>ShowGuidedLibrary(kind));
            if(campaigns)
            {
                Button(box,"FOUR PORTS",new Rect(325,footer,169,48),()=>ShowGuidedLibrary(kind,0,true));
                Button(box,"TWIN WATCH",new Rect(504,footer,176,48),()=>ShowTwinWatch(false));
            }
            Button(box,"MENU",new Rect(campaigns?690:645,footer,campaigns?150:195,48),()=>{CloseModal();ShowMenu();});
        }
        void AddGuidedHud()
        {
            guideRevision=-1;captionRevision=-1;nextGuideRefresh=0;
            portClock=null;
            if(game.Guided!=null&&FourPortsCampaign.Contains(game.Guided.Definition.Id))AddPortsOrders();
            else if(game.Guided!=null)
            {
                var pane=Panel(gamePanel,"Guided objective",new Rect(18,205,710,116),new Color(.055f,.105f,.115f,.87f));pane.GetComponent<Image>().raycastTarget=false;
                guideLabel=Label(pane,"",new Rect(12,10,685,96),18,gold);guideLabel.font=cjkFont??font;
                Button(gamePanel,"MISSION BRIEFING",new Rect(22,330,240,42),ShowGuidedBriefing);
                Button(gamePanel,"FIND OBJECTIVE",new Rect(274,330,240,42),()=>game.Controls.Focus(game.Guided.ObjectivePoint));
            }
            else guideLabel=null;
            captionRail=Panel(gamePanel,"Sound captions",new Rect(540,224,520,30),new Color(.035f,.029f,.021f,.78f),true);
            captionRail.GetComponent<Image>().raycastTarget=false;
            captionLabel=Label(captionRail,"",new Rect(12,7,496,18),14,ink);
            captionLabel.font=cjkFont??font;captionLabel.raycastTarget=false;
            captionLabel.alignment=TextAnchor.MiddleCenter;
            captionLabel.verticalOverflow=VerticalWrapMode.Truncate;
            captionRail.gameObject.SetActive(false);
        }
        void RefreshProgressionHud()
        {
            if(captionLabel!=null&&captionRevision!=game.Settings.Captions.Revision)
            {captionRevision=game.Settings.Captions.Revision;captionLabel.text=BattleAudioCaptions(game.Settings.Captions.Text);LayoutCaptionRail(CanvasSize.x);}
            if(guideLabel==null||game.Guided==null||Time.unscaledTime<nextGuideRefresh)return;
            nextGuideRefresh=Time.unscaledTime+.25f;var s=game.Guided;
            if(briefingChecklist!=null)
            {
                briefingChecklist.text=GuidedChecklistText(s,out var optionalPoint);
                if(briefingOptional!=null)briefingOptional.interactable=optionalPoint.HasValue;
            }
            if(portClock!=null)
            {
                RefreshPortsOrders(s);
                return;
            }
            if(s.Revision==guideRevision)return;guideRevision=s.Revision;
            var b=new StringBuilder();b.Append(s.Definition.Title).Append(" · ").Append(s.Status).Append('\n');
            if(s.Stage!=null)b.Append(s.Stage.Title).Append(": ").Append(s.Stage.Instruction);
            else b.Append(s.Reason);
            guideLabel.text=b.ToString();
        }
        public void ShowGuidedBriefing()
        {
            var s=game.Guided;if(s==null)return;var box=Modal(s.Definition.Title,720);
            MissionPainting(box,new Rect(29,83,140,140),s.Definition);
            var setup=Label(box,s.StartingSetupDescription,new Rect(190,78,651,151),s.StartingSetupDescription.Length>150?15:17,MenuText);
            setup.alignment=TextAnchor.MiddleLeft;
            Label(box,"Objectives",new Rect(30,237,170,34),21,gold);
            MenuLine(box,new Rect(185,254,655,1),MenuStroke);
            briefingChecklist=Label(box,GuidedChecklistText(s,out var optionalPoint),new Rect(31,273,808,278),s.Checklist.Count>9?15:19,MenuText);
            briefingChecklist.supportRichText=false;
            briefingOptional=null;
            MenuLine(box,new Rect(30,553,810,1),MenuStroke);
            var hint=Label(box,"Save to keep this attempt and its objectives. Retry starts again on the same map.",new Rect(30,565,810,52),17,muted);
            hint.alignment=TextAnchor.MiddleLeft;
            Button(box,"LOCATE",new Rect(25,640,250,52),()=>{CloseModal();game.Controls.Focus(s.ObjectivePoint);});
            if(optionalPoint.HasValue)
                briefingOptional=Button(box,"LOCATE OPTIONAL",new Rect(310,640,245,52),()=>
                {
                    GuidedChecklistText(s,out var point);
                    if(point.HasValue){CloseModal();game.Controls.Focus(point.Value);}
                });
            Button(box,"CONTINUE",new Rect(590,640,250,52),CloseModal);
        }
        string GuidedChecklistText(GuidedPlaySession session,out Vector2? optionalPoint)
        {
            var text=new StringBuilder();
            foreach(var item in session.Checklist)
                text.Append(item.Complete?"[DONE] ":item.Current?"> ":"  ").Append(FrontierLocale.Translate(interfaceLanguage,item.Text)).Append("  ")
                    .Append(item.Progress.ToString("0")).Append('/').Append(item.Required.ToString("0")).Append('\n');
            optionalPoint=AppendGuidedSideGoals(text,true);
            return text.ToString();
        }
        Vector2? AppendGuidedSideGoals(StringBuilder text,bool includeBriefing)
        {
            var world=game.World;var doc=ScenarioHudDocument(world);if(doc==null)return null;
            var states=world.ScenarioObjectiveStates;Vector2? point=null;
            for(int i=0;i<doc.objectives.Length;i++)
            {
                var goal=doc.objectives[i];var state=states[i];
                if(goal.required||!world.AreAllies(goal.player,game.ObserverPlayer)||state.status=="locked")continue;
                text.Append('\n');AppendScenarioGoal(text,goal,state,!includeBriefing);
                if(!includeBriefing)continue;
                text.Append('\n').Append(goal.description).Append('\n');
                if(point.HasValue||state.status!="active")continue;
                if(goal.regionId!="")point=Array.Find(doc.regions,r=>r.id==goal.regionId)?.center;
                else if(goal.objectId!="")point=world.ScenarioEntity(goal.objectId)?.position;
            }
            return point;
        }
        public void ShowGuidedResult()
        {
            var s=game.Guided;if(s==null)return;ResultVisible=true;
            var box=Modal(s.Status==GuidedPlayStatus.Completed?"CHALLENGE COMPLETED":"CHALLENGE FAILED",640);
            var result=new StringBuilder(s.Definition.Title).Append('\n').Append(s.Reason);
            AppendGuidedSideGoals(result,false);
            MissionPainting(box,new Rect(29,88,164,164),s.Definition);
            var report=Label(box,result.ToString(),new Rect(215,82,625,174),22,gold);
            report.alignment=TextAnchor.MiddleLeft;
            report.resizeTextForBestFit=true;report.resizeTextMinSize=15;report.resizeTextMaxSize=22;
            MenuLine(box,new Rect(30,267,810,1),MenuStroke);
            var setup=Label(box,s.StartingSetupDescription,new Rect(30,277,810,96),s.StartingSetupDescription.Length>150?15:16,muted);
            setup.alignment=TextAnchor.MiddleLeft;
            bool next=s.Status==GuidedPlayStatus.Completed&&!string.IsNullOrEmpty(s.NextId)&&game.Progress.IsUnlocked(s.NextId);
            Button(box,"RETRY",new Rect(25,385,397,60),()=>game.StartGuided(s.Definition.Id));
            Button(box,"NEXT",new Rect(443,385,397,60),()=>game.StartGuided(s.NextId),"",next);
            Button(box,"SAVE PROGRESS",new Rect(25,466,397,60),()=>{game.SaveLearningProgress();ShowGuidedResult();},game.Progress.LastError,s.Status==GuidedPlayStatus.Completed);
            Button(box,"MAIN MENU",new Rect(443,466,397,60),()=>game.ReturnToMenu());
            Label(box,string.IsNullOrEmpty(game.Progress.LastError)?"Completion progress is saved separately from match checkpoints.":game.Progress.LastError,new Rect(25,558,815,58),17,muted);
        }
        public void ShowRoster()
        {
            if(game.IsLan){ShowLanLobby();return;}
            var roster=game.RosterCivilizations();var teams=game.RosterTeams();
            int height=348+roster.Length*78;
            var box=Modal("LOCAL PLAYERS & TEAMS",height);
            Button(box,game.SkirmishModeLabel,new Rect(25,82,815,54),()=>{game.CycleSkirmishMode();ShowRoster();});
            Label(box,"You control your local slot. Other slots use the selected AI difficulty. Allies share sight; economies and unit control remain separate.",new Rect(25,148,815,70),18,muted);
            for(int i=0;i<roster.Length;i++)
            {
                int slot=i;string role=i==game.LocalPlayerSlot?"YOU":teams[i]==teams[game.LocalPlayerSlot]?"ALLY AI":"ENEMY AI";
                var row=Button(box,"SLOT "+(i+1)+" · TEAM "+(teams[i]+1)+" · "+role+"\n"+(game.Rules.Civ(roster[i])?.name??"CHOOSE CIVILIZATION"),new Rect(25,233+i*78,815,66),()=>ShowRosterCivilizations(slot,0));
                Position(row.GetComponentInChildren<Text>().rectTransform,80,3,720,60);
                Insignia(row.transform,new Rect(8,6,54,54),roster[i]);
            }
            Button(box,"DONE",new Rect(25,height-85,815,55),()=>{CloseModal();ShowMenu();});
        }
        void ShowRosterCivilizations(int slot,int page)
        {
            var civs=game.Rules.civs;int pages=Mathf.CeilToInt(civs.Length/4f);page=Mathf.Clamp(page,0,pages-1);
            var box=Modal("CIVILIZATION FOR SLOT "+(slot+1),650);
            for(int i=0;i<4&&page*4+i<civs.Length;i++)
            {
                var d=civs[page*4+i];var choice=Button(box,d.name+"\n"+d.description,new Rect(25+(i%2)*414,100+(i/2)*208,400,190),()=>{game.SetRosterCivilization(slot,d.id);ShowRoster();});
                DescribeCivilization(choice,d,false);
            }
            Button(box,"PREVIOUS",new Rect(25,548,240,55),()=>ShowRosterCivilizations(slot,page-1),"",page>0);
            Button(box,"NEXT",new Rect(280,548,240,55),()=>ShowRosterCivilizations(slot,page+1),"",page+1<pages);
            Button(box,"BACK",new Rect(600,548,240,55),ShowRoster);
        }
    }
}
