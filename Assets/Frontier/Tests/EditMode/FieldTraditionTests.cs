using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FieldTraditionTests : TraditionScenario
    {
        [Test] public void MusterMarchesRealIdleInfantryAndLeavesHeldDefendersAtHome()
        {
            w=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            p.age=4;p.resources=new Cost(5000,5000,5000);
            var origin=town.position;
            var point=Enumerable.Range(16,8).SelectMany(radius=>Enumerable.Range(0,48)
                .Select(i=>origin+new Vector2(Mathf.Cos(i*Mathf.PI/24),Mathf.Sin(i*Mathf.PI/24))*radius))
                .Select(v=>new Vector2(Mathf.Round(v.x),Mathf.Round(v.y)))
                .First(v=>w.CanBuild(0,World.IncaTambo,v)=="");
            var station=w.Spawn(World.IncaTambo,0,point);
            var road=w.IncaRoads.Single();
            var volunteer=w.Spawn(World.IncaGuard,0,(road.Start+road.End)*.5f);
            var guard=At(World.IncaGuard,town,-5);
            Order(guard,OrderKind.Hold);
            float speed=w.IncaRoadSpeedFactor(volunteer);
            var start=volunteer.position;
            Use(station);
            Assert.AreEqual(start,volunteer.position);
            Assert.AreEqual(OrderKind.Move,volunteer.orders.Peek().kind);
            Assert.AreEqual(speed+.4f,w.IncaRoadSpeedFactor(volunteer),.001);
            Assert.IsTrue(guard.hold);Assert.IsEmpty(guard.orders);
            Until(()=>Vector2.Distance(volunteer.position,point)<7,180);
            w.Remove(station,1);
            Assert.AreEqual(1,w.IncaRoadSpeedFactor(volunteer));
            Assert.AreEqual(0,p.tradition.until);
        }

        [Test] public void WoodlandWatchRequiresHoldAndExposesAfterDamageOrCloseApproach()
        {
            var lodge=Begin("haudenosaunee",new Vector2(41,84));
            var archer=At(World.HaudArcher,lodge,7);
            var tree=At("tree",archer,2,0,-1);
            w.Tick();Use(lodge);
            w.Fog.Reveal(1,archer.position,12);
            Assert.IsTrue(w.IsVisible(1,archer));
            Order(archer,OrderKind.Hold);
            Assert.IsTrue(w.InWoodlandCover(archer));
            Assert.IsFalse(w.IsVisible(1,archer));
            w.ApplyDamage(archer,5,DamageKind.Ranged,1);
            Assert.IsTrue(w.IsVisible(1,archer));
            w.Time+=6.1f;
            Assert.IsFalse(w.IsVisible(1,archer));
            var close=At("coureur",archer,-3,0,1);
            Assert.IsTrue(w.IsVisible(1,archer));
            w.Remove(close);w.Remove(tree);
            Assert.IsFalse(w.InWoodlandCover(archer));
        }

        [Test] public void MutualSupportRequiresBothUnitsToStandAndBreaksOnMove()
        {
            var armory=Begin("usa");
            var regular=At(World.AmericanRegular,armory,6);
            var rifle=At(World.AmericanRifleman,armory,10);
            w.Tick();Use(armory);
            float range=w.RangedRange(rifle);
            Order(regular,OrderKind.Hold);
            Assert.IsFalse(w.FederalLine(regular));
            Order(rifle,OrderKind.Hold);
            Assert.AreEqual(range+3,w.RangedRange(rifle),.001);
            float hp=regular.hp;
            w.ApplyDamage(regular,40,DamageKind.Ranged,1);
            float resisted=hp-regular.hp;
            Order(rifle,OrderKind.Move,town);
            Assert.AreEqual(range,w.RangedRange(rifle),.001);
            hp=regular.hp;
            w.ApplyDamage(regular,40,DamageKind.Ranged,1);
            Assert.AreEqual(resisted+6,hp-regular.hp,.001);
        }

        [Test] public void StaffedWardSavesOneInfantrymanAndConsumesARealBedAcrossRestore()
        {
            var hall=Begin("malta",new Vector2(42,88));
            var soldier=At("malta_warden",hall,12);
            var second=At("malta_warden",hall,9);
            At("malta_surgeon",hall,-6);
            Use(hall);
            float before=p.resources.food;
            w.ApplyDamage(soldier,10000,DamageKind.Melee,1);
            Assert.IsTrue(soldier.Alive);
            Assert.AreEqual(before-45,p.resources.food);
            Assert.AreEqual(hall.id,soldier.garrisonedIn);
            Assert.AreEqual(.2f,soldier.hp/w.MaxHp(soldier),.001);
            Restore();soldier=w.Get(soldier.id);
            Assert.Contains(soldier.id,w.Get(hall.id).occupants);
            w.ApplyDamage(w.Get(second.id),10000,DamageKind.Melee,1);
            Assert.IsFalse(w.Get(second.id)?.Alive??false);
            Accept(new GameCommand{kind=CommandKind.Ungarrison,actors=new[]{hall.id}});
            Assert.AreEqual(0,soldier.garrisonedIn);
            Assert.Less(Vector2.Distance(soldier.position,hall.position),10);
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="FieldEvacuation"));
        }

        [Test] public void CampMovesToChiefAndPreservesDamageAndNavigation()
        {
            var tent=Begin("lakota",new Vector2(36,86));
            var chief=w.Entities.First(e=>e.owner==0&&e.def.id==World.LakotaWarChief);
            chief.position=tent.position+Vector2.right*7;
            w.Fog.Tick(w.Entities);
            Assert.IsFalse(w.Issue(w.TraditionCommand(0,tent)).accepted);
            chief.position=tent.position+Vector2.right*37;
            w.Fog.Tick(w.Entities);
            int version=w.Navigation.Version;
            tent.hp-=50;
            float before=tent.hp,wood=p.resources.wood;
            Use(tent);
            Assert.AreEqual(wood-20,p.resources.wood);
            Assert.AreEqual(before,tent.hp);
            Assert.Greater(w.Navigation.Version,version);
            Assert.LessOrEqual(Vector2.Distance(tent.position,chief.position),8.01f);
            Restore();
            Assert.Less(Vector2.Distance(w.Get(tent.id).position,tent.position),.001f);
        }
    }
}
