using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaTrailWardenTests
    {
        [Test]
        public void JavelinKeepsItsGroundAimAcrossRestoreAsTheSelectedRiderEscapes()
        {
            var (world,warden,forward)=Field();
            var point=warden.position+forward*17;
            var side=new Vector2(-forward.y,forward.x);
            var rider=world.Spawn("hussar",1,point);
            var nearby=world.Spawn("pike",1,point+side*1.6f);
            var friendly=world.Spawn(World.IncaGuard,0,point-side*1.6f);
            var worker=world.Spawn("villager",1,point+side*2.35f);
            foreach(var unit in new[]{rider,nearby,friendly,worker})unit.attackReadyAt=100;
            world.Fog.Reveal(0,point,10);
            Assert.IsFalse(world.Issue(Javelin(warden,rider)).accepted,"Age I must not unlock the ability");
            world.Players[0].age=2;
            Assert.IsFalse(world.Issue(Javelin(warden,friendly)).accepted);
            Assert.IsFalse(world.Issue(Javelin(warden,worker)).accepted);
            Accept(world.Issue(Javelin(warden,rider)));
            Assert.IsFalse(world.Issue(Javelin(warden,rider)).accepted,"The accepted shot owns its cooldown");
            var flight=world.Projectiles.Single(p=>p.ridgeJavelin);
            Assert.AreEqual(point,flight.end);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{rider.id},point=point+forward*8}));
            world=World.Restore(world.Rules,world.CaptureState());
            rider=world.Get(rider.id);
            nearby=world.Get(nearby.id);
            friendly=world.Get(friendly.id);
            worker=world.Get(worker.id);
            warden=world.Get(warden.id);
            Assert.That(warden.ridgeJavelinReadyAt,Is.EqualTo(World.RidgeJavelinCooldown).Within(.001f));
            Assert.AreEqual(point,world.Projectiles.Single(p=>p.ridgeJavelin).end);
            for(int i=0;i<16&&!world.Events.Any(e=>e.kind=="RidgeJavelinImpact");i++)world.Tick();
            var impact=world.Events.Single(e=>e.kind=="RidgeJavelinImpact");
            Assert.AreEqual(point,impact.position);
            Assert.AreEqual(1,impact.amount);
            Assert.Greater(Vector2.Distance(rider.position,point),World.RidgeJavelinRadius);
            Assert.AreEqual(world.MaxHp(rider),rider.hp);
            Assert.AreEqual(world.MaxHp(worker),worker.hp);
            Assert.AreEqual(world.MaxHp(friendly),friendly.hp);
            Assert.Less(nearby.hp,world.MaxHp(nearby));
        }

        [Test]
        public void TribalRecruitsUseTheWardenAuraInAnActualSwingAndLoseItBeyondTheRadius()
        {
            var (world,warden,forward)=Field();
            var tribe=world.Rules.neutralAllies.First(d=>d.unit=="ally_highland_guard");
            var ally=world.Spawn(tribe.unit,0,warden.position+forward*6);
            var ordinary=world.Spawn(World.IncaGuard,0,ally.position+Vector2.up*1.4f);
            var foe=world.Spawn("pike",1,ally.position+forward*1.35f);
            foe.attackReadyAt=ordinary.attackReadyAt=100;
            float baseAttack=world.Attack(ally);
            Assert.AreEqual(World.IncaAllianceCommandAttack,world.IncaAllianceAttackBonus(ally));
            Assert.AreEqual(0,world.IncaAllianceAttackBonus(ordinary));
            var place=warden.position;
            warden.position=ally.position-forward*(World.IncaAllianceCommandRadius+1);
            Assert.That(baseAttack,Is.EqualTo(world.Attack(ally)*1.15f).Within(.001f));
            warden.position=place;
            world.Fog.Reveal(0,foe.position,8);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{ally.id},target=foe.id}));
            for(int i=0;i<20&&!world.Events.Any(e=>e.kind=="Fire"&&e.entity==ally.id);i++)world.Tick();
            var fire=world.Events.Single(e=>e.kind=="Fire"&&e.entity==ally.id);
            Assert.That(fire.amount,Is.EqualTo(baseAttack).Within(.01f));
            world.Remove(warden);
            Assert.AreEqual(0,world.IncaAllianceAttackBonus(ally));
        }

        [Test]
        public void IncaAiWaitsForASecondLandCombatantBeforeSpendingTheJavelin()
        {
            var (world,warden,forward)=Field();
            world.Players[0].age=2;
            world.Players[0].resources=new Cost();
            var point=warden.position+forward*10;
            var single=world.Spawn("musketeer",1,point);
            world.Fog.Reveal(0,point,12);
            var ai=new SkirmishAI(world,0);
            ai.Tick(2);
            Assert.IsFalse(world.Projectiles.Any(p=>p.ridgeJavelin));
            var second=world.Spawn("pike",1,point+new Vector2(-forward.y,forward.x)*1.4f);
            ai.Tick(2);
            var flight=world.Projectiles.Single(p=>p.ridgeJavelin);
            Assert.Contains(flight.target,new[]{single.id,second.id});
        }

        [Test]
        public void ASeparatedWoundedWardenReturnsTowardHomeInsteadOfChasingATreasure()
        {
            var (world,warden,forward)=Field();
            world.Players[0].age=2;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            warden.position+=forward*14;
            warden.previousPosition=warden.position;
            warden.hp=world.MaxHp(warden)*.4f;
            new SkirmishAI(world,0).Tick(2);
            var order=warden.orders.Single();
            Assert.AreEqual(OrderKind.Move,order.kind);
            Assert.Less(Vector2.Distance(order.point,town.position),9f);
            Assert.Greater(Vector2.Distance(warden.position,town.position),18f);
        }

        static (World world,EntityState warden,Vector2 forward) Field()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var warden=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaRunner);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var line=Enumerable.Range(0,24).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12)))
                .Select(direction=>(start:town.position+direction*9,direction))
                .First(f=>world.Navigation.ClearLine(f.start,f.start+f.direction*26,.85f));
            warden.position=warden.previousPosition=line.start;
            foreach(var bystander in world.Entities.Where(e=>e.def.damage>0))bystander.attackReadyAt=100;
            return (world,warden,line.direction);
        }
        static GameCommand Javelin(EntityState warden,EntityState target)=>new GameCommand{player=0,kind=CommandKind.RidgeJavelin,
            actors=new[]{warden.id},target=target.id};
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);
    }
}
