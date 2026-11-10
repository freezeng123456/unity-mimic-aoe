#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class SkinnedUnitWorldView134Tests
    {
        SkinnedUnitAnimation134Tests.SkinFixture skin;
        SkinnedUnitCatalog catalog;
        GameObject gameRoot;
        GameController game;
        World world;

        [UnitySetUp] public IEnumerator CreateWorld()
        {
            skin=new SkinnedUnitAnimation134Tests.SkinFixture(deathSpeed:2);
            skin.Actor.gameObject.SetActive(false);
            catalog=ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
            catalog.entries=new[]{new SkinnedUnitCatalog.Entry{unitId="musketeer",civilization="france",asset=skin.Asset}};
            gameRoot=new GameObject("Skinned WorldView integration test");
            game=gameRoot.AddComponent<GameController>();yield return null;
            game.PlayerCivilization="france";game.OpponentCivilization="coast";
            game.View.SkinnedUnits=catalog;game.StartMatch();world=game.World;
            Assert.IsNotNull(world,game.Notice);world.Paused=true;world.Time=10;
            yield return null;
        }

        [UnityTearDown] public IEnumerator DestroyWorld()
        {
            if(gameRoot!=null)Object.Destroy(gameRoot);
            yield return null;
            if(catalog!=null)Object.DestroyImmediate(catalog);
            skin?.Dispose();skin=null;world=null;game=null;
        }

        [UnityTest] public IEnumerator ExactCivilizationUsesSkinnedPrefabWhileOtherUnitsRetainLegacyRigs()
        {
            var french=world.Spawn("musketeer",0,new Vector2(31,30));
            var british=world.Spawn("musketeer",1,new Vector2(33,30));
            var pike=world.Spawn("pike",0,new Vector2(35,30));
            world.Fog.Reveal(0,french.position,12);yield return null;
            var selected=FindSkin(french.id);
            Assert.IsNotNull(selected);Assert.IsNull(selected.GetComponent<UnitRig>());
            Assert.AreSame(skin.Mesh,selected.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh);
            Assert.IsNull(FindSkin(british.id));Assert.IsNull(FindSkin(pike.id));
            Assert.IsNotNull(FindRig(british.id));Assert.IsNotNull(FindRig(pike.id));
        }

        [UnityTest] public IEnumerator PausedWorldFreezesPlaybackAndFogHidesThenRestoresTheSameInstance()
        {
            // Enemy ownership makes this exercise fog eligibility instead of permanent own-unit visibility.
            world.Players[1].civilization="france";
            var entity=world.Spawn("musketeer",1,new Vector2(70,60));
            entity.status="Moving";entity.previousPosition=entity.position-Vector2.right*.3f;
            game.Controls.Selected.Add(entity.id);world.Fog.Reveal(0,entity.position,8);world.Time=10.25f;
            yield return null;
            var actor=FindSkin(entity.id);Assert.IsNotNull(actor);Assert.AreEqual(UnitPoseState.Move,actor.CurrentState);
            var tip=skin.Tip(actor);float x=tip.localPosition.x;int applications=actor.PoseApplicationCount;
            yield return null;yield return null;yield return null;
            Assert.That(world.Time,Is.EqualTo(10.25f));Assert.AreEqual(applications,actor.PoseApplicationCount);
            Assert.That(tip.localPosition.x,Is.EqualTo(x).Within(.0002f));
            Assert.That(actor.ModelRoot.localPosition,Is.EqualTo(Vector3.zero),"Imported playback must not receive the legacy walking bob");
            world.Fog.RestoreState(new int[world.Fog.CaptureState().Length]);yield return null;
            Assert.IsFalse(actor.gameObject.activeInHierarchy);
            world.Time=11.75f;yield return null;Assert.AreEqual(applications,actor.PoseApplicationCount);
            world.Fog.Reveal(0,entity.position,8);game.Controls.Selected.Add(entity.id);yield return null;
            Assert.AreSame(actor,FindSkin(entity.id));Assert.IsTrue(actor.gameObject.activeInHierarchy);
            Assert.Greater(actor.PoseApplicationCount,applications);
            var fresh=skin.Create();fresh.ResetPlayback(world.Time,entity.id);
            fresh.Apply(new AnimationPose{state=UnitPoseState.Move},world.Time);
            Assert.That(tip.localPosition.x,Is.EqualTo(skin.Tip(fresh).localPosition.x).Within(.0002f));
        }

        [UnityTest] public IEnumerator AuthoredDeathUsesClipDurationThenPooledReplacementStartsClean()
        {
            var entity=world.Spawn("musketeer",0,new Vector2(31,30));
            world.Fog.Reveal(0,entity.position,8);game.Controls.Selected.Add(entity.id);yield return null;
            var actor=FindSkin(entity.id);Assert.IsNotNull(actor);
            world.Emit("Fire",0,entity.id,"Ranged");yield return null;
            Assert.AreEqual(UnitPoseState.Fire,actor.CurrentState,"A fire event at the paused world time must still reach playback");
            world.Time=10.11f;yield return null;
            Assert.That(skin.Tip(actor).localPosition.x,Is.GreaterThan(1));
            actor.Muzzle.localPosition=Vector3.one*9;
            world.Time=20;world.Remove(entity,1);yield return null;
            Assert.AreEqual(UnitPoseState.Death,actor.CurrentState);
            world.Time=21;yield return null;
            Assert.IsTrue(actor.gameObject.activeInHierarchy,"The two-second authored death must outlive the legacy 0.7-second window");
            Assert.That(skin.Tip(actor).localPosition.x,Is.EqualTo(4).Within(.0002f),"WorldView must normalize by clip duration without multiplying speed again");
            Assert.That(actor.ModelRoot.localPosition,Is.EqualTo(Vector3.zero));
            Assert.That(Vector3.Dot(actor.ModelRoot.up,Vector3.up),Is.GreaterThan(.999f),"Do not add the procedural corpse tilt");
            world.Time=22.1f;yield return null;Assert.IsFalse(actor.gameObject.activeInHierarchy);
            var replacement=world.Spawn("musketeer",0,new Vector2(31,30));yield return null;
            var reused=FindSkin(replacement.id);Assert.AreSame(actor,reused);
            Assert.AreEqual(UnitPoseState.Idle,reused.CurrentState);Assert.IsFalse(reused.UsingFallbackIdle);
            Assert.That(skin.Tip(reused).localPosition.x,Is.EqualTo(0).Within(.0002f));
            Assert.That(Vector3.Distance(reused.Muzzle.localPosition,skin.SourceTip.Find("Muzzle").localPosition),Is.LessThan(.0002f));
            Assert.That(Vector3.Dot(reused.ModelRoot.up,Vector3.up),Is.GreaterThan(.999f));
        }

        SkinnedUnitAnimation FindSkin(int id)=>game.View.GetComponentsInChildren<SkinnedUnitAnimation>(true)
            .SingleOrDefault(actor=>actor.transform.parent.name=="Entity "+id);
        UnitRig FindRig(int id)=>game.View.GetComponentsInChildren<UnitRig>(true)
            .SingleOrDefault(rig=>rig.transform.parent.name=="Entity "+id);
    }
}
#endif
