using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class DistrictPresentationTests : NativeInputFixture
    {
        Transform Standard => game.View.transform.Find("Transient Effects/Active district standard");

        [UnityTest]
        public IEnumerator MirroredVillagesUpgradeIndependentlyAndFlyOnlyTheObserversStandard()
        {
            game.PlayerCivilization = game.OpponentCivilization = "chinese";
            game.SelectedMap = MapTopology.Frontier;
            game.StartMatch();
            var world = game.World;
            var west = SpawnHere("village",0,new Vector2(70,24));
            var east = SpawnHere("village",0,new Vector2(80,24));
            var other = SpawnHere("village",1,new Vector2(70,35));
            SpawnHere("village",1,new Vector2(80,35));
            world.Fog.Reveal(0,new Vector2(75,30),24);
            world.Players[0].age=2;
            world.Players[1].age=4;
            Assert.IsTrue(world.Issue(world.TraditionCommand(1,other)).accepted);
            int navigation=world.Navigation.Version;
            yield return new WaitForSecondsRealtime(.47f);

            var roads=game.View.GetComponentsInChildren<MeshRenderer>()
                .Where(x=>x.name=="chinese settlement streets").ToArray();
            Assert.AreEqual(2,roads.Length);
            float Finish(Renderer road)
            {
                var properties=new MaterialPropertyBlock();
                road.GetPropertyBlock(properties);
                return properties.GetVector("_Paving").z;
            }
            Assert.Less(Finish(roads[0]),Finish(roads[1]));
            var firstRoad=roads[0].GetComponent<MeshFilter>().sharedMesh;
            Assert.IsTrue(Standard==null || !Standard.gameObject.activeInHierarchy);
            world.Players[0].age=4;
            Assert.IsTrue(world.Issue(world.TraditionCommand(0,west)).accepted);
            yield return new WaitForSecondsRealtime(.47f);
            Assert.AreEqual(Finish(roads[0]),Finish(roads[1]));
            Assert.AreSame(firstRoad,roads[0].GetComponent<MeshFilter>().sharedMesh);
            Assert.IsTrue(Standard.gameObject.activeInHierarchy);
            Assert.IsEmpty(Standard.GetComponentsInChildren<Collider>());
            Assert.Less(Mathf.Abs(Standard.position.x-west.position.x),west.def.width);
            var old=Standard;
            world.Players[0].tradition.readyAt=0;
            Assert.IsTrue(world.Issue(world.TraditionCommand(0,east)).accepted);
            yield return Ready();
            Assert.AreSame(old,Standard);
            Assert.Less(Mathf.Abs(Standard.position.x-east.position.x),east.def.width);
            world.Players[0].tradition.readyAt=0;
            Assert.IsTrue(world.Issue(world.TraditionCommand(0,east)).accepted);
            yield return Ready();
            Assert.IsFalse(Standard.gameObject.activeInHierarchy);
            Assert.AreEqual(navigation,world.Navigation.Version);
        }

        [UnityTest]
        public IEnumerator TimedTownActionDoesNotLeaveAFlagThroughoutTheCooldown()
        {
            game.PlayerCivilization="river";
            game.StartMatch();
            var world=game.World;
            world.Players[0].age=3;
            var bank=SpawnHere("bank",0);
            Assert.IsTrue(world.Issue(world.TraditionCommand(0,bank)).accepted);
            yield return Ready();
            Assert.IsTrue(Standard.gameObject.activeInHierarchy);
            for(int i=0;i<60;i++)world.Tick(.1f);
            yield return Ready();
            Assert.IsFalse(Standard.gameObject.activeInHierarchy);
            Assert.Greater(world.Players[0].tradition.readyAt, world.Time);
        }
    }
}
