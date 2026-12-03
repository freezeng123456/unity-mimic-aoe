using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaRavineRunnerTests
    {
        private World world;
        private EntityState town=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");

        [SetUp] public void Start()
        {
            world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            world.Players[0].age=2;
        }

        [Test] public void SprintRequiresOwnershipAndPreservesDurationAndCooldownAcrossRestore()
        {
            var runner=world.Spawn(World.IncaRavineRunner,0,town.position-Vector2.up*6);
            var guard=world.Spawn(World.IncaGuard,0,town.position+Vector2.right*6);
            float regular=world.Speed(runner);
            Assert.IsFalse(world.Issue(new GameCommand{player=1,kind=CommandKind.RavineSprint,actors=new[]{runner.id}}).accepted);
            Assert.IsTrue(Sprint(runner.id,runner.id,guard.id).accepted);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="RavineSprint"));
            Assert.That(world.Speed(runner),Is.EqualTo(regular+World.RavineSprintSpeed).Within(.001f));
            Steps(12);
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            runner=world.Get(runner.id);
            Assert.IsTrue(World.RavineSprintActive(runner,world.Time));
            Assert.IsFalse(Sprint(runner.id).accepted);
            Steps(35);
            Assert.That(world.Speed(runner),Is.EqualTo(regular).Within(.001f));
            Assert.IsFalse(Sprint(runner.id).accepted);
            while(world.Time<runner.ravineSprintReadyAt)world.Tick();
            Assert.IsTrue(Sprint(runner.id).accepted);
        }

        [Test] public void ActualAttacksDistinguishCannonLightInfantryAndHeavyInfantry()
        {
            Check("cannon",1.8f);
            Check("skirmisher",1.4f);
            Check("pike",.75f);

            void Check(string definition,float factor)
            {
                var point=town.position+Vector2.right*7;
                var runner=world.Spawn(World.IncaRavineRunner,0,point);
                var enemy=world.Spawn(definition,1,point+Vector2.up*1.3f);
                world.Fog.Reveal(0,enemy.position,6);
                Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                    actors=new[]{runner.id},target=enemy.id}).accepted);
                Steps(9);
                var fire=world.Events.First(e=>e.kind=="Fire"&&e.entity==runner.id&&e.target==enemy.id);
                Assert.IsTrue(fire.fireMelee);
                Assert.AreEqual(18*factor,fire.amount,.01f);
                var damage=world.Events.First(e=>e.kind=="Damage"&&e.entity==runner.id&&e.target==enemy.id);
                Assert.That(damage.amount,Is.EqualTo(fire.amount*(1-world.MeleeResistance(enemy))).Within(.01f));
                world.Remove(enemy);world.Remove(runner);
            }
        }

        [TestCase(1,1)] [TestCase(4,1)] [TestCase(4,3)]
        public void ArmyDistinguishesAnIsolatedRunnerFromASquadAgainstAScreen(int escorts,int runners)
        {
            var layout=FindOpenApproach();
            var guard=world.Spawn(World.IncaGuard,0,layout.start-Vector2.up*1.8f);
            var cannon=world.Spawn("cannon",1,layout.gun);
            var screen=world.Spawn("pike",1,Vector2.Lerp(layout.start,layout.gun,.64f));
            var troopLine=new List<EntityState>{guard};
            var visible=new List<EntityState>{screen,cannon};
            for(int i=0;i<runners;i++)
                troopLine.Add(world.Spawn(World.IncaRavineRunner,0,layout.start+Vector2.up*i*.83f));
            for(int i=1;i<escorts;i++)
                visible.Add(world.Spawn("skirmisher",1,cannon.position+new Vector2(i*.68f,2+i*.7f)));
            world.Fog.Reveal(0,cannon.position,12);
            var difficulty=AiDifficultyProfile.From(world.Rules,"standard");
            var army=new AiArmyPlan072(world,0,difficulty);
            var water=new AiWaterEconomy(world,0);
            var revolution=new AiRevolution071(world,0,difficulty);
            var economy=new AiCivilizationEconomy(world,0);
            var search=new AiSearchPlan(world,0,world.OpeningTownPosition(1));
            var own=world.Entities.Where(e=>e.owner==0&&e.Alive).ToList();
            army.Review(own,troopLine,visible,layout.gun,true,search,water,revolution,economy);
            var runner=troopLine[1];
            var orders=runner.orders.ToArray();
            Assert.AreEqual(AiArmyPhase072.Defend,army.Phase);
            Assert.AreEqual(OrderKind.AttackMove,guard.orders.Single().kind);
            if(escorts>=4&&runners<3)
            {
                Assert.IsFalse(orders.Any(order=>order.kind==OrderKind.Attack));
                Assert.IsFalse(World.RavineSprintActive(runner,world.Time));
                Assert.IsFalse(world.Events.Any(e=>e.kind=="IncaCounterBattery"));
                return;
            }
            Assert.AreEqual(2,orders.Length);
            Assert.AreEqual(OrderKind.Move,orders[0].kind);
            Assert.AreEqual(OrderKind.Attack,orders[1].kind);
            Assert.AreEqual(cannon.id,orders[1].target);
            Assert.That(Vector2.Distance(orders[0].point,screen.position),Is.GreaterThan(4));
            Assert.IsTrue(World.RavineSprintActive(runner,world.Time));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="IncaCounterBattery"&&e.target==cannon.id&&e.amount==1));
            Assert.AreEqual(runners,troopLine.Count(unit=>unit.orders.Any(order=>order.kind==OrderKind.Attack&&order.target==cannon.id)));
        }

        private (Vector2 start,Vector2 gun) FindOpenApproach()
        {
            for(int angle=0;angle<24;angle++)
            {
                float r=angle*Mathf.PI/12;
                Vector2 facing=new Vector2(Mathf.Cos(r),Mathf.Sin(r)),side=new Vector2(-facing.y,facing.x);
                Vector2 start=town.position+facing*9,gun=start+facing*14;
                foreach(int sideSign in new[]{-1,1})
                {
                    var flank=gun-facing*2.6f+side*(sideSign*7.6f);
                    var nav=world.Navigation;
                    if(nav.ClearLine(start,gun,.75f)&&nav.IsWalkable(flank,.37f)&&
                        nav.ClearLine(start,flank,.37f)&&nav.ClearLine(flank,gun,.37f))return (start,gun);
                }
            }
            Assert.Fail("The frontier fixture needs a walkable side approach");
            return default;
        }
        private void Steps(int count){for(int i=0;i<count;i++)world.Tick();}
        private CommandResult Sprint(params int[] actors)=>
            world.Issue(new GameCommand{player=0,kind=CommandKind.RavineSprint,actors=actors});
    }
}
