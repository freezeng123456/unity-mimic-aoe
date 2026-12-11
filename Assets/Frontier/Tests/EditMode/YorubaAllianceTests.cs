using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class YorubaAllianceTests
    {
        internal static void RemoveYorubaRules(RuleCatalog rules)
        {
            FulaniAllianceTests.RemoveFulaniRules(rules);
            if(rules.Tech(World.YorubaCharter)==null)return;
            rules.entities=rules.entities.Where(unit=>unit.id is not (World.YorubaLegionary or World.YorubaEsoRider)).ToArray();
            var gunner=rules.Entity(World.LeviedGunner);
            gunner.healthDecay=0;
            gunner.description="A modest Palace firearm levy for 90 Influence.";
            rules.techs=rules.techs.Where(tech=>tech.id is not
                (World.YorubaCharter or World.YorubaImperialCharter or World.YorubaWrestling or World.YorubaTwins)).ToArray();
            rules.ageChoices=rules.ageChoices.Where(choice=>choice.tech is not (World.YorubaCharter or World.YorubaImperialCharter)).ToArray();
            rules.productionCharters=rules.productionCharters.Where(charter=>charter.technology!=World.YorubaCharter).ToArray();
        }

        [TestCase(4,2)]
        [TestCase(5,4)]
        public void LateAllianceDeliversCollectibleTokensAndOpensBothRecruitmentSites(int age,int tokenCount)
        {
            var world=Opening(age-1);
            var player=world.Players[0];
            var home=Town(world).position;
            var palace=world.Spawn(World.HausaPalace,0,home+new Vector2(11,4));
            Assert.IsNotEmpty(world.ProductionReason(0,palace,World.YorubaEsoRider));
            Assert.IsFalse(world.MayFoundNativeEmbassy(0));
            Assert.IsFalse(world.AgeChoices(1,age).Any(choice=>choice.tech==World.YorubaCharter||choice.tech==World.YorubaImperialCharter));
            Advance(world,age);
            Assert.AreEqual(age,player.age);
            Assert.IsTrue(world.HasYorubaAlliance(0));
            Assert.IsTrue(world.MayFoundNativeEmbassy(0));
            var tokens=world.Entities.Where(e=>e.owner==0&&e.def.id==World.InfluenceCrate).ToArray();
            Assert.AreEqual(tokenCount,tokens.Length);
            Assert.IsTrue(tokens.All(token=>token.remaining==500));
            Assert.AreEqual(0,player.influence);
            Assert.IsFalse(world.AgeChoices(0,5).Any(choice=>choice.tech==World.YorubaImperialCharter));

            var embassy=world.Spawn(World.NativeEmbassy,0,home+new Vector2(-11,6));
            world.Spawn("house",0,home+new Vector2(-10,-7));
            player.influence=500;
            var ordinary=player.resources;
            Order(world,palace,CommandKind.Train,World.YorubaLegionary);
            Order(world,embassy,CommandKind.Train,World.YorubaEsoRider);
            Assert.AreEqual(3,player.reservedPopulation);
            Assert.AreEqual(180,player.influence);
            Assert.AreEqual(ordinary,player.resources);
            var replica=new LanReplica(world.Rules);
            replica.Install(LanProjection.Full(world,"yoruba317","test",1,0,new LanQueueTracker().Capture(world)));
            Assert.AreEqual(160,replica.World.Get(embassy.id).queue.Single().paidInfluence);
            world=Reload(world);
            world.Tick(50.1f);
            Assert.AreEqual(1,Count(world,World.YorubaLegionary));
            Assert.AreEqual(1,Count(world,World.YorubaEsoRider));
        }

        [Test]
        public void TokensBecomeInfluenceOnlyWhenGathered()
        {
            var world=Opening(3);
            Advance(world,4);
            var token=world.Entities.First(e=>e.owner==0&&e.def.id==World.InfluenceCrate);
            var worker=world.Entities.First(e=>e.owner==0&&e.Worker);
            var order=new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{worker.id},target=token.id};
            Accept(world.Issue(order));
            for(int i=0;i<500&&world.Players[0].influence==0;i++)world.Tick(.1f);
            Assert.Greater(world.Players[0].influence,0);
            Assert.Less(token.remaining,500);
        }

        [Test]
        public void TwinsWaitForHousingAndMusterOnlyTheCurrentLivingArmyOnce()
        {
            var world=Opening(4);
            world.ApplyTechnology(0,World.YorubaCharter);
            var p=world.Players[0];p.influence=2000;
            var home=Town(world).position;
            var campus=world.Spawn(World.HausaUniversity,0,home+new Vector2(11,4));
            var palace=world.Spawn(World.HausaPalace,0,home+new Vector2(-11,5));
            for(int i=0;i<5;i++)world.Spawn(World.YorubaLegionary,0,home+new Vector2(-7+i*2,9));
            world.Spawn(World.YorubaEsoRider,0,home+new Vector2(1,10));
            world.Spawn(World.HausaRaider,0,home+new Vector2(3,10));
            for(int i=0;p.populationCap-p.usedPopulation>=7;i++)
                world.Spawn(world.WorkerDefinition(0).id,0,home+new Vector2(-10,-8-i));
            var resources=p.resources;
            Order(world,campus,CommandKind.Research,World.YorubaTwins);
            Assert.AreEqual(1500,campus.queue.Single().paidInfluence);
            Assert.AreEqual(resources,p.resources);
            world.Tick(60.1f);
            Assert.That(campus.status,Does.Contain("waiting for housing"));
            Assert.IsFalse(p.technologies.Contains(World.YorubaTwins));
            Assert.AreEqual(5,Count(world,World.YorubaLegionary));
            world=Reload(world);campus=world.Get(campus.id);palace=world.Get(palace.id);p=world.Players[0];
            world.Spawn("house",0,home+new Vector2(8,-10));
            world.Tick(.1f);
            Assert.AreEqual(10,Count(world,World.YorubaLegionary));
            Assert.AreEqual(2,Count(world,World.YorubaEsoRider));
            Assert.AreEqual(1,Count(world,World.HausaRaider));
            Assert.IsTrue(p.technologies.Contains(World.YorubaTwins));
            Assert.That(world.ProductionReason(0,palace,World.YorubaLegionary),Does.Contain("limit"));
            Assert.AreEqual(6,world.Events.Single(e=>e.kind=="YorubaTwinsArrived").amount);
            Assert.IsNotEmpty(world.ProductionReason(0,campus,World.YorubaTwins,research:true));
            Order(world,palace,CommandKind.Train,World.YorubaEsoRider);
            world.Tick(20.1f);
            Assert.AreEqual(3,Count(world,World.YorubaEsoRider));
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="YorubaTwinsArrived"));
        }

        [Test]
        public void WrestlingSlowsDecayWithoutHealingCombatInjuries()
        {
            var world=Opening(4);
            world.ApplyTechnology(0,World.YorubaCharter);
            var p=world.Players[0];p.influence=540;
            var home=Town(world).position;
            var campus=world.Spawn(World.HausaUniversity,0,home+new Vector2(11,4));
            var rider=world.Spawn(World.YorubaEsoRider,0,home+new Vector2(-7,6));
            var gunner=world.Spawn(World.LeviedGunner,0,home+new Vector2(-11,9));
            var legionary=world.Spawn(World.YorubaLegionary,0,home+new Vector2(-9,9));
            var riderMax=world.MaxHp(rider);
            world.Tick(10);
            Assert.AreEqual(riderMax*(1-.075f),rider.hp,.01f);
            Assert.AreEqual(world.MaxHp(gunner)*.9f,gunner.hp,.01f);
            Assert.AreEqual(world.MaxHp(legionary),legionary.hp);
            Order(world,campus,CommandKind.Research,World.YorubaWrestling);
            world.Tick(40.1f);
            Assert.IsTrue(p.technologies.Contains(World.YorubaWrestling));
            float before=rider.hp;
            world.Tick(10);
            Assert.AreEqual(riderMax*.0075f*.75f*10,before-rider.hp,.01f);
            world.Tick(200);
            Assert.AreEqual(riderMax*.25f,rider.hp,.01f);
            Assert.AreEqual(world.MaxHp(gunner)*.25f,gunner.hp,.01f);
            world.ApplyDamage(rider,10,DamageKind.Siege,1);
            before=rider.hp;
            world.Tick(10);
            Assert.Less(before,riderMax*.25f);
            Assert.AreEqual(before,rider.hp,.01f);
        }

        [Test]
        public void OyoThrowsFasterAtCloseRangeAndTheWoundedEsoStrikesFaster()
        {
            var world=Opening(4);
            world.ApplyTechnology(0,World.YorubaCharter);
            var home=Town(world).position;
            var legionary=world.Spawn(World.YorubaLegionary,0,home+new Vector2(0,9));
            var near=world.Spawn("musketeer",1,legionary.position+new Vector2(4,0));
            var far=world.Spawn("musketeer",1,legionary.position+new Vector2(16+legionary.def.radius+near.def.radius,0));
            Assert.AreEqual(1.5f,world.WeaponPeriod(legionary,false,near),.001f);
            Assert.AreEqual(3,world.WeaponPeriod(legionary,false,far),.001f);
            var rider=world.Spawn(World.YorubaEsoRider,0,home+new Vector2(5,9));
            Assert.AreEqual(2,world.WeaponPeriod(rider,true,near),.001f);
            world.ApplyDamage(rider,100,DamageKind.Siege,1);
            Assert.AreEqual(1.5f,world.WeaponPeriod(rider,true,near),.001f);

            world.Remove(near);world.Remove(far);
            var horse=world.Spawn("hussar",1,legionary.position+new Vector2(1.5f,0));
            world.Fog.Tick(world.Entities);
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{legionary.id},target=horse.id}));
            for(int i=0;i<30&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==legionary.id&&e.target==horse.id);i++)world.Tick(.1f);
            var fired=world.Events.First(e=>e.kind=="Fire"&&e.entity==legionary.id&&e.target==horse.id);
            Assert.AreEqual(DamageKind.Melee.ToString(),fired.message);
            Assert.AreEqual(48,fired.amount,.001f);
        }

        [Test]
        public void AiChoosesYorubaOnceWhenTheLateAllianceIsAvailable()
        {
            var world=Opening(3);
            var plan=new AiAgePlan(world,0);
            Assert.AreEqual("hausa_yoruba_alliance_4",plan.ChooseBranch(false));
            Advance(world,4);
            Assert.AreNotEqual("hausa_yoruba_alliance_5",plan.ChooseBranch(false));
        }

        [Test]
        public void PreviousRulesLoadWithoutGrantingTheNewAllianceOrChangingOldEntitlements()
        {
            var current=Catalog.Load();
            var previous=SnapshotCodec.Clone(current);
            RemoveYorubaRules(previous);
            var world=Opening(3,previous);
            world.ApplyTechnology(0,World.SonghaiCharter);
            var loaded=World.Restore(current,world.CaptureState());
            Assert.IsTrue(loaded.HasSonghaiAlliance(0));
            Assert.IsFalse(loaded.HasYorubaAlliance(0));
            Advance(loaded,4);
            Assert.IsTrue(loaded.HasYorubaAlliance(0));
        }

        static World Opening(int age,RuleCatalog rules=null)
        {
            var world=new World(rules??Catalog.Load(),314159,World.Hausa,"france",5,MapTopology.Frontier);
            var player=world.Players[0];player.age=age;player.resources=new Cost(9000,9000,9000);
            player.influence=0;
            return world;
        }
        static EntityState Town(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
        static World Reload(World world)=>World.Restore(world.Rules,world.CaptureState());
        static int Count(World world,string unit)=>world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id==unit);
        static void Advance(World world,int age)
        {
            var town=Town(world);
            Accept(world.Issue(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice="hausa_yoruba_alliance_"+age}));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
        }
        static void Order(World world,EntityState site,CommandKind kind,string item)
            =>Accept(world.Issue(new GameCommand{kind=kind,item=item,actors=new[]{site.id}}));
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
