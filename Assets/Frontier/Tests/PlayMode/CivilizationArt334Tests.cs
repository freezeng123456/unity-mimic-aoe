using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class CivilizationArt334Tests : NativeInputFixture
    {
        private RawImage Face => session.GetComponentsInChildren<RawImage>().Single(i=>i.name=="Field portrait");

        [UnityTest] public IEnumerator SameTownDefinitionUsesTheOwnerAndRestoresTheFirstPortrait()
        {
            var home=game.World.Entities.First(e=>e.owner==0&&e.def.id=="town");
            var away=game.World.Entities.First(e=>e.owner==1&&e.def.id=="town");
            game.World.Fog.Reveal(0,away.position,12);
            game.Controls.Select(home);yield return Ready();
            var image=Face;
            Assert.IsTrue(image.enabled);
            var original=(image.texture,image.uvRect);
            game.Controls.Select(away);yield return Ready();
            Assert.AreNotEqual(original,(Face.texture,Face.uvRect));
            game.Controls.Select(home);yield return Ready();
            Assert.AreEqual(original,(Face.texture,Face.uvRect));
        }

        [UnityTest] public IEnumerator AfterTheBritishReformTheBarracksPortraitAndOrderMatchTheRanger()
        {
            var world=game.World;
            var player=world.Players[0];
            player.age=4;
            player.technologies.Add(World.BritishRangersTechnology);
            player.resources=new Cost(5000,5000,5000);
            var barracks=SpawnHere("barracks",0);
            var ranger=SpawnHere(World.BritishRanger,0,site+Vector2.right*5);
            game.Controls.Select(ranger);yield return Ready();
            var portrait=Face.texture;
            var cell=Face.uvRect;
            Assert.IsNotNull(portrait);
            game.Controls.Select(barracks);yield return Ready();
            var icon=session.GetComponentsInChildren<RawImage>().Single(i=>i.name=="Model portrait"&&
                i.enabled&&i.texture==portrait&&i.uvRect==cell&&i.transform.parent.GetComponent<Button>()!=null);
            yield return Click(ButtonCenter(icon.transform.parent.GetComponent<Button>()));
            Assert.AreEqual(World.BritishRanger,barracks.queue.Single().item);
            Assert.AreEqual(World.BritishRanger,world.TrainingOutputDefinition(0,world.Rules.Entity("longbow"),barracks.def.id).id);
        }
    }
}
