using System;
using System.Linq;
using NUnit.Framework;
namespace Frontier.Tests
{
    public sealed class ContentExpansionRulesTests
    {
        [Test] public void EachCivilizationHasASubstantialLegalPoolAndDistinctCompletePresets()
        {
            var r=Catalog.Load();CollectionAssert.AreEqual(new[]{"coast","river","france","ottoman","wayfarer","highland","portuguese","spanish","german","swedish",World.Japanese,World.Chinese,World.Indian,World.Russian,World.Hausa,World.Ethiopian,
                World.Inca,World.Haudenosaunee,World.Aztec,World.Italian,"malta",World.Lakota,
                World.UnitedStates,World.Mexico,World.Denmark,World.Poland},r.civs.Select(c=>c.id));
            foreach(var civ in r.civs)
            {
                var available=DeckLibrary.Available(r,civ.id);
                Assert.GreaterOrEqual(available.Count,43,civ.id);
                var harborCards=civ.id==World.Japanese?new[]{"japanese_fune_2","japanese_atakebune_3","japanese_tekkousen_4"}:
                    civ.id==World.Inca?new[]{"naval_transport",World.IncaReedPatrol}:
                    new[]{"naval_transport","naval_frigate","naval_monitor"};
                CollectionAssert.IsSubsetOf(harborCards,available.Select(c=>c.id),civ.id+" needs legal harbor support cards");
                var presets=new[]{"economy","military","technology"}.Select(name=>DeckLibrary.Preset(r,civ.id,name)).ToArray();
                foreach(var deck in presets)
                {
                    Assert.AreEqual(25,deck.Count,civ.id);Assert.AreEqual(25,deck.Distinct().Count());
                    Assert.AreEqual("",DeckLibrary.Validate(r,civ.id,deck));
                    Assert.IsTrue(deck.Select(r.Card).Any(c=>c.age==1),civ.id+" needs an opening shipment");
                    Assert.IsTrue(deck.Select(r.Card).Any(c=>c.age==5),civ.id+" needs a late-game shipment");
                    if(civ.id=="swedish")
                        CollectionAssert.IsSubsetOf(new[]{"swedish_settlers_1","swedish_carolean_company_2","swedish_julita_cannon_2","card_swedish_engelsberg"},deck);
                }
                for(int i=0;i<presets.Length;i++)for(int j=i+1;j<presets.Length;j++)
                    Assert.IsFalse(presets[i].OrderBy(x=>x).SequenceEqual(presets[j].OrderBy(x=>x)),civ.id+" presets need different contents");
            }
        }
        [Test] public void ExpandedCardRewardsAreDefinedAndAvailableInTheirRequiredEra()
        {
            var r=Catalog.Load();Assert.AreEqual(r.cards.Length,r.cards.Select(c=>c.id).Distinct().Count());
            foreach(var card in r.cards)
            {
                Assert.That(card.age,Is.InRange(1,5),card.id);
                bool reward=card.crates.food+card.crates.wood+card.crates.coin>0||World.ShipmentInfluenceTokens(card.id)>0;
                if(!string.IsNullOrEmpty(card.unit))
                {
                    var u=r.Entity(card.unit);Assert.NotNull(u,card.id);
                    // This existing Age III muster precedes Age IV barracks recruitment.
                    if(card.id=="ottoman_nizam_six_3")
                    {Assert.AreEqual(World.NizamFusilier,u.id);Assert.AreEqual(3,card.age);}
                    else if(card.id==World.ShipMamelukes)
                    {Assert.AreEqual(World.Mameluke,u.id);Assert.AreEqual(3,card.age);}
                    else if(card.id=="mx_baja_assembly_shipment_1")
                    {Assert.AreEqual(World.MexicanVaquero,u.id);Assert.AreEqual(2,card.age);}
                    else Assert.LessOrEqual(RequiredAge(r,card.civilization,u),card.age,card.id);
                    // These two cargos are counted when the shipment leaves.
                    if(card.id==World.TexasSettlementCard)Assert.AreEqual("villager",card.unit);
                    else if(card.id==World.SpanishReconquistaCard)Assert.AreEqual(World.SpanishConquistador,card.unit);
                    else Assert.Greater(card.count,0,card.id);
                    reward=true;
                    if(!string.IsNullOrEmpty(card.civilization))Assert.IsTrue(DeckLibrary.EntityAllowed(r,card.civilization,u.id),card.id);
                }
                if(!string.IsNullOrEmpty(card.tech))
                {
                    var t=r.Tech(card.tech);Assert.NotNull(t,card.id);Assert.LessOrEqual(t.age,card.age,card.id);reward=true;
                    if(!string.IsNullOrEmpty(t.civilization))Assert.AreEqual(t.civilization,card.civilization,card.id);
                }
                Assert.IsTrue(reward,card.id+" must deliver an actual reward");
            }
        }
        [Test] public void ReplacedMilitaryUnitsCannotReturnThroughSharedCards()
        {
            var r=Catalog.Load();
            foreach(var id in new[]{"reserve_pike","hussars","reserve_hussar","skirmishers","reserve_skirmisher"})
            {
                Assert.IsFalse(DeckLibrary.Available(r,"wayfarer").Any(c=>c.id==id),id);
                Assert.IsNotEmpty(DeckLibrary.Validate(r,"wayfarer",new[]{id}),id);
                Assert.AreEqual(id!="skirmishers"&&id!="reserve_skirmisher",DeckLibrary.CardAllowed(r,"coast",r.Card(id)),id+" respects British longbow replacement");
                Assert.IsTrue(DeckLibrary.CardAllowed(r,"river",r.Card(id)),id+" still belongs in existing river pool");
            }
            foreach(var id in new[]{"skirmishers","reserve_skirmisher"})
                Assert.IsFalse(DeckLibrary.CardAllowed(r,"portuguese",r.Card(id)),id+" respects the Cassador replacement");
            Assert.IsTrue(DeckLibrary.EntityAllowed(r,"portuguese","cannon"));
            Assert.IsFalse(DeckLibrary.CardAllowed(r,"highland",r.Card("reserve_pike")));
            Assert.IsFalse(DeckLibrary.CardAllowed(r,"coast",r.Card("highland_culverin_battery")));
        }
        [Test] public void EveryAdvancementOffersValidFactionSpecificChoices()
        {
            var r=Catalog.Load();
            var fastChoices=new[]{"river_exiled_prince_3","france_exiled_prince_3","ottoman_exiled_prince_3"};
            var japanWonders=new[]{new[]{"toshogu_shrine","torii_gates",World.GreatBuddha},new[]{"golden_pavilion","shogunate",World.GreatBuddha},
                new[]{"toshogu_shrine","golden_pavilion",World.GreatBuddha},new[]{"torii_gates","shogunate",World.GreatBuddha}};
            var timedRewards=new[]{"spanish_papal_guard_4","inca_dispatch_2","inca_dispatch_3","inca_dispatch_4","inca_dispatch_5"};
            CollectionAssert.AreEquivalent(fastChoices.Concat(timedRewards),r.ageChoices.Where(c=>c.queueSeconds>0).Select(c=>c.id));
            Assert.AreEqual(r.ageChoices.Length,r.ageChoices.Select(c=>c.id).Distinct().Count());
            foreach(var civ in r.civs)for(int age=2;age<=5;age++)
            {
                var choices=r.ageChoices.Where(c=>c.civilization==civ.id&&c.age==age).ToArray();
                bool japan=civ.id==World.Japanese;
                bool china=civ.id==World.Chinese;
                bool india=civ.id==World.Indian;
                var counts=civ.id switch
                {
                    "coast"=>new[]{3,4,3,4},
                    "river" or "france" or "ottoman"=>new[]{3,5,3,4},
                    "wayfarer" or "highland" or World.Japanese=>new[]{3,3,3,3},
                    "portuguese" or "swedish" or World.Italian or "malta" or World.Poland or
                    "spanish" or World.Indian or "german" or World.Russian or World.Denmark=>new[]{2,3,3,3},
                    World.Chinese=>new[]{4,4,4,4},
                    World.Hausa=>new[]{6,6,8,10},
                    World.Ethiopian=>new[]{5,3,3,3},
                    World.Inca=>new[]{3,4,4,3},
                    World.UnitedStates or World.Mexico=>new[]{5,5,5,5},
                    World.Haudenosaunee or World.Aztec or World.Lakota=>new[]{2,3,3,2},
                    _=>throw new System.ArgumentException("Missing age choice counts for "+civ.id)
                };
                Assert.AreEqual(counts[age-2],choices.Length,civ.id+age);
                if(japan)CollectionAssert.AreEquivalent(japanWonders[age-2],choices.Select(choice=>choice.wonder));
                if(china)CollectionAssert.AreEquivalent(new[]{World.SummerPalace,World.PorcelainTower,World.ConfucianAcademy,World.TempleOfHeaven},choices.Select(choice=>choice.wonder));
                if(india)
                {
                    var indianWonders=age<=3?new[]{World.AgraFort,World.KarniMata}:new[]{World.CharminarGate,World.TowerOfVictory};
                    CollectionAssert.AreEquivalent(age==2?indianWonders:indianWonders.Append(World.TajMahal),choices.Select(choice=>choice.wonder));
                }
                foreach(var choice in choices)
                {
                    if(japan||china||india)
                    {
                        var wonder=r.Entity(choice.wonder);
                        Assert.IsTrue(World.IsAgeWonder(choice.wonder));
                        Assert.IsTrue(DeckLibrary.EntityAllowed(r,civ.id,choice.wonder));
                        Assert.AreEqual(EntityKind.Building,wonder.kind);
                        Assert.AreEqual(0,choice.queueSeconds);
                    }
                    else Assert.IsTrue(string.IsNullOrEmpty(choice.wonder),choice.id);
                    bool hasReward=choice.crates.food+choice.crates.wood+choice.crates.coin>0;
                    if(!string.IsNullOrEmpty(choice.tech))
                    {
                        var tech=r.Tech(choice.tech);Assert.NotNull(tech,choice.id);
                        if(choice.tech!="imperial_mercenary_contract")Assert.AreEqual(civ.id,tech.civilization,choice.id);
                        if(japan||civ.id is World.Inca or World.Hausa)Assert.LessOrEqual(tech.age,age,choice.id);
                        else Assert.AreEqual(age,tech.age);
                        Assert.IsTrue(string.IsNullOrEmpty(tech.building),choice.id+" choice cannot also be bought at a building");
                        Assert.IsFalse(r.cards.Any(c=>c.tech==choice.tech),choice.id+" choice cannot also be granted by a card");
                        hasReward=true;
                    }
                    if(!string.IsNullOrEmpty(choice.unit))
                    {
                        Assert.IsTrue(DeckLibrary.EntityAllowed(r,civ.id,choice.unit),choice.id);
                        if(choice.id=="japanese_torii_gates_2")Assert.AreEqual("samurai",choice.unit);
                        else if(choice.id=="japanese_great_buddha_2")Assert.AreEqual("naginata",choice.unit);
                        else if(choice.id is "mercenary_contractor_france_3" or "mercenary_contractor_italian_3")
                            Assert.AreEqual("charter_mercenary_mounted_rifleman",choice.unit);
                        else Assert.LessOrEqual(RequiredAge(r,civ.id,r.Entity(choice.unit)),age,choice.id);
                        Assert.Greater(choice.count,0);
                        hasReward=true;
                    }
                    if(choice.queueSeconds>0)
                    {
                        Assert.Less(choice.queueSeconds,r.Age(age).time,choice.id);
                        Assert.AreEqual(timedRewards.Contains(choice.id),hasReward,choice.id);
                    }
                    else Assert.IsTrue(hasReward,choice.id+" must grant a valid reward");
                }
            }
        }
        [Test] public void SpecialistMilitaryUnitsHaveLegalProducersAndSequentialUpgradeLadders()
        {
            var r=Catalog.Load();
            foreach(var id in new[]{"escort","outrider","convoy_gunner","field_engineer","culverin","shield_guard"})
            {
                var unit=r.Entity(id);Assert.NotNull(unit);Assert.IsTrue(DeckLibrary.EntityAllowed(r,unit.civilization,unit.producer));
                var producer=r.Entity(unit.producer);Assert.AreEqual(EntityKind.Building,producer.kind);Assert.LessOrEqual(producer.age,unit.age);
                string previous="";int age=3;
                foreach(var rank in new[]{"veteran","guard","imperial"})
                {
                    var tech=r.Tech(rank+"_"+id);Assert.NotNull(tech);Assert.AreEqual(unit.civilization,tech.civilization);
                    Assert.AreEqual(age++,tech.age);Assert.AreEqual(previous,tech.requires);CollectionAssert.AreEqual(new[]{id},tech.units);
                    Assert.Greater(tech.attack,0);Assert.Greater(tech.health,0);previous=tech.id;
                }
            }
        }
        [Test] public void FreightAndEngineeringHaveDifferentRolesAndExplicitCosts()
        {
            var r=Catalog.Load();var wagon=r.Entity("caravan");Assert.IsTrue(wagon.civilian);Assert.AreEqual(Tags.None,wagon.tags);
            Assert.AreEqual(0,wagon.damage);Assert.AreEqual(0,wagon.meleeDamage);Assert.AreEqual(0,wagon.siegeDamage);
            Assert.Greater(wagon.population,0);Assert.Greater(wagon.cost.wood+wagon.cost.coin,0);Assert.AreEqual("waystation",wagon.producer);
            var engineer=r.Entity("field_engineer");Assert.IsTrue(engineer.repairArtillery);Assert.AreEqual(Tags.None,engineer.tags&Tags.Villager);
            Assert.IsTrue(r.Entity("shield_guard").shieldAbility);
            var culverin=r.Entity("culverin");Assert.AreEqual("workshop",culverin.producer);Assert.AreEqual(0,culverin.splash);
            Assert.IsTrue(culverin.bonuses.Any(b=>b.tags==Tags.Artillery&&b.multiplier>=3));
            Assert.IsFalse(culverin.bonuses.Any(b=>(b.tags&Tags.Infantry)!=0));
        }
        [Test] public void ManufactureRecipeHasAnExplicitPricePrerequisiteAndFiniteOutput()
        {
            var r=Catalog.Load();Assert.IsTrue(r.Civ("highland").manufacturing);Assert.IsTrue(r.Civ("wayfarer").caravanTrade);
            Assert.AreEqual(1,r.manufactureRecipes.Length);var recipe=r.manufactureRecipes[0];
            Assert.Greater(recipe.cost.food+recipe.cost.wood+recipe.cost.coin,0);Assert.Greater(recipe.time,0);Assert.AreEqual(1,recipe.prefabs);
            var unlock=r.Tech(recipe.requires);Assert.NotNull(unlock);Assert.AreEqual("highland",unlock.civilization);Assert.AreEqual("workshop",unlock.building);
        }
        [Test] public void NewFactionPresetsAlwaysIncludeTheirCoreEconomyAndSpecialists()
        {
            var r=Catalog.Load();foreach(var preset in new[]{"economy","military","technology"})
            {
                var wayfarer=DeckLibrary.Preset(r,"wayfarer",preset);
                CollectionAssert.IsSubsetOf(new[]{"wayfarer_cargo_wagons","card_wayfarer_cargo_bonds","wayfarer_escort_patrol"},wayfarer);
                var highland=DeckLibrary.Preset(r,"highland",preset);
                CollectionAssert.IsSubsetOf(new[]{"card_highland_standard_jigs","highland_engineer_team","highland_culverin_battery"},highland);
            }
        }
        private static int RequiredAge(RuleCatalog rules,string civilization,EntityDef unit)
        {
            var civ=string.IsNullOrEmpty(civilization)?null:rules.Civ(civilization);
            var age=civ?.unitAges?.FirstOrDefault(x=>x.unit==unit.id);
            return age==null?unit.age:age.age;
        }
    }
}
