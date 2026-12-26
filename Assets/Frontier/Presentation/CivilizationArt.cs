using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    internal static class CivilizationArt
    {
        // Shared structures depend on the owner. Allied units and shipments keep
        // their own identity even when serving a different civilization.
        private static readonly Dictionary<(string,string),(Sheet sheet,int cell)> cells=new();

        private sealed class Sheet
        {
            private readonly string path;
            private Texture2D texture;

            public Sheet(string name) { path="Interface334/"+name; }
            public Texture2D Texture
            {
                get
                {
                    if(texture==null)texture=Resources.Load<Texture2D>(path);
                    return texture;
                }
            }
        }

        internal static bool Paint(RawImage target,string civilization,string id)
        {
            if(string.IsNullOrEmpty(id))return false;
            if(!cells.TryGetValue((civilization,id),out var art)&&!cells.TryGetValue((null,id),out art))
                return false;
            return FieldArt.PaintCell(target,art.sheet.Texture,art.cell);
        }

        // Each line of the registration below corresponds to one row in the painting.
        private static void Register(string name,params string[] subjects)
        {
            var sheet=new Sheet(name);
            for(int i=0;i<subjects.Length;i++)
            {
                string key=subjects[i];
                int split=key.IndexOf(':');
                string owner=split<0?null:key.Substring(0,split);
                cells.Add((owner,key.Substring(split+1)),(sheet,i));
            }
        }

        static CivilizationArt()
        {
            Register("Civic0",
                "coast:town","river:town","france:town","ottoman:town",
                "wayfarer:town","highland:town","portuguese:town","spanish:town",
                "german:town","swedish:town","japanese:town","chinese:town",
                "indian:town","russia:town","hausa:town","ethiopia:town");
            Register("Civic1",
                "inca:town","haudenosaunee:town","aztec:town","italian:town",
                "malta:town","lakota:town","usa:town","mexico:town",
                "denmark:town","poland:town","mx_california_capitol","mx_texas_inspiring_flag",
                "mx_california_standard","coast:house","portuguese:market","mx_california_grizzly");
            Register("Frontier0",
                "inca_reed_guard_raft","inca_road_courier","inca_court_priestess","inca_ridgeworks_train",
                "inca_ridgeline_slinger","inca_cord_thrower","inca_maulguard","inca_trail_runner",
                "inca_pass_guard","inca_hillside_bow","inca_ravine_runner","inca_wall_crew",
                "aztec_lake_guide","aztec_causeway_guard","aztec_lake_bowman","aztec_embankment_sapper");
            Register("Frontier1",
                "lakota_war_chief","lakota_cetan_bow","lakota_club_warrior","lakota_bow_rider",
                "lakota_axe_rider","lakota_rifle_rider","lakota_tokala","usa_field_surveyor",
                "usa_regular","usa_long_rifle","usa_volunteer_dragoon","usa_steamer",
                "usa_ironclad","mx_texas_steamer","mx_texas_ironclad","mx_texas_napoleon_gun");
            Register("Frontier2",
                "mx_california_capitol_wagon","mx_california_prospector","mx_california_town_wagon","mx_texas_hacienda_wagon",
                "mx_california_estate_wagon","mx_california_trade_post_wagon","mx_california_outpost_wagon","mx_surveyor",
                "mx_texas_general","mx_california_rider","mx_texas_volunteer","mx_texas_regular",
                "mx_texas_sharpshooter","mx_texas_minuteman","mx_texas_marine","mx_guard");
            Register("Frontier3",
                "mx_rifle","mx_vaquero","inca_llama","pl_manor_pig",
                "pl_border_horse","pl_foot_rifle","pl_frontier_archer","pl_order_footman",
                "pl_legion_line","pl_arsenal_gun","pl_grenzer","pl_honved",
                "pl_magyar_hussar","pl_continental_militia","pl_continental_sharpshooter","pl_pulaski_uhlan");
            Register("Works0",
                "dojo","shrine","japanese_castle","consulate",
                "great_buddha","toshogu_shrine","torii_gates","golden_pavilion",
                "shogunate","village","war_academy","chinese_castle",
                "summer_palace","porcelain_tower","confucian_academy","temple_of_heaven");
            Register("Works1",
                "sacred_field","caravanserai","agra_fort","karni_mata",
                "charminar_gate","tower_of_victory","taj_mahal","mosque",
                "hausa_livestock_market","hausa_university","hausa_palace","hausa_moroccan_mosque",
                "hausa_british_arsenal","mountain_monastery","ethiopian_palace","spanish_recruitment_mission");
            Register("Works2",
                "inca_terrace_house","inca_tambo","inca_assembly_court","inca_pass_lodge",
                "inca_masonry_yard","inca_reserve_hall","inca_ridge_citadel","haud_longhouse",
                "haud_relay","haud_woodland_lodge","haud_ordnance_yard","aztec_chinampa",
                "aztec_causeway_lodge","aztec_siege_house","lakota_teepee","lakota_war_hut");
            Register("Works3",
                "lakota_corral","lakota_tribal_marketplace","lakota_community_plaza","usa_federal_armory",
                "mx_hacienda","dk_customs_house","dk_round_church","pl_folwark",
                "pl_sejm","pl_charter_bastion","italian_loggia","malta_relief_hall",
                "waystation","workshop","torp","blockhouse");
            Register("West0",
                "longbow","ranger","black_watch_highlander","rocket",
                "envoy","carabineer","halberdier","bank_wagon",
                "native_scout","coureur","cuirassier","fluyt",
                "italian_billman","malta_warden","malta_surgeon","italian_galleass");
            Register("West1",
                "yoruk","bashibozuk","azap","deli",
                "humbaraci","imam","janissary","nizam_fusilier",
                "abus","spahi","great_bombard","field_engineer",
                "shield_guard","culverin","carolean","leather_cannon");
            Register("West2",
                "caravan","escort","outrider","convoy_gunner",
                "portuguese_galleon","cassador","organ_gun","covered_wagon",
                "voluntario","portuguese_crossbowman","portuguese_ordinance_rifleman","spanish_conquistador",
                "rodelero","spanish_crossbowman","lancer","missionary");
            Register("West3",
                "settler_wagon","uhlan","doppelsoldner","war_wagon",
                "russian_pole_guard","strelet","russian_musketeer","cossack",
                "dk_strait_scout","dk_strait_guard","dk_fjord_ranger","dk_patrol_cutter",
                "pl_hetman","pl_winged_lancer","oprichnik","war_dog");
            Register("East0",
                "dojo_rickshaw","ashigaru","yumi","samurai",
                "naginata","yabusame","flaming_arrow","morutaru",
                "daimyo","consulate_besteiro","consulate_organ_gun","consulate_tercio",
                "consulate_garrochista","consulate_blue_guard","consulate_ruyter","consulate_yamabushi");
            Register("East1",
                "consulate_hatamoto","fune","atakebune","tekkousen",
                "meiji_musketeer","meiji_rifleman","meiji_grenadier","meiji_uhlan",
                "meiji_dragoon","meiji_gatling","chu_ko_nu","qiang_pikeman",
                "steppe_rider","keshik","changdao_swordsman","arquebusier");
            Register("East2",
                "iron_flail","meteor_hammer","hand_mortar","flamethrower",
                "flying_crow","indian_villager","sepoy","gurkha",
                "rajput","sowar","zamburak","sepoy_mansabdar",
                "sacred_cow","brahmin","flail_elephant","mahout_lancer");
            Register("East3",
                "howdah","siege_elephant","haud_guide","haud_stockade_guard",
                "haud_forest_archer","haud_woodland_marksman","haud_trade_gun","hausa_zebu",
                "fulani_archer","hausa_raider","lifidi_knight","maigadi",
                "hausa_akan_musketeer","hausa_berber_camel","hausa_berber_nomad","hausa_berber_salt_camel");
            Register("East4",
                "hausa_imported_cannon","abun","gascenya","shotel_warrior",
                "neftenya","oromo_warrior","sebastopol_mortar","ethiopian_portuguese_musketeer",
                "ethiopian_somali_javelin","ethiopian_rotary_camel","hausa_moroccan_mosque_wagon","hausa_moroccan_tower_builder",
                "hausa_moroccan_imam","hausa_moroccan_muhbir","hausa_moroccan_zouave","hausa_moroccan_marksman");
            Register("East5",
                "hausa_british_arsenal_wagon","hausa_british_heavy_cannon","hausa_british_frigate","hausa_british_redcoat",
                "hausa_british_imperial_rocket","hausa_xebec","mountain_monastery_builder","hausa_akan_prospector",
                "african_colonial_hausa_builder","african_colonial_jesuit_builder","hausa_griot","hausa_kingdom_builder",
                "hausa_songhai_camp_builder","hausa_yoruba_legionary","hausa_yoruba_eso_rider","hausa_fulani_goat");
        }
    }
}
