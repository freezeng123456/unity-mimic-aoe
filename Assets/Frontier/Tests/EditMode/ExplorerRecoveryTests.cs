using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ExplorerRecoveryTests
    {
        [Test]
        public void SafeFieldRescueRestoresSameExplorerAcrossACompressedSave()
        {
            var world=Skirmish();
            var explorer=OpeningExplorer(world);
            var point=OpenGround(world,explorer);
            explorer.position=explorer.previousPosition=point;
            var rescuer=world.Spawn("pike",0,Neighbor(world,point,3,explorer.def.radius));
            rescuer.attackReadyAt=100;
            Assert.IsTrue(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{explorer.id},point=rescuer.position}).accepted);

            Down(world,explorer);
            Assert.IsFalse(explorer.Alive);
            Assert.IsFalse(world.IsVisible(0,explorer));
            Assert.IsEmpty(explorer.orders);
            Assert.IsFalse(world.Issue(new GameCommand{player=0,kind=CommandKind.Order,order=OrderKind.Move,
                actors=new[]{explorer.id},point=rescuer.position}).accepted);
            world.Tick(10);
            Assert.IsTrue(explorer.ExplorerDowned);
            world=ReloadMatch(world);
            explorer=world.Get(explorer.id);
            Assert.IsTrue(explorer.ExplorerDowned);

            world.Tick(9);

            Assert.IsTrue(explorer.Alive);
            Assert.AreEqual(world.MaxHp(explorer),explorer.hp);
            Assert.AreEqual(point,explorer.position);
            Assert.AreEqual(rescuer.id,world.Events.Single(e=>e.kind=="ExplorerRecovered").target);
            Assert.IsFalse(world.Events.Any(e=>e.hasEconomy&&e.target==explorer.id));
        }

        [Test]
        public void EnemyBlocksFieldRescueAndTownRansomChargesOnce()
        {
            var world=Skirmish();
            var explorer=OpeningExplorer(world);
            var point=OpenGround(world,explorer);
            explorer.position=explorer.previousPosition=point;
            var rescuer=world.Spawn("pike",0,Neighbor(world,point,4,explorer.def.radius));
            var hostile=world.Spawn("pike",1,Neighbor(world,point,5,explorer.def.radius));
            rescuer.attackReadyAt=hostile.attackReadyAt=100;
            world.Fog.Reveal(0,point,12);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var enemyTown=world.Entities.Single(e=>e.owner==1&&e.def.id=="town");
            Down(world,explorer);
            var command=Ransom(town,explorer);
            Assert.IsFalse(world.Issue(command).accepted,"The recovery wait applies to both routes.");
            world.Tick(19);
            Assert.IsTrue(explorer.ExplorerDowned,"A visible enemy present stops the allied rescue.");
            Assert.IsFalse(world.Issue(Ransom(enemyTown,explorer)).accepted);
            world.Players[0].resources=new Cost(0,0,99);
            Assert.IsFalse(world.Issue(command).accepted);
            Assert.AreEqual(99,world.Players[0].resources.coin);

            world.Players[0].resources=new Cost(0,0,150);
            var result=world.Issue(command);

            Assert.IsTrue(result.accepted,result.reason);
            Assert.IsTrue(explorer.Alive);
            Assert.That(Vector2.Distance(explorer.position,town.position),Is.LessThan(12));
            Assert.IsTrue(world.Navigation.IsWalkable(explorer.position,explorer.def.radius));
            Assert.AreEqual(50,world.Players[0].resources.coin);
            Assert.IsFalse(world.Issue(command).accepted);
            Assert.AreEqual(50,world.Players[0].resources.coin);
            Assert.AreEqual(1,world.Events.Count(e=>e.kind=="Payment"&&e.target==explorer.id));
            Assert.AreEqual(0,world.Players[0].losses);
        }

        [Test]
        public void CorruptSaveCannotMakeAnotherUnitRecoverable()
        {
            var world=Skirmish();
            var ordinary=world.Spawn("pike",0,new Vector2(60,60));
            world.Remove(ordinary);
            var snapshot=SnapshotCodec.Clone(world.CaptureState());
            snapshot.entities.Single(e=>e.state.id==ordinary.id).state.explorerRecoverAt=World.ExplorerRecoveryDelay;
            StringAssert.Contains("downed explorer",Assert.Throws<System.ArgumentException>(()=>World.Restore(world.Rules,snapshot)).Message);
        }

        [Test]
        public void IncaOpeningLeaderCanFallButManualRemovalIsPermanent()
        {
            var world=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
            var leader=world.Entities.Single(e=>e.owner==0&&e.def.id==World.IncaRunner);
            Down(world,leader);
            Assert.AreSame(leader,world.DownedExplorer(0));

            var opponent=world.Entities.Single(e=>e.owner==1&&e.def.id=="explorer");
            world.Remove(opponent,0);
            Assert.IsFalse(opponent.ExplorerDowned);
            Assert.IsNull(world.DownedExplorer(1));
        }

        private static World ReloadMatch(World world)
        {
            string directory=Path.Combine(Path.GetTempPath(),"Frontier-explorer-recovery-"+System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path=MatchSaveStore.SlotPath(directory,1);
                var data=new SavedMatch{matchId="explorer-recovery",appVersion="0.8.0",world=world.CaptureState(),
                    simulation=new MatchSimulation(world).CaptureState(),cameraPosition=new Vector3(50,30,20),
                    cameraFocus=new Vector2(52,24),cameraSize=18};
                MatchSaveStore.Write(path,data);
                return World.Restore(world.Rules,MatchSaveStore.Read(path,"0.8.0").world);
            }
            finally{Directory.Delete(directory,true);}
        }

        private static World Skirmish()=>new World(Catalog.Load(),314159,"france","ottoman",5,MapTopology.Frontier);
        private static EntityState OpeningExplorer(World world)=>world.Entities.Single(e=>e.owner==0&&e.def.id=="explorer");
        private static void Down(World world,EntityState explorer)=>world.ApplyDamage(explorer,10000,DamageKind.Ranged,1);
        private static GameCommand Ransom(EntityState town,EntityState explorer)=>new GameCommand
            {player=0,kind=CommandKind.RansomExplorer,actors=new[]{town.id},target=explorer.id};

        private static Vector2 OpenGround(World world,EntityState explorer)
        {
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            return Enumerable.Range(0,24).Select(i=>town.position+Direction(i)*23)
                .First(p=>world.Navigation.ClearLine(p,p+Vector2.right*5,explorer.def.radius)&&
                    world.Entities.All(e=>!e.Alive||Vector2.Distance(e.position,p)>10));
        }

        private static Vector2 Neighbor(World world,Vector2 point,float distance,float radius)
            =>Enumerable.Range(0,24).Select(i=>point+Direction(i)*distance)
                .First(p=>world.Navigation.ClearLine(point,p,radius));

        private static Vector2 Direction(int i)=>new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12));
    }
}
