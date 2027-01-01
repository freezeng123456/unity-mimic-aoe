using System;
using System.IO;
using NUnit.Framework;

namespace Frontier.Tests
{
    public sealed class HomeCityCollectionTests
    {
        string directory;
        [SetUp] public void Start()=>directory=Path.Combine(Path.GetTempPath(),"Frontier-Plates-"+Guid.NewGuid().ToString("N"));
        [TearDown] public void Finish(){if(Directory.Exists(directory))Directory.Delete(directory,true);}

        [Test] public void ThreeArrivalsAndAWinUnlockOnlyThisCivAndSurviveAColdLoad()
        {
            var rules=Catalog.Load();
            var gallery=HomeCityCollection.Load(rules,directory);
            var world=new World(rules,319,"chinese","coast",5);
            var p=world.Players[0];
            p.age=2;p.shipmentTokens=3;
            p.deck.Clear();
            foreach(var id in new[]{"food_supply_2","wood_supply_2","coin_supply_2"})
            {
                p.deck.Add(id);
                var result=world.Issue(new GameCommand{player=0,kind=CommandKind.Ship,item=id});
                Assert.IsTrue(result.accepted,result.reason);
            }
            for(int i=0;i<760;i++)world.Tick();
            Assert.AreEqual(1,p.shipments.Count);
            gallery.RecordMatch(world,0);
            Assert.IsFalse(gallery.Select(p.civilization,CityPlate.Trade));
            world=World.Restore(rules,world.CaptureState());
            for(int i=0;i<360;i++)world.Tick();
            Assert.AreEqual(0,world.Players[0].shipments.Count);
            gallery.RecordMatch(world,0);
            Assert.IsTrue(gallery.Select("chinese",CityPlate.Trade));
            Assert.IsFalse(gallery.Select("chinese",CityPlate.Guard));
            Assert.IsFalse(gallery.Owns("coast",CityPlate.Trade));
            Assert.IsTrue(world.Issue(new GameCommand{player=1,kind=CommandKind.Resign}).accepted);
            world.Tick();
            gallery.RecordMatch(world,0);gallery.RecordMatch(world,1);
            gallery=HomeCityCollection.Load(rules,directory);
            Assert.IsTrue(gallery.CanSave);
            Assert.AreEqual(CityPlate.Trade,gallery.Selected("chinese"));
            Assert.IsFalse(gallery.Select("coast",CityPlate.Guard));
            Assert.IsTrue(gallery.Select("chinese",CityPlate.Guard));
            Assert.AreEqual(CityPlate.Guard,HomeCityCollection.Load(rules,directory).Selected("chinese"));
        }

        [Test] public void ANewerOrTruncatedProfileIsNeverOverwritten()
        {
            var rules=Catalog.Load();
            Directory.CreateDirectory(directory);
            string file=Path.Combine(directory,"city-plates.json"),original="{\"schema\":2,\"cities\":[]}";
            File.WriteAllText(file,original);
            var gallery=HomeCityCollection.Load(rules,directory);
            Assert.IsFalse(gallery.CanSave);
            var world=new World(rules,22,"france","ottoman",5);
            Assert.IsTrue(world.Issue(new GameCommand{player=1,kind=CommandKind.Resign}).accepted);
            world.Tick();
            gallery.RecordMatch(world,0);
            Assert.IsTrue(gallery.Select("france",CityPlate.Guard));
            Assert.AreEqual(original,File.ReadAllText(file));
        }
    }
}
