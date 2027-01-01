using System;

namespace Frontier
{
    // A commitment to fund one age. Reads only own economy and observed threats.
    public sealed class AiAgePlan
    {
        private readonly World world;
        private readonly int player;
        private float retryAt,resumeAt,progressAt,bestCoverage;
        private bool saving;
        public int TargetAge { get; private set; }
        internal int OpeningWorkforce=>DeckLibrary.RegionalOpening(world.Players[player]) switch
        {
            "military"=>10,
            "technology"=>11,
            _=>12
        };
        public bool Saving=>TargetAge>0&&saving;
        public Cost Reserve=>Saving?world.AgeCommitmentCost(player,TargetAge):new Cost();
        public AiAgePlan(World world,int player){this.world=world;this.player=player;}
        public AiAgePlanSnapshot CaptureState()=>new AiAgePlanSnapshot{targetAge=TargetAge,saving=saving,retryAt=retryAt,resumeAt=resumeAt,progressAt=progressAt,bestCoverage=bestCoverage};
        public void RestoreState(AiAgePlanSnapshot state)
        {
            AiSaveValidation.Require(state!=null,"missing age plan");
            AiSaveValidation.Require(state.targetAge==0||state.targetAge>=2&&state.targetAge<=world.MaxAge,"age target");
            AiSaveValidation.Require(!state.saving||state.targetAge>0,"age savings without a target");
            AiSaveValidation.Require(AiSaveValidation.Clock(state.retryAt)&&AiSaveValidation.Clock(state.resumeAt)&&AiSaveValidation.Clock(state.progressAt)&&
                SnapshotCodec.Finite(state.bestCoverage)&&state.bestCoverage>=0&&state.bestCoverage<=3.001f,"age plan clocks or coverage");
            TargetAge=state.targetAge;saving=state.saving;retryAt=state.retryAt;resumeAt=state.resumeAt;progressAt=state.progressAt;bestCoverage=state.bestCoverage;
        }
        public void Tick(EntityState town,int workers,int soldiers,int visibleRaiders,bool advancing,bool allowAdvance=true,int opposingFormation=0,
            bool underAttack=false)
        {
            if(world.Paused||world.IsMatchEnded||!world.IsPlayerActive(player))return;
            var p=world.Players[player];
            if(!allowAdvance||p.politicalPhase!=PoliticalPhase.Empire||world.WorkerSourcesClosed(player))
            {if(TargetAge>0)End(town,"Political commitment replaces age savings",0);return;}
            bool protectedDevelopment=world.CommerceLeagueActive||world.TreatyRemainingSeconds>SkirmishAI.TreatyMobilizationSeconds;
            bool defenseContact=underAttack||visibleRaiders>=3||opposingFormation>=4;
            const int fieldGuard=8;
            // The army muster controls when to launch an offensive. A smaller
            // standing guard can fund advancement while the settlement is safe.
            int defenseFloor=protectedDevelopment||p.age<3?0:
                defenseContact?Math.Max(fieldGuard,AiArmyPlan072.RequiredMuster(p.age)-2):fieldGuard;
            bool outnumbered=!protectedDevelopment&&p.age>=3&&defenseContact&&
                Math.Max(visibleRaiders,opposingFormation)>soldiers+2;
            bool needsDefense=soldiers<defenseFloor||outnumbered||visibleRaiders>0&&soldiers<4;
            if(world.TreatyActive&&!protectedDevelopment&&p.age>=2&&soldiers<AiArmyPlan072.RequiredMuster(p.age))
            {
                if(TargetAge>0)End(town,"Treaty ending; fund the field army",0);
                return;
            }
            int required=Math.Min(world.WorkerLimit(player),p.age==1?OpeningWorkforce:p.age==2?20:p.age==3?30:38);
            if(world.MobilizationActive&&world.Time>=60)required=Math.Min(required,p.age==3?16:22);
            float recoveryFloor=Math.Min(required,Math.Max(6,required*.6f));
            if(TargetAge>0)
            {
                if(advancing||p.age>=TargetAge){End(town,"Age study queued or completed",0);return;}
                if(town==null||!town.Alive||workers<recoveryFloor)
                {End(town,"Rebuild town or workforce before advancing",30);return;}
            }
            if(TargetAge==0)
            {
                if(world.Time<retryAt||advancing||p.age>=world.MaxAge||town==null||!town.Alive||!town.Complete||
                    needsDefense||!protectedDevelopment&&p.age>1&&soldiers<fieldGuard)return;
                // Trade or industry can already have funded the next age. Keep a
                // viable workforce, but don't delay payment to train excess workers.
                if(workers<required&&(p.age<3||defenseContact||workers<recoveryFloor||
                    !world.CanAfford(player,world.AgeCommitmentCost(player,p.age+1))))return;
                TargetAge=p.age+1;saving=true;progressAt=world.Time;resumeAt=world.Time;bestCoverage=Coverage();
                Log(town,"Saving for age "+TargetAge);
            }
            if(needsDefense)
            {
                if(saving)Log(town,"Pause age "+TargetAge+" savings to defend");
                saving=false;resumeAt=world.Time+20;progressAt=world.Time;return;
            }
            if(!saving)
            {
                if(world.Time<resumeAt)return;
                saving=true;progressAt=world.Time;bestCoverage=Coverage();Log(town,"Resume saving for age "+TargetAge);
            }
            float coverage=Coverage();
            if(coverage>bestCoverage+.02f){bestCoverage=coverage;progressAt=world.Time;}
            if(world.Time-progressAt>150)End(town,"Age savings stalled; rebuild economy",30);
        }
        public string ChooseBranch(bool underAttack,bool rangedRaid=false,bool enemyHeavyInfantry=false)
        {
            var choices=world.AgeChoices(player,world.Players[player].age+1);
            string selected=underAttack?"military":"economic";float best=float.MinValue;
            string civ=world.Players[player].civilization;
            string opportunity=FrontierOpportunity(civ,underAttack,rangedRaid,enemyHeavyInfantry);
            if(opportunity!=null&&choices.Exists(c=>c.id==opportunity))return opportunity;
            string preferred=civ=="coast"?(underAttack?"militia":"homestead"):
                civ=="river"?(underAttack?"contracts":"banking"):
                civ=="france"?(underAttack?"cavalry":"homesteads"):
                civ=="ottoman"?(underAttack?"janissaries":"administration"):
                civ=="wayfarer"?(underAttack?"armed":world.Players[player].age==1?"safe":"distant"):
                civ=="highland"?(underAttack?"fortress":world.Players[player].age==1?"civil":"ordnance"):"";
            if(civ==World.Portuguese)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"logistician":"quartermaster",
                    2=>underAttack?"cassador":"navigator",
                    3=>underAttack?"engineer":"viceroy",
                    _=>underAttack?"arsenal":"treasury"
                };
            if(civ==World.Spanish)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack||world.CanAfford(player,world.Rules.Entity("barracks").cost)?"logistician":"quartermaster",
                    2=>enemyHeavyInfantry?"adventurer":underAttack?"lancer_captain":"bishop",
                    3=>world.Rules.Tech(World.SpanishPapalGuard)!=null&&
                        world.UnitCountIncludingProduction(player,World.SpanishCrossbowman)>=4&&
                        world.UnitCountIncludingProduction(player,"pike")+world.UnitCountIncludingProduction(player,World.SpanishCrossbowman)>=8
                            ?"papal_guard":underAttack?"master_of_horse":"trade_consul",
                    _=>underAttack?"imperial_tercios":"royal_treasury"
                };
            if(civ==World.German)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"sergeant":"quartermaster",
                    2=>underAttack?"cavalry_marshal":"mechanic",
                    3=>underAttack?"marshal":"viceroy",
                    _=>underAttack?"general":"treasurer"
                };
            if(civ==World.Swedish)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"logistician":"quartermaster",
                    2=>underAttack?"marksman":"bishop",
                    3=>underAttack?"kings_musketeer":"tycoon",
                    _=>underAttack?"general":"treasurer"
                };
            if(civ==World.Japanese)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"torii_gates":"toshogu_shrine",
                    2=>underAttack?"golden_pavilion":"shogunate",
                    3=>rangedRaid?"great_buddha":underAttack?"golden_pavilion":"toshogu_shrine",
                    _=>rangedRaid?"shogunate":"torii_gates"
                };
            if(civ==World.Russian)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"strelet_captain":"frontier_builder",
                    2=>underAttack?"military_governor":"neva_steward",
                    3=>underAttack?"raid_commander":"provincial_treasurer",
                    _=>underAttack?"artillery_marshal":"imperial_steward"
                };
            if(civ==World.Hausa)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"fulani_alliance":world.Rules.Tech(World.HausaCharter)!=null?"hausa_alliance":"songhai_alliance",
                    2 when !underAttack&&world.Rules.Tech(World.FulaniCharter)!=null&&
                        world.UnitCountIncludingProduction(player,World.HausaZebu)>=3&&
                        world.Entities.Exists(site=>site.owner==player&&site.Alive&&site.Complete&&site.def.id==World.HausaMarket)
                        =>"fulani_alliance",
                    2 or 3 or 4 when !underAttack&&!world.HasHausaHomeAlliance(player)&&world.Rules.Tech(World.HausaHomeCharter)!=null&&
                        world.Players[player].resources.wood<350=>"hausa_home_alliance",
                    2=>underAttack&&!rangedRaid?"akan_alliance":"berber_alliance",
                    3 or 4 when underAttack&&!rangedRaid&&!world.HasAkanAlliance(player)&&world.Rules.Tech(World.AkanGoldEconomy)!=null
                        =>"akan_alliance",
                    3 or 4 when !world.HasSonghaiAlliance(player)&&
                        (world.SonghaiPayout(player,World.TimbuktuChronicle)>500||world.SonghaiPayout(player,World.MansaMusaEpic)>400)
                        =>"songhai_alliance",
                    3 or 4 when world.Rules.Tech(World.YorubaCharter)!=null&&!world.HasYorubaAlliance(player)
                        =>"yoruba_alliance",
                    _=>""
                };
            if(civ==World.Ethiopian)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"sudanese_alliance":world.Layout.HasWater&&world.Rules.Tech(World.SomaliCharter)!=null?"somali_alliance":"habesha_alliance",
                    2=>underAttack&&!rangedRaid?"jesuit_alliance":"somali_alliance",
                    3=>underAttack?"omani_alliance":"indian_alliance",
                    _=>underAttack?"red_sea_league":"gondar_coalition"
                };
            if(civ==World.UnitedStates)
                preferred=world.Players[player].age switch
                {
                    1=>underAttack?"virginia":"new_york",
                    2=>underAttack||enemyHeavyInfantry?"kentucky":"pennsylvania",
                    3=>underAttack?"ohio":"louisiana",
                    _=>underAttack?"new_jersey":"maryland"
                };
            if(civ==World.Mexico&&world.Players[player].age==1&&world.Layout.HasWater&&!underAttack)
                preferred="michoacan";
            string opening=DeckLibrary.RegionalOpening(world.Players[player]);
            if(world.Players[player].age==1&&opening!="")
            {
                bool muster=underAttack||opening=="military";
                preferred=civ switch
                {
                    World.Aztec=>muster?"shore_captain":"canal_steward",
                    World.Haudenosaunee=>muster?"stockade_captain":"settlement_measures",
                    _=>muster?"pass_captain":"road_steward"
                };
            }
            if(civ==World.Inca)
            {
                int age=world.Players[player].age;
                bool rivalInFortress=Array.Exists(world.Players,rival=>world.AreEnemies(player,rival.id)&&
                    world.IsPlayerActive(rival.id)&&rival.age>=3);
                var fort=world.Rules.Entity(World.IncaRidgeCitadel);
                bool needsMasonry=fort!=null&&world.Players[player].resources.wood<world.EntityCost(player,fort).wood;
                if(age==2&&!world.TreatyActive&&(underAttack||rangedRaid||rivalInFortress||needsMasonry))preferred="ridge_masons";
                if(age==3&&world.UnitCountIncludingProduction(player,World.IncaRidgeCitadel)<2&&
                    world.UnitCountIncludingProduction(player,World.IncaRidgeworksTrain)==0)
                    preferred="pass_engineer";
            }
            if(underAttack&&world.Players[player].age==1)
            {
                if(civ=="coast"&&rangedRaid)preferred="bowguard";
                if(civ=="ottoman"&&enemyHeavyInfantry)preferred="gunners";
            }
            string preferredWonder=civ switch
            {
                World.Chinese=>world.Players[player].age switch
                {
                    1=>World.SummerPalace,
                    2=>underAttack?World.ConfucianAcademy:World.PorcelainTower,
                    3=>underAttack?World.TempleOfHeaven:World.ConfucianAcademy,
                    _=>World.TempleOfHeaven
                },
                World.Indian when world.Players[player].age>=2&&underAttack&&rangedRaid&&
                    choices.Exists(choice=>choice.wonder==World.TajMahal)=>World.TajMahal,
                World.Indian=>world.Players[player].age<3
                    ?underAttack||rangedRaid?World.AgraFort:World.KarniMata
                    :underAttack?World.TowerOfVictory:World.CharminarGate,
                _=>null
            };
            foreach(var choice in choices)
            {
                if(choice.id!=World.SpanishPapalGuardAge&&string.IsNullOrEmpty(choice.wonder)&&
                    world.AgeAdvanceSeconds(choice)<world.Rules.Age(choice.age).time)
                {
                    if(civ==World.Inca&&choice.age==2&&opening!="")
                    {
                        if(opening=="technology"&&!underAttack)return choice.id;
                        continue;
                    }
                    if(!underAttack&&CanFundEarlyProduction(civ,choice.age))return choice.id;
                    continue;
                }
                float score=0;var unit=world.Rules.Entity(choice.unit);
                if(unit!=null)score+=underAttack?(unit.kind==EntityKind.Unit&&!unit.civilian&&(unit.tags&Tags.Villager)==0?40:0):((unit.tags&Tags.Villager)!=0?30:5);
                float crates=choice.crates.food+choice.crates.wood+choice.crates.coin;
                score+=crates*(underAttack?.003f:.015f);
                // Route IDs are authored civilization choices. Prefer the civ's
                // economic path in peace and military path in observed danger.
                string id=choice.id??"";
                if(underAttack&&(id.Contains("military")||id.Contains("defense")||id.Contains("armed")||id.Contains("arsenal")))score+=30;
                if(!underAttack&&(id.Contains("economic")||id.Contains("trade")||id.Contains("civil")||id.Contains("bank")||id.Contains("manor")))score+=30;
                if(!string.IsNullOrEmpty(choice.tech))score+=8;
                if(preferred!=""&&id.Contains("_"+preferred+"_"))score+=100;
                if(preferredWonder!=null&&choice.wonder==preferredWonder)score+=100;
                score+=MercenaryContractValue(choice,underAttack);
                if(score>best){best=score;selected=choice.id;}
            }
            return selected;
        }
        // Prefer a new charter only where it opens an existing second mustering
        // point or supports the force in the field. No enemy state beyond sight.
        private string FrontierOpportunity(string civ,bool danger,bool raid,bool heavyFoot)
        {
            var owner=world.Players[player];
            bool Has(string id,int minimum=1)
            {
                foreach(var e in world.Entities)
                    if(e.owner==player&&e.Alive&&e.Complete&&e.def.id==id&&--minimum==0)return true;
                return false;
            }
            return (civ,owner.age+1) switch
            {
                (World.German,3) when Has("doppelsoldner",3)&&danger=>"german_free_companies_3",
                (World.German,4) when Has("foundry")&&(raid||Has("war_wagon",2))=>"german_mobile_arsenal_4",
                (World.Russian,3) when Has("blockhouse")&&raid=>"russia_steppe_garrisons_3",
                (World.Russian,4) when Has("stable")&&danger&&!raid=>"russia_frontier_staves_4",
                (World.Denmark,3) when Has("dk_customs_house")&&(Has("trade_post")||Has("dock"))=>"denmark_sound_patrol_3",
                (World.Denmark,4) when Has("dk_round_church")&&(heavyFoot||Has("dk_fjord_ranger",3))=>"denmark_island_garrisons_4",
                (World.Portuguese,4) when Has("tower")&&(heavyFoot||Has("cassador",3))=>"portuguese_lookout_chain_4",
                (World.Swedish,4) when Has("torp",3)&&(danger||Has("carolean",5))=>"swedish_farm_rotations_4",
                (World.Italian,4) when Has("italian_loggia")&&(danger||Has("italian_billman",3))=>"italian_guild_fellowship_4",
                ("malta",4) when Has("malta_surgeon",2)&&!danger=>"malta_field_hospices_4",
                (World.Poland,4) when Has("pl_sejm")&&!heavyFoot&&(raid||Has("pl_winged_lancer",3))=>"poland_district_banners_4",
                (World.Ethiopian,3) when Has("mountain_monastery",2)&&Has("gascenya",4)=>"ethiopia_highland_wards_3",
                (World.Ethiopian,4) when Has("ethiopian_palace")&&raid=>"ethiopia_royal_remounts_4",
                (World.Haudenosaunee,3) when Has("haud_relay")&&(heavyFoot||Has("trade_post"))=>"haudenosaunee_relay_sentries_3",
                (World.Haudenosaunee,4) when Has("haud_woodland_lodge")&&(heavyFoot||Has("haud_trade_gun"))=>"haudenosaunee_timber_carriages_4",
                (World.Aztec,3) when Has("aztec_chinampa")&&(heavyFoot||Has("aztec_lake_bowman",3))=>"aztec_floating_muster_3",
                (World.Aztec,4) when !danger&&Has("aztec_causeway_lodge")&&Has("aztec_embankment_sapper")=>"aztec_stone_crews_4",
                (World.Lakota,3) when Has("lakota_war_hut")&&Has("lakota_bow_rider",3)=>"lakota_prairie_remounts_3",
                (World.Lakota,4) when Has("lakota_teepee")&&(raid||Has("lakota_rifle_rider",2))=>"lakota_roving_outposts_4",
                (World.UnitedStates,2) when danger&&Has("house",2)=>"usa_connecticut_2",
                (World.UnitedStates,2) when !danger&&owner.treasuresClaimed>=2=>"usa_new_hampshire_2",
                (World.UnitedStates,2) when !danger&&(world.MapId is MapTopology.PearlSound or MapTopology.CoralIsles or MapTopology.GeneratedStrait)=>"usa_massachusetts_2",
                (World.UnitedStates,3) when raid&&Has("stable")=>"usa_georgia_3",
                (World.UnitedStates,4) when !danger&&Has("dock")&&Has("fishing_boat",2)=>"usa_michigan_4",
                (World.UnitedStates,5) when Has("foundry")&&Has("cannon",2)=>"usa_illinois_5",
                (World.UnitedStates,3) when Has("dock")&&Has("tower")=>"usa_delaware_3",
                (World.UnitedStates,3) when !heavyFoot&&Has("farm",2)&&Has("market")=>"usa_south_carolina_3",
                (World.UnitedStates,4) when Has("trade_post",2)=>"usa_missouri_4",
                (World.UnitedStates,4) when Has("usa_federal_armory")&&owner.technologies.Count>=10=>"usa_indiana_4",
                (World.UnitedStates,5) when heavyFoot&&Has("fort")=>"usa_tennessee_5",
                (World.UnitedStates,5) when !danger&&owner.gathered.food>=10500=>"usa_wisconsin_5",
                (World.Mexico,2) when danger&&Has("trade_post")=>"mx_queretaro_2",
                (World.Mexico,2) when !danger&&!world.Layout.HasWater&&owner.treasuresClaimed>=1=>"mx_yucatan_2",
                (World.Mexico,3) when Has("tower",2)=>"mx_guerrero_3",
                (World.Mexico,3) when !danger&&Has("market")&&owner.shipsSent>=4=>"mx_zacatecas_3",
                (World.Mexico,3) when heavyFoot&&Has("barracks")=>"mx_oaxaca_3",
                (World.Mexico,4) when !danger&&Has("mx_hacienda",2)=>"mx_guanajuato_4",
                (World.Mexico,4) when Has("mx_hacienda")&&Has("dock")=>"mx_sinaloa_4",
                (World.Mexico,4) when danger&&Has("mx_guard",6)=>"mx_hidalgo_4",
                (World.Mexico,5) when Has("foundry")&&Has("fort")=>"mx_nuevo_leon_5",
                (World.Mexico,5) when heavyFoot&&Has("mx_rifle",4)=>"mx_chiapas_5",
                (World.Mexico,5) when !heavyFoot&&Has("mx_vaquero",4)=>"mx_jalisco_5",
                _=>null
            };
        }
        private float MercenaryContractValue(AgeChoiceDef choice,bool underAttack)
        {
            if(choice.tech==World.ImperialMercenaryContract)
                return world.Entities.FindAll(unit=>unit.owner==player&&unit.Alive&&(unit.def.tags&Tags.Mercenary)!=0).Count>=4?130:0;
            if(choice.tech!=World.FortressMercenaryContract(world.Players[player].civilization))return 0;
            var reserve=world.AgeCommitmentCost(player,choice.age);
            foreach(var charter in world.Rules.productionCharters)
            {
                if(charter==null||charter.technology!=choice.tech||charter.age>choice.age)continue;
                var recruit=world.Rules.Entity(charter.unit);
                if(recruit!=null&&world.CanAfford(player,reserve+world.UnitCost(player,recruit)*2)&&
                    world.Entities.Exists(site=>site.owner==player&&site.Alive&&site.Complete&&site.def.id==charter.producer))
                    return underAttack?160:145;
            }
            return 0;
        }
        private bool CanFundEarlyProduction(string civilization,int age)
        {
            string unitId=civilization=="france"?"cuirassier":civilization=="river"?"carabineer":civilization=="ottoman"?"cannon":null;
            var unit=world.Rules.Entity(unitId);
            if(unit==null||!world.EntityAvailable(player,unit)||world.MinimumTrainingAge(player,unit,unit.producer)!=age)return false;
            var state=world.Players[player];
            int count=Math.Min(2,unit.batch);
            int freePopulation=Math.Min(state.populationCap,world.Rules.populationLimit)-state.usedPopulation-state.reservedPopulation;
            if(freePopulation<unit.population*count||world.UnitLimitReason(player,unit,count)!=""||
                !world.CanAfford(player,world.Rules.Age(age).cost+world.UnitCost(player,unit)*count))return false;
            return world.Entities.Exists(e=>e.Alive&&e.Complete&&e.owner==player&&e.def.id==unit.producer&&e.queue.Count==0);
        }
        private float Coverage()
        {
            var cost=world.AgeCommitmentCost(player,TargetAge);var r=world.Players[player].resources;
            float fraction(float amount,float required)=>required>0?Math.Min(1,amount/required):1;
            return fraction(r.food,cost.food)+fraction(r.wood,cost.wood)+fraction(r.coin,cost.coin);
        }
        private void End(EntityState town,string reason,float retry)
        {Log(town,reason);TargetAge=0;saving=false;retryAt=world.Time+retry;}
        private void Log(EntityState town,string message)=>world.Emit("AIStrategy",player,town?.id??0,message);
    }
}
