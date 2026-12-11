using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class HausaGriotTests
    {
        internal static void RemoveGriotRules(RuleCatalog rules)
        {
            HausaExpansionTests.RemoveExpansionRules(rules);
            rules.entities=rules.entities.Where(unit=>unit.id!=World.Griot).ToArray();
            rules.cards=rules.cards.Where(card=>card.id!=World.TimbuktuUniversityCard).ToArray();
            rules.techs=rules.techs.Where(technology=>technology.id!=World.TimbuktuUniversity).ToArray();
        }

        [Test]
        public void UniversityTrainsGriotForCoinAndLegacySaveLoads()
        {
            var world=Opening();
            var university=Campus(world);
            var player=world.Players[0];
            player.age=1;
            StringAssert.Contains("age 2",world.ProductionReason(0,university,World.Griot));
            player.age=2;
            float coin=player.resources.coin;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{university.id},item=World.Griot}));
            Assert.AreEqual(coin-150,player.resources.coin);
            world.Tick(40.1f);
            var griot=world.Entities.Single(unit=>unit.owner==0&&unit.def.id==World.Griot);
            Assert.IsTrue(griot.Healer);
            Assert.IsTrue(World.CanClaimTreasure(griot));

            var older=SnapshotCodec.Clone(world.Rules);
            RemoveGriotRules(older);
            var legacy=Opening(older);
            var oldCampus=Campus(legacy);
            var cold=World.Restore(world.Rules,legacy.CaptureState());
            Assert.AreEqual(legacy.HausaUniversityRate(oldCampus),cold.HausaUniversityRate(cold.Get(oldCampus.id)),.001f);
            Assert.AreEqual(4,cold.UniversityLimit(0));
        }

        [Test]
        public void BuildingAssignmentIncreasesActualProductionAndSurvivesColdRestoreWithoutStacking()
        {
            var world=Opening();
            var campus=Campus(world);
            var camp=world.Spawn("barracks",0,campus.position+new Vector2(1,9));
            var griot=world.Spawn(World.Griot,0,camp.position+new Vector2(0,3));
            var second=world.Spawn(World.Griot,0,camp.position+new Vector2(3,0));
            Accept(Order(world,griot,OrderKind.Inspire,camp));
            Accept(Order(world,second,OrderKind.Inspire,camp));
            Assert.IsFalse(Order(world,griot,OrderKind.Inspire,world.Entities.Single(e=>e.owner==1&&e.def.id=="town")).accepted);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{camp.id},item="fulani_archer"}));
            world.Tick(1);
            Assert.AreEqual(1.5f,camp.queue.Single().elapsed,.001f);

            var cold=World.Restore(world.Rules,world.CaptureState());
            var coldCamp=cold.Get(camp.id);
            Assert.AreEqual(griot.id,cold.GriotInspiring(coldCamp).id);
            cold.Tick(1);
            Assert.AreEqual(3,coldCamp.queue.Single().elapsed,.001f);
            Accept(Order(cold,cold.Get(griot.id),OrderKind.Stop));
            Accept(Order(cold,cold.Get(second.id),OrderKind.Stop));
            cold.Tick(1);
            Assert.AreEqual(4,coldCamp.queue.Single().elapsed,.001f);
        }

        [Test]
        public void MarchAuraDoesNotStackAndGriotCanHealAnInjuredSoldier()
        {
            var world=Opening();
            var home=Town(world).position;
            var soldier=world.Spawn("fulani_archer",0,home+new Vector2(15,0));
            float speed=world.Speed(soldier);
            var griot=world.Spawn(World.Griot,0,home+new Vector2(9,0));
            var reserve=world.Spawn(World.Griot,0,home+new Vector2(8,3));
            Assert.AreEqual(speed*1.05f,world.Speed(soldier),.001f);
            world.Remove(reserve);
            soldier.hp-=35;
            world.Fog.Tick(world.Entities);
            Accept(Order(world,griot,OrderKind.Heal,soldier));
            float injured=soldier.hp;
            for(int i=0;i<10;i++)world.Tick(.1f);
            Assert.Greater(soldier.hp,injured);
            world.Remove(griot);
            Assert.AreEqual(speed,world.Speed(soldier),.001f);
        }

        [Test]
        public void GriotAcceleratesConstructionWithAnActualSettlerCrew()
        {
            var world=Opening();
            var center=Town(world).position;
            var point=Enumerable.Range(0,24).Select(i=>i*Mathf.PI/12).Select(angle=>
                world.BuildPoint(0,"house",center+12*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))))
                .First(site=>world.CanBuild(0,"house",site)=="");
            var worker=world.Entities.First(unit=>unit.owner==0&&unit.Worker);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{worker.id},item="house",point=point}));
            var house=world.Entities.Single(unit=>unit.owner==0&&unit.def.id=="house");
            var griot=world.Spawn(World.Griot,0,point+new Vector2(3,0));
            Accept(Order(world,griot,OrderKind.Inspire,house));
            for(int i=0;i<250&&(house.construction==0||world.GriotInspiring(house)==null);i++)world.Tick(.1f);
            Assert.AreEqual(griot,world.GriotInspiring(house));
            Assert.Greater(house.construction,0);
            float progress=house.construction;
            world.Tick(.2f);
            Assert.AreEqual(.2f*1.75f/house.def.time,house.construction-progress,.0002f);
        }

        [Test]
        public void AiAssignsAnAvailableGriotToAUniversityOrOperatingTownCenter()
        {
            var world=Opening();
            var home=Town(world).position;
            var campus=world.Spawn(World.HausaUniversity,0,home+new Vector2(-12,2));
            var griot=world.Spawn(World.Griot,0,home+new Vector2(-7,-3));
            world.Fog.Tick(world.Entities);
            var threats=world.Entities.Where(unit=>AiResourceContinuity072.EconomicThreat(world,0,unit)).ToList();
            Assert.IsTrue(AiResourceContinuity072.Safe(world,0,griot.position,threats),"Griot needs a safe starting position");
            Assert.IsTrue(AiResourceContinuity072.Safe(world,0,campus.position,threats),"Campus needs a safe starting position");
            var ai=new SkirmishAI(world,0);
            ai.Tick(MatchSimulation.StepSeconds);
            var order=griot.orders.Single();
            Assert.AreEqual(OrderKind.Inspire,order.kind,string.Join("; ",
                world.Events.Where(ev=>ev.entity==griot.id&&ev.kind=="Command").Select(ev=>ev.message)));
            Assert.That(world.Get(order.target).def.id,Is.EqualTo(World.HausaUniversity).Or.EqualTo("town"));
        }

        [Test]
        public void RangedIntimidationHitsNearbyEnemiesAndTimesOutAfterReloadSuppression()
        {
            var world=Opening();
            var griot=world.Spawn(World.Griot,0,new Vector2(35,29));
            var target=world.Spawn("musketeer",1,new Vector2(50,29));
            var neighbor=world.Spawn("musketeer",1,new Vector2(50,29.9f));
            var far=world.Spawn("musketeer",1,new Vector2(50,33));
            world.Fog.Tick(world.Entities);
            float normal=world.WeaponPeriod(target,false);
            Accept(Order(world,griot,OrderKind.Attack,target));
            for(int i=0;i<12&&!world.GriotIntimidated(target);i++)world.Tick(.1f);
            Assert.IsTrue(world.GriotIntimidated(target));
            Assert.IsTrue(world.GriotIntimidated(neighbor));
            Assert.IsFalse(world.GriotIntimidated(far));
            Assert.AreEqual(normal/.6f,world.WeaponPeriod(target,false),.001f);
            Assert.AreEqual(target.def.hp-2,target.hp,.001f);
            Assert.AreEqual(neighbor.def.hp-2,neighbor.hp,.001f);
            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.IsTrue(cold.GriotIntimidated(cold.Get(neighbor.id)));
            Accept(Order(cold,cold.Get(griot.id),OrderKind.Stop));
            cold.Tick(World.GriotIntimidationSeconds+.1f);
            Assert.AreEqual(normal,cold.WeaponPeriod(cold.Get(target.id),false),.001f);
        }

        [Test]
        public void TimbuktuDeliversBothUnitsAndUnlocksDeploymentOfTheFifthUniversity()
        {
            var world=Opening();
            var home=Town(world).position;
            for(int i=0;i<4;i++)world.Spawn(World.HausaUniversity,0,home+new Vector2(13,6*i));
            var player=world.Players[0];
            player.deck.Clear();player.deck.Add(World.TimbuktuUniversityCard);
            world.AwardXp(0,900,0,"Timbuktu shipment");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=World.TimbuktuUniversityCard}));
            Assert.AreEqual(4,world.UniversityLimit(0));
            world=World.Restore(world.Rules,world.CaptureState());
            world.Tick(world.Rules.Card(World.TimbuktuUniversityCard).travel+.1f);

            Assert.AreEqual(5,world.UniversityLimit(0));
            var builder=world.Entities.Single(unit=>unit.owner==0&&unit.def.id==World.HausaBuilder);
            Assert.AreEqual(1,world.Entities.Count(unit=>unit.owner==0&&unit.def.id==World.Griot));
            var point=Enumerable.Range(0,24).Select(i=>i*Mathf.PI/12).Select(angle=>
                world.BuildPoint(0,World.HausaUniversity,home+12*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))))
                .First(p=>world.AllianceBuilderDeploymentReason(0,p,builder.id)=="");
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Build,actors=new[]{builder.id},
                item=World.HausaUniversity,point=point}));
            for(int i=0;i<450&&builder.Alive;i++)world.Tick(.1f);
            Assert.IsFalse(builder.Alive);
            world.Tick(60);
            Assert.AreEqual(5,world.Entities.Count(unit=>unit.owner==0&&unit.def.id==World.HausaUniversity&&unit.Complete));
            StringAssert.Contains("limit reached (5)",world.CanBuild(0,World.HausaUniversity,home+new Vector2(-9,0)));
            var cold=World.Restore(world.Rules,world.CaptureState());
            Assert.AreEqual(5,cold.UniversityLimit(0));
        }

        private static World Opening(RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            world.Players[0].age=2;
            world.Players[0].resources=new Cost(2500,2500,2500);
            return world;
        }
        private static EntityState Town(World world)=>world.Entities.Single(unit=>unit.owner==0&&unit.def.id=="town");
        private static EntityState Campus(World world)=>world.Spawn(World.HausaUniversity,0,Town(world).position+new Vector2(12,3));
        private static CommandResult Order(World world,EntityState actor,OrderKind order,EntityState target=null)
            =>world.Issue(new GameCommand{player=actor.owner,kind=CommandKind.Order,actors=new[]{actor.id},order=order,
                target=target?.id??0,point=target?.position??actor.position});
        private static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
