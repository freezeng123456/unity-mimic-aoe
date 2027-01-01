using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FrontierAgeTests
    {
        static World Prepare(AgeChoiceDef route)
        {
            var w=new World(Catalog.Load(),314159,route.civilization,"france",5);
            var player=w.Players[0];
            player.age=route.age-1;player.resources=new Cost(20000,20000,20000);
            string house=player.civilization switch
            {
                World.Haudenosaunee=>"haud_longhouse",World.Swedish=>"torp",_=>"house"
            };
            if(player.civilization!=World.Lakota)
                for(int i=0;i<3;i++)w.Spawn(house,0,new Vector2(50+i*7,32));
            return w;
        }

        static void Accept(CommandResult result)=>Assert.IsTrue(result.accepted,result.reason);

        static void Advance(World w,AgeChoiceDef route)
        {
            var town=w.Entities.First(e=>e.owner==0&&e.def.id=="town");
            Assert.IsTrue(w.AgeChoices(0,route.age).Any(c=>c.id==route.id));
            Accept(w.Issue(new GameCommand{player=0,kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=route.id}));
            Assert.IsFalse(w.Players[0].technologies.Contains(route.tech));
            w.Tick(w.AgeAdvanceSeconds(0,route)+.25f);
            Assert.AreEqual(route.age,w.Players[0].age);
            Assert.IsTrue(w.Players[0].technologies.Contains(route.tech));
        }

        [TestCase("german_free_companies_3")]
        [TestCase("german_mobile_arsenal_4")]
        [TestCase("russia_steppe_garrisons_3")]
        [TestCase("russia_frontier_staves_4")]
        [TestCase("denmark_sound_patrol_3")]
        [TestCase("denmark_island_garrisons_4")]
        [TestCase("portuguese_lookout_chain_4")]
        [TestCase("swedish_farm_rotations_4")]
        [TestCase("italian_guild_fellowship_4")]
        [TestCase("malta_field_hospices_4")]
        [TestCase("poland_district_banners_4")]
        [TestCase("ethiopia_highland_wards_3")]
        [TestCase("ethiopia_royal_remounts_4")]
        [TestCase("haudenosaunee_relay_sentries_3")]
        [TestCase("haudenosaunee_timber_carriages_4")]
        [TestCase("aztec_floating_muster_3")]
        [TestCase("aztec_stone_crews_4")]
        [TestCase("lakota_prairie_remounts_3")]
        [TestCase("lakota_roving_outposts_4")]
        public void NewProductionPointNeedsThePaidChoiceAndPreservesTraining(string id)
        {
            var rules=Catalog.Load();
            var route=rules.ageChoices.Single(c=>c.id==id);
            var permit=rules.productionCharters.Single(c=>c.technology==route.tech);
            var w=Prepare(route);
            var town=w.Entities.Single(e=>e.owner==0&&e.def.id=="town");
            Assert.IsTrue(w.EntityAvailable(0,rules.Entity(permit.producer)));
            EntityState site;
            if(permit.producer==World.MountainMonastery)
            {
                var mine=w.Entities.First(e=>e.def.id=="mine"&&w.CanBuild(0,permit.producer,e.position)=="");
                var worker=w.Entities.First(e=>e.owner==0&&e.Worker);
                Accept(w.Issue(new GameCommand{kind=CommandKind.Build,actors=new[]{worker.id},item=permit.producer,point=mine.position}));
                site=w.MonasteryAtMine(mine.id);
                for(int i=0;i<1100&&!site.Complete;i++)w.Tick();
                Assert.IsTrue(site.Complete);
            }
            else site=permit.producer=="town"?town:w.Spawn(permit.producer,0,town.position+new Vector2(0,10));
            var def=rules.Entity(permit.unit);
            var train=new GameCommand{player=0,kind=CommandKind.Train,actors=new[]{site.id},item=def.id};
            Assert.AreEqual(int.MaxValue,w.MinimumTrainingAge(0,def,permit.producer));
            Assert.IsFalse(w.Issue(train).accepted);
            Advance(w,route);
            Assert.AreEqual(route.age,w.MinimumTrainingAge(0,def,permit.producer));
            var balance=w.Players[0].resources;
            Accept(w.Issue(train));
            Assert.AreEqual(balance,w.Players[0].resources+w.UnitCost(0,def)*w.TrainingBatchSize(0,def.id));
            var saved=w.CaptureState();
            var resumed=World.Restore(rules,saved);
            resumed.Tick(def.time+1);
            Assert.IsTrue(resumed.Events.Any(e=>e.kind=="UnitTrained"&&e.entity==site.id&&e.message==def.id));
            Assert.IsTrue(resumed.UnitBenefitsFromTechnology(resumed.Entities.First(e=>e.owner==0&&e.def.id==def.id),rules.Tech(route.tech)));
            saved.players[0].technologies=saved.players[0].technologies.Where(t=>t!=route.tech).ToArray();
            Assert.Throws<ArgumentException>(()=>World.Restore(rules,saved));
        }

        [TestCase("usa_massachusetts_2")]
        [TestCase("usa_georgia_3")]
        [TestCase("usa_michigan_4")]
        [TestCase("usa_illinois_5")]
        [TestCase("mx_oaxaca_3")]
        [TestCase("mx_guanajuato_4")]
        [TestCase("mx_jalisco_5")]
        [TestCase("usa_connecticut_2")]
        [TestCase("usa_new_hampshire_2")]
        [TestCase("usa_delaware_3")]
        [TestCase("usa_south_carolina_3")]
        [TestCase("usa_missouri_4")]
        [TestCase("usa_indiana_4")]
        [TestCase("usa_wisconsin_5")]
        [TestCase("usa_tennessee_5")]
        [TestCase("mx_yucatan_2")]
        [TestCase("mx_queretaro_2")]
        [TestCase("mx_zacatecas_3")]
        [TestCase("mx_guerrero_3")]
        [TestCase("mx_sinaloa_4")]
        [TestCase("mx_hidalgo_4")]
        [TestCase("mx_nuevo_leon_5")]
        [TestCase("mx_chiapas_5")]
        public void StateOffersTwoUsableCardsAndExcludesAllCompetingStates(string id)
        {
            var rules=Catalog.Load();
            var route=rules.ageChoices.Single(c=>c.id==id);
            var w=Prepare(route);
            var cards=rules.cards.Where(c=>c.statehood==route.tech).ToArray();
            var rivals=w.AgeChoices(0,route.age).Where(c=>c.tech!=route.tech).ToArray();
            Assert.AreEqual(2,cards.Length);
            Assert.AreEqual(4,rivals.Length);
            var initial=w.Players[0].deck.ToArray();
            w.Players[0].shipmentTokens=2;
            foreach(var card in cards)
                Assert.IsFalse(w.Issue(new GameCommand{kind=CommandKind.Ship,item=card.id}).accepted);
            Advance(w,route);
            foreach(var card in cards)
            {
                Assert.IsTrue(w.ActiveShipmentCards(0).Contains(card.id));
                Accept(w.Issue(new GameCommand{kind=CommandKind.Ship,item=card.id}));
            }
            w=World.Restore(rules,w.CaptureState());
            foreach(var card in cards)
            {
                w.Tick(card.travel+1);
                Assert.IsTrue(w.Events.Any(e=>e.kind=="ShipmentArrived"&&e.player==0));
                if(!string.IsNullOrEmpty(card.tech))Assert.Contains(card.tech,w.Players[0].technologies.ToArray());
                if(!string.IsNullOrEmpty(card.unit))Assert.GreaterOrEqual(w.Entities.Count(e=>e.owner==0&&e.def.id==card.unit),card.count);
            }
            Assert.IsEmpty(w.Players[0].shipments);
            CollectionAssert.AreEqual(initial,w.Players[0].deck);
            var permit=rules.productionCharters.SingleOrDefault(c=>c.technology==cards[1].tech);
            if(permit!=null)
            {
                var site=w.Entities.FirstOrDefault(e=>e.owner==0&&e.def.id==permit.producer)??
                    w.Spawn(permit.producer,0,new Vector2(48,49));
                Assert.IsTrue(w.EntityAvailable(0,site.def),permit.producer);
                Accept(w.Issue(new GameCommand{kind=CommandKind.Train,item=permit.unit,actors=new[]{site.id}}));
                w=World.Restore(rules,w.CaptureState());
                w.Tick(rules.Entity(permit.unit).time+1);
                Assert.IsTrue(w.Events.Any(e=>e.kind=="UnitTrained"&&e.entity==site.id&&e.message==permit.unit));
            }
            foreach(var rival in rivals)
            {
                Assert.IsFalse(w.ActiveShipmentCards(0).Any(c=>rules.Card(c).statehood==rival.tech));
                var invalid=w.CaptureState();
                invalid.players[0].technologies=invalid.players[0].technologies.Append(rival.tech).ToArray();
                Assert.Throws<ArgumentException>(()=>World.Restore(rules,invalid));
            }
        }

        [Test] public void AgePlanUsesLocalInfrastructureAndKnownThreats()
        {
            var r=Catalog.Load();
            var w=new World(r,10,"russia","france",5);
            var plan=new AiAgePlan(w,0);
            w.Players[0].age=2;
            const string route="russia_steppe_garrisons_3";
            Assert.AreNotEqual(route,plan.ChooseBranch(true,true));
            w.Spawn("blockhouse",0,new Vector2(26,17));
            Assert.AreNotEqual(route,plan.ChooseBranch(false));
            Assert.AreEqual(route,plan.ChooseBranch(true,true));
            var coastal=new World(r,12,World.UnitedStates,"france",5,MapTopology.PearlSound);
            Assert.AreEqual("usa_massachusetts_2",new AiAgePlan(coastal,0).ChooseBranch(false));
            Assert.AreEqual("usa_virginia_2",new AiAgePlan(coastal,0).ChooseBranch(true));
        }
    }
}
