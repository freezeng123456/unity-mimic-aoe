using System.Collections;
using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class UnexploredMovementInputTests : NativeInputFixture
    {
        private EntityState Worker()=>game.World.Entities.First(e=>e.owner==0&&e.Worker&&e.garrisonedIn==0);
        private Vector2 Unexplored(float x,float y)=>new Vector2(x,y);
        private void AssertUnexplored(Vector2 p){Assert.AreEqual(VisibilityState.Unexplored,game.World.Fog.At(0,p),"destination must remain unexplored");}
        private IEnumerator QueueRight(Vector2 p){AssertWorldPoint(ScreenPoint(p));yield return Click(ScreenPoint(p),MouseButton.Right);}

        [UnityTest] public IEnumerator RightClickUnexploredGroundQueuesMoveAndAdvances()
        {
            var unit=Worker();unit.position=new Vector2(76,25);game.World.Fog.Tick(game.World.Entities);var destination=Unexplored(108,25);AssertUnexplored(destination);game.Controls.Focus(destination);var before=unit.position;game.Controls.Select(unit);
            yield return QueueRight(destination);Assert.IsTrue(unit.orders.Any(o=>o.kind==OrderKind.Move));
            for(int i=0;i<120;i++)game.World.Tick(.1f);
            Assert.Greater(Vector2.Distance(unit.position,before),.1f);Assert.Less(Vector2.Distance(unit.position,destination),3f);Assert.AreEqual(VisibilityState.Visible,game.World.Fog.At(0,destination));
        }

        [UnityTest] public IEnumerator AThenUnexploredGroundQueuesAttackMove()
        {
            var unit=Worker();unit.position=new Vector2(76,25);game.World.Fog.Tick(game.World.Entities);var destination=Unexplored(108,25);AssertUnexplored(destination);game.Controls.Focus(destination);game.Controls.Select(unit);yield return Press(Key.A);yield return Click(ScreenPoint(destination),MouseButton.Left);
            Assert.IsTrue(unit.orders.Any(o=>o.kind==OrderKind.AttackMove));
        }

        [UnityTest] public IEnumerator HiddenEnemyAtUnexploredGroundCannotBecomeAttackTarget()
        {
            var unit=Worker();unit.position=new Vector2(76,25);game.World.Fog.Tick(game.World.Entities);var destination=Unexplored(108,25);AssertUnexplored(destination);game.Controls.Focus(destination);var hidden=game.World.Spawn("pike",1,destination,true);Assert.IsFalse(game.World.IsVisible(0,hidden));game.Controls.Select(unit);
            yield return QueueRight(destination);Assert.IsTrue(unit.orders.Any(o=>o.kind==OrderKind.Move));Assert.IsFalse(unit.orders.Any(o=>o.kind==OrderKind.Attack&&o.target==hidden.id));
        }

        [UnityTest] public IEnumerator UnexploredMinimapLeftClickFocusesAndRightClickQueuesMove()
        {
            var minimap=session.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Interactive minimap");Assert.IsNotNull(minimap,"production minimap must be present");var p=RectTransformUtility.WorldToScreenPoint(null,minimap.TransformPoint(minimap.rect.center));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left));InputSystem.QueueStateEvent(mouse,new MouseState{position=p});yield return Ready();
            Assert.That(game.Controls.CameraFocus.x,Is.InRange(55,73));Assert.That(game.Controls.CameraFocus.y,Is.InRange(55,73));
            var unit=Worker();unit.position=new Vector2(76,25);game.World.Fog.Tick(game.World.Entities);game.Controls.Select(unit);var destination=Unexplored(108,25);AssertUnexplored(destination);var local=minimap.rect;var q=RectTransformUtility.WorldToScreenPoint(null,minimap.TransformPoint(new Vector2(Mathf.Lerp(local.xMin,local.xMax,destination.x/128f),Mathf.Lerp(local.yMin,local.yMax,destination.y/128f))));
            yield return Click(q,MouseButton.Right);Assert.IsTrue(unit.orders.Any(o=>o.kind==OrderKind.Move));
        }

        [UnityTest] public IEnumerator ExpandedMapKeepsOrdersAndFocusAlignedAtLargeHudScale()
        {
            var settings=game.Settings.Current;
            settings.uiScale=1.3f;
            Assert.IsTrue(game.Settings.TryUpdate(settings,out var error),error);
            // Saving preferences clears transient input for 220 ms. Exercise a
            // fresh gesture after that barrier, with no pause after pressing zoom.
            yield return new WaitForSecondsRealtime(.25f);
            var unit=Worker();unit.position=new Vector2(76,25);
            game.World.Fog.Tick(game.World.Entities);game.Controls.Select(unit);
            yield return Ready();
            var map=session.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Interactive minimap");
            var toggle=session.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Chart scale");
            Vector2 OnChart(float u,float v)=>RectTransformUtility.WorldToScreenPoint(null,
                map.TransformPoint(Rect.NormalizedToPoint(map.rect,new Vector2(u,v))));
            var corner=OnChart(1,1);
            yield return Click(ButtonCenter(toggle));
            Assert.Greater(OnChart(1,1).x,corner.x+1);
            Assert.IsTrue(game.Hud.BlocksCameraEdgePan(OnChart(.5f,.5f)));
            Assert.IsFalse(game.Hud.TryMinimapPoint(ButtonCenter(toggle),out _));
            yield return Click(OnChart(.25f,.75f));
            Assert.Less(Vector2.Distance(game.Controls.CameraFocus,new Vector2(32,96)),.1f);
            var target=Unexplored(108,25);
            yield return Click(OnChart(target.x/128,target.y/128),MouseButton.Right);
            Assert.IsTrue(unit.orders.Any(o=>o.kind==OrderKind.Move&&Vector2.Distance(o.point,target)<.2f));
            yield return Click(ButtonCenter(toggle));
            Assert.Less(Vector2.Distance(OnChart(1,1),corner),.1f);
        }

        [UnityTest] public IEnumerator ScoutRouteStaysChartedWithoutKeepingEnemyUnitsVisible()
        {
            var world=game.World;
            var scout=Worker();
            Vector2 start=new Vector2(76,25),destination=new Vector2(108,25);
            Vector2 enemyPosition=new Vector2(109,28),terrainPoint=new Vector2(108,22);
            scout.position=start;
            var enemy=world.Spawn("pike",1,enemyPosition,true);
            enemy.hold=true;
            world.Fog.Tick(world.Entities);
            game.Controls.Select(scout);
            var minimap=session.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Interactive minimap");
            var map=game.View.Minimap;
            var unknown=new Color32(12,23,30,255);
            var settings=game.Settings.Current;
            var visibleTerrain=new Color32[2];
            var visibleEnemy=new Color32[2];
            string evidence=System.Environment.GetEnvironmentVariable("FRONTIER_MINIMAP_REVIEW");

            AssertUnexplored(terrainPoint);
            yield return CaptureStyles("unexplored");
            yield return Click(MinimapPoint(destination),MouseButton.Right);
            Assert.IsTrue(scout.orders.Any(o=>o.kind==OrderKind.Move));
            for(int i=0;i<120&&Vector2.Distance(scout.position,destination)>1;i++)world.Tick(.1f);
            Assert.Less(Vector2.Distance(scout.position,destination),1.1f);
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(0,terrainPoint));
            Assert.IsTrue(world.IsVisible(0,enemy));
            yield return CaptureStyles("visible");

            yield return Click(MinimapPoint(start),MouseButton.Right);
            Assert.IsTrue(scout.orders.Any(o=>o.kind==OrderKind.Move));
            for(int i=0;i<120&&Vector2.Distance(scout.position,start)>1;i++)world.Tick(.1f);
            Assert.Less(Vector2.Distance(scout.position,start),1.1f);
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,terrainPoint));
            Assert.IsFalse(world.IsVisible(0,enemy));
            yield return CaptureStyles("explored");

            Vector2 MinimapPoint(Vector2 point)
            {
                var rect=minimap.rect;
                var location=new Vector2(Mathf.Lerp(rect.xMin,rect.xMax,point.x/128),
                    Mathf.Lerp(rect.yMin,rect.yMax,point.y/128));
                return RectTransformUtility.WorldToScreenPoint(null,minimap.TransformPoint(location));
            }
            Color32 MapPixel(Vector2 position)
                =>map.GetPixel(Mathf.RoundToInt(position.x*map.width/128),Mathf.RoundToInt(position.y*map.height/128));
            int Brightness(Color32 color)=>color.r+color.g+color.b;
            IEnumerator CaptureStyles(string phase)
            {
                foreach(bool contrast in new[]{false,true})
                {
                    int styleIndex=contrast?1:0;
                    var style=contrast?"contrast":"standard";
                    settings.highContrastMinimap=contrast;
                    Assert.IsTrue(game.Settings.TryUpdate(settings,out var error),error);
                    yield return new WaitForSecondsRealtime(.4f);
                    if(!string.IsNullOrWhiteSpace(evidence))
                    {
                        Directory.CreateDirectory(evidence);
                        File.WriteAllBytes(Path.Combine(evidence,style+"-"+phase+".png"),map.EncodeToPNG());
                    }
                    var terrain=MapPixel(terrainPoint);
                    if(phase=="unexplored")Assert.AreEqual(unknown,terrain,style);
                    else if(phase=="visible")
                    {
                        visibleTerrain[styleIndex]=terrain;
                        visibleEnemy[styleIndex]=MapPixel(enemyPosition);
                    }
                    else
                    {
                        Assert.Greater(Brightness(terrain),Brightness(unknown),style);
                        Assert.Less(Brightness(terrain),Brightness(visibleTerrain[styleIndex]),style);
                        Assert.AreNotEqual(visibleEnemy[styleIndex],MapPixel(enemyPosition),style);
                    }
                }
            }
        }

        [UnityTest] public IEnumerator RightClickOnChartedMineRechecksBeforeGatheringOrClearingIt()
        {
            var world=game.World;
            Vector2 start=new Vector2(76,25),site=new Vector2(108,26);
            var worker=Worker();worker.position=start;
            var scout=world.Spawn("explorer",0,new Vector2(76,19));
            var mine=world.Spawn("mine",-1,site);
            world.Tick(.1f);
            AssertUnexplored(site);
            var survey=new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.SurveyResource,
                actors=new[]{worker.id},target=mine.id,point=site};
            Assert.IsFalse(world.Issue(survey).accepted,"An unscouted mine is not an order target");
            var minimap=session.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Interactive minimap");
            var rect=minimap.rect;
            var local=new Vector2(Mathf.Lerp(rect.xMin,rect.xMax,site.x/128),Mathf.Lerp(rect.yMin,rect.yMax,site.y/128));
            Vector2 click=RectTransformUtility.WorldToScreenPoint(null,minimap.TransformPoint(local));
            string capture=System.Environment.GetEnvironmentVariable("FRONTIER_RESOURCE_MEMORY_REVIEW");
            yield return new WaitForSecondsRealtime(.4f);
            SaveMap("unknown");

            Move(scout,new Vector2(108,20));Step(125);
            Assert.IsTrue(world.IsVisible(0,mine));
            yield return new WaitForSecondsRealtime(.4f);
            SaveMap("seen");
            Move(scout,new Vector2(76,19));Step(125);
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,site));
            Assert.IsTrue(world.ResourcesLastSeenBy(0).Any(s=>s.id==mine.id));
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsNotNull(Ghost());
            SaveMap("remembered");

            game.Controls.Select(worker);
            yield return Click(click,MouseButton.Right);
            Assert.AreEqual(OrderKind.SurveyResource,worker.orders.Peek().kind);
            Assert.AreEqual(mine.id,worker.orders.Peek().target);
            float coins=world.Players[0].gathered.coin;
            for(int i=0;i<180&&world.Players[0].gathered.coin<=coins;i++)world.Tick(.1f);
            Assert.Greater(world.Players[0].gathered.coin,coins);
            Assert.AreEqual(OrderKind.Gather,worker.orders.Peek().kind);

            Move(worker,start);Step(125);
            Assert.AreEqual(VisibilityState.Explored,world.Fog.At(0,site));
            var enemy=world.Spawn(world.WorkerDefinition(1).id,1,site+Vector2.up*2);
            mine.remaining=1;
            Step(6);
            Assert.IsTrue(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Gather,
                actors=new[]{enemy.id},target=mine.id,point=site}).accepted);
            for(int i=0;i<70&&mine.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(mine.Alive);
            Assert.IsTrue(world.ResourcesLastSeenBy(0).Any(s=>s.id==mine.id),"Hidden depletion cannot erase charted knowledge");
            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsNotNull(Ghost());
            SaveMap("depleted-in-fog");

            var restored=World.Restore(world.Rules,world.CaptureState());
            Assert.IsTrue(restored.ResourcesLastSeenBy(0).Any(s=>s.id==mine.id));
            yield return Click(click,MouseButton.Right);
            Assert.AreEqual(OrderKind.SurveyResource,worker.orders.Peek().kind);
            Step(125);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.AreEqual(VisibilityState.Visible,world.Fog.At(0,site));
            Assert.IsFalse(world.ResourcesLastSeenBy(0).Any(s=>s.id==mine.id));
            Assert.IsNull(Ghost());
            Assert.IsEmpty(worker.orders,"Reaching an exhausted site finishes the survey");
            SaveMap("rechecked");

            Transform Ghost()=>session.GetComponentsInChildren<Transform>()
                .SingleOrDefault(t=>t.name=="Remembered resource "+mine.id);
            void Step(int count){for(int i=0;i<count;i++)world.Tick(.1f);}
            void Move(EntityState actor,Vector2 point)
            {
                var result=world.Issue(new GameCommand{player=actor.owner,kind=CommandKind.Order,order=OrderKind.Move,
                    actors=new[]{actor.id},point=point});
                Assert.IsTrue(result.accepted,result.reason);
            }
            void SaveMap(string phase)
            {
                if(string.IsNullOrEmpty(capture))return;
                Directory.CreateDirectory(capture);
                File.WriteAllBytes(Path.Combine(capture,"mine-"+phase+".png"),game.View.Minimap.EncodeToPNG());
            }
        }
    }
}
