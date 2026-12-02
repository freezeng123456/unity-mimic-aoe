#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class SkinnedUnitMuzzle134Tests
    {
        SkinnedUnitAnimation134Tests.SkinFixture skin;
        SkinnedUnitCatalog catalog;
        GameObject gameRoot;
        GameController game;
        World world;

        [UnitySetUp] public IEnumerator CreateWorld()
        {
            skin=new SkinnedUnitAnimation134Tests.SkinFixture();skin.Actor.gameObject.SetActive(false);
            catalog=ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
            catalog.entries=new[]{new SkinnedUnitCatalog.Entry{unitId="musketeer",civilization="france",asset=skin.Asset}};
            gameRoot=new GameObject("Skinned muzzle integration test");game=gameRoot.AddComponent<GameController>();yield return null;
            game.PlayerCivilization="france";game.View.SkinnedUnits=catalog;game.StartMatch();
            world=game.World;world.Paused=true;world.Time=10;yield return null;
        }

        [UnityTearDown] public IEnumerator DestroyWorld()
        {
            if(gameRoot!=null)Object.Destroy(gameRoot);yield return null;
            if(catalog!=null)Object.DestroyImmediate(catalog);skin?.Dispose();
        }

        [UnityTest] public IEnumerator FlashAndProjectileKeepTheCapturedMuzzleAfterShooterAndBonesMove()
        {
            var source=world.Spawn("musketeer",0,new Vector2(31,30));source.facing=Vector2.right;
            var target=world.Spawn("pike",1,new Vector2(40,30));world.Fog.Reveal(0,source.position,20);yield return null;
            var actor=FindSkin(source.id);Assert.IsNotNull(actor.Muzzle);
            var projectile=Fire(source,target);yield return null;
            var origin=actor.Muzzle.position;var line=ProjectileLine();
            Near(origin,line.GetPosition(1));
            TickFeedback();var flash=Flash();Near(origin,flash.position);

            source.position+=Vector2.up*8;source.facing=Vector2.left;actor.Muzzle.localPosition+=new Vector3(2,3,4);
            yield return null;
            Near(origin,line.GetPosition(1),"An in-flight shot must not follow the shooter's new root or bone position");
            Near(origin,flash.position);
            world.Time=10.5f;yield return null;
            var finish=new Vector3(target.position.x,world.SurfaceHeight(target.position)+.8f,target.position.y);
            var expected=Vector3.Lerp(origin,finish,.1f)+Vector3.up*(Mathf.Sin(Mathf.PI*.1f)*.15f);
            Near(expected,line.GetPosition(1));Near(origin,flash.position);
            Assert.AreEqual(new Vector2(31,30),projectile.start,"Presentation must not rewrite simulation projectile data");
            Assert.AreEqual(10,projectile.firedAt);Assert.AreEqual(15,projectile.hitAt);
        }

        [UnityTest] public IEnumerator MissingOrFogHiddenMuzzleRetainsLegacyOrigins()
        {
            foreach(bool missing in new[]{true,false})
            {
                skin.Asset.muzzlePath=missing?"":"Root/Tip/Muzzle";
                // Keep the previous source alive so the next spawn creates a new instance.
                var source=world.Spawn("musketeer",0,new Vector2(31,30));source.facing=Vector2.up;
                var target=world.Spawn("pike",1,new Vector2(34,30));world.Fog.Reveal(0,source.position,7);yield return null;
                var actor=FindSkin(source.id);
                if(missing)Assert.IsNull(actor.Muzzle);
                else
                {
                    Assert.IsNotNull(actor.Muzzle);actor.Muzzle.localPosition=new Vector3(65,1,65);
                    world.Fog.RestoreState(new int[world.Fog.CaptureState().Length]);world.Fog.Reveal(0,source.position,7);
                    Assert.AreNotEqual(VisibilityState.Visible,world.Fog.At(0,new Vector2(actor.Muzzle.position.x,actor.Muzzle.position.z)));
                }
                Fire(source,target);yield return null;
                var expected=new Vector3(source.position.x,world.SurfaceHeight(source.position)+1.25f,source.position.y);
                Near(expected,ProjectileLine().GetPosition(1));TickFeedback();
                var flashExpected=new Vector3(source.position.x,world.SurfaceHeight(source.position)+1.2f,source.position.y+.35f);
                Near(flashExpected,Flash().position);
                world.Projectiles.Clear();world.Time+=3;yield return null;
            }
        }

        [UnityTest] public IEnumerator InvisibleFireEventCannotInvokeAuthoredOriginOrSpawnFlash()
        {
            var source=world.Spawn("musketeer",0,new Vector2(31,30));world.Fog.Reveal(0,source.position,8);yield return null;
            var stage=new GameObject("Visibility-only feedback");stage.transform.SetParent(gameRoot.transform,false);
            var feedback=stage.AddComponent<CombatFeedback>();int resolved=0;
            feedback.Bind(world,0,stage.transform,(id,time)=>{resolved++;return new Vector3(31,2,30);});
            world.Emit("Fire",0,source.id,"Ranged");world.Events.Last().visibilityMask=0;
            world.Paused=false;feedback.Tick();world.Paused=true;
            Assert.AreEqual(0,resolved);Assert.AreEqual(0,feedback.ActiveCount);
            world.Emit("Fire",0,source.id,"Ranged");
            world.Fog.RestoreState(new int[world.Fog.CaptureState().Length]);
            world.Paused=false;feedback.Tick();world.Paused=true;
            Assert.AreEqual(0,resolved);Assert.AreEqual(0,feedback.ActiveCount);
        }

        [UnityTest] public IEnumerator ActualMeleeSiegeUsesContactAudioAndMeleeClipWithoutGunFlash()
        {yield return CheckActualSiege(true);}

        [UnityTest] public IEnumerator ActualRangedSiegeRetainsGunAudioFlashProjectileAndRangedClip()
        {yield return CheckActualSiege(false);}

        IEnumerator CheckActualSiege(bool melee)
        {
            game.enabled=false;game.Controls.enabled=false;world.Paused=false;
            var settings=game.Settings.Current;settings.subtitles=true;
            Assert.IsTrue(game.Settings.TryUpdate(settings,out var settingsError),settingsError);
            var simulation=new MatchSimulation(world);
            foreach(var guardian in world.Entities.Where(World.Guardian).ToArray())world.Remove(guardian);
            skin.AddMotion(UnitPoseState.Fire,SkinnedUnitAsset.Variant.Ranged,8);
            skin.AddMotion(UnitPoseState.Fire,SkinnedUnitAsset.Variant.Melee,-4);
            var source=world.Spawn("musketeer",0,new Vector2(70,25));
            var target=world.Spawn("house",1,new Vector2(80,25));float hp=target.hp;
            world.Fog.Tick(world.Entities);game.Controls.RestoreSelection(new[]{source.id});game.Controls.RestoreCamera(source.position,12);
            if(melee)Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.ToggleMode,actors=new[]{source.id}}).accepted);
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,actors=new[]{source.id},order=OrderKind.Attack,target=target.id,point=target.position}).accepted);
            int cursor=world.Events.Count;SimEvent shot=null;
            for(int i=0;i<100&&shot==null;i++)
            {
                Assert.IsTrue(simulation.Step());
                shot=world.Events.Skip(cursor).FirstOrDefault(e=>e.kind=="Fire"&&e.entity==source.id&&e.target==target.id);
                if(shot==null)yield return null;
            }
            Assert.IsNotNull(shot,"The actual simulation must attack the requested building");
            Assert.AreEqual("Siege",shot.message,"Damage category must stay Siege in both weapon modes");
            Assert.IsTrue(shot.hasFireMode);Assert.AreEqual(melee,shot.fireMelee);
            Assert.That(shot.amount,Is.EqualTo(source.def.siegeDamage).Within(.0001f));
            Assert.AreEqual(!melee,world.Projectiles.Any(p=>p.source==source.id&&p.firedAt==shot.time));
            string frozen=JsonUtility.ToJson(shot);
            // Model a newer projected unit state arriving alongside an older Fire event.
            // Consumers must use the event's frozen mode, not these now-opposite fields.
            source.shotMelee=!melee;source.forceMelee=!melee;
            yield return null;
            var actor=FindSkin(source.id);Assert.AreEqual(UnitPoseState.Fire,actor.CurrentState);
            Assert.AreEqual(melee?SkinnedUnitAsset.Variant.Melee:SkinnedUnitAsset.Variant.Ranged,actor.CurrentVariant);
            var feedback=game.View.GetComponentInChildren<CombatFeedback>();
            var flashes=feedback.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Flash or impact core"&&r.enabled).ToArray();
            Assert.AreEqual(melee?0:1,flashes.Length,"Melee siege must not produce a muzzle flash");
            if(!melee)Near(actor.Muzzle.position,flashes[0].transform.parent.position);
            game.Audio.ResetMatch();game.Audio.OnEvent(shot);
            Assert.AreEqual(1,game.Audio.PlayedCount);
            Assert.AreEqual(melee?EventAudio.SoundCategory.Melee:EventAudio.SoundCategory.Gun,game.Audio.LastCategory);
            game.Settings.Captions.Clear();game.Settings.Captions.OnEvent(world,0,shot);
            StringAssert.Contains(melee?"[Melee contact]":"[Gunfire]",game.Settings.Captions.Text);
            Assert.IsTrue(simulation.Step());yield return null;
            Assert.AreEqual(melee?SkinnedUnitAsset.Variant.Melee:SkinnedUnitAsset.Variant.Ranged,actor.CurrentVariant);
            Assert.That(skin.Tip(actor).localPosition.x*(melee?-1:1),Is.GreaterThan(0));
            for(int i=0;i<10&&!world.Events.Skip(cursor).Any(e=>e.kind=="Damage"&&e.entity==source.id&&e.target==target.id);i++)
            {Assert.IsTrue(simulation.Step());yield return null;}
            var damage=world.Events.Skip(cursor).First(e=>e.kind=="Damage"&&e.entity==source.id&&e.target==target.id);
            Assert.AreEqual("Siege",damage.message);Assert.That(hp-target.hp,Is.EqualTo(damage.amount).Within(.0001f));
            Assert.AreEqual(frozen,JsonUtility.ToJson(shot),"Presentation must leave the event and its damage data unchanged");
        }

        ProjectileState Fire(EntityState source,EntityState target)
        {
            world.Emit("Fire",source.owner,source.id,"Ranged");
            var shot=new ProjectileState{source=source.id,target=target.id,owner=source.owner,start=source.position,end=target.position,firedAt=world.Time,hitAt=world.Time+5};
            world.Projectiles.Add(shot);return shot;
        }
        void TickFeedback()
        {
            world.Paused=false;game.View.GetComponentInChildren<CombatFeedback>().Tick();world.Paused=true;
        }
        SkinnedUnitAnimation FindSkin(int id)=>game.View.GetComponentsInChildren<SkinnedUnitAnimation>(true)
            .Single(actor=>actor.transform.parent.name=="Entity "+id);
        LineRenderer ProjectileLine()=>game.View.GetComponentsInChildren<LineRenderer>().Single(line=>line.name=="Projectile");
        Transform Flash()=>game.View.GetComponentsInChildren<Transform>().Single(value=>value.name=="Pooled combat feedback");
        static void Near(Vector3 expected,Vector3 actual,string message=null)=>Assert.That(Vector3.Distance(expected,actual),Is.LessThan(.0003f),message);
    }
}
#endif
