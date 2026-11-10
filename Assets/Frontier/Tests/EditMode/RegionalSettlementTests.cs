using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class RegionalSettlementTests
    {
        [TestCase(MapTopology.Highlands,"somali_caravans",false)]
        [TestCase(MapTopology.Sahel,"berber_caravans",true)]
        public void PaidAllianceRecruitsAndUpgradesItsOwnUnitAfterSaveRestore(string map,string faction,bool speedUpgrade)
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",5,map);
            var state=world.NeutralAllies.Single(ally=>ally.id==faction);
            var definition=world.NeutralDefinition(faction);
            Assert.AreEqual(world.TradeSockets[1].entity,state.site);
            Assert.IsNull(world.NeutralAllies.Find(ally=>ally.id=="highland_covenant"));
            var player=world.Players[0];
            var unit=world.Rules.Entity(definition.unit);
            var tech=world.Rules.Tech(definition.tech);
            Assert.AreEqual(speedUpgrade?3:2,unit.age);
            var socket=world.Get(state.site);
            var post=world.Spawn("trade_post",0,socket.position);
            world.Spawn("villager",0,socket.position+new Vector2(0,-5));
            world.Fog.Tick(world.Entities);
            player.resources=new Cost(1000,1000,1000);
            var before=player.resources;
            Accept(Service(world,state,CommandKind.NeutralAlliance));
            Assert.AreEqual(before+definition.allianceCost*-1,player.resources);
            Until(world,()=>state.owner==0,definition.allianceSeconds+1);
            StringAssert.Contains("Requires age",Service(world,state,CommandKind.NeutralRecruit).reason);
            player.age=unit.age;
            before=player.resources;
            Accept(Service(world,state,CommandKind.NeutralRecruit));
            Assert.AreEqual(before+world.UnitCost(0,unit)*-1,player.resources);
            Assert.AreEqual(unit.population,player.reservedPopulation);
            world=World.Restore(world.Rules,SnapshotCodec.Clone(world.CaptureState()));
            state=world.NeutralAt(socket.id);
            player=world.Players[0];
            Assert.AreEqual(post.id,state.post);
            Until(world,()=>state.jobs.Count==0,unit.time+2);
            var recruit=world.Entities.Single(entity=>entity.Alive&&entity.owner==0&&entity.def.id==unit.id);
            Assert.AreEqual(0,player.reservedPopulation);
            float original=speedUpgrade?world.Speed(recruit):world.Attack(recruit);
            var ordinary=world.Spawn("musketeer",0,new Vector2(27,40));
            float ordinaryStat=speedUpgrade?world.Speed(ordinary):world.Attack(ordinary);
            before=player.resources;
            Accept(Service(world,state,CommandKind.NeutralResearch));
            Assert.AreEqual(before+tech.cost*-1,player.resources);
            Until(world,()=>player.technologies.Contains(tech.id),tech.time+2);
            Assert.AreEqual(original*1.15f,speedUpgrade?world.Speed(recruit):world.Attack(recruit),.0001f);
            Assert.AreEqual(ordinaryStat,speedUpgrade?world.Speed(ordinary):world.Attack(ordinary));
        }

        [Test]
        public void OrdinaryAndScenarioOpeningsAcceptOnlyTheDeclaredSocketBindings()
        {
            var rules=Catalog.Load();
            var plain=new World(rules);
            CollectionAssert.AreEqual(new[]{"river_guild","highland_covenant","coastal_league"},plain.NeutralAllies.Select(ally=>ally.id));
            var world=new World(rules,314159,"france","ottoman",5,MapTopology.Sahel);
            var snapshot=world.CaptureState();
            snapshot.neutralAllies[1].id="somali_caravans";
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,snapshot));
            snapshot=world.CaptureState();
            (snapshot.neutralAllies[0].site,snapshot.neutralAllies[1].site)=(snapshot.neutralAllies[1].site,snapshot.neutralAllies[0].site);
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,snapshot));
            var scenario=ScenarioEditorSession.FromMap(rules,MapTopology.Sahel,314159,2);
            Assert.AreEqual("berber_caravans",scenario.neutralBindings.Single(binding=>binding.socketId=="socket-1").definition);
            scenario.neutralBindings.Single(binding=>binding.socketId=="socket-1").definition="somali_caravans";
            var custom=new World(rules,scenario,new[]{"coast","coast"},new[]{0,1},5);
            Assert.IsNotNull(custom.NeutralAllies.Find(ally=>ally.id=="somali_caravans"));
        }

        [Test]
        public void SahelCanResumeARealCaravanAtItsLastWaypoint()
        {
            var world=new World(Catalog.Load(),314159,"france","ottoman",5,MapTopology.Sahel);
            var snapshot=world.CaptureState();
            for(int step=0;step<1600&&snapshot.caravanWaypoint!=world.TradeRoute.Length-1;step++)
            {
                world.Tick(.1f);
                if(step%10==0)snapshot=world.CaptureState();
            }
            Assert.AreEqual(world.TradeRoute.Length-1,snapshot.caravanWaypoint);
            Assert.GreaterOrEqual(snapshot.caravanWaypoint,world.Rules.landmarks.route.Length);
            var restored=World.Restore(world.Rules,SnapshotCodec.Clone(snapshot));
            Assert.AreEqual(snapshot.caravanWaypoint,restored.CaptureState().caravanWaypoint);
            Assert.AreEqual(snapshot.caravanPosition,restored.CaravanPosition);
        }

        private static CommandResult Service(World world,NeutralAllianceState state,CommandKind kind)
            =>world.Issue(new GameCommand{player=0,target=state.site,kind=kind});

        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static void Until(World world,Func<bool> done,float seconds)
        {
            for(int step=0;step<Mathf.CeilToInt(seconds*10)&&!done();step++)world.Tick(.1f);
            Assert.IsTrue(done(),"Settlement service timed out");
        }
    }
}
