using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class TexasFrontlineTests
    {
        internal static void RemoveBurnet(RuleCatalog rules)
        {
            TexasMarinesTests.RemoveMarines(rules);
            rules.cards=rules.cards.Where(card=>card.id!=World.TexasBurnetCard).ToArray();
            rules.techs=rules.techs.Where(tech=>tech.id!=World.TexasBurnetPermit).ToArray();
            var route=rules.revolutions.Single(revolt=>revolt.id==World.TexasRevolt);
            route.cards=route.cards.Where(card=>card!=World.TexasBurnetCard).ToArray();
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static EntityState General(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id==World.TexasGeneral);
        static GameCommand ShipBurnet()=>new GameCommand{kind=CommandKind.Ship,item=World.TexasBurnetCard};

        static void Revolt(World world)
        {
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,choice=World.TexasRevolt,actors=new[]{Town(world).id}}));
            world.Tick(15.1f);
        }

        static EntityState PlantFlag(World world)
        {
            var general=General(world);
            world.Fog.Reveal(0,general.position,24);
            var point=Enumerable.Range(0,160).Select(i=>
            {
                float angle=(i%32)*Mathf.PI/16;
                return general.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(7+i/32*2);
            }).First(site=>world.TexasFlagTargetReason(0,general,site)=="");
            Accept(world.Issue(new GameCommand{kind=CommandKind.PlantTexasFlag,actors=new[]{general.id},point=point}));
            return world.Entities.Single(e=>e.Alive&&e.def.id==World.TexasInspiringFlag);
        }

        [Test]
        public void BurnetUpgradesAnExistingFlagAndNeverHealsByCrossingTheBoundary()
        {
            var world=new World(Catalog.Load(),314159,new[]{World.Mexico,"france","france"},new[]{0,1,0},5);
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(6000,6000,6000);
            world.AwardXp(0,4000,0,"Land of Burnet test");
            Revolt(world);
            var flag=PlantFlag(world);
            var enemyTown=world.Entities.Single(e=>e.owner==1&&e.def.id=="town");
            var withinUpgrade=Enumerable.Range(0,32).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16)))
                .Select(dir=>flag.position+dir*25).First(p=>world.Navigation.IsWalkable(p,.4f)&&
                    world.Layout.LandRegion(p)==world.Layout.LandRegion(flag.position)&&Vector2.Distance(p,enemyTown.position)>36);
            var ally=world.Spawn("pike",2,withinUpgrade);
            float baseHealth=world.MaxHp(ally),baseAttack=world.Attack(ally);
            ally.hp=baseHealth*.6f;
            Assert.AreEqual(World.TexasFlagRadius,world.VisionRange(flag));
            int available=world.Players[0].shipmentTokens;
            Accept(world.Issue(ShipBurnet()));
            world.Tick(12);
            world=Reload(world);
            Assert.AreEqual(baseHealth,world.MaxHp(world.Get(ally.id)));
            Assert.AreEqual(available-1,world.Players[0].shipmentTokens);
            Assert.IsFalse(world.Issue(ShipBurnet()).accepted);
            world.Tick(world.Rules.Card(World.TexasBurnetCard).travel);
            flag=world.Get(flag.id);
            ally=world.Get(ally.id);
            Assert.AreEqual(World.TexasBurnetRadius,world.VisionRange(flag));
            Assert.AreEqual(baseAttack*1.1f,world.Attack(ally),.001f);
            Assert.AreEqual(baseHealth*1.1f,world.MaxHp(ally),.001f);
            Assert.AreEqual(.6f,ally.hp/world.MaxHp(ally),.001f);
            world=Reload(world);
            flag=world.Get(flag.id);
            ally=world.Get(ally.id);
            var newAlly=world.Spawn("pike",2,ally.position+Vector2.right);
            Assert.AreEqual(world.MaxHp(ally),newAlly.hp,.001f);
            world.ApplyDamage(ally,11,DamageKind.Siege,1);
            float damaged=ally.hp/world.MaxHp(ally);
            ally.position=world.OpeningTownPosition(2);
            if(Vector2.Distance(ally.position,flag.position)<=World.TexasBurnetRadius)
                ally.position=new Vector2(flag.position.x<64?110:15,flag.position.y<64?110:15);
            world.Tick(.1f);
            Assert.AreEqual(baseHealth,world.MaxHp(ally),.001f);
            Assert.AreEqual(damaged,ally.hp/world.MaxHp(ally),.001f);
            ally.position=withinUpgrade;
            world.Tick(.1f);
            Assert.AreEqual(damaged,ally.hp/world.MaxHp(ally),.001f);
            world.Remove(flag,1);
            Assert.AreEqual(baseHealth,world.MaxHp(ally),.001f);
            Assert.AreEqual(damaged,ally.hp/world.MaxHp(ally),.001f);
        }

        [Test]
        public void ChargedSaberUsesTheNormalAttackAndKeepsItsCooldownAcrossReload()
        {
            var world=Opening();
            Revolt(world);
            var general=General(world);
            general.position=world.Navigation.NearestWalkable(new Vector2(56,86),general.def.radius);
            world.Fog.Reveal(0,general.position,14);
            var foe=world.Spawn("pike",1,general.position+new Vector2(1.4f,0));
            var worker=world.Spawn(world.WorkerDefinition(1).id,1,foe.position+new Vector2(0,1.6f));
            var guardian=world.Spawn("guardian",-1,foe.position+new Vector2(0,-1.6f));
            var friendly=world.Spawn(World.TexasVolunteer,0,foe.position+new Vector2(1,0));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{general.id},target=foe.id,point=foe.position}));
            for(int i=0;i<20&&!world.Events.Any(e=>e.kind=="TexasSaberStrike");i++)world.Tick(.1f);
            var swing=world.Events.Single(e=>e.kind=="TexasSaberStrike");
            Assert.AreEqual(general.id,swing.entity);
            Assert.AreEqual(3,swing.amount);
            var hits=world.Events.Where(e=>e.kind=="Damage"&&e.entity==general.id&&e.time==swing.time).ToArray();
            Assert.AreEqual(8*(1-foe.def.meleeResist),hits.Single(e=>e.target==foe.id).amount,.001f);
            Assert.AreEqual(2*(1-worker.def.meleeResist),hits.Single(e=>e.target==worker.id).amount,.001f);
            Assert.AreEqual(32*(1-guardian.def.meleeResist),hits.Single(e=>e.target==guardian.id).amount,.001f);
            Assert.IsFalse(hits.Any(e=>e.target==friendly.id));
            float remaining=world.TexasSaberCooldownRemaining(general);
            world=Reload(world);
            general=General(world);
            Assert.AreEqual(remaining,world.TexasSaberCooldownRemaining(general),.001f);
            float previous=world.Time;
            for(int i=0;i<40;i++)world.Tick(.1f);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="TexasSaberStrike"));
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Fire"&&e.entity==general.id&&e.time>previous),"Normal attacks continue while the saber recharges");
        }

        [Test]
        public void PreviousTexasMatchesGainTheCardAndAReadySaber()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            RemoveBurnet(previous);
            var world=Opening(rules:previous);
            Assert.IsFalse(world.Issue(ShipBurnet()).accepted);
            Revolt(world);
            var restored=World.Restore(rules,world.CaptureState());
            Assert.AreEqual(0,restored.TexasSaberCooldownRemaining(General(restored)));
            Accept(restored.Issue(ShipBurnet()));
        }
    }
}
