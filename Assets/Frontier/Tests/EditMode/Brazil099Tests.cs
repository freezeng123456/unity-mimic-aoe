using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class Brazil099Tests
    {
        [Test]
        public void PaidBrazilRevolutionConvertsInPlaceAndDeliversOnlyTheReinforcementsThatFit()
        {
            var world=Prepare(out int town);
            var settlers=world.Entities.Where(e=>e.owner==0&&e.Alive&&e.Worker).ToArray();
            var originalIds=settlers.Select(e=>e.id).ToArray();
            settlers[0].hp=world.MaxHp(settlers[0])*.5f;
            var fillers=new System.Collections.Generic.List<int>();
            int available=world.Players[0].populationCap-world.Players[0].usedPopulation;
            for(int i=0;i<available;i++)
                fillers.Add(world.Spawn("musketeer",0,new Vector2(8+2*(i%8),8+2*(i/8))).id);

            var rule=world.RevolutionDefinition(0);
            Assert.AreEqual(World.BrazilRevolution,rule.id);
            Assert.AreEqual(world.Rules.Entity("revolutionary").damage*.5f,world.Rules.Entity(rule.unit).damage);
            var balance=world.Players[0].resources;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Revolution,actors=new[]{town}}));
            Assert.AreEqual(balance+rule.cost*-1,world.Players[0].resources);
            Assert.AreEqual(0,CountVolunteers(world));
            world.Tick();
            world=World.Restore(world.Rules,world.CaptureState());
            Advance(world,()=>world.Players[0].politicalPhase==PoliticalPhase.Revolutionary,rule.time+2);
            Assert.AreEqual(4,world.Players[0].age);
            Assert.IsTrue(originalIds.All(id=>world.Get(id).def.id==World.BrazilVolunteer));
            Assert.AreEqual(world.MaxHp(world.Get(originalIds[0]))*.5f,world.Get(originalIds[0]).hp,.001f);
            Assert.AreEqual(originalIds.Length,CountVolunteers(world));
            Assert.AreEqual(originalIds.Length,Pending(world));
            CollectionAssert.AreEqual(rule.cards,world.ActiveShipmentCards(0));
            Assert.IsFalse(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{town},item="villager"}).accepted);
            Assert.IsFalse(world.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town},choice="economic"}).accepted);

            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Disband,actors=fillers.Take(3).ToArray()}));
            world.Tick();
            Assert.AreEqual(originalIds.Length+3,CountVolunteers(world));
            Assert.AreEqual(originalIds.Length-3,Pending(world));
            world=World.Restore(world.Rules,world.CaptureState());
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Disband,actors=fillers.Skip(3).Take(originalIds.Length-3).ToArray()}));
            Advance(world,()=>Pending(world)==0,2);
            Assert.AreEqual(originalIds.Length*2,CountVolunteers(world));
            Assert.AreEqual(originalIds.Length,world.Events.Where(e=>e.kind=="BrazilReinforcementsArrived").Sum(e=>e.amount));
        }

        [Test]
        public void TownMusterPauseSurvivesRestoreAndCivilianRebuildingReopensPaidSettlers()
        {
            var world=Prepare(out int town);
            var rule=world.RevolutionDefinition(0);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Revolution,actors=new[]{town}}));
            Advance(world,()=>world.Players[0].politicalPhase==PoliticalPhase.Revolutionary,rule.time+2);
            Assert.AreEqual(World.BrazilVolunteer,world.AutoRecruitUnit(0).id);
            Assert.AreEqual(World.BrazilVolunteerSeconds,world.AutoRecruitInterval(0));
            Assert.AreEqual(World.BrazilVolunteerBatch,world.AutoRecruitBatch(0));
            Assert.AreEqual(0,world.AutoRecruitSeconds(0));

            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ToggleRecruitment,actors=new[]{town}}));
            float progress=world.Get(town).autoRecruitElapsed;
            world=World.Restore(world.Rules,world.CaptureState());
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Research,actors=new[]{town},item=World.CivilianRebuildingTechnology}));
            var rebuilding=world.Rules.Tech(World.CivilianRebuildingTechnology);
            Advance(world,()=>world.Players[0].politicalPhase==PoliticalPhase.CivilianRebuilt,rebuilding.time+2);
            Assert.AreEqual(progress,world.Get(town).autoRecruitElapsed);
            Assert.AreEqual("Paused by player",world.AutoRecruitReason(world.Get(town)));
            Assert.AreEqual(0,world.Events.Count(e=>e.kind=="BrazilVolunteersMustered"));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{town},item="villager"}));
            Advance(world,()=>world.Entities.Any(e=>e.Alive&&e.owner==0&&e.Worker),25);
            Assert.AreEqual(World.BrazilVolunteer,world.AutoRecruitUnit(0).id);

            var prior=CountVolunteers(world);
            var funds=world.Players[0].resources;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.ToggleRecruitment,actors=new[]{town}}));
            Assert.AreEqual("Need more housing",world.AutoRecruitReason(world.Get(town)));
            world.Tick(2);
            Assert.AreEqual(progress,world.Get(town).autoRecruitElapsed,"A blocked batch cannot accumulate time");
            world.Spawn("house",0,new Vector2(12,14));
            Advance(world,()=>world.Events.Any(e=>e.kind=="BrazilVolunteersMustered"),World.BrazilVolunteerSeconds+2);
            Assert.AreEqual(prior+World.BrazilVolunteerBatch,CountVolunteers(world));
            Assert.AreEqual(funds,world.Players[0].resources);
            Assert.AreEqual(town,world.Events.Single(e=>e.kind=="BrazilVolunteersMustered").entity);
            Assert.AreEqual(World.BrazilVolunteerBatch,world.Events.Single(e=>e.kind=="BrazilVolunteersMustered").amount);
            Assert.DoesNotThrow(()=>World.Restore(world.Rules,world.CaptureState()));
        }

        private static World Prepare(out int town)
        {
            var world=new World(Catalog.Load(),314159,World.Portuguese,"coast",5);
            town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town").id;
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(2000,2000,2000);
            return world;
        }

        private static int CountVolunteers(World world)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==World.BrazilVolunteer);
        private static int Pending(World world)=>world.Players[0].rewards.Where(reward=>reward.unit==World.BrazilVolunteer).Sum(reward=>reward.count);
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        private static void Advance(World world,Func<bool> done,float seconds)
        {
            float deadline=world.Time+seconds;
            while(!done()&&world.Time<deadline&&!world.IsMatchEnded)world.Tick();
            Assert.IsTrue(done(),"Timed out at "+world.Time);
        }
    }
}
