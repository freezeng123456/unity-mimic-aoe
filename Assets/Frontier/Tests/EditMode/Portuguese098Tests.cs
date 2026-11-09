using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Portuguese098Tests
    {
        [Test]
        public void ACompletedPaidAgeDeliversOneWagonInEveryAgeAfterDiscovery()
        {
            var rules=Catalog.Load();
            var world=new World(rules,314159,World.Portuguese,"coast",5);
            int town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town").id;
            Assert.AreEqual(7,world.Entities.Count(e=>e.owner==0&&e.Worker));
            Assert.AreEqual(0,Wagons(world));
            for(int age=2;age<=5;age++)
            {
                var definition=rules.Age(age);
                var choice=world.AgeChoices(0,age)[0];
                world.Players[0].resources=definition.cost;
                Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town},choice=choice.id}));
                Assert.AreEqual(new Cost(),world.Players[0].resources);
                Assert.AreEqual(age-2,Wagons(world));
                world=World.Restore(rules,world.CaptureState());
                Advance(world,()=>world.Players[0].age==age&&Wagons(world)==age-1,definition.time+10);
                Assert.AreEqual(age-1,Wagons(world));
                Assert.AreEqual(age-1,world.Events.Count(e=>e.kind=="AgeRewardArrived"&&e.player==0&&e.message.Contains("Covered Wagon")));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FreeTownDeploymentSurvivesMovingAndBuildingCheckpoints(bool cancelFoundation)
        {
            var rules=Catalog.Load();
            var world=new World(rules,314159,World.Portuguese,"coast",5);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            world.Players[0].resources=rules.Age(2).cost;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=world.AgeChoices(0,2)[0].id}));
            Advance(world,()=>Wagons(world)==1,110);

            var wagon=world.Entities.Single(e=>e.owner==0&&e.def.id==World.CoveredWagon);
            int wagonId=wagon.id;
            world.Players[0].resources=new Cost();
            world.Fog.Reveal(0,town.position,23);
            var position=new[]{new Vector2(24,43),new Vector2(40,28),new Vector2(24,14),new Vector2(40,20)}
                .First(point=>world.CoveredWagonDeploymentReason(0,point,wagonId)=="");
            StringAssert.Contains("Need",world.CanBuild(0,"town",position));
            Assert.AreEqual("",world.CoveredWagonDeploymentReason(0,position,wagonId));
            var spent=world.Players[0].spent;
            var losses=world.Players[0].losses;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{wagonId},item="town",point=position}));
            Assert.AreEqual(OrderKind.DeployTown,wagon.orders.Peek().kind);
            world.Tick();
            world=World.Restore(rules,world.CaptureState());
            Advance(world,()=>world.Events.Any(e=>e.kind=="TownFoundationStarted"&&e.target==wagonId),60);
            var foundation=world.Entities.Single(e=>e.owner==0&&e.wagonFoundation);
            int id=foundation.id;
            Assert.IsFalse(world.Get(wagonId).Alive);
            Assert.AreEqual(position,foundation.position);
            Assert.AreEqual(spent,world.Players[0].spent);
            Assert.AreEqual(losses,world.Players[0].losses);
            Advance(world,()=>world.Get(id).construction>.1f,20);
            world=World.Restore(rules,world.CaptureState());

            if(cancelFoundation)
            {
                Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.CancelBuilding,actors=new[]{id}}));
                world=World.Restore(rules,world.CaptureState());
                Assert.IsFalse(world.Get(id).Alive);
                Assert.AreEqual(0,Wagons(world));
            }
            else
            {
                Advance(world,()=>world.Get(id).Complete,110);
                Assert.AreEqual(2,world.Entities.Count(e=>e.owner==0&&e.Alive&&e.Complete&&e.def.id=="town"));
                Assert.IsFalse(world.Get(id).wagonFoundation);
            }
            Assert.AreEqual(spent,world.Players[0].spent);
            Assert.AreEqual(new Cost(),world.Players[0].resources);
        }

        private static int Wagons(World world)=>world.Entities.Count(e=>e.owner==0&&e.Alive&&e.def.id==World.CoveredWagon);

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static void Advance(World world,System.Func<bool> completed,float seconds)
        {
            float deadline=world.Time+seconds;
            while(!completed()&&world.Time<deadline&&!world.IsMatchEnded)world.Tick();
            Assert.IsTrue(completed(),"Timed out at "+world.Time);
        }
    }
}
