using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class ExplorerRecoveryInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator TownCenterRansomButtonRecoversTheOpeningUnit()
        {
            var world=game.World;
            var explorer=world.Entities.Single(e=>e.owner==0&&(e.def.tags&Tags.Explorer)!=0);
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            explorer.position=explorer.previousPosition=site;
            world.ApplyDamage(explorer,10000,DamageKind.Ranged,1);
            Assert.IsTrue(explorer.ExplorerDowned);
            var resources=world.Players[0];
            resources.resources=new Cost(0,0,150);
            game.Controls.Select(town);
            yield return Ready();
            Assert.IsFalse(FindButton("RANSOM EXPLORER").interactable);

            world.Tick(World.ExplorerRecoveryDelay+.5f);
            yield return Ready();
            Button button=FindButton("RANSOM EXPLORER");
            Assert.IsTrue(button.interactable);
            float coins=resources.resources.coin;
            yield return Click(ButtonCenter(button));

            Assert.AreSame(explorer,world.Get(explorer.id));
            Assert.IsTrue(explorer.Alive);
            Assert.AreEqual(World.ExplorerRansomCost.coin,coins-resources.resources.coin,.001f);
            Assert.IsFalse(session.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("RANSOM EXPLORER")));
        }
    }
}
