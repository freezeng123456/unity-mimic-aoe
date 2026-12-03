using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class IncaMaulguardTests
    {
        [Test]
        public void StoneOathKeepsProgressAcrossPauseAndRestoreAndWaitsForHousing()
        {
            var world=Create();
            var owner=world.Players[0];
            owner.age=2;
            var court=world.Spawn(World.IncaPlaza,0,new Vector2(28,39));
            var priestess=world.Spawn(World.IncaPriestess,0,new Vector2(24,38));
            CommandResult Rite(IncaCeremonyMode mode)=>world.Issue(new GameCommand{player=0,kind=CommandKind.IncaCeremony,
                actors=new[]{court.id},index=(int)mode});
            Assert.IsFalse(Rite(IncaCeremonyMode.StoneOath).accepted);
            owner.age=3;
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Garrison,
                actors=new[]{priestess.id},target=court.id}));
            Until(world,()=>priestess.garrisonedIn==court.id,300);
            Accept(Rite(IncaCeremonyMode.StoneOath));
            Until(world,()=>court.incaStoneOathWork>=40,300);
            float partial=court.incaStoneOathWork;
            Accept(Rite(IncaCeremonyMode.Muster));
            Until(world,()=>court.incaMusterWork>=20,180);
            Assert.AreEqual(partial,court.incaStoneOathWork);
            world=World.Restore(world.Rules,world.CaptureState());
            owner=world.Players[0];
            court=world.Get(court.id);
            Assert.AreEqual(partial,court.incaStoneOathWork);
            Accept(Rite(IncaCeremonyMode.StoneOath));
            owner.populationCap=owner.usedPopulation+1;
            Until(world,()=>court.status=="Rite waiting for housing",1800);
            Assert.AreEqual(World.IncaStoneOathWork,court.incaStoneOathWork);
            Assert.IsFalse(world.Events.Any(e=>e.kind=="IncaStoneOathReady"));
            world.Spawn(World.IncaHouse,0,new Vector2(40,32));
            Until(world,()=>world.Events.Any(e=>e.kind=="IncaStoneOathReady"),10);
            var recruit=world.Get(world.Events.Single(e=>e.kind=="IncaStoneOathReady").target);
            Assert.AreEqual(World.IncaMaulguard,recruit.def.id);
            Assert.AreEqual(0,court.incaStoneOathWork);
            Assert.GreaterOrEqual(court.incaMusterWork,20);
            Assert.IsFalse(world.IsWater(recruit.position));
        }

        [Test]
        public void MaulHitsTheFrontRankWithoutHittingAnAllyOrAnEnemyAtItsBack()
        {
            var world=Create();
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var point=town.position+Vector2.right*8;
            var guard=world.Spawn(World.IncaMaulguard,0,point);
            var primary=world.Spawn("pike",1,point+new Vector2(1.35f,0));
            var front=world.Spawn("pike",1,point+new Vector2(1.72f,1.28f));
            var back=world.Spawn("pike",1,point+new Vector2(-.64f,.66f));
            var ally=world.Spawn(World.IncaGuard,0,point+new Vector2(1.72f,-1.15f));
            foreach(var fighter in new[]{primary,front,back,ally})
            {
                fighter.hold=true;
                fighter.attackReadyAt=30;
            }
            world.Fog.Reveal(0,point,10);
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{guard.id},target=primary.id}));
            Until(world,()=>world.Events.Any(e=>e.kind=="Fire"&&e.entity==guard.id),16);
            var hits=world.Events.Where(e=>e.kind=="Damage"&&e.entity==guard.id).ToArray();
            CollectionAssert.AreEquivalent(new[]{primary.id,front.id},hits.Select(e=>e.target));
            Assert.AreEqual(1,world.Events.Single(e=>e.kind=="MeleeAreaHit"&&e.entity==guard.id).amount);
        }

        [Test]
        public void AFieldSkirmisherCanFireAndRetreatBeforeTheMaulMakesContact()
        {
            var world=Create();
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var line=Enumerable.Range(0,24).Select(i=>new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12)))
                .Select(direction=>(point:town.position+direction*9,direction))
                .First(f=>world.Navigation.ClearLine(f.point,f.point+f.direction*24,.85f));
            var guard=world.Spawn(World.IncaMaulguard,0,line.point);
            var rifle=world.Spawn("skirmisher",1,line.point+line.direction*10);
            world.Fog.Reveal(0,rifle.position,26);
            world.Fog.Reveal(1,guard.position,26);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{rifle.id},target=guard.id}));
            Accept(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Attack,
                actors=new[]{guard.id},target=rifle.id}));
            Until(world,()=>world.Events.Any(e=>e.kind=="Fire"&&e.entity==rifle.id),17);
            Accept(world.Issue(new GameCommand{player=1,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{rifle.id},point=line.point+line.direction*24}));
            for(int tick=0;tick<19;tick++)world.Tick();
            Assert.IsTrue(world.Events.Any(e=>e.kind=="Damage"&&e.entity==rifle.id&&e.target==guard.id&&e.amount>0));
            Assert.IsFalse(world.Events.Any(e=>e.kind=="Damage"&&e.entity==guard.id&&e.target==rifle.id));
            Assert.Greater(Vector2.Distance(guard.position,rifle.position),5);
        }

        static World Create()=>new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static void Until(World world,Func<bool> complete,int ticks)
        {
            for(int i=0;i<ticks&&!complete();i++)world.Tick();
            Assert.IsTrue(complete(),"Expected state did not occur within the tick limit");
        }
    }
}
