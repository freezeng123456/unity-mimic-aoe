using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class TraditionAiSituationTests : TraditionScenario
    {
        [TestCase("coast")] [TestCase("river")] [TestCase("france")] [TestCase("ottoman")]
        [TestCase("wayfarer")] [TestCase("highland")] [TestCase("portuguese")] [TestCase("spanish")]
        [TestCase("german")] [TestCase("swedish")] [TestCase("japanese")] [TestCase("chinese")]
        [TestCase("indian")] [TestCase("russia")] [TestCase("hausa")] [TestCase("ethiopia")]
        [TestCase("inca")] [TestCase("haudenosaunee")] [TestCase("aztec")] [TestCase("italian")]
        [TestCase("malta")] [TestCase("lakota")] [TestCase("usa")] [TestCase("mexico")]
        [TestCase("denmark")] [TestCase("poland")]
        public void StandardAiCanChooseTheCivilizationAction(string civ)
        {
            var site=SetUpPosition(civ);
            // In these two seeded positions the neutral camp covers the actual work site.
            // Clear it for the positive control, keep it intact in the refusal test below.
            if(civ==World.Inca||civ==World.Swedish)
            {
                foreach(var guard in NearbyGuardians(site))w.Remove(guard);
                w.Fog.Tick(w.Entities);
            }
            Assert.AreEqual("",w.TraditionReason(0,site),civ);
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            var used=w.Events.Single(e=>e.kind=="TraditionUsed"&&e.player==0);
            Assert.AreEqual(World.TraditionFor(civ).name,used.message);
        }

        [TestCase("swedish")] [TestCase("inca")]
        public void AiWaitsWhenGuardiansThreatenTheSite(string civ)
        {
            var site=SetUpPosition(civ);
            Assert.IsNotEmpty(NearbyGuardians(site));
            Assert.AreEqual("",w.TraditionReason(0,site));
            var ai=new SkirmishAI(w,0);
            ai.Tick(.1f);
            Assert.IsFalse(w.Events.Any(e=>e.kind=="TraditionUsed"&&e.player==0));
            Assert.AreEqual(0,p.tradition.readyAt);
        }

        EntityState[] NearbyGuardians(EntityState site)=>w.Entities.Where(e=>
            e.def.id=="guardian"&&e.Alive&&Vector2.Distance(site.position,e.position)<=25).ToArray();

        // Only the economic and placement prerequisites are arranged. The AI chooses
        // the command, including its target, during its normal first review.
        EntityState SetUpPosition(string civ)
        {
            Vector2? position=civ switch {
                "wayfarer"=>new Vector2(45,25),
                "chinese"=>new Vector2(42,24),
                "portuguese"=>new Vector2(65,32),
                "aztec" or "lakota"=>new Vector2(35,87),
                "swedish" or "hausa" or "indian" or "japanese" or "ethiopia" or "poland"=>new Vector2(43,88),
                _=>(Vector2?)null
            };
            EntityState site;
            if (civ==World.Inca)
            {
                w=new World(Catalog.Load(),314159,World.Inca,"france",5,MapTopology.Frontier);
                p.age=4;p.resources=new Cost(5000,5000,5000);
                var origin=town.position;
                var point=Enumerable.Range(16,8).SelectMany(radius=>Enumerable.Range(0,48)
                    .Select(i=>origin+new Vector2(Mathf.Cos(i*Mathf.PI/24),Mathf.Sin(i*Mathf.PI/24))*radius))
                    .Select(v=>new Vector2(Mathf.Round(v.x),Mathf.Round(v.y)))
                    .First(v=>w.CanBuild(0,World.IncaTambo,v)=="");
                site=w.Spawn(World.IncaTambo,0,point);
                var road=w.IncaRoads.Single();
                w.Spawn(World.IncaGuard,0,(road.Start+road.End)*.5f);
            }
            else site=Begin(civ,position);

            switch(civ)
            {
                case "coast":
                    site=At("house",town,9);
                    At("house",site,6);
                    At("pike",town,7,3,1);At("pike",town,7,4,1);
                    break;
                case "river": p.resources.coin=0;break;
                case "ottoman":
                    for(int i=0;i<4;i++)At("house",town,12+6*i,11);
                    for(int i=0;i<24;i++)At("yoruk",town,6+i%7,6+i/7);
                    break;
                case "wayfarer":
                    var cart=At("caravan",town,6);
                    At("escort",site,5);
                    Accept(new GameCommand{kind=CommandKind.TradeRoute,actors=new[]{cart.id},target=site.id});
                    break;
                case "highland":
                    w.ApplyTechnology(0,"highland_standard_jigs");p.prefabCharges=1;
                    var worker=At("villager",site,site.def.width*.5f+1);
                    w.Fog.Tick(w.Entities);Order(worker,OrderKind.Manufacture,site);
                    Accept(new GameCommand{kind=CommandKind.Manufacture,actors=new[]{site.id},item="construction_prefab"});
                    w.Spawn("tower",0,site.position+Vector2.right*14,false);
                    break;
                case "spanish":
                    At("missionary",site,4);p.shipmentTokens=2;
                    var card=p.deck.Select(id=>w.Rules.Card(id)).First(c=>c.age==1&&w.ShipmentReason(0,c.id)=="");
                    Accept(new GameCommand{kind=CommandKind.Ship,item=card.id});
                    break;
                case "swedish":
                    foreach(var tree in w.Entities.Where(e=>e.def.id=="tree"&&Vector2.Distance(e.position,site.position)<=8).ToArray())w.Remove(tree);
                    break;
                case "japanese":At("deer",site,5,0,-1);p.export=0;break;
                case "chinese":At(World.WarAcademy,site,12);break;
                case "indian":At(World.SacredCow,site,5);At(World.FlailElephant,site,-6).hp=30;break;
                case "russia":
                    var guard=At(World.Strelet,site,5);
                    w.Tick();Order(guard,OrderKind.Garrison,site);
                    Until(()=>guard.garrisonedIn!=0,100);break;
                case "hausa":
                    At(World.HausaUniversity,site,16);
                    At(World.HausaZebu,site,-5).hausaCattleAge=World.HausaMatureAge;
                    At(World.HausaZebu,site,5).hausaCattleAge=World.HausaMatureAge;
                    break;
                case "ethiopia":
                    var mine=At("mine",site,0,0,-1);site.monasteryMine=mine.id;
                    p.influence=200;mine.remaining=300;break;
                case "aztec":At(World.AztecChinampa,site,12);At(World.AztecChinampa,site,24);break;
                case "lakota":
                    var chief=w.Entities.First(e=>e.owner==0&&e.def.id==World.LakotaWarChief);
                    chief.position=site.position+Vector2.right*37;
                    At("lakota_club_warrior",chief,7);break;
                case "poland":
                    var farm=At(World.PolishFolwark,site,14);
                    void Charter(EntityState estate,FolwarkCharter charter)=>Accept(new GameCommand{
                        kind=CommandKind.FolwarkCharter,actors=new[]{estate.id},index=(int)charter});
                    Charter(site,FolwarkCharter.Remount);Charter(farm,FolwarkCharter.Grain);break;
            }
            w.Fog.Tick(w.Entities);
            return site;
        }
    }
}
