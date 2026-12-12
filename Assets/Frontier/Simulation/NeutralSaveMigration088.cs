using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Frontier
{
    // Narrow, explicitly invoked copy migration for the 087 additive neutral
    // content only. It does not migrate authored scenarios, challenges or replays.
    public static class NeutralSaveMigration088
    {
        public const string LegacyAppVersion="0.25.0";
        public const string LegacyRulesHash="ad70350d6ed009c853117f4d4beafaa4c9d5d6bbd55e80da72dff02c07e4243b";
        internal const string NeutralExpandedRulesHash="be43d23923c334be31b757cbd916275c3882bb0146ebe5a03574fe438dfa5cc3";
        static readonly string[] ShipmentCards={"card_coast_provincial_mints","card_coast_foundry_sawmills","coast_royal_rocket_5",
            "river_port_flotilla_2","card_river_imperial_exchange","card_river_stadswacht_charter",
            "france_royal_watch_2","france_lancer_patrol_2","card_france_remount_depots",
            "ottoman_imperial_foundry_4","ottoman_field_imams_4","card_ottoman_siege_establishment"};
        static readonly string[] ShipmentTechnologies={"coast_provincial_mints","coast_foundry_sawmills","river_imperial_exchange",
            "river_stadswacht_charter","france_remount_depots","ottoman_siege_establishment"};
        static readonly string[] FastAgeChoices={"river_exiled_prince_3","france_exiled_prince_3","ottoman_exiled_prince_3"};
        static readonly string[] Units={"ally_river_pike","ally_highland_rifle","ally_coastal_marine"};
        static readonly string[] Techs={"ally_river_pike_drill","ally_highland_rifle_drill","ally_coastal_marine_drill"};
        static readonly string[] Allies={"river_guild","highland_covenant","coastal_league"};
        const string AddedFields=",\"additionalUnits\":[],\"additionalTechs\":[]";
        const string FreeShipmentPriceField=",\"coinCost\":0";
        const string EmptyProductionChartersField=",\"productionCharters\":[]";
        const string DefaultAgeTimingField=",\"queueSeconds\":0";

        // Ordinary matches generate a canonical lowercase GUID. Restricting this
        // field also prevents an untrusted save from injecting path components
        // into report file names after the copied match is loaded.
        public static bool IsNormalMatchId(string value)
        {return value!=null&&Guid.TryParseExact(value,"N",out var parsed)&&parsed.ToString("N")==value;}

        // Reconstruct the exact old rules from the current catalog. The old hash
        // covers all old values and ordering, not only the known additions.
        public static RuleCatalog ReconstructPreviousRules(RuleCatalog current)
        {
            if(current?.entities==null||current.techs==null||current.neutralAllies==null)
                throw new InvalidDataException("Neutral migration: unexpected current rules");
            var old=ReconstructNeutralExpandedRules(current);
            if(old.entities.Length<Units.Length||old.techs.Length<Techs.Length||old.neutralAllies.Length!=Allies.Length)
                throw new InvalidDataException("Neutral migration: missing additions");
            for(int i=0;i<Units.Length;i++)
            {
                if(old.entities[old.entities.Length-Units.Length+i]?.id!=Units[i]||old.techs[old.techs.Length-Techs.Length+i]?.id!=Techs[i])
                    throw new InvalidDataException("Neutral migration: additions differ");
                var ally=old.neutralAllies[i];
                if(ally==null||ally.id!=Allies[i]||ally.additionalUnits==null||ally.additionalTechs==null||
                   ally.additionalUnits.Length!=1||ally.additionalUnits[0]!=Units[i]||ally.additionalTechs.Length!=1||ally.additionalTechs[0]!=Techs[i])
                    throw new InvalidDataException("Neutral migration: services differ");
                ally.additionalUnits=Array.Empty<string>();ally.additionalTechs=Array.Empty<string>();
            }
            Array.Resize(ref old.entities,old.entities.Length-Units.Length);
            Array.Resize(ref old.techs,old.techs.Length-Techs.Length);
            var modern=HistoricalRulesJson(old);int count=0,at=0;
            while((at=modern.IndexOf(AddedFields,at,StringComparison.Ordinal))>=0){count++;at+=AddedFields.Length;}
            if(count!=3||SnapshotCodec.Hash(modern.Replace(AddedFields,""))!=LegacyRulesHash)
                throw new InvalidDataException("Neutral migration: previous rules do not match the trusted baseline");
            return old;
        }

        internal static RuleCatalog ReconstructNeutralExpandedRules(RuleCatalog current)
        {
            var old=SnapshotCodec.Clone(current);
            if(old!=null){World.RemoveCivicOrders(old);World.RemoveDevelopmentRules(old);World.RemoveRegionalShipmentRules(old);World.RemoveHausaBritishRules(old);World.RemoveMoroccanRules(old);World.RemoveHausaHomeRules(old);World.RemoveBerberRules(old);World.RemoveAkanRules(old);World.RemoveFulaniRules(old);World.RemoveYorubaRules(old);World.RemoveSonghaiRules(old);World.RemoveHausaExpansionRules(old);World.RemoveGriotRules(old);World.RemoveUniversityDistrictRules(old);World.RemoveSomaliEconomyRules(old);World.RemoveColonialAllianceRules(old);World.RemoveMonasteryBuilderRules(old);World.RemoveAfricanShipmentRules(old);World.RemoveMercenaryShipmentRules(old);World.RemoveMercenaryContractorRules(old);World.RemoveAfricanRecruitmentRules(old);World.RemoveRegionalContractRules(old);World.RemoveContractRecruitmentRules(old);World.RemoveMexicanCoastalRules(old);World.RemoveEarlyFederalFleetRules(old);World.RemoveAmericanSteamFleetRules(old);World.RemoveTexasSteamerRules(old);World.RemoveTexasNavyRules(old);World.RemoveTexasEconomyRules(old);World.RemoveTexasFortificationRules(old);World.RemoveTexasMarinesRules(old);World.RemoveTexasFrontlineRules(old);World.RemoveTexasCommandRules(old);World.RemoveTexasStatehoodRules(old);World.RemoveCaliforniaUtilityWagonRules(old);World.RemoveCapitolIntelligenceRules(old);World.RemoveCaliforniaStatehoodRules(old);World.RemoveBearFlagRules(old);World.RemoveCaliforniaRules(old);World.RemoveTexasRules(old);}
            if(old!=null)World.RemoveGalleassRules(old);
            if(old!=null)World.RemoveSharedGalleonRules(old);
            if(old!=null)World.RemovePortugueseGalleonRules(old);
            if(old!=null)World.RemovePortugueseOrdenancaRules(old);
            if(old!=null)World.RemoveSpanishPapalGuardRules(old);
            if(old!=null)World.RemoveSpanishCrossbowRules(old);
            if(old!=null)World.RemoveSpanishReconquistaRules(old);
            if(old!=null)World.RemoveSpanishTrastamaraRules(old);
            if(old!=null)World.RemoveSpanishUnctionRules(old);
            if(old!=null)World.RemovePortugueseCommerceRules(old);
            if(old?.Entity(World.BankWagon)!=null)World.RemoveDutchBankingRules(old);
            if(old?.neutralAllies!=null)
            {
                old.neutralAllies=old.neutralAllies.Where(ally=>ally.id!="somali_caravans"&&ally.id!="berber_caravans").ToArray();
                old.entities=old.entities.Where(entity=>entity.id!="ally_somali_javelineer"&&entity.id!="ally_berber_camel").ToArray();
                old.techs=old.techs.Where(tech=>tech.id!="ally_somali_skirmish_drill"&&tech.id!="ally_berber_caravan_tack").ToArray();
            }
            if(old?.Civ(World.Lakota)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Lakota).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Lakota).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Lakota).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Lakota).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Lakota).ToArray();
                foreach(string id in new[]{"house","barracks","stable","pike","musketeer","skirmisher","hussar","dragoon"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Lakota)
                        throw new InvalidDataException("Neutral migration: unexpected Lakota availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.Civ(World.Ethiopian)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Ethiopian).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Ethiopian).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Ethiopian).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Ethiopian).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Ethiopian).ToArray();
                foreach(string id in new[]{"musketeer","skirmisher","priest","mortar"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Ethiopian)
                        throw new InvalidDataException("Neutral migration: unexpected Ethiopian availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.Civ(World.Hausa)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Hausa).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Hausa).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Hausa).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Hausa).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Hausa).ToArray();
                foreach(string id in new[]{"hussar","skirmisher","musketeer"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Hausa)
                        throw new InvalidDataException("Neutral migration: unexpected Hausa availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.Civ(World.Russian)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Russian).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Russian).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Russian).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Russian).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Russian).ToArray();
                foreach(string id in new[]{"barracks","tower","pike","musketeer","skirmisher","hussar"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Russian)
                        throw new InvalidDataException("Neutral migration: unexpected Russian availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.Civ(World.Indian)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Indian).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Indian).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Indian).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Indian).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Indian).ToArray();
                foreach(string id in new[]{"villager","pike","musketeer","skirmisher","hussar","dragoon","stable"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Indian)
                        throw new InvalidDataException("Neutral migration: unexpected Indian availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.Civ(World.Chinese)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Chinese).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Chinese).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Chinese).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Chinese).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Chinese).ToArray();
                foreach(string id in new[]{"pike","musketeer","skirmisher","hussar","dragoon","cannon","mortar","heavy_cannon",
                    "house","barracks","stable","foundry","factory","factory_wagon","fort"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Chinese)
                        throw new InvalidDataException("Neutral migration: unexpected Chinese availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.entities!=null)old.entities=old.entities.Where(entity=>entity.id!=World.RegentDefinition&&entity.id!=World.IndependenceFort).ToArray();
            if(old?.Civ(World.Japanese)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Japanese).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Japanese&&entity.id!=World.CherryOrchard).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Japanese).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Japanese).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Japanese).ToArray();
                foreach(string id in new[]{"house","pike","musketeer","skirmisher","hussar","dragoon","factory","factory_wagon",
                    "cannon","mortar","foundry","fishing_boat","transport_ship","gunboat","frigate","monitor"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Japanese)
                        throw new InvalidDataException("Neutral migration: unexpected Japanese availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.Civ(World.Swedish)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Swedish).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Swedish).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Swedish).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Swedish).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Swedish).ToArray();
                foreach(string id in new[]{"house","musketeer"})
                {
                    var definition=old.Entity(id);
                    if(definition==null||definition.excludedCivilizations.LastOrDefault()!=World.Swedish)
                        throw new InvalidDataException("Neutral migration: unexpected Swedish unit availability");
                    Array.Resize(ref definition.excludedCivilizations,definition.excludedCivilizations.Length-1);
                }
            }
            if(old?.Civ(World.German)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.German).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.German).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.German).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.German).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.German).ToArray();
                var hussar=old.Entity("hussar");
                if(hussar==null||hussar.excludedCivilizations.LastOrDefault()!=World.German)
                    throw new InvalidDataException("Neutral migration: unexpected German cavalry availability");
                Array.Resize(ref hussar.excludedCivilizations,hussar.excludedCivilizations.Length-1);
            }
            if(old?.Civ(World.Spanish)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Spanish).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Spanish).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Spanish).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Spanish).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Spanish).ToArray();
                var priest=old.Entity("priest");
                if(priest==null||priest.excludedCivilizations.LastOrDefault()!=World.Spanish)
                    throw new InvalidDataException("Neutral migration: unexpected Spanish healer availability");
                Array.Resize(ref priest.excludedCivilizations,priest.excludedCivilizations.Length-1);
            }
            if(old?.Civ(World.Portuguese)!=null)
            {
                old.civs=old.civs.Where(civ=>civ.id!=World.Portuguese).ToArray();
                old.entities=old.entities.Where(entity=>entity.civilization!=World.Portuguese).ToArray();
                old.cards=old.cards.Where(card=>card.civilization!=World.Portuguese).ToArray();
                old.techs=old.techs.Where(tech=>tech.civilization!=World.Portuguese).ToArray();
                old.ageChoices=old.ageChoices.Where(choice=>choice.civilization!=World.Portuguese).ToArray();
                old.revolutions=old.revolutions.Where(revolution=>revolution.id!="rev_portuguese_brazil").ToArray();
                var skirmisher=old.Entity("skirmisher");
                if(skirmisher==null||skirmisher.excludedCivilizations.LastOrDefault()!=World.Portuguese)
                    throw new InvalidDataException("Neutral migration: unexpected Portuguese availability");
                Array.Resize(ref skirmisher.excludedCivilizations,skirmisher.excludedCivilizations.Length-1);
            }
            if(old?.cards==null||old.techs==null||old.cards.Length<ShipmentCards.Length||old.techs.Length<ShipmentTechnologies.Length||
                !old.cards.Skip(old.cards.Length-ShipmentCards.Length).Select(card=>card?.id).SequenceEqual(ShipmentCards)||
                !old.techs.Skip(old.techs.Length-ShipmentTechnologies.Length).Select(tech=>tech?.id).SequenceEqual(ShipmentTechnologies))
                throw new InvalidDataException("Neutral migration: unexpected shipment additions");
            Array.Resize(ref old.cards,old.cards.Length-ShipmentCards.Length);
            Array.Resize(ref old.techs,old.techs.Length-ShipmentTechnologies.Length);
            if(old.ageChoices==null||old.ageChoices.Length<FastAgeChoices.Length||
                !old.ageChoices.Skip(old.ageChoices.Length-FastAgeChoices.Length).Select(choice=>choice?.id).SequenceEqual(FastAgeChoices))
                throw new InvalidDataException("Neutral migration: unexpected fast age routes");
            Array.Resize(ref old.ageChoices,old.ageChoices.Length-FastAgeChoices.Length);
            old.productionCharters=Array.Empty<ProductionCharterDef>();
            if(old.mapObjectives!=null)old.mapObjectives=old.mapObjectives.Where(objective=>objective?.id!=World.RegicideMode&&
                objective?.id!=World.IndependenceMode&&!World.IsTreatyMode(objective?.id)).ToArray();
            if(old.mapObjectives==null||old.mapObjectives.Length==0||old.mapObjectives[old.mapObjectives.Length-1]?.id!=World.TradeMonopolyMode)
                throw new InvalidDataException("Neutral migration: unexpected map objectives");
            Array.Resize(ref old.mapObjectives,old.mapObjectives.Length-1);
            if(SnapshotCodec.Hash(HistoricalRulesJson(old))!=NeutralExpandedRulesHash)
                throw new InvalidDataException("Neutral migration: earlier catalog differs from its trusted identity");
            return old;
        }

        private static string HistoricalRulesJson(RuleCatalog rules)
        {
            if(rules.cards.Any(card=>card==null||card.coinCost!=0))
                throw new InvalidDataException("Historical catalog contains a nonzero shipment price");
            if(rules.ageChoices.Any(choice=>choice==null||choice.queueSeconds!=0||!string.IsNullOrEmpty(choice.wonder)))
                throw new InvalidDataException("Historical catalog contains a custom age duration or wonder");
            if(rules.neutralAllies.Any(ally=>ally.maps?.Length>0))
                throw new InvalidDataException("Historical catalog contains a regional settlement");
            return JsonUtility.ToJson(rules).Replace(",\"maps\":[]","").Replace(FreeShipmentPriceField,"").Replace(EmptyProductionChartersField,"")
                .Replace(DefaultAgeTimingField,"").Replace(",\"wonder\":\"\"","").Replace(",\"wonder\":null","");
        }

        // Validates source state as old rules, then a copy as new rules.
        // Both files stay untouched on any validation error. Destination is always
        // newly created via File.Move; no existing slot is replaced.
        public static void CreateCopy(string source,string destination,RuleCatalog current,string expectedVersion)
        {
            if(string.IsNullOrWhiteSpace(source)||string.IsNullOrWhiteSpace(destination)||string.IsNullOrWhiteSpace(expectedVersion))
                throw new ArgumentException("Source, destination and exact game version are required");
            if(expectedVersion!=LegacyAppVersion||Application.version!=LegacyAppVersion)
                throw new InvalidDataException("Neutral migration is only available in the verified 0.25.0 build");
            source=Path.GetFullPath(source);destination=Path.GetFullPath(destination);
            if(string.Equals(source,destination,StringComparison.Ordinal)||File.Exists(destination))throw new IOException("Migration requires an unused destination");
            var oldRules=ReconstructPreviousRules(current);
            var saved=MatchSaveStore.Read(source,expectedVersion);
            if(!IsNormalMatchId(saved.matchId))throw new InvalidDataException("Checkpoint has an invalid match identity");
            if(saved.hasGuided||saved.guided!=null||saved.world.hasScenarioDocument||!string.IsNullOrEmpty(saved.world.scenarioHash)||saved.world.mapId==MapTopology.Scenario)
                throw new InvalidDataException("Challenges and authored scenarios require their original game version");
            if(saved.world.rulesHash!=LegacyRulesHash)throw new InvalidDataException("Save is not from the supported previous rules");
            var original=SnapshotCodec.Clone(saved.world);
            original.rulesHash=SnapshotCodec.RulesHash(oldRules);
            var oldWorld=World.Restore(oldRules,original);
            MatchSimulation.Restore(oldWorld,saved.simulation);
            var migrated=SnapshotCodec.Clone(saved);
            // JsonUtility creates an empty object for a null serializable class.
            // The prior eligibility check established that this is an ordinary save.
            migrated.hasGuided=false;migrated.guided=null;
            migrated.world.rulesHash=SnapshotCodec.RulesHash(current);
            var newWorld=World.Restore(current,migrated.world);
            MatchSimulation.Restore(newWorld,migrated.simulation);
            string dir=Path.GetDirectoryName(destination);
            if(!Directory.Exists(dir))throw new DirectoryNotFoundException("Destination directory must already exist");
            string temp=Path.Combine(dir,".neutral-migration-"+Guid.NewGuid().ToString("N"));
            try
            {
                MatchSaveStore.Write(temp,migrated);
                var readback=MatchSaveStore.Read(temp,expectedVersion);
                var verified=World.Restore(current,readback.world);MatchSimulation.Restore(verified,readback.simulation);
                // Compare the complete checkpoint, including camera, selection,
                // groups, audio and speed. Only the catalog identity may differ.
                readback.world.rulesHash=LegacyRulesHash;
                if(JsonUtility.ToJson(readback)!=JsonUtility.ToJson(saved))
                    throw new IOException("Migration readback did not match the original checkpoint");
                File.Move(temp,destination);
            }
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
}
