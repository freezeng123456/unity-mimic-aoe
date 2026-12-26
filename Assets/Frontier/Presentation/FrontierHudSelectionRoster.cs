using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private const int SelectionRosterPageSize=6;
        private RectTransform selectionRoster;
        private Button selectionRosterPrevious,selectionRosterNext;
        private SelectionRosterSlot[] selectionRosterSlots;
        private readonly List<(int id,string definition,int owner)> selectionRosterMembers=new();
        private readonly List<SelectionRosterGroup> selectionRosterGroups=new();
        private readonly Dictionary<(string definition,int owner),int> selectionRosterIndices=new();
        private readonly HashSet<int> selectionRosterOwners=new();
        private readonly List<int> selectionRosterKept=new();
        private int selectionRosterPage,selectionRosterLastUnit;
        private float selectionRosterHp,selectionRosterMaxHp;

        private struct SelectionRosterGroup
        {
            public EntityDef definition;
            public int owner,count,firstId;
        }

        private sealed class SelectionRosterSlot
        {
            public Button button;
            public Text count;
            public Image ownerStripe;
            public BattleCommandIcon icon;
            public EntityPortraitBinding portrait;
            public string definition;
            public int owner;
        }

        private void BuildSelectionRoster()
        {
            selectionRoster=Rect(compactSelection,"Selection roster",new Rect(12,130,306,31));
            selectionRosterMembers.Clear();selectionRosterGroups.Clear();selectionRosterIndices.Clear();selectionRosterOwners.Clear();
            selectionRosterPage=selectionRosterLastUnit=0;
            selectionRosterSlots=new SelectionRosterSlot[SelectionRosterPageSize];
            for(int i=0;i<selectionRosterSlots.Length;i++)
            {
                var slot=new SelectionRosterSlot();selectionRosterSlots[i]=slot;
                slot.button=Button(selectionRoster,"Selection group",new Rect(22+i*44,0,40,31),()=>FilterSelectionRoster(slot));
                slot.button.GetComponent<Image>().color=new Color(.19f,.16f,.105f);
                slot.button.GetComponentInChildren<Text>().enabled=false;
                slot.ownerStripe=Panel(slot.button.transform,"Owner color",new Rect(0,0,2,31),gold).GetComponent<Image>();
                slot.ownerStripe.raycastTarget=false;
                slot.icon=Rect(slot.button.transform,"Group pictogram",new Rect(8,3,23,24)).gameObject.AddComponent<BattleCommandIcon>();
                slot.icon.color=gold;slot.icon.raycastTarget=false;
                slot.portrait=AddEntityPortrait(slot.button.transform,new Rect(3,0,31,31),slot.icon);
                Panel(slot.button.transform,"Count backing",new Rect(19,17,21,14),new Color(.04f,.04f,.03f,.88f)).GetComponent<Image>().raycastTarget=false;
                slot.count=Label(slot.button.transform,"",new Rect(19,15,20,16),13,ink);
                slot.count.alignment=TextAnchor.MiddleRight;slot.count.resizeTextForBestFit=true;
                slot.count.resizeTextMinSize=8;slot.count.resizeTextMaxSize=13;
                slot.button.gameObject.SetActive(false);
            }
            selectionRosterPrevious=Button(selectionRoster,"<",new Rect(0,0,18,31),()=>ChangeSelectionRosterPage(-1),"Previous selection groups");
            selectionRosterNext=Button(selectionRoster,">",new Rect(288,0,18,31),()=>ChangeSelectionRosterPage(1),"Next selection groups");
            foreach(var button in new[]{selectionRosterPrevious,selectionRosterNext})
            {
                var label=button.GetComponentInChildren<Text>();Position(label.rectTransform,0,0,18,31);
                label.alignment=TextAnchor.MiddleCenter;label.fontSize=12;
            }
            selectionRoster.gameObject.SetActive(false);
        }

        // Also called after PruneInvisibleSelection at the native input boundary.
        // Cancel a held roster gesture before a slot can acquire a different group.
        private void RefreshSelectionRoster()
        {
            if(selectionRoster==null||game.World==null)return;
            var controls=game.Controls;var world=game.World;
            controls.PruneInvisibleSelection();
            bool changed=selectionRosterMembers.Count!=controls.Selected.Count;
            selectionRosterHp=selectionRosterMaxHp=0;
            for(int i=0;i<controls.Selected.Count;i++)
            {
                var entity=world.Get(controls.Selected[i]);
                selectionRosterHp+=entity.hp;selectionRosterMaxHp+=world.MaxHp(entity);
                if(!changed)
                {
                    var previous=selectionRosterMembers[i];
                    changed=previous.id!=entity.id||previous.definition!=entity.def.id||previous.owner!=entity.owner;
                }
            }
            if(changed)
            {
                uiPointer?.CancelWithin(selectionRoster,null);
                selectionRosterMembers.Clear();selectionRosterGroups.Clear();selectionRosterIndices.Clear();selectionRosterOwners.Clear();
                foreach(int id in controls.Selected)
                {
                    var entity=world.Get(id);var key=(entity.def.id,entity.owner);
                    selectionRosterMembers.Add((id,entity.def.id,entity.owner));selectionRosterOwners.Add(entity.owner);
                    if(selectionRosterIndices.TryGetValue(key,out int index))
                    {var group=selectionRosterGroups[index];group.count++;selectionRosterGroups[index]=group;}
                    else
                    {
                        selectionRosterIndices.Add(key,selectionRosterGroups.Count);
                        selectionRosterGroups.Add(new SelectionRosterGroup{definition=entity.def,owner=entity.owner,count=1,firstId=id});
                    }
                }
                selectionRosterPage=0;
            }
            var selected=controls.FirstSelected;
            if(controls.Selected.Count!=1||selected?.id!=selectionRosterLastUnit)selectionRosterLastUnit=0;
            // A building keeps its production queue, including multi-building selection.
            // Keep a survivor's slot after filtering so Shift-click can clear it too.
            bool visible=selected?.def.kind==EntityKind.Unit&&(controls.Selected.Count>1||selectionRosterLastUnit!=0);
            bool visibilityChanged=selectionRoster.gameObject.activeSelf!=visible;
            if(visibilityChanged){uiPointer?.CancelWithin(selectionRoster,queuePanel);selectionRoster.gameObject.SetActive(visible);}
            queuePanel.gameObject.SetActive(selected!=null&&!visible);
            if(changed||visibilityChanged){RenderSelectionRoster();MarkUiLayoutDirty();}
            if(visible)foreach(var slot in selectionRosterSlots)
                if(slot.button.gameObject.activeSelf&&selectionRosterIndices.TryGetValue((slot.definition,slot.owner),out int index))
                    BindEntityPortrait(slot.portrait,selectionRosterGroups[index].definition,slot.owner);
        }

        private bool InlineGroups=>selectionRoster.gameObject.activeSelf&&selectionRosterMembers.Count>1&&selectionRosterGroups.Count<=4;

        private void RenderSelectionRoster()
        {
            // With at most four stacks the portraits fit under the health bar.
            // Larger rosters retain the dedicated paged strip and its arrow targets.
            if(InlineGroups)Position(selectionRoster,126,84,195,31);
            else Position(selectionRoster,12,130,306,31);
            int pages=Mathf.Max(1,(selectionRosterGroups.Count+SelectionRosterPageSize-1)/SelectionRosterPageSize);
            selectionRosterPage=Mathf.Clamp(selectionRosterPage,0,pages-1);
            selectionRosterPrevious.gameObject.SetActive(pages>1);selectionRosterNext.gameObject.SetActive(pages>1);
            selectionRosterPrevious.interactable=selectionRosterPage>0;selectionRosterNext.interactable=selectionRosterPage+1<pages;
            for(int i=0;i<selectionRosterSlots.Length;i++)
            {
                var slot=selectionRosterSlots[i];
                Position((RectTransform)slot.button.transform,InlineGroups?i*48:22+i*44,0,40,31);
                int index=selectionRosterPage*SelectionRosterPageSize+i;
                bool visible=index<selectionRosterGroups.Count;slot.button.gameObject.SetActive(visible);if(!visible)continue;
                var group=selectionRosterGroups[index];slot.definition=group.definition.id;slot.owner=group.owner;
                string name=ObjectName(game.World,game.World.Get(group.firstId));
                slot.button.gameObject.name="Selection group · "+name+" · owner "+group.owner;
                slot.count.text=group.count.ToString();slot.ownerStripe.color=group.owner<0?muted:ProceduralArt.OwnerColor(group.owner);
                slot.icon.Symbol=CommandSymbol(name);slot.icon.SetVerticesDirty();
                BindEntityPortrait(slot.portrait,group.definition,group.owner);
                slot.button.GetComponent<FrontierHover>().SetMessage(name+" ×"+group.count+" · "+SelectionRosterOwnerName(group.owner)+
                    "\nClick: keep this group · Shift-click: remove");
            }
        }

        private string SelectionRosterOwnerName(int owner)
        {
            if(owner<0)return "Neutral";
            var player=game.World.Players[owner];
            return "Player "+(owner+1)+" · "+(game.Rules.Civ(player.civilization)?.name??player.civilization);
        }

        private void ChangeSelectionRosterPage(int direction)
        {selectionRosterPage+=direction;RenderSelectionRoster();MarkUiLayoutDirty();}

        private void FilterSelectionRoster(SelectionRosterSlot slot)
        {
            var controls=game.Controls;controls.PruneInvisibleSelection();
            bool exclude=controls.Shift,found=false;selectionRosterKept.Clear();
            // Retain only IDs already selected at click time; never search the world
            // for additional members of the clicked definition or owner.
            foreach(int id in controls.Selected)
            {
                var entity=game.World.Get(id);bool matches=entity.def.id==slot.definition&&entity.owner==slot.owner;
                found|=matches;if(matches!=exclude)selectionRosterKept.Add(id);
            }
            if(!found)return;
            controls.CancelTargetMode();controls.Select(null);controls.Selected.AddRange(selectionRosterKept);
            selectionRosterLastUnit=selectionRosterKept.Count==1?selectionRosterKept[0]:0;
            InvalidateActions();RefreshCompactSelection(controls.FirstSelected);
        }
    }
}
