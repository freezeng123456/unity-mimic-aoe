using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        PlayerSettings settingsDraft;
        PlayerAction waitingBinding=PlayerAction.None;
        Text bindingPrompt;
        int bindingPage;
        public void ShowSettings(){settingsDraft=game.Settings.Current;RenderSettings(0);}
        void RenderSettings(int tab,int page=0)
        {
            waitingBinding=PlayerAction.None;
            int height=tab==3?402:720;
            var box=Modal("PLAYER SETTINGS",height);bindingPage=page;
            MenuLine(box,new Rect(25,123,816,1),MenuStroke);
            void Tab(string title,int index)
            {
                var button=Button(box,title,new Rect(25+207*index,78,195,46),()=>RenderSettings(index));
                bool selected=tab==index;
                EnamelCaption(button,selected);
                if(!selected)return;
                MenuLine(button.transform,new Rect(12,44,171,2),MenuBrass);
                MenuLozenge(button.transform,97.5f,45,7,MenuText);
            }
            Tab("AUDIO",0);
            Tab("ACCESSIBILITY",1);
            Tab("HOTKEYS",2);
            Tab("语言 / Language",3);
            if(tab==0)
            {
                SettingsSlider(box,"Master volume",150,settingsDraft.masterVolume,v=>settingsDraft.masterVolume=v);
                SettingsSlider(box,"Effects & alerts",232,settingsDraft.sfxVolume,v=>settingsDraft.sfxVolume=v);
                SettingsSlider(box,"Music",314,settingsDraft.musicVolume,v=>settingsDraft.musicVolume=v);
                SettingsSlider(box,"Environment",396,settingsDraft.environmentVolume,v=>settingsDraft.environmentVolume=v);
                SettingsToggle(box,"Mute all",new Rect(25,500,255,50),()=>settingsDraft.muted,v=>settingsDraft.muted=v);
                SettingsToggle(box,"Music enabled",new Rect(300,500,255,50),()=>settingsDraft.musicEnabled,v=>settingsDraft.musicEnabled=v);
                SettingsToggle(box,"Environment enabled",new Rect(575,500,265,50),()=>settingsDraft.environmentEnabled,v=>settingsDraft.environmentEnabled=v);
                Label(box,"Effects, environment and music use separate gain controls. This build has synthetic sound effects and no recorded unit voices.",new Rect(25,568,815,55),17,muted);
            }
            else if(tab==1)
            {
                SettingsSlider(box,"UI scale",150,settingsDraft.uiScale,v=>settingsDraft.uiScale=v,.85f,1.3f);
                SettingsToggle(box,"Friend / foe markers",new Rect(25,248,815,56),()=>settingsDraft.friendEnemyPatterns,v=>settingsDraft.friendEnemyPatterns=v);
                SettingsToggle(box,"High contrast minimap",new Rect(25,324,815,56),()=>settingsDraft.highContrastMinimap,v=>settingsDraft.highContrastMinimap=v);
                SettingsToggle(box,"Event captions",new Rect(25,400,815,56),()=>settingsDraft.subtitles,v=>settingsDraft.subtitles=v);
                SettingsToggle(box,"Action hints",new Rect(25,476,815,56),()=>settingsDraft.eventHints,v=>settingsDraft.eventHints=v);
                Label(box,"Markers add distinct player shapes and friend / foe cues. Captions describe audible game events, including when sound is muted.",new Rect(25,557,815,65),17,muted);
            }
            else if(tab==2)
            {
                bindingPrompt=Label(box,"Click an action, then press a key. A successful rebind is saved immediately. Escape, F8–F10, digits and modifiers stay reserved.",new Rect(25,140,815,72),18,muted);
                var actions=(PlayerAction[])Enum.GetValues(typeof(PlayerAction));int total=actions.Length-1,pages=Mathf.CeilToInt(total/8f);page=Mathf.Clamp(page,0,pages-1);bindingPage=page;
                for(int i=0;i<8&&page*8+i<total;i++)
                {
                    var action=actions[1+page*8+i];
                    Button(box,PlayerBindings.ActionLabel(action)+"  ["+game.Settings.BindingLabel(action)+"]",new Rect(25+(i%2)*414,229+(i/2)*75,400,62),()=>{waitingBinding=action;bindingPrompt.text="Press a new key for "+PlayerBindings.ActionLabel(action)+". Conflicting and reserved keys are rejected.";});
                }
                Button(box,"PREVIOUS",new Rect(25,550,250,50),()=>RenderSettings(2,page-1),"",page>0);
                Button(box,"NEXT "+(page+1)+"/"+pages,new Rect(590,550,250,50),()=>RenderSettings(2,page+1),"",page+1<pages);
            }
            else
            {
                Engraving(box,"Compass",new Rect(515,170,240,96));
                InterfaceLanguageOption(box,"English",FrontierLocale.English,153);
                InterfaceLanguageOption(box,"简体中文",FrontierLocale.SimplifiedChinese,225);
            }
            Button(box,"SAVE SETTINGS",new Rect(25,height-70,397,48),()=>
            {
                if(game.Settings.TryUpdate(settingsDraft,out string reason)){CloseModal();if(game.InMenu)ShowMenu();else ShowPause(true);game.Notify("Player settings saved");}
                else game.Notify("Settings not saved: "+reason);
            });
            Button(box,"BACK",new Rect(443,height-70,397,48),()=>{CloseModal();if(game.InMenu)ShowMenu();else ShowPause(true);});
        }
        void InterfaceLanguageOption(Transform box,string label,string code,float y)
        {
            bool selected=settingsDraft.language==code;
            Button(box,label,new Rect(25,y,400,52),()=>
            {
                settingsDraft.language=code;
                RenderSettings(3);
            },enabled:!selected);
            if(selected)Label(box,"✓",new Rect(396,y+11,20,24),18,gold);
        }
        // Keep the full hit rectangle, but let the lettering carry the hover state.
        Text EnamelCaption(Button button,bool selected,float inset=0)
        {
            var rect=(RectTransform)button.transform;
            var label=button.GetComponentInChildren<Text>();
            Position(label.rectTransform,inset+4,0,rect.sizeDelta.x-inset-8,rect.sizeDelta.y);
            label.alignment=inset>0?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=11;label.resizeTextMaxSize=16;
            label.color=selected?new Color(1f,.84f,.52f):MenuText;
            button.GetComponent<Image>().color=Color.clear;
            button.targetGraphic=label;
            var colors=button.colors;
            colors.highlightedColor=new Color(1.2f,1.03f,.77f);
            colors.pressedColor=MenuBrass;colors.fadeDuration=.09f;
            button.colors=colors;
            return label;
        }

        // Use the same brass scale on the replay timeline and the audio desk.
        // Fill and handle anchors are driven by Slider, not by a per-frame update.
        void FitBrassScale(Slider slider)
        {
            var track=(RectTransform)slider.transform;
            float width=track.sizeDelta.x-22,height=track.sizeDelta.y,mid=height*.5f;
            track.GetComponent<Image>().color=new Color(.018f,.042f,.066f,.24f);
            MenuLine(track,new Rect(11,mid-4,width,8),new Color(.015f,.032f,.043f));
            MenuLine(track,new Rect(11,mid+3,width,1),new Color(.34f,.44f,.48f));
            for(int i=0;i<=10;i++)
            {
                float mark=i%5==0?6:3;
                MenuLine(track,new Rect(11+width*i/10f,mid-4-mark,1,mark),i%5==0?MenuBrass:MenuStroke);
            }
            var fillArea=Rect(track,"Fill area",new Rect(11,mid-2,width,4));
            var fill=Panel(fillArea,"Track",new Rect(),MenuBrass);
            fill.GetComponent<Image>().raycastTarget=false;
            float grip=Mathf.Max(28,height);
            var handleArea=Rect(track,"Handle area",new Rect(11,mid-grip*.5f,width,grip));
            var handle=Panel(handleArea,"Handle",new Rect(0,0,22,0),new Color(.70f,.55f,.32f));
            handle.pivot=new Vector2(.5f,.5f);
            slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();
            MenuLine(handle,new Rect(1,1,20,1),MenuText);
            MenuLine(handle,new Rect(1,grip-2,20,1),new Color(.30f,.20f,.10f));
            MenuLozenge(handle,11,grip*.5f,9,new Color(.09f,.16f,.21f));
            MenuLozenge(handle,11,grip*.5f,4,MenuText);
            var colors=slider.colors;
            colors.highlightedColor=new Color(1.3f,1.34f,1.4f);colors.pressedColor=MenuText;
            slider.colors=colors;
        }

        void SettingsSlider(Transform parent,string name,float y,float value,Action<float> changed,float min=0,float max=1)
        {
            var text=Label(parent,name+" · "+value.ToString("0.00"),new Rect(25,y,815,32),20,gold);
            var track=Panel(parent,name+" slider",new Rect(25,y+39,815,20),panelColor);
            var slider=track.gameObject.AddComponent<Slider>();
            slider.direction=Slider.Direction.LeftToRight;slider.minValue=min;slider.maxValue=max;slider.value=value;
            FitBrassScale(slider);
            slider.onValueChanged.AddListener(v=>{changed(v);text.text=name+" · "+v.ToString("0.00");});
        }
        void SettingsToggle(Transform parent,string name,Rect rect,Func<bool> value,Action<bool> changed)
        {
            Button button=null;button=Button(parent,name+": "+(value()?"ON":"OFF"),rect,()=>{changed(!value());button.GetComponentInChildren<Text>().text=name+": "+(value()?"ON":"OFF");});
        }
        void CaptureBinding()
        {
            if(waitingBinding==PlayerAction.None||!ModalVisible||Keyboard.current==null)return;
            foreach(var key in Keyboard.current.allKeys)
            {
                if(!key.wasPressedThisFrame)continue;
                var action=waitingBinding;waitingBinding=PlayerAction.None;
                if(game.Settings.TryRebind(action,key.keyCode,out string reason))
                {settingsDraft.hotkeys=game.Settings.Current.hotkeys;RenderSettings(2,bindingPage);}
                else bindingPrompt.text=reason+" Click the action to try again.";
                break;
            }
        }
        static readonly PlayerAction[] hintActions=(PlayerAction[])Enum.GetValues(typeof(PlayerAction));
        static readonly string[] hintMarkers={"[A]","[S]","[J]","[G]","[R]","[H]","[B]","[V]","[T]","[M]","[F]"};
        string lastHintInput,lastHintOutput;int lastHintRevision=-1;
        string DynamicBindingLabel(string text)
        {
            if(text.EndsWith(" [X]",StringComparison.Ordinal))return text.Replace("[X]","["+game.Settings.BindingLabel(PlayerAction.FireDiscipline)+"]");
            if(text=="PATROL [P]")return "PATROL ["+game.Settings.BindingLabel(PlayerAction.Patrol)+"]";
            if(lastHintRevision==game.Settings.Revision&&lastHintInput==text)return lastHintOutput;
            lastHintInput=text;lastHintRevision=game.Settings.Revision;
            var actions=hintActions;
            var old=hintMarkers;
            for(int i=0;i<old.Length;i++)if(text.Contains(old[i]))text=text.Replace(old[i],"["+game.Settings.BindingLabel(actions[i+1])+"]");
            lastHintOutput=text;return text;
        }
    }
}
