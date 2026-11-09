using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    internal sealed class RaidAlerts090
    {
        internal const int DisplayLimit=3;
        private const float RegionRadius=12, Cooldown=12, Lifetime=8;
        private readonly List<Alert> recent=new List<Alert>(8);

        internal sealed class Alert
        {
            internal readonly Vector2 Point;
            internal readonly string TargetName;
            internal readonly float At;
            internal bool Acknowledged;

            internal Alert(Vector2 point,string targetName,float at)
            {Point=point;TargetName=targetName;At=at;}
        }

        internal void Clear()=>recent.Clear();

        internal bool Record(Vector2 point,string targetName,float now)
        {
            for(int i=recent.Count-1;i>=0;i--)
            {
                if(now-recent[i].At>=Cooldown)recent.RemoveAt(i);
                else if((recent[i].Point-point).sqrMagnitude<=RegionRadius*RegionRadius)return false;
            }
            if(recent.Count==8)recent.RemoveAt(recent.Count-1);
            recent.Insert(0,new Alert(point,targetName,now));
            return true;
        }

        internal Alert Active(int index,float now)
        {
            foreach(var alert in recent)
            {
                if(alert.Acknowledged||now-alert.At>=Lifetime)continue;
                if(index==0)return alert;
                index--;
            }
            return null;
        }
    }

    public sealed partial class WorldView
    {
        internal readonly RaidAlerts090 RaidAlerts090=new RaidAlerts090();

        internal void ObserveRaidDamage090(SimEvent damage)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            if(game.IsWatching||game.Autoplay||game.BenchmarkMode||game.ObserverPlayer!=player||!world.IsPlayerActive(player)
                ||world.IsMatchEnded||!world.AreEnemies(player,damage.player)||!(damage.amount>0))return;
            var victim=world.Get(damage.target);
            // Record the impact on our own actor, never the source or its location.
            // A lethal hit can leave explored fog by the time the event is consumed.
            if(victim==null||victim.owner!=player||victim.def.kind==EntityKind.Resource
                ||world.Fog.At(player,damage.position)==VisibilityState.Unexplored)return;
            var point=damage.position;
            var viewport=game.GameCamera.WorldToViewportPoint(new Vector3(point.x,world.SurfaceHeight(point,victim.def.waterborne)+1,point.y));
            if(viewport.z>0&&viewport.x>=0&&viewport.x<=1&&viewport.y>=0&&viewport.y<=1)return;
            if(RaidAlerts090.Record(point,victim.def.name,Time.unscaledTime))game.Audio.OnRaidAlert(point);
        }
    }

    public sealed partial class FrontierHud
    {
        private Button raidAlertButton090;
        private Text raidAlertText090;
        private RaidAlerts090.Alert shownRaid090;
        private readonly Image[] raidMarkers090=new Image[RaidAlerts090.DisplayLimit];

        private void AddRaidAlertHud090()
        {
            shownRaid090=null;
            raidAlertButton090=Button(gamePanel,"Raid alert",new Rect(21,0,182,44),FocusRaid090,"Go to the last known position of your unit or building under attack.");
            var buttonRect=(RectTransform)raidAlertButton090.transform;
            buttonRect.anchorMin=buttonRect.anchorMax=buttonRect.pivot=Vector2.zero;
            buttonRect.anchoredPosition=new Vector2(21,226);
            raidAlertButton090.GetComponent<Image>().color=new Color(.45f,.14f,.09f);
            raidAlertText090=raidAlertButton090.GetComponentInChildren<Text>();
            raidAlertText090.fontSize=13;
            raidAlertText090.supportRichText=false;
            raidAlertText090.verticalOverflow=VerticalWrapMode.Truncate;
            raidAlertText090.rectTransform.anchoredPosition=new Vector2(10,-4);
            raidAlertText090.rectTransform.sizeDelta=new Vector2(162,36);
            raidAlertButton090.gameObject.SetActive(false);

            for(int i=0;i<raidMarkers090.Length;i++)
            {
                var marker=Panel(minimapRect,"Raid marker",new Rect(0,0,15,15),new Color(.92f,.24f,.13f));
                marker.pivot=new Vector2(.5f,.5f);
                marker.localRotation=Quaternion.Euler(0,0,45);
                var image=marker.GetComponent<Image>();
                image.raycastTarget=false;
                var outline=marker.gameObject.AddComponent<Outline>();
                outline.effectColor=new Color(1,.83f,.57f);
                outline.effectDistance=new Vector2(1.5f,1.5f);
                raidMarkers090[i]=image;
                marker.gameObject.SetActive(false);
            }
        }

        private bool RaidAlertVisible090=>!game.IsPaused&&!game.IsWatching&&!game.Autoplay&&!ModalVisible&&!ResultVisible;

        private void RefreshRaidAlertHud090()
        {
            float now=Time.unscaledTime;
            bool visible=RaidAlertVisible090;
            var alert=visible?game.View.RaidAlerts090.Active(0,now):null;
            if(shownRaid090!=alert)
            {
                uiPointer?.CancelWithin(raidAlertButton090.transform,null);
                shownRaid090=alert;
                raidAlertButton090.gameObject.SetActive(alert!=null);
                if(alert!=null)raidAlertText090.text="UNDER ATTACK\n"+alert.TargetName+"  ›";
            }
            for(int i=0;i<raidMarkers090.Length;i++)
            {
                var marker=raidMarkers090[i];
                var current=i==0?alert:visible?game.View.RaidAlerts090.Active(i,now):null;
                if(marker.gameObject.activeSelf!=(current!=null))marker.gameObject.SetActive(current!=null);
                if(current==null)continue;
                var rect=marker.rectTransform;
                rect.anchorMin=rect.anchorMax=current.Point/128f;
                rect.anchoredPosition=Vector2.zero;
                rect.localScale=Vector3.one*(1+.16f*Mathf.Sin((now-current.At)*8));
            }
        }

        private void FocusRaid090()
        {
            if(!RaidAlertVisible090||shownRaid090==null)return;
            var alert=shownRaid090;
            alert.Acknowledged=true;
            game.Controls.Focus(alert.Point);
            RefreshRaidAlertHud090();
        }
    }
}
