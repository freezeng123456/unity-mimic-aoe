using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class CaliforniaStatehoodTests
    {
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static GameCommand Build(EntityState wagon,string project,Vector2 site)=>
            new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item=project,point=site};
        static GameCommand Train(EntityState site,string unit)=>new GameCommand{kind=CommandKind.Train,actors=new[]{site.id},item=unit};
        static GameCommand Research(EntityState site,string item)=>new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=item};

        static World Declared(RuleCatalog rules=null)
        {
            var world=Opening(rules:rules);
            Accept(world.Issue(Declare(Town(world))));
            world.Tick(15.1f);
            return world;
        }

        static Vector2 ClearSite(World world,EntityState wagon)
        {
            string project=World.CaliforniaWagonProject(wagon.def.id);
            var center=Town(world).position;
            world.Fog.Reveal(0,center,23);
            for(int ring=0;ring<5;ring++)for(int sector=0;sector<16;sector++)
            {
                float angle=sector*Mathf.PI/8;
                var point=world.BuildPoint(0,project,center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(8+ring*2));
                if(world.CaliforniaWagonDeploymentReason(0,point,wagon.id)=="")return point;
            }
            throw new AssertionException("No clear legal "+project+" site");
        }

        static void FinishDeployment(World world,int id)
        {
            for(int i=0;i<250&&world.Get(id).Alive;i++)world.Tick(.1f);
            Assert.IsFalse(world.Get(id).Alive,world.Get(id).status);
        }

        [Test]
        public void GoldRushSuppliesOneWagonAndOpensANeutralMineAfterReload()
        {
            var world=Declared();
            var city=Town(world);
            Deliver(world,World.CaliforniaGoldRush);
            Assert.AreEqual(World.CaliforniaSettlerSeconds,world.AutoRecruitSeconds(0));
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaProspector);
            var site=ClearSite(world,wagon);
            Assert.IsFalse(world.Issue(Build(wagon,"mine",city.position)).accepted);
            var stock=world.Players[0].resources;
            Accept(world.Issue(Build(wagon,"mine",site)));
            Assert.AreEqual(stock,world.Players[0].resources);
            int wagonId=wagon.id;
            Assert.AreEqual(OrderKind.DeployCaliforniaWagon,wagon.orders.Single().kind);
            world=Reload(world);
            FinishDeployment(world,wagonId);
            var seam=world.Entities.Single(e=>e.Alive&&e.prospectedMine);
            Assert.AreEqual(-1,seam.owner);
            Assert.AreEqual(World.ProspectedGold,seam.remaining);
            Assert.AreEqual(site,seam.position);
            Assert.IsFalse(world.Issue(new GameCommand{kind=CommandKind.Ship,item=World.CaliforniaGoldRush}).accepted);

            var miner=world.Spawn("villager",0,seam.position+new Vector2(1.6f,0));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Gather,actors=new[]{miner.id},
                target=seam.id,point=seam.position}));
            for(int i=0;i<18;i++)world.Tick(.1f);
            Assert.Less(seam.remaining,World.ProspectedGold);
            world=Reload(world);
            Assert.AreEqual(seam.remaining,world.Get(seam.id).remaining,.001f);
            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            snapshot.entities.Single(e=>e.state.id==seam.id).state.remaining=World.ProspectedGold+1;
            Assert.Throws<ArgumentException>(()=>World.Restore(world.Rules,snapshot));
        }

        [Test]
        public void StateCapitolResearchAndBothWagonsUseTheOrdinaryPaidQueues()
        {
            var world=Declared();
            Assert.IsFalse(world.EntityAvailable(0,world.Rules.Entity(World.CaliforniaCapitol)));
            Deliver(world,World.CaliforniaStatehoodCard);
            var wagon=world.Entities.Single(e=>e.Alive&&e.owner==0&&e.def.id==World.CaliforniaCapitolWagon);
            int wagonId=wagon.id;
            Accept(world.Issue(Build(wagon,World.CaliforniaCapitol,ClearSite(world,wagon))));
            FinishDeployment(world,wagonId);
            var capitol=world.Entities.Single(e=>e.Alive&&e.def.id==World.CaliforniaCapitol);
            Assert.IsTrue(capitol.wagonFoundation);
            Assert.IsFalse(capitol.Complete);
            world=Reload(world);
            world.Tick(50.1f);
            capitol=world.Get(capitol.id);
            Assert.IsTrue(capitol.Complete);
            Assert.That(world.CanBuild(0,World.CaliforniaCapitol,capitol.position),Does.Contain("limit"));
            Assert.IsFalse(world.Issue(Research(Town(world),World.MountainGoldRush)).accepted);

            Accept(world.Issue(Research(capitol,World.CaliforniaTrail)));
            Accept(world.Issue(Train(capitol,World.CaliforniaTownWagon)));
            Assert.AreEqual(new Cost(0,500,0),capitol.queue[1].paid);
            world.Tick(10.1f);
            Assert.IsTrue(world.Players[0].technologies.Contains(World.CaliforniaTrail));
            world=Reload(world);
            capitol=world.Get(capitol.id);
            Accept(world.Issue(Train(capitol,World.CaliforniaEstateWagon)));
            Assert.AreEqual(new Cost(0,225,0),capitol.queue.Last().paid);
            world.Tick(10.1f);
            world.Tick(10.1f);
            var townWagon=world.Entities.Single(e=>e.Alive&&e.def.id==World.CaliforniaTownWagon);
            var estateWagon=world.Entities.Single(e=>e.Alive&&e.def.id==World.CaliforniaEstateWagon);
            Assert.AreEqual(townWagon.def.hp*1.25f,world.MaxHp(townWagon),.001f);
            Assert.AreEqual(townWagon.def.speed*1.25f,world.Speed(townWagon),.001f);
            Accept(world.Issue(Build(townWagon,"town",ClearSite(world,townWagon))));
            Accept(world.Issue(Build(estateWagon,World.MexicanHacienda,ClearSite(world,estateWagon))));
            FinishDeployment(world,townWagon.id);
            FinishDeployment(world,estateWagon.id);
            Assert.AreEqual(2,world.Entities.Count(e=>e.Alive&&e.owner==0&&e.def.id=="town"));
            Assert.IsTrue(world.Entities.Any(e=>e.Alive&&e.owner==0&&e.def.id==World.MexicanHacienda));
            world=Reload(world);
            var miner=world.Spawn("villager",0,new Vector2(25,20));
            var mine=world.Entities.First(e=>e.Alive&&e.def.id=="mine");
            float rate=world.GatherRate(miner,mine);
            Accept(world.Issue(Research(world.Get(capitol.id),World.MountainGoldRush)));
            world=Reload(world);
            world.Tick(30.1f);
            Assert.AreEqual(rate*1.4f,world.GatherRate(world.Get(miner.id),world.Get(mine.id)),.001f);
        }

        [Test]
        public void ThePreviousGoldRushSaveDoesNotGenerateASecondShipment()
        {
            var current=Catalog.Load();
            var old=SnapshotCodec.Clone(current);
            TexasStatehoodTests.RemoveStatehoodCard(old);
            string[] projects={World.CaliforniaCapitol,World.CaliforniaCapitolWagon,World.CaliforniaProspector,
                World.CaliforniaTownWagon,World.CaliforniaEstateWagon,World.CaliforniaTradingPostWagon,World.CaliforniaOutpostWagon};
            old.entities=old.entities.Where(e=>!projects.Contains(e.id)).ToArray();
            old.techs=old.techs.Where(t=>t.id is not (World.CaliforniaStatehoodPermit or World.CaliforniaTrail or World.MountainGoldRush or
                World.CaliforniaBlockade or World.CaliforniaSpies)).ToArray();
            old.cards=old.cards.Where(c=>c.id!=World.CaliforniaStatehoodCard).ToArray();
            var route=old.revolutions.Single(r=>r.id==World.CaliforniaRevolt);
            route.cards=route.cards.Where(c=>c!=World.CaliforniaStatehoodCard).ToArray();
            var gold=old.Card(World.CaliforniaGoldRush);
            gold.unit="";
            gold.count=0;
            gold.description="Town centers muster a settler every 38 seconds when housing and a clear exit are available.";
            var world=Declared(old);
            Deliver(world,World.CaliforniaGoldRush);
            var restored=World.Restore(current,world.CaptureState());
            Assert.AreEqual(PoliticalPhase.CivilianRebuilt,restored.Players[0].politicalPhase);
            Assert.AreEqual(0,restored.Entities.Count(e=>e.Alive&&e.def.id==World.CaliforniaProspector));
            Assert.IsFalse(restored.Issue(new GameCommand{kind=CommandKind.Ship,item=World.CaliforniaGoldRush}).accepted);
        }
    }
}
