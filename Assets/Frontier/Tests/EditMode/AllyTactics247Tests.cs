using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class AllyTactics247Tests
    {
        World world;
        MatchSimulation simulation;
        static readonly Vector2 Site=new Vector2(66,62);

        [SetUp] public void SetUp()
        {
            world=new World(Catalog.Load(),314159,new[]{"coast","river","france","ottoman"},
                new[]{0,1,0,1},5,MapTopology.Frontier);
            world.Players[2].age=2;
            simulation=new MatchSimulation(world,2);
        }

        EntityState Building(int player)
        {
            var building=world.Spawn("house",player,Site);
            world.Fog.Reveal(0,building.position,14);
            return building;
        }

        EntityState[] Soldiers(Vector2 position,int count=6)=>world.Navigation.FormationSlots(position,count,2f)
            .Select(point=>world.Spawn("musketeer",2,point)).ToArray();

        static GameCommand Request(AllyTactic tactic,Vector2 point,int ally=2)
            =>new GameCommand{player=0,kind=CommandKind.RequestAllyTactic,target=ally,index=(int)tactic,point=point};

        static AllyTacticSnapshot Mission(MatchSimulation sim)=>sim.CaptureState().controllers.Single().armyPlan.allyTactics.Single();

        [Test] public void ASelectedEnemyBuildingTakesDamageAndTheSquadSurvivesSaveAndReplay()
        {
            var building=Building(1);
            Soldiers(Site+new Vector2(-9,-1));
            var identity=ReplayIdentity.Create(world.Rules,"0.25.0","ally-tactics","ally-tactics-tests");
            using var recorder=new ReplayRecorder(simulation,identity,segmentId:"ally-attack-247");
            var result=recorder.Issue(Request(AllyTactic.Attack,building.position));
            Assert.IsTrue(result.accepted,result.reason);
            var mission=Mission(simulation);
            Assert.AreEqual(building.id,mission.building);
            Assert.AreEqual(4,mission.squad.Length);
            var cold=MatchSimulation.Restore(World.Restore(world.Rules,world.CaptureState()),SnapshotCodec.Clone(simulation.CaptureState()));
            CollectionAssert.AreEqual(mission.squad,Mission(cold).squad);
            float initialHp=building.hp;
            for(int i=0;i<160&&building.hp==initialHp;i++)
            {
                Assert.IsTrue(simulation.Step());
                Assert.IsTrue(cold.Step());
            }
            Assert.Less(building.hp,initialHp,"The squad should hit the selected building");
            Assert.AreEqual(building.hp,cold.World.Get(building.id).hp);
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.target==building.id&&mission.squad.Contains(e.entity)));
            using var replay=new ReplaySession(world.Rules,recorder.Capture(),identity);
            replay.Advance(200);
            Assert.IsTrue(replay.Verified,replay.Error);
            Assert.AreEqual(building.hp,replay.World.Get(building.id).hp);
        }

        [Test] public void ADefenseSquadArrivesAndHoldsAtTheMarkedAllyBuilding()
        {
            var building=Building(0);
            Soldiers(Site+new Vector2(-17,2));
            var result=simulation.Issue(Request(AllyTactic.Defend,building.position));
            Assert.IsTrue(result.accepted,result.reason);
            var squad=Mission(simulation).squad;
            int Held()=>squad.Count(id=>world.Get(id) is EntityState unit&&unit.Alive&&unit.hold&&
                (unit.position-building.position).sqrMagnitude<8*8);
            for(int i=0;i<240&&Held()<2;i++)Assert.IsTrue(simulation.Step());
            Assert.GreaterOrEqual(Held(),2,"The squad must reach the location and hold it");
            var raider=world.Spawn("musketeer",1,building.position+Vector2.right*6);
            var hp=raider.hp;
            for(int i=0;i<100&&raider.hp>=hp;i++)Assert.IsTrue(simulation.Step());
            Assert.Less(raider.hp,hp,"The squad must engage enemies at the protected site");
        }

        [Test] public void AHomeRaidEndsTheRequestAndRecallsTheSameSquad()
        {
            var building=Building(1);
            Soldiers(Site+new Vector2(-12,1));
            var result=simulation.Issue(Request(AllyTactic.Attack,building.position));
            Assert.IsTrue(result.accepted,result.reason);
            var squad=Mission(simulation).squad;
            var home=world.OpeningTownPosition(2);
            var enemy=world.Spawn("musketeer",1,world.Navigation.NearestWalkable(home+new Vector2(4,0)));
            world.Fog.Reveal(2,enemy.position,8);
            for(int i=0;i<60&&!world.Events.Any(e=>e.kind=="AllyTacticEnded");i++)Assert.IsTrue(simulation.Step());
            var ended=world.Events.Last(e=>e.kind=="AllyTacticEnded");
            StringAssert.Contains("defend home",ended.message);
            Assert.IsEmpty(simulation.CaptureState().controllers.Single().armyPlan.allyTactics);
            Assert.IsTrue(squad.Any(id=>world.Get(id).orders.Any(order=>order.kind==OrderKind.AttackMove&&
                (order.point-enemy.position).sqrMagnitude<9)));
        }

        [Test] public void AnEmptySiteAFoggedSiteAnEnemyRecipientAndInsufficientTroopsAreRejected()
        {
            var target=world.Spawn("house",1,Site);
            var request=Request(AllyTactic.Attack,target.position);
            Assert.IsFalse(simulation.Issue(request).accepted);
            world.Fog.Reveal(0,target.position,10);
            StringAssert.Contains("six available",simulation.Issue(request).reason);
            Assert.IsFalse(simulation.Issue(Request(AllyTactic.Attack,target.position,1)).accepted);
            Assert.IsFalse(simulation.Issue(Request(AllyTactic.Attack,new Vector2(8,120))).accepted);
            Soldiers(Site+new Vector2(-13,0));
            world.Players[2].age=1;
            StringAssert.Contains("first era",simulation.Issue(request).reason);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="AllyTacticAccepted"));
        }
    }
}
