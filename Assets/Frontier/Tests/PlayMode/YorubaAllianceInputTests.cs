using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    public sealed class YorubaAllianceInputTests : NativeInputFixture
    {
        [UnityTest]
        public IEnumerator ChooseYorubaRecruitFromBothBuildingsAndResearchWrestling()
        {
            game.PlayerCivilization=World.Hausa;game.OpponentCivilization="france";
            game.MatchSeed=314159;game.SelectedMap=MapTopology.Frontier;game.AgeLimit=5;
            game.StartMatch();game.enabled=false;
            var world=game.World;
            var player=world.Players[0];player.age=3;player.resources=new Cost(2500,2500,2500);
            player.influence=1000;
            var town=world.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            var palace=world.Spawn(World.HausaPalace,0,town.position+new Vector2(11,4));
            game.Controls.Select(town);yield return Ready();
            yield return Click(ButtonCenter(FindButton("ADVANCE AGE")));
            var visible=session.GetComponentsInChildren<UnityEngine.UI.Button>();
            if(!visible.Any(button=>button.name.StartsWith("YORUBA ALLIANCE")))
                yield return Click(ButtonCenter(FindButton("MORE ALLIANCES")));
            var alliance=FindButton("YORUBA ALLIANCE");
            StringAssert.Contains("1000 Influence in collectible tokens",alliance.name);
            yield return Click(ButtonCenter(alliance));
            world.Tick(town.queue.Single().duration+.1f);
            for(int i=0;i<5;i++)world.Tick(.1f);
            Assert.IsTrue(world.HasYorubaAlliance(0));

            var embassy=world.Spawn(World.NativeEmbassy,0,town.position+new Vector2(-11,6));
            var campus=world.Spawn(World.HausaUniversity,0,town.position+new Vector2(0,-10));
            world.Spawn("house",0,town.position+new Vector2(-8,-11));
            game.Controls.Select(palace);yield return Ready();
            var rider=FindButton("Eso Rider");
            StringAssert.Contains("160 INFLUENCE",rider.name);
            yield return Click(ButtonCenter(rider));
            Assert.AreEqual(160,palace.queue.Single().paidInfluence);
            game.Controls.Select(embassy);yield return Ready();
            yield return Click(ButtonCenter(FindButton("Oyo Legionary")));
            for(int frame=0;frame<12&&embassy.queue.Count==0;frame++)yield return null;
            Assert.AreEqual(160,embassy.queue.Single().paidInfluence);
            world.Tick(50.1f);
            var eso=world.Entities.Single(e=>e.owner==0&&e.def.id==World.YorubaEsoRider);
            var oyo=world.Entities.Single(e=>e.owner==0&&e.def.id==World.YorubaLegionary);
            var mount=ProceduralArt.BuildEntity(eso,session.transform,World.Hausa,4);
            var infantry=ProceduralArt.BuildEntity(oyo,session.transform,World.Hausa,4);
            Assert.IsNotNull(mount.GetComponent<SkinnedMount178>());
            Assert.IsNotEmpty(mount.GetComponentsInChildren<SkinnedMeshRenderer>());
            Assert.IsNotEmpty(infantry.GetComponentsInChildren<SkinnedMeshRenderer>());
            Assert.IsTrue(infantry.GetComponent<UnitRig>().JavelinThrow);

            game.Controls.Select(campus);yield return Ready();
            yield return Click(ButtonCenter(FindButton("TECHNOLOGIES")));
            yield return Click(ButtonCenter(FindButton("Yoruba Wrestling\nRESEARCH")));
            for(int frame=0;frame<12&&campus.queue.Count==0;frame++)yield return null;
            Assert.AreEqual(540,campus.queue.Single().paidInfluence);
            world.Tick(40.1f);
            Assert.IsTrue(player.technologies.Contains(World.YorubaWrestling));
        }
    }
}
