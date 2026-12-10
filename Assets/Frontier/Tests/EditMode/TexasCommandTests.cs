using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Frontier.Tests.CaliforniaRevolutionTests;

namespace Frontier.Tests
{
    public sealed class TexasCommandTests
    {
        internal static void RemoveLeadershipRules(RuleCatalog rules)
        {
            TexasFrontlineTests.RemoveBurnet(rules);
            rules.entities=rules.entities.Where(e=>e.id is not (World.TexasGeneral or World.TexasInspiringFlag)).ToArray();
            rules.techs=rules.techs.Where(t=>t.id is not (World.TexasCadets or World.TexasBrigadier)).ToArray();
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
        static EntityState General(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id==World.TexasGeneral);
        static GameCommand Research(EntityState capitol,string item)=>
            new GameCommand{kind=CommandKind.Research,actors=new[]{capitol.id},item=item};

        static void Revolt(World world)
        {
            Accept(world.Issue(new GameCommand{kind=CommandKind.Revolution,actors=new[]{Town(world).id},choice=World.TexasRevolt}));
            world.Tick(15.1f);
        }

        static GameCommand Flag(EntityState general,Vector2 point)=>
            new GameCommand{kind=CommandKind.PlantTexasFlag,actors=new[]{general.id},point=point};

        [Test]
        public void TheSameScoutBecomesARecoverableMountedGeneralAndKeepsHisWounds()
        {
            var world=Opening();
            var scout=world.Entities.Single(e=>e.owner==0&&e.def.id==World.MexicanSurveyor);
            scout.hp=world.MaxHp(scout)*.65f;
            Revolt(world);
            var general=General(world);
            Assert.AreEqual(scout.id,general.id);
            Assert.AreEqual(.65f,general.hp/world.MaxHp(general),.001f);
            Assert.IsTrue((general.def.tags&Tags.Cavalry)!=0);
            Assert.AreEqual(500,world.MaxHp(general));
            general.position=new Vector2(61,116);
            world.ApplyDamage(general,10000,DamageKind.Melee,1);
            Assert.IsTrue(general.ExplorerDowned);
            world=Reload(world);
            Assert.AreEqual(scout.id,world.DownedExplorer(0).id);
            world.Tick(World.ExplorerRecoveryDelay+.1f);
            Accept(world.Issue(new GameCommand{kind=CommandKind.RansomExplorer,actors=new[]{Town(world).id},target=general.id}));
            Assert.IsTrue(world.Get(general.id).Alive);
            Assert.AreEqual(World.TexasGeneral,world.Get(general.id).def.id);
        }

        [Test]
        public void CadetsAndBrigadierArePaidInOrderAndOnlyUpgradeTheGeneral()
        {
            var world=Opening();
            Revolt(world);
            Deliver(world,World.TexasStatehoodCard);
            var capitol=world.Spawn(World.CaliforniaCapitol,0,Town(world).position+new Vector2(10,0));
            var soldier=world.Entities.First(e=>e.Alive&&e.owner==0&&e.def.id==World.TexasVolunteer);
            float hp=world.MaxHp(soldier),attack=world.Attack(soldier),saber=world.Attack(General(world));
            Assert.IsFalse(world.Issue(Research(capitol,World.TexasBrigadier)).accepted);
            Accept(world.Issue(Research(capitol,World.TexasCadets)));
            Assert.AreEqual(new Cost(1500,0,0),capitol.queue.Single().paid);
            world=Reload(world);
            world.Tick(30.1f);
            capitol=world.Get(capitol.id);
            Assert.AreEqual(1500,world.MaxHp(General(world)));
            Assert.AreEqual(saber,world.Attack(General(world)),.001f);
            Accept(world.Issue(Research(capitol,World.TexasBrigadier)));
            Assert.AreEqual(new Cost(1000,0,0),capitol.queue.Single().paid);
            world.Tick(30.1f);
            world=Reload(world);
            Assert.AreEqual(2500,world.MaxHp(General(world)));
            Assert.AreEqual(saber*2,world.Attack(General(world)),.001f);
            Assert.AreEqual(hp,world.MaxHp(world.Get(soldier.id)),.001f);
            Assert.AreEqual(attack,world.Attack(world.Get(soldier.id)),.001f);
        }

        [Test]
        public void AFlagSupportsAlliedCombatConstructionAndTrainingAndCanBeOverrun()
        {
            var world=new World(Catalog.Load(),314159,new[]{World.Mexico,"france","france"},new[]{0,1,0},5);
            world.Players[0].age=4;
            world.Players[0].resources=new Cost(6000,6000,6000);
            world.Players[2].age=2;
            world.Players[2].resources=new Cost(6000,6000,6000);
            Revolt(world);
            var general=General(world);
            var position=FlagSite(world,general);
            var ally=world.Spawn("pike",2,position+new Vector2(2,0));
            var enemy=world.Spawn("pike",1,position+new Vector2(0,10));
            float alliedAttack=world.Attack(ally),enemyAttack=world.Attack(enemy);
            var rally=world.Spawn("barracks",2,position+new Vector2(-5,-3));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Train,player=2,actors=new[]{rally.id},item="pike"}));
            var foundation=world.Spawn("house",2,position+new Vector2(5,3),false);
            var worker=world.Spawn(world.WorkerDefinition(2).id,2,position+new Vector2(7,3));
            Accept(world.Issue(new GameCommand{kind=CommandKind.Order,player=2,order=OrderKind.Build,
                actors=new[]{worker.id},target=foundation.id,point=foundation.position}));
            Assert.IsFalse(world.Issue(Flag(general,Town(world).position)).accepted);
            Accept(world.Issue(Flag(general,position)));
            Assert.AreEqual(alliedAttack*1.10f,world.Attack(ally),.001f);
            Assert.AreEqual(enemyAttack,world.Attack(enemy),.001f);
            Assert.IsFalse(world.Issue(Flag(general,position+Vector2.right)).accepted);
            float readyAt=general.texasFlagReadyAt;
            world.Tick(1);
            Assert.AreEqual(1.25f,rally.queue.Single().elapsed,.001f);
            Assert.AreEqual(1.5f/foundation.def.time,foundation.construction,.001f);

