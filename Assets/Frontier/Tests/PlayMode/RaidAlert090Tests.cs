using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class RaidAlert090Tests : NativeInputFixture
    {
        private readonly Vector2 raidSite=new Vector2(110,108);

        [UnityTest] public IEnumerator OffscreenEnemyDamageMarksTheMinimapAndPointerFocusesTheHit()
        {
            var nearby=SpawnHere("house",0);
            var remote=SpawnHere("house",0,raidSite);
            var opponent=SpawnHere("house",1,new Vector2(35,108));
            game.Controls.Select(nearby);
            game.Muted=false;
            game.enabled=true;

            Hit(nearby,1,10);
            Hit(opponent,0,10);
            Hit(remote,1,0);
            yield return Ready();
            Assert.IsFalse(AlertVisible());

            game.Audio.ResetMatch();
            Hit(remote,1,10);
            yield return Ready();
            var alert=FindButton("Raid alert");
            StringAssert.Contains(remote.def.name,alert.GetComponentInChildren<Text>().text);
            var marker=session.GetComponentsInChildren<Image>().Single(image=>image.name=="Raid marker");
            Assert.AreEqual(raidSite/128f,marker.rectTransform.anchorMin);
            Assert.IsFalse(marker.raycastTarget,"Normal minimap controls remain available at a raid marker");
            Assert.AreEqual(NoticeCue.Raid,game.Audio.LastNotice,"Offscreen damage uses the strategic cue without camera proximity");

            yield return Click(ButtonCenter(alert));
            Assert.AreEqual(raidSite,game.Controls.CameraFocus);
            CollectionAssert.AreEqual(new[]{nearby.id},game.Controls.Selected);
            Assert.IsFalse(AlertVisible());

            game.Controls.Focus(site);
            Hit(remote,1,10);
            yield return Ready();
            Assert.IsFalse(AlertVisible(),"Continuous hits in an acknowledged raid area do not reopen the alert");

            game.Muted=true;
            game.Audio.ResetMatch();
            var otherArea=SpawnHere("house",0,new Vector2(32,110));
            Hit(otherArea,1,10);
            yield return Ready();
            Assert.IsTrue(AlertVisible());
            Assert.AreEqual(0,game.Audio.PlayedCount,"Muted players still get the visual alert without sound");
        }

        [UnityTest] public IEnumerator LoadingDoesNotReplayDamageFromTheCheckpoint()
        {
            string directory=Path.Combine(Path.GetTempPath(),"frontier-raid-alert-"+Guid.NewGuid().ToString("N"));
            try
            {
                SetPath("saveDirectoryOverride",Path.Combine(directory,"Saves"));
                SetPath("reportDirectoryOverride",Path.Combine(directory,"Reports"));
                SetPath("replayDirectoryOverride",Path.Combine(directory,"Replays"));
                var target=SpawnHere("house",0,raidSite);
                game.enabled=true;
                Hit(target,1,10);
                yield return Ready();
                Assert.IsTrue(AlertVisible());
                Assert.IsTrue(game.SaveMatch(1),game.Notice);
                Assert.IsTrue(game.LoadMatch(1),game.Notice);
                game.TogglePause();
                yield return Ready();
                Assert.IsFalse(AlertVisible(),"A restored event must not be treated as a new raid");

                Hit(game.World.Get(target.id),1,10);
                yield return Ready();
                Assert.IsTrue(AlertVisible(),"A genuine hit after resuming still alerts");
            }
            finally
            {
                typeof(GameController).GetMethod("FinishReplayFileWrites",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
        }

        private void Hit(EntityState target,int player,float damage)=>game.World.ApplyDamage(target,damage,DamageKind.Melee,player);
        private bool AlertVisible()=>session.GetComponentsInChildren<Button>().Any(button=>button.name=="Raid alert");
        private void SetPath(string field,string value)=>typeof(GameController).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,value);
    }
}
