using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HausaExpansionTests
    {
        internal static void RemoveExpansionRules(RuleCatalog rules)
        {
            SonghaiAllianceTests.RemoveSonghaiRules(rules);
            rules.entities=rules.entities.Where(unit=>unit.id!=World.KingdomBuilder).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id is not (World.HausaBakwai or World.BanzaBakwai)).ToArray();
        }

        [Test]
        public void EarlyTownLimitOnlyExpandsAfterPaidResearchCompletes()
        {
            var world=Opening(out var campus);
            var p=world.Players[0];
            var point=Town(world).position+new Vector2(-11,0);
            Assert.That(world.CanBuild(0,"town",point),Does.Contain("limit reached (1)"));
            StringAssert.Contains("Hausa Bakwai",world.ProductionReason(0,campus,World.BanzaBakwai,true));
            var ordinary=p.resources;
            float influence=p.influence;
            Accept(Research(world,campus,World.HausaBakwai));
            Assert.AreEqual(influence-500,p.influence);
            Assert.AreEqual(ordinary,p.resources);
            Assert.AreEqual(500,campus.queue.Single().paidInfluence);
            Assert.AreEqual(1,world.HausaTownLimit(0));
            var restored=World.Restore(world.Rules,world.CaptureState());
            restored.Tick(30.1f);
            Assert.AreEqual(4,restored.HausaTownLimit(0));
            Assert.AreEqual("",restored.CanBuild(0,"town",point));
            restored.Players[0].age=3;
            Assert.AreEqual(6,restored.HausaTownLimit(0));
        }

        [Test]
        public void KingdomBuilderTrainingNeedsTheAllianceAndPaysOnlyInfluence()
        {
            var world=Opening(out _);
            var town=Town(world);
            var p=world.Players[0];
            Assert.IsNotEmpty(world.ProductionReason(0,town,World.KingdomBuilder));
            world.ApplyTechnology(0,World.HausaCharter);
            float influence=p.influence;
            var ordinary=p.resources;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,item=World.KingdomBuilder,actors=new[]{town.id}}));
            Assert.AreEqual(400,town.queue.Single().paidInfluence);
            Assert.AreEqual(0,town.queue.Single().population);
            Assert.AreEqual(influence-400,p.influence);
            Assert.AreEqual(ordinary,p.resources);
            world.Tick(2.6f);
            Assert.AreEqual(1,Crew(world).Count());
            Assert.AreEqual(0,p.reservedPopulation);
        }

        [Test]
        public void BanzaFundsThreeFreeProjectsAndKeepsTheChosenProjectThroughColdRestore()
        {
            var world=Opening(out var campus);
            CompleteBakwai(world,campus);
            float influence=world.Players[0].influence;
            Accept(Research(world,campus,World.BanzaBakwai));
            Assert.AreEqual(influence-3000,world.Players[0].influence);
            Assert.AreEqual(3000,campus.queue.Single().paidInfluence);
            world.Tick(5.1f);world.Tick(.1f);
            Assert.AreEqual(7,world.UniversityLimit(0));
            var builders=Crew(world).Select(unit=>unit.id).ToArray();
            Assert.AreEqual(3,builders.Length);

            string[] projects={"town",World.HausaPalace,World.HausaUniversity};
            for(int i=0;i<projects.Length;i++)
            {
                var builder=world.Get(builders[i]);
                string project=projects[i];
                var point=Site(world,builder,project);
                var ordinary=world.Players[0].resources;
                Accept(Deploy(world,builder,project,point));
                Assert.AreEqual(i+1,builder.orders.Single().target);
                Assert.AreEqual(OrderKind.DeployAlliance,builder.orders.Single().kind);
                if(i==0)
                {
                    var collision=Deploy(world,world.Get(builders[1]),World.HausaPalace,point);
                    Assert.IsFalse(collision.accepted);
                    StringAssert.Contains("deploying to this site",collision.reason);
                    var replica=new LanReplica(world.Rules);
                    const string match="bakwai",epoch="bakwai-epoch";
                    var state=LanProjection.Full(world,match,epoch,1,0);
                    replica.Install(LanWire.Body<LanFullState>(LanWire.Decode(LanWire.Encode("full",state,match,epoch))));
                    Assert.AreEqual(1,replica.World.Get(builder.id).orders.Single().target);
                }
                world=World.Restore(world.Rules,world.CaptureState());
                builder=world.Get(builders[i]);
                for(int tick=0;tick<830&&builder.Alive;tick++)world.Tick(.1f);
                Assert.IsFalse(builder.Alive,builder.status);
                var foundation=world.Entities.Single(site=>site.Alive&&site.owner==0&&site.def.id==project&&site.position==point);
                Assert.AreEqual(default(Cost),foundation.paidConstruction);
                Assert.AreEqual(ordinary,world.Players[0].resources);
                var cold=World.Restore(world.Rules,world.CaptureState());
                cold.Tick(foundation.def.time+1);
                Assert.IsTrue(cold.Get(foundation.id).Complete);
                world=cold;
            }
        }

        [Test]
        public void PendingBanzaBuildersResumeOnceEnoughSlotsOpen()
        {
            var world=Opening(out var campus);
            world.ApplyTechnology(0,World.HausaCharter);
            var home=Town(world).position;
            for(int i=0;i<8;i++)world.Spawn(World.KingdomBuilder,0,home+new Vector2(-5-i%4,6+i/4*2));
            CompleteBakwai(world,campus);
            Accept(Research(world,campus,World.BanzaBakwai));
            world.Tick(5.1f);world.Tick(.1f);
            Assert.AreEqual(8,Crew(world).Count());
            var pending=world.Players[0].rewards.Single(reward=>reward.technology==World.BanzaBakwai);
            Assert.AreEqual(3,pending.count);
            Assert.That(pending.waiting,Does.Contain("limit reached"));
            StringAssert.Contains("limit reached",world.ProductionReason(0,Town(world),World.KingdomBuilder));
            var forged=SnapshotCodec.Clone(world.CaptureState());
            forged.players[0].rewards.Single().count=4;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,forged));

            world=World.Restore(world.Rules,world.CaptureState());
            world.Remove(Crew(world).First());
            world.Tick(.1f);
            Assert.AreEqual(10,Crew(world).Count());
            Assert.That(world.Players[0].rewards,Is.Empty);
            world.Tick(1);
            Assert.AreEqual(1,world.Events.Count(ev=>ev.kind=="BanzaBuildersArrived"));
        }

        [Test]
        public void EarlierSavePreservesExtraTownCentersAndNewFoundationsUseTheCurrentLimit()
        {
            var rules=Catalog.Load();
            var older=SnapshotCodec.Clone(rules);
            RemoveExpansionRules(older);
            var world=Opening(out var oldCampus,older);
            var home=Town(world).position;
            var extra=world.Spawn("town",0,home+new Vector2(-12,0));
            Assert.AreEqual(int.MaxValue,world.HausaTownLimit(0));
            var cold=World.Restore(rules,world.CaptureState());
            Assert.IsTrue(cold.Get(extra.id).Complete);
            Assert.IsTrue(cold.Get(oldCampus.id).Complete);
            StringAssert.Contains("limit reached (1)",cold.CanBuild(0,"town",home+new Vector2(0,-13)));
        }

        [Test]
        public void AiUsesItsKingdomBuilderToAddASecondTownWhenTheEarlyLimitOpens()
        {
            var world=Opening(out var campus);
            CompleteBakwai(world,campus);
            var home=Town(world).position;
            world.ApplyTechnology(0,World.HausaCharter);
            var builder=world.Spawn(World.KingdomBuilder,0,home+new Vector2(-6,1));
            world.Fog.Tick(world.Entities);
            new SkirmishAI(world,0).Tick(MatchSimulation.StepSeconds);
            var order=builder.orders.Single();
            Assert.AreEqual(OrderKind.DeployAlliance,order.kind);
            Assert.AreEqual(1,order.target);
        }

        private static World Opening(out EntityState campus,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            world.Players[0].age=2;
            world.Players[0].influence=5000;
            world.Players[0].resources=new Cost(2500,2500,2500);
            campus=world.Spawn(World.HausaUniversity,0,Town(world).position+new Vector2(11,4));
            world.Fog.Tick(world.Entities);
            return world;
        }
        private static EntityState Town(World world)=>world.Entities.First(site=>site.owner==0&&site.def.id=="town");
        private static System.Collections.Generic.IEnumerable<EntityState> Crew(World world)
            =>world.Entities.Where(unit=>unit.Alive&&unit.owner==0&&unit.def.id==World.KingdomBuilder);
        private static CommandResult Research(World world,EntityState campus,string item)
            =>world.Issue(new GameCommand{player=0,kind=CommandKind.Research,item=item,actors=new[]{campus.id}});
        private static void CompleteBakwai(World world,EntityState campus)
        {
            Accept(Research(world,campus,World.HausaBakwai));
            world.Tick(30.1f);
        }
        private static CommandResult Deploy(World world,EntityState builder,string item,Vector2 point)
            =>world.Issue(new GameCommand{player=0,kind=CommandKind.Build,item=item,point=point,actors=new[]{builder.id}});
        private static Vector2 Site(World world,EntityState builder,string item)
        {
            var home=Town(world).position;
            return Enumerable.Range(0,48).Select(i=>
            {
                float angle=i%16*Mathf.PI/8;
                return world.BuildPoint(0,item,home+(10+i/16*3)*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)));
            }).First(point=>world.AllianceBuilderDeploymentReason(0,point,builder.id,item)=="");
        }
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
