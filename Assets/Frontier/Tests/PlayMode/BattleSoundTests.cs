using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class BattleSoundTests
    {
        private GameObject root;
        private GameController game;
        private World World => game.World;
        private static readonly MethodInfo Update = typeof(GameController).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);
        private static readonly Vector2 Center = new Vector2(64,64);

        [UnitySetUp] public IEnumerator Open()
        {
            root = new GameObject("Battle sound fixture");
            game = root.AddComponent<GameController>();
            yield return null;
            game.SelectedMap = MapTopology.River;
            game.StartMatch();
            game.enabled = game.Controls.enabled = game.View.enabled = false;
            game.Autoplay = true;
            game.SimulationSpeed = 0;
            game.Controls.RestoreCamera(Center,16);
            game.Audio.ResetMatch();
        }

        [UnityTearDown] public IEnumerator Close()
        {
            Object.Destroy(root);
            yield return null;
        }

        private void Pump() => Update.Invoke(game,null);
        private AudioSource Voice(string name) => game.Audio.GetComponentsInChildren<AudioSource>()
            .Single(s => s.clip != null && s.clip.name.StartsWith(name));

        [UnityTest] public IEnumerator VisibleRanksShareReportsButHiddenShotsCannotPromoteASingleShot()
        {
            Vector2 left = Center - Vector2.right * 11, right = Center + Vector2.right * 11;
            Assert.AreNotEqual(VisibilityState.Visible,World.Fog.At(0,right));
            for (int i=0;i<6;i++) World.Emit("Fire",1,0,"Ranged",1,0,right);
            World.Fog.Reveal(0,Center,21);
            World.Emit("Fire",0,0,"Ranged",1,0,right);
            for (int i=0;i<18;i++) World.Emit("Fire",0,0,"Ranged",1,0,left);
            Pump();
            Assert.AreEqual(2,game.Audio.PlayedCount);
            var volley = Voice("Volley_");
            var single = Voice("Gun_");
            Assert.Less(volley.panStereo,-.1f);
            Assert.Greater(single.panStereo,.1f);
            game.Controls.RestoreCamera(Center,16,new Vector2(180,0));
            game.Audio.TickActivity();
            Assert.Greater(volley.panStereo,.1f);
            Assert.Less(single.panStereo,-.1f);
            var previous = single.clip;
            game.Controls.RestoreCamera(Center,12);
            game.Audio.TickActivity();
            float near = single.volume, bright = single.GetComponent<AudioLowPassFilter>().cutoffFrequency;
            game.Controls.Focus(Center - Vector2.right*14);
            game.Audio.TickActivity();
            Assert.Less(single.volume,near);
            Assert.Less(single.GetComponent<AudioLowPassFilter>().cutoffFrequency,bright);
            Assert.AreSame(previous,single.clip);
            game.Muted = true;
            Assert.IsNull(single.clip);
            Assert.IsNull(volley.clip);
            yield return null;
        }

        [UnityTest] public IEnumerator ConfirmationsYieldToNoticesAndRaidKeepsItsOwnCooldown()
        {
            game.Autoplay = false;
            var actor = World.Spawn("musketeer",0,new Vector2(34,36));
            World.Fog.Tick(World.Entities);
            var result = game.Command(new GameCommand{player=0,actors=new[]{actor.id},kind=CommandKind.Order,
                order=OrderKind.Move,point=actor.position + Vector2.right*4});
            Assert.IsTrue(result.accepted,result.reason);
            var click = Voice("Confirm_");
            Assert.AreEqual(0,game.Audio.ActivityPlayedCount);
            Assert.AreEqual(0,click.panStereo);
            game.Audio.OnEvent(World.Emit("ShipmentArrived",0,0,"Shipment"));
            game.Audio.OnEvent(World.Emit("AgeAdvanced",0,0,"Age"));
            Assert.AreEqual("AgeAdvanced",click.clip.name);
            var raid = typeof(EventAudio).GetMethod("OnRaidAlert",BindingFlags.NonPublic|BindingFlags.Instance);
            raid.Invoke(game.Audio,new object[]{Center});
            raid.Invoke(game.Audio,new object[]{Center});
            Assert.AreEqual(NoticeCue.Raid,game.Audio.LastNotice);
            Assert.AreEqual(3,game.Audio.PlayedCount);
            Assert.AreEqual(0,Voice("Raid").panStereo);
            Assert.IsNotNull(Voice("AgeAdvanced"));
            Assert.AreEqual(12,game.Audio.SourceCount);
            yield return null;
        }

        [UnityTest] public IEnumerator WaterUsesVisibleTerrainAndActualVesselMovement()
        {
            var ship = World.Spawn("frigate",0,new Vector2(64,56));
            Assert.IsTrue(World.IsWater(ship.position));
            World.Fog.Tick(World.Entities);
            game.Controls.Focus(ship.position);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.Greater(game.Ambience.ShoreLevel,.5f);
            Assert.IsTrue(game.Ambience.WindPlaying);
            var order = World.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{ship.id},
                order=OrderKind.Move,point=new Vector2(64,74)});
            Assert.IsTrue(order.accepted,order.reason);
            var start = ship.position;
            for(int i=0;i<45 && game.Audio.ActivityPlayedCount==0;i++){World.Tick(.1f);Pump();}
            Assert.Greater(Vector2.Distance(start,ship.position),3);
            Assert.AreEqual(EventAudio.SoundCategory.Wake,game.Audio.LastCategory);
            Assert.IsNotNull(Voice("Wake_"));
            game.Audio.OnEvent(World.Emit("Impact",1,0,"Projectile impact",1,ship.id,ship.position));
            Assert.IsNotNull(Voice("Splash_"));
            game.Controls.Focus(new Vector2(18,18));
            World.Fog.Reveal(0,game.Controls.CameraFocus,4);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(0,game.Ambience.ShoreLevel);
            game.Controls.Focus(new Vector2(64,116));
            yield return null;
            Assert.IsFalse(game.Ambience.WindPlaying);
        }
    }
}