            world=Reload(world);
            ally=world.Get(ally.id);
            Assert.AreEqual(alliedAttack*1.10f,world.Attack(ally),.001f);
            Assert.AreEqual(readyAt,General(world).texasFlagReadyAt,.001f);
            world.Get(enemy.id).position=position+new Vector2(1,1);
            world.Tick(.1f);
            Assert.IsFalse(world.Entities.Any(e=>e.Alive&&e.def.id==World.TexasInspiringFlag));
            Assert.AreEqual(alliedAttack,world.Attack(ally),.001f);
        }

        [Test]
        public void AFlagByItselfCannotKeepItsPlayerInTheMatch()
        {
            var world=Opening();
            Revolt(world);
            var general=General(world);
            Accept(world.Issue(Flag(general,FlagSite(world,general))));
            foreach(var entity in world.Entities.Where(e=>e.Alive&&e.owner==0&&e.def.id!=World.TexasInspiringFlag))
                world.Remove(entity);
            world.Tick(.1f);
            Assert.IsFalse(world.IsPlayerActive(0));
            Assert.IsFalse(world.Entities.Any(e=>e.Alive&&e.def.id==World.TexasInspiringFlag));
        }

        static Vector2 FlagSite(World world,EntityState general)
        {
            world.Fog.Reveal(0,general.position,21);
            return Enumerable.Range(0,160).Select(i=>
            {
                float angle=(i%32)*Mathf.PI/16;
                return general.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(6+i/32*2);
            }).First(point=>world.TexasFlagTargetReason(0,general,point)=="");
        }

        [Test]
        public void APreviousTexasSaveUpgradesTheExistingScoutWithoutGrantingResearch()
        {
            var rules=Catalog.Load();
            var previous=SnapshotCodec.Clone(rules);
            RemoveLeadershipRules(previous);
            var world=Opening(rules:previous);
            var scout=world.Entities.Single(e=>e.owner==0&&e.def.id==World.MexicanSurveyor);
            Revolt(world);
            Deliver(world,World.TexasStatehoodCard);
            var restored=World.Restore(rules,world.CaptureState());
            Assert.AreEqual(scout.id,General(restored).id);
            Assert.AreEqual(500,restored.MaxHp(General(restored)));
            Assert.IsFalse(restored.Players[0].technologies.Contains(World.TexasBrigadier));
        }
    }
}
