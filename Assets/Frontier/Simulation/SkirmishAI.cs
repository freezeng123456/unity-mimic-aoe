using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frontier
{
    // Commands share exactly the human command authority. No privileged economy or hidden targets.
    public sealed partial class SkirmishAI
    {
        private readonly World world;
        private readonly int player;
        internal int Player=>player;
        internal int TeamAgeBudgetTarget=>agePlan.Saving?agePlan.TargetAge:0;
        internal bool ReviewsAfter(float dt)=>thinkAt<=dt;
        private Vector2 home=>armyPlan.Home;
        private Vector2 enemyStart=>world.OpeningTownPosition(world.FirstEnemyPlayer(player));
        private readonly Dictionary<int,Vector2> memory=new Dictionary<int,Vector2>();
        private float thinkAt,armyAt;
        public AiDifficultyProfile Difficulty { get; }
        private bool expedition;
        private int expeditionSize;
        private readonly AiWorkforce workforce;
        private readonly AiResourceContinuity072 continuity;
        private readonly AiArmyPlan072 armyPlan;
        private readonly AiAgePlan agePlan;
        private readonly AiRevolution071 revolution;
        private readonly AiConstruction construction;
        private readonly AiSearchPlan search;
        private readonly AiCivilizationEconomy civilizationEconomy;
        private readonly AiMedicalSupport076 medicalSupport;
        private readonly AiWaterEconomy waterEconomy;
        internal const float TreatyMobilizationSeconds=120;
        private bool searchingLastReview;
        private int rotation,buildSerial;
        public SkirmishAI(World world,int player):this(world,player,AiDifficultyProfile.From(world.Rules,"standard")){}
        public SkirmishAI(World world,int player,AiDifficultyProfile difficulty)
        {this.world=world??throw new ArgumentNullException(nameof(world));if(player<0||player>=world.Players.Length)throw new ArgumentOutOfRangeException(nameof(player));this.player=player;Difficulty=difficulty??throw new ArgumentNullException(nameof(difficulty));workforce=new AiWorkforce(world,player);agePlan=new AiAgePlan(world,player);revolution=new AiRevolution071(world,player,Difficulty);construction=new AiConstruction(world,player);continuity=new AiResourceContinuity072(world,player,()=>agePlan.Reserve+revolution.Reserve);civilizationEconomy=new AiCivilizationEconomy(world,player,continuity);medicalSupport=new AiMedicalSupport076(world,player,continuity);waterEconomy=new AiWaterEconomy(world,player,continuity);armyPlan=new AiArmyPlan072(world,player,Difficulty);search=new AiSearchPlan(world,player,enemyStart);waterEconomy.BindBridgeArmy(armyPlan,revolution,medicalSupport);}
        public AiSnapshot CaptureState()
        {
            var remembered=new List<IntPointSnapshot>();
            // Equal-distance targets and removal of stale sightings depend on this original order.
            foreach(var item in memory)remembered.Add(new IntPointSnapshot{id=item.Key,point=item.Value});
            return new AiSnapshot{player=player,thinkAt=thinkAt,armyAt=armyAt,expedition=expedition,expeditionSize=expeditionSize,
                searchingLastReview=searchingLastReview,rotation=rotation,buildSerial=buildSerial,memory=remembered.ToArray(),
                armyPlan=armyPlan.CaptureState(),agePlan=agePlan.CaptureState(),workforce=workforce.CaptureState(),search=search.CaptureState(),
                waterEconomy=waterEconomy.CaptureState(),civilizationEconomy=civilizationEconomy.CaptureState(),medicalSupport=medicalSupport.CaptureState(),
                trainingFocus=TrainingFocus};
        }
        internal static SkirmishAI Restore(World world,AiSnapshot state,AiDifficultyProfile difficulty)
        {
            AiSaveValidation.Require(world!=null&&state!=null&&difficulty!=null,"missing controller");
            AiSaveValidation.Require(state.player>=0&&state.player<world.Players.Length,"controller player");
            AiSaveValidation.Require(AiSaveValidation.Clock(state.thinkAt)&&state.thinkAt<=difficulty.DecisionSeconds+MatchSimulation.StepSeconds&&
                AiSaveValidation.Clock(state.armyAt)&&state.expeditionSize>=0&&state.rotation>=0&&state.buildSerial>=0,"controller clocks or army state");
            AiSaveValidation.Require(state.memory!=null&&state.memory.Length<100000,"enemy memory");
            AiSaveValidation.Require(Enum.IsDefined(typeof(AllyTrainingFocus),state.trainingFocus)&&
                (state.trainingFocus==AllyTrainingFocus.Balanced||world.SupportsAiDiplomacy),"ally training focus");
            var result=new SkirmishAI(world,state.player,difficulty);var ids=new HashSet<int>();
            foreach(var item in state.memory)
            {
                AiSaveValidation.Require(item!=null&&item.id>0&&ids.Add(item.id)&&SnapshotCodec.Finite(item.point),"enemy memory entry");
                var remembered=world.Get(item.id);AiSaveValidation.Require(remembered==null||world.AreEnemies(state.player,remembered.owner),"allied enemy memory");
                result.memory.Add(item.id,item.point);
            }
            result.armyPlan.RestoreState(state.armyPlan);result.agePlan.RestoreState(state.agePlan);result.workforce.RestoreState(state.workforce);result.search.RestoreState(state.search);
            result.waterEconomy.RestoreState(state.waterEconomy);result.civilizationEconomy.RestoreState(state.civilizationEconomy);
            result.medicalSupport.RestoreState(state.medicalSupport);
            result.waterEconomy.ValidateBridgeState();
            result.SetTrainingFocus(state.trainingFocus);
            foreach(int id in result.medicalSupport.RecoveryMembers)
                AiSaveValidation.Require(Array.IndexOf(result.armyPlan.WaveMembers,id)<0&&Array.IndexOf(result.armyPlan.GuardMembers,id)<0,"medical and army cohort overlap");
            result.thinkAt=state.thinkAt;result.armyAt=state.armyAt;result.expedition=state.expedition;result.expeditionSize=state.expeditionSize;
            result.searchingLastReview=state.searchingLastReview;result.rotation=state.rotation;result.buildSerial=state.buildSerial;return result;
        }
        public void Tick(float dt)
        {
            if(world.Paused||world.IsMatchEnded||!world.IsPlayerActive(player))return;
            // Existing paid repairs tick between full reviews. Recovery stops
            // only this AI's orders at every fixed-step boundary.
            continuity.StopRecoveryRepairs(world.Entities);thinkAt-=dt;if(thinkAt>0)return;thinkAt=Difficulty.DecisionSeconds;
            continuity.BeginDecision();
            try{ReviewDecision(dt);}
            finally{continuity.EndDecision();}
        }
        void ReviewDecision(float dt)
        {
            if(world.Players[player].civilization==World.Portuguese&&world.SpyglassCooldownRemaining(player)<=0)
                SurveyPortugueseApproach();
            bool commerce=world.CommerceLeagueActive;
            bool treaty=world.TreatyActive;
            bool hostilitiesPaused=treaty||world.CeasefireActive;
            bool developing=world.TreatyRemainingSeconds>TreatyMobilizationSeconds;
            bool regicide=world.MapObjective.mode==World.RegicideMode;
            var regent=regicide?world.Regent(player):null;
            bool removedMemory=false;
            var own=new List<EntityState>();var workers=new List<EntityState>();var army=new List<EntityState>();var enemies=new List<EntityState>();var economicThreats=new List<EntityState>();
            foreach(var e in world.Entities)
            {
                if(regicide&&e.owner>=0&&!world.IsPlayerActive(e.owner))
                {removedMemory|=memory.Remove(e.id);continue;}
                if(!e.Alive)continue;
                if(e.owner==player)
                {
                    own.Add(e);
                    if(e.Worker)workers.Add(e);
                    else if(e!=regent&&e.Military&&!e.def.waterborne&&!world.HasAssaultOrder(e))army.Add(e);
                }
                else if(world.AreEnemies(player,e.owner)&&e.def.kind!=EntityKind.Resource&&world.IsVisible(player,e))
                {
                    enemies.Add(e);
                    if(!regicide||e.def.id!=World.RegentDefinition)memory[e.id]=e.position;
                    if(!hostilitiesPaused)economicThreats.Add(e);
                }
                else if(AiResourceContinuity072.EconomicThreat(world,player,e))economicThreats.Add(e);
            }
            if(removedMemory)CompactMemory();
            // Neutral camp weapons affect civilian safety, never enemy-faction
            // memory, counter selection or the army's strategic destination.
            if(regent?.Alive==true&&regent.garrisonedIn==0)ProtectRegent(regent,economicThreats);
            DevelopIndustry(own,economicThreats);
            int soldierCount=army.FindAll(e=>(e.def.tags&Tags.Explorer)==0).Count;
            bool trainArmy=!commerce&&(!developing||soldierCount<6);
            var p=world.Players[player];var town=Find(own,"town");bool advancing=false;
            if(town==null&&workers.Count>0||town?.Complete==true&&workers.Count==0)
                world.LetAiSpendForTeamEmergency(player);
            bool portuguese=p.civilization==World.Portuguese;
            bool german=p.civilization==World.German;
            bool swedish=p.civilization==World.Swedish;
            bool japanese=p.civilization==World.Japanese;
            bool chinese=p.civilization==World.Chinese;
            bool indian=p.civilization==World.Indian;
            bool russian=p.civilization==World.Russian;
            bool hausa=p.civilization==World.Hausa;
            bool ethiopian=p.civilization==World.Ethiopian;
            bool wonderAges=world.UsesWonderAges(player);
            string infantryBuilding=InfantryBuilding(p);
            string cavalryBuilding=CavalryBuilding(p);
            string artilleryBuilding=ArtilleryBuilding(p);
            if(wonderAges)advancing=world.PendingAgeWonder(player)!=null;
            foreach(var e in own)foreach(var j in e.queue)if(j.kind is "Age" or "Revolution" or World.RegionalRevoltJob)advancing=true;
            if(!commerce&&!world.HasScenario&&town?.Complete==true)
                MaintainTownPalisades(town,own,workers,economicThreats);
            construction.ResumeOne(own,workers,economicThreats);
            bool deployingTown=portuguese&&DevelopPortugueseSettlement(own,economicThreats);
            if(workers.Count>0&&!deployingTown&&
                (town==null||AiConstruction.TownAtRisk(world,player,town,economicThreats)&&continuity.Evaluate().TownAtRisk))
                Build(own,workers,"town");
            construction.RepairTown(town,workers,economicThreats);
            HerdLivestock(own,town,economicThreats);
            int workerTarget=p.age==1?agePlan.OpeningWorkforce:p.age==2?24:p.age==3?34:42;
            if(developing&&p.age>=2)workerTarget+=8;
            int workerGoal=Math.Min(world.WorkerLimit(player),workerTarget);
            var combatEnemies=hostilitiesPaused?new List<EntityState>():enemies;
            var workerDefinition=world.WorkerDefinition(player);bool paidWorkers=world.AutoRecruitSeconds(player)<=0;
            int workerBatch=world.TrainingBatchSize(player,workerDefinition.id);
            var workerCost=world.UnitCost(player,workerDefinition)*workerBatch;
            bool underAttack=armyPlan.HasImmediateThreat(own,combatEnemies,out int opposingFormation);
            if(underAttack)world.LetAiSpendForTeamEmergency(player);
            var trainingBias=trainArmy?ChooseTrainingBias(own,underAttack):AllyTrainingFocus.Balanced;
            if(world.ExpeditionRushActive)DeployFieldWorks(own,town,economicThreats,underAttack);
            if(p.civilization=="river"&&!underAttack)DeployBankWagon(own,town,economicThreats);
            bool universityBuilder=!underAttack&&World.UsesInfluence(p.civilization)&&DeployAllianceBuilder(own,town,economicThreats);
            if(town?.Complete==true&&(world.HasCaliforniaRevolt(player)||world.HasTexasRevolt(player))&&!underAttack)
                PlaceCaliforniaWagon(own,town,combatEnemies);
            bool incaGunRaid=p.civilization==World.Inca&&combatEnemies.Exists(e=>(e.def.tags&Tags.Artillery)!=0&&
                !e.def.waterborne&&(e.position-home).sqrMagnitude<39*39);
            bool rangedRaid=combatEnemies.Exists(e=>(e.def.tags&Tags.Infantry)!=0&&world.RangedRange(e)>=16&&(e.position-home).sqrMagnitude<40*40);
            // Fund the first company before another three settlers consume the opening food surplus.
            bool fundOpeningInfantry=russian&&p.age==2&&workers.Count>=12&&soldierCount<5&&trainArmy&&
                Find(own,infantryBuilding)?.Complete==true&&world.UnitCountIncludingProduction(player,World.Strelet)+
                world.UnitCountIncludingProduction(player,World.RussianMusketeer)<5;
            // The first lodge is often under construction when local hunts run out.
            // Keep one defender affordable until it opens, without holding market wood.
            bool guardLodge=p.civilization==World.Haudenosaunee&&p.age==2&&trainArmy&&soldierCount==0&&
                workers.Count>=11&&Find(own,World.HaudLodge) is EntityState lodge&&lodge.queue.Count==0&&
                p.resources.food<workerCost.food+world.UnitCost(player,world.Rules.Entity(World.HaudGuard)).food;
            bool investWorkers=!guardLodge&&!world.WorkerSourcesClosed(player)&&world.CivilianWorkersEnabled(player)&&workers.Count<workerGoal&&
                !fundOpeningInfantry&&(!underAttack||soldierCount>=6||workers.Count<12);
            int raiders=combatEnemies.FindAll(e=>(e.Military||(e.Scout||e.def.healer)&&(e.def.damage>0||e.def.meleeDamage>0||e.def.siegeDamage>0))&&(e.def.tags&Tags.Explorer)==0&&(e.position-home).sqrMagnitude<34*34).Count;
            int gatheringWorkforce=workers.Count+(german?Mathf.FloorToInt(workers.FindAll(e=>e.def.id==World.SettlerWagon).Count*.8f):0);
            agePlan.Tick(town,gatheringWorkforce,soldierCount,raiders,advancing,revolution.AllowsAgeAdvance,opposingFormation,underAttack);
            var politicalReserve=revolution.Reserve;
            bool saveForAge=agePlan.Saving||politicalReserve.food+politicalReserve.wood+politicalReserve.coin>0;
            bool awaitingSpanishCharter=!underAttack&&p.age<world.MaxAge&&p.shipments.Count>0&&
                p.shipments[0].card==World.SpanishTrastamaraCard&&p.shipments[0].elapsed<world.Rules.Card(World.SpanishTrastamaraCard).travel;
            if(town!=null&&town.Complete&&town.queue.Count==0)
            {
                var next=world.Rules.Age(p.age+1);
                if(revolution.TryFreeCivilianSeat(town,combatEnemies))
                {own.RemoveAll(e=>!e.Alive);army.RemoveAll(e=>!e.Alive);workers.RemoveAll(e=>!e.Alive);}
                if(revolution.NeedsFirstPaidWorker&&paidWorkers&&investWorkers&&!world.WorkerSourcesClosed(player)&&
                    world.ProductionReason(player,town,workerDefinition.id,count:workerBatch)==""&&CanSpend(workerCost,new Cost())&&
                    Send(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item=workerDefinition.id,count=workerBatch}).accepted)
                {politicalReserve=revolution.Reserve;saveForAge=agePlan.Saving||politicalReserve.food+politicalReserve.wood+politicalReserve.coin>0;}
                else if(!commerce&&revolution.TryCommit(town))
                {politicalReserve=revolution.Reserve;saveForAge=agePlan.Saving||politicalReserve.food+politicalReserve.wood+politicalReserve.coin>0;}
                else if(underAttack&&raiders>=3&&raiders>soldierCount&&TryTownLevy(town,raiders,politicalReserve))
                {
                    soldierCount+=town.queue[town.queue.Count-1].count;
                }
                else if(!commerce&&TryMexicanRevolt(town,workers.Count,underAttack,soldierCount))
                {
                    saveForAge=false;
                }
                else if(p.age<world.MaxAge&&next!=null&&CanSpend(world.AgeCommitmentCost(player,next.age),new Cost())&&agePlan.Saving&&
                    revolution.AllowsAgeAdvance&&!awaitingSpanishCharter)
                {
                    string choice=agePlan.ChooseBranch(underAttack,rangedRaid,
                        enemies.Exists(e=>(e.def.tags&Tags.HeavyInfantry)!=0&&(e.position-home).sqrMagnitude<34*34));
                    if(wonderAges)StartWonder(town,choice,workers,economicThreats);
                    else Send(new GameCommand{kind=CommandKind.AdvanceAge,actors=new[]{town.id},choice=choice});
                }
                else if(!chinese&&underAttack&&rangedRaid&&soldierCount<6&&Find(own,"stable")==null&&
                    world.ProductionReason(player,town,"hussar")==""&&
                    CanSpend(world.UnitCost(player,world.Rules.Entity("hussar")),agePlan.Reserve+politicalReserve,urgentDefense:true))
                    Send(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item="hussar",count=1});
                else if(paidWorkers&&investWorkers&&!world.WorkerSourcesClosed(player)&&!saveForAge&&CanSpend(workerCost,new Cost()))
                    Send(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item=workerDefinition.id,count=workerBatch});
            }
            // Forecast the next research during the transition to age III, including wonders.
            // Release the budget immediately on payment, on emergency or during a late age push.
            bool enteringThird=p.age==2&&(world.PendingAgeWonder(player)!=null||
                own.Exists(e=>e.queue.Exists(job=>job.kind=="Age"&&job.item=="3")));
            var savings=agePlan.Reserve;
            bool earlySavings=p.age==3&&agePlan.Saving&&p.resources.food<savings.food*.65f&&p.resources.coin<savings.coin*.75f;
            var development=town!=null&&(enteringThird||!advancing&&(!saveForAge||earlySavings))?
                world.PreferredDevelopment(player,commerce,enteringThird):null;
            Cost pathReserve=default;
            if(development!=null)
            {
                var price=world.ResearchCost(development,player);
                var reserve=politicalReserve+(paidWorkers&&investWorkers?workerCost:new Cost());
                if(!enteringThird&&TryDevelopment(own,workerDefinition,development,price,reserve,underAttack))development=null;
                else if(!underAttack)pathReserve=price;
            }
            if((portuguese||treaty)&&paidWorkers&&investWorkers&&!saveForAge)
                RecruitExtraTownWorkers(own,town,workerDefinition,workerGoal);
            if(trainArmy&&world.HasBearFlag(player)&&Find(own,World.MexicanSurveyor) is EntityState general&&
                world.BearFlagReason(player,general)=="")
            {
                var threat=combatEnemies.Find(enemy=>enemy.Military&&!enemy.def.waterborne&&
                    (enemy.position-general.position).sqrMagnitude<=22*22);
                if(threat!=null)
                    Send(new GameCommand{kind=CommandKind.CaliforniaBearFlag,actors=new[]{general.id},
                        point=general.position+(general.position-threat.position).normalized*3});
            }
            if(trainArmy&&Find(own,World.TexasGeneral) is EntityState commander&&world.TexasFlagReason(player,commander)=="")
            {
                var threat=combatEnemies.Find(enemy=>enemy.Military&&!enemy.def.waterborne&&
                    (enemy.position-commander.position).sqrMagnitude<=22*22);
                if(threat!=null)
                {
                    Vector2 point=commander.position+(commander.position-threat.position).normalized*4;
                    if(world.TexasFlagTargetReason(player,commander,point)=="")
                        Send(new GameCommand{kind=CommandKind.PlantTexasFlag,actors=new[]{commander.id},point=point});
                }
            }
            if(world.HasCaliforniaRevolt(player)&&!underAttack&&
                Find(own,World.MexicanHacienda) is EntityState ranch&&ranch.Complete&&ranch.queue.Count==0)
            {
                var cattle=world.Rules.Entity(World.BeefCattle);
                if(workers.Count>=6&&world.UnitCountIncludingProduction(player,cattle.id)<6&&
                    CanSpend(world.UnitCost(player,cattle),workerCost))
                    Send(new GameCommand{kind=CommandKind.Train,actors=new[]{ranch.id},item=cattle.id,count=1});
            }
            bool expandTown=!portuguese&&world.TreatyRemainingSeconds>240&&p.age>=3&&workers.Count>=24&&
                town?.Complete==true&&own.FindAll(e=>e.def.id=="town").Count==1;
            if(expandTown&&Build(own,workers,"town"))expandTown=false;
            bool monopoly=world.MapObjective.mode==World.TradeMonopolyMode;
            Cost monopolyReserve=monopoly&&!underAttack&&world.TradeMonopolyReason(player,checkCost:false)==""
                ?World.TradeMonopolyCost:new Cost();
            Cost advancementReserve=agePlan.Reserve+politicalReserve;
            Cost progressReserve=advancementReserve+monopolyReserve+pathReserve;
            Cost workerReserve=!world.WorkerSourcesClosed(player)&&paidWorkers&&town!=null&&town.Complete&&town.queue.Count==0&&investWorkers&&!saveForAge?workerCost:new Cost();
            string hausaBuilding=hausa&&town?.Complete==true&&!underAttack?HausaBuildingNeeded(own,p.age,workers.Count,saveForAge):"";
            if(universityBuilder&&hausaBuilding==World.HausaUniversity)hausaBuilding="";
            Cost hausaReserve=hausaBuilding==""?new Cost():world.EntityCost(player,world.Rules.Entity(hausaBuilding));
            var ethiopianRoutes=ethiopian?new AiGatherRoutes074(world,player,economicThreats):null;
            var workingMine=ethiopian?WorkingEthiopianMine(own,workers,ethiopianRoutes):
                p.civilization==World.Lakota?WorkingLakotaMine(own,workers,economicThreats):null;
            bool investEthiopian=ethiopian&&town?.Complete==true&&(!underAttack||soldierCount>=6);
            bool deployingMonastery=investEthiopian&&DeployEthiopianMonasteryBuilder(own,ethiopianRoutes);
            var monasterySite=investEthiopian&&!deployingMonastery?EthiopianMineForConstruction(own,workingMine,workers,economicThreats):null;
            bool earlyEthiopianPalace=p.age==2&&!saveForAge&&workers.Count>=12&&workingMine!=null&&
                world.Rules.Entity(World.LeviedGunner)!=null&&p.influence>=90;
            bool needPalace=investEthiopian&&(p.age>=3||earlyEthiopianPalace)&&Find(own,World.EthiopianPalace)==null&&
                (workingMine!=null||monasterySite==null&&p.influence>=115);
            string ethiopianBuilding=needPalace?World.EthiopianPalace:monasterySite!=null?World.MountainMonastery:"";
            Cost ethiopianReserve=ethiopianBuilding==""?new Cost():world.EntityCost(player,world.Rules.Entity(ethiopianBuilding));
            bool bankWagonPending=p.civilization=="river"&&BankWagonPending(own);
            bool firstBank=p.age>=2&&world.CountingHouseLimit(player)>0&&Find(own,"bank")==null&&!bankWagonPending&&!saveForAge&&!underAttack;
            Cost bankReserve=firstBank?world.EntityCost(player,world.Rules.Entity("bank")):new Cost();
            string specialBuilding=civilizationEconomy.Building;
            bool firstSpecial=specialBuilding!=""&&p.age>=world.UnitAge(player,world.Rules.Entity(specialBuilding))&&Find(own,specialBuilding)==null&&!saveForAge&&!underAttack;
            Cost specialReserve=firstSpecial?world.EntityCost(player,world.Rules.Entity(specialBuilding)):new Cost();
            var factoryArtillery=world.FactoryArtilleryDefinition(player);
            int housingMargin=factoryArtillery!=null&&own.Exists(e=>e.def.id=="factory")?Math.Max(5,factoryArtillery.population):5;
            if(german&&!world.IndependenceActive&&p.age>=2)housingMargin=p.age==2?10:16;
            if(japanese&&own.Exists(e=>e.Complete&&e.def.id==World.Dojo))housingMargin=Math.Max(housingMargin,8);
            if(chinese&&p.age>=2)housingMargin=Math.Max(housingMargin,12);
            if(russian&&p.age>=2)housingMargin=Math.Max(housingMargin,8);
            if(p.civilization=="coast"&&world.HasBritishChurchCharter(player))
                foreach(var reward in p.rewards)
                    if(reward.unit==World.BritishRanger||reward.unit==World.BlackWatchHighlander)
                        housingMargin=Math.Max(housingMargin,reward.count*world.Rules.Entity(reward.unit).population);
            if(p.civilization=="ottoman"&&world.HasPalaceIntrigue(player))
                foreach(var reward in p.rewards)
                    if(World.IsPalaceResearch(reward.technology))
                        housingMargin=Math.Max(housingMargin,reward.count*world.PopulationCost(player,world.Rules.Entity(reward.unit)));
            var recovery=continuity.Evaluate();
            // Assign the regular output before considering its loss to pilgrimage.
            if(japanese)
            {
                int shrineIndex=0;
                foreach(var shrine in own)
                {
                    if(!shrine.Complete||!World.IsShrine(shrine.def.id))continue;
                    var mode=shrine.def.id==World.Toshogu?ResourceKind.Food:(ResourceKind)(1+shrineIndex++%3);
                    if(world.ShrineOutputResource(shrine)!=mode)
                        Send(new GameCommand{kind=CommandKind.TradeMode,actors=new[]{shrine.id},index=(int)mode});
                }
            }
            if(p.age>=3&&!recovery.TownRecovery)
                ReviewTraditions(p,own,workers,economicThreats,workerReserve+progressReserve+specialReserve,
                    underAttack,saveForAge,soldierCount);
            if(p.age>=4&&!saveForAge&&!underAttack&&!recovery.TownRecovery&&!recovery.TownAtRisk&&
                world.CivicOrderFor(player) is TechDef order)
            {
                var site=own.Find(e=>e.Complete&&e.Alive&&e.def.id==order.building&&e.queue.Count==0);
                var path=World.DevelopmentFor(p.civilization);
                bool canCollect=workers.Count>=4&&!own.Exists(e=>e.Alive&&e.def.id.StartsWith("crate_",StringComparison.Ordinal));
                if(site!=null&&(order.requires==path.military||canCollect)&&
                    CanSpend(world.ResearchCost(order,player),workerReserve+progressReserve+specialReserve)&&
                    world.ProductionReason(player,site,order.id,true)=="")
                    Send(new GameCommand{kind=CommandKind.Research,actors=new[]{site.id},item=order.id});
            }
            Cost readyAge=p.age>=3&&!underAttack&&town?.Complete==true&&town.queue.Count==0?agePlan.Reserve:default;
            if(AiMarket073.TryRelieve(world,player,own,recovery,progressReserve+workerReserve+bankReserve+specialReserve,readyAge))
            {continuity.InvalidateSourceSurvey();recovery=continuity.Evaluate();}
            if(recovery.CoreBuilding!=""&&recovery.CoreBuilding!="town"&&!(bankWagonPending&&recovery.CoreBuilding=="bank"))Build(own,workers,recovery.CoreBuilding);
            string housing=world.HousingDefinition(player).id;
            if(p.civilization==World.Lakota&&!underAttack&&!saveForAge)
                InvestInLakotaHunt(own,workers,workerReserve+(p.age>=2&&Find(own,infantryBuilding)==null?
                    world.EntityCost(player,world.Rules.Entity(infantryBuilding)):new Cost()));
            if(p.populationCap-p.usedPopulation-p.reservedPopulation<housingMargin&&p.populationCap<world.Rules.populationLimit)
                Build(own,workers,housing);
            if(swedish&&!saveForAge&&!underAttack&&own.FindAll(e=>e.def.id==housing).Count<Math.Min(6,p.age+1))
                Build(own,workers,housing,minimumSiteValue:.75f);
            if(japanese&&!saveForAge&&!underAttack&&own.FindAll(e=>e.def.id==housing).Count<Math.Min(5,p.age+1))
                Build(own,workers,housing,minimumSiteValue:1);
            if(firstSpecial&&p.age<2&&CanSpend(specialReserve,workerReserve))Build(own,workers,specialBuilding);
            if(hausaBuilding!=""&&p.age<2&&BuildHausaInfrastructure(own,workers,hausaBuilding,hausaReserve,workerReserve+progressReserve))
                hausaReserve=new Cost();
            if(p.age<2&&monasterySite!=null&&BuildEthiopianMonastery(own,workers,monasterySite,economicThreats,workerReserve+progressReserve))
                ethiopianReserve=new Cost();
            if(p.age>=2)
            {
                if(commerce&&Find(own,"market")==null)Build(own,workers,"market");
                else if(!commerce&&Find(own,infantryBuilding)==null)Build(own,workers,infantryBuilding);
                else if(!chinese&&rangedRaid&&Find(own,cavalryBuilding)==null)Build(own,workers,cavalryBuilding);
                else if(hausaBuilding!="")
                {
                    if(BuildHausaInfrastructure(own,workers,hausaBuilding,hausaReserve,workerReserve+progressReserve))
                        hausaReserve=new Cost();
                }
                else if(ethiopianBuilding!="")
                {
                    bool placed=needPalace?CanSpend(ethiopianReserve,workerReserve+progressReserve,ethiopianBuilding)&&
                        Build(own,workers,ethiopianBuilding):BuildEthiopianMonastery(own,workers,monasterySite,economicThreats,workerReserve+progressReserve);
                    if(placed)ethiopianReserve=new Cost();
                }
                else if(firstSpecial){if(CanSpend(specialReserve,workerReserve))Build(own,workers,specialBuilding);}
                else if(firstBank){if(CanSpend(bankReserve,workerReserve))Build(own,workers,"bank");}
                else if(p.civilization==World.Poland&&p.age>=2&&!saveForAge&&!underAttack&&
                    Find(own,World.PolishFolwark)==null&&CanSpend(world.EntityCost(player,world.Rules.Entity(World.PolishFolwark)),workerReserve))
                    Build(own,workers,World.PolishFolwark);
                else if(!fundOpeningInfantry&&Find(own,"market")==null)Build(own,workers,"market");
                else if(!commerce&&!fundOpeningInfantry&&!chinese&&Find(own,cavalryBuilding)==null&&
                    (workers.Count>=16||trainingBias==AllyTrainingFocus.Cavalry&&workers.Count>=12&&!saveForAge&&
                    CanSpend(world.EntityCost(player,world.Rules.Entity(cavalryBuilding)),workerReserve+progressReserve)))
                    Build(own,workers,cavalryBuilding);
                else if(world.CountingHouseLimit(player)>0&&!bankWagonPending&&!saveForAge&&!underAttack&&own.FindAll(x=>x.def.id=="bank").Count<
                    Math.Min(world.CountingHouseLimit(player),p.age+(p.technologies.Contains("river_imperial_exchange")?1:0)))Build(own,workers,"bank");
                if(!saveForAge&&!underAttack&&workers.Count>=12&&world.MayRaiseSheep(player)&&
                    !own.Exists(world.IsLivestockPaddock)&&!own.Exists(e=>e.def.id is World.Sheepfold or World.PastureWagon)&&
                    own.FindAll(e=>World.IsEdibleLivestock(e.def.id)&&!e.livestockHarvesting).Count>=2)
                    Build(own,workers,World.Sheepfold);
                if(!commerce&&NeedsArtillery(p,artilleryBuilding)&&Find(own,artilleryBuilding)==null&&
                    (hausaBuilding==""||hausaReserve.wood==0)&&ethiopianReserve.wood==0)Build(own,workers,artilleryBuilding);
            }
            if(World.UsesExport(p.civilization)&&p.age>=2)
                DevelopConsulate(p,own,workers,combatEnemies,recovery,underAttack,saveForAge);
            if(p.civilization=="coast"&&world.HasBritishChurchCharter(player)&&!underAttack&&!saveForAge&&workers.Count>=12)
            {
                if(Find(own,"church")==null&&CanSpend(world.EntityCost(player,world.Rules.Entity("church")),workerReserve+progressReserve))
                    Build(own,workers,"church");
            }
            if(portuguese&&p.age>=4&&!underAttack&&!saveForAge&&world.HasPortugueseTordesillas(player)&&
                !world.HasPortugueseOrdenanca(player)&&Find(own,"church")==null&&
                CanSpend(world.EntityCost(player,world.Rules.Entity("church")),workerReserve+progressReserve))
                Build(own,workers,"church");
            if(japanese&&p.age>=3)DevelopDojo(own,combatEnemies,economicThreats);
            if(chinese)DevelopChineseWonders(own,army,combatEnemies,recovery,underAttack,trainingBias);
            if(world.HasPolishLivonianLeague(player)&&!underAttack&&Find(own,World.PolishCharterBastion)==null&&
                CanSpend(world.EntityCost(player,world.Rules.Entity(World.PolishCharterBastion)),workerReserve))
            {
                var post=own.Find(e=>e.def.id=="trade_post"&&e.Alive&&e.Complete);
                Build(own,workers,World.PolishCharterBastion,eligibleSite:post==null?null:
                    point=>world.PolishBastionProtects(player,point,post));
            }
            if(hausa)DevelopHausaLivestock(own,economicThreats,workerReserve+progressReserve+hausaReserve,hausaReserve,saveForAge,underAttack);
            if(indian&&!hostilitiesPaused&&underAttack&&raiders>=3&&raiders>soldierCount)
            {
                var taj=Find(own,World.TajMahal);
                if(world.CeasefireReason(player,taj)=="")
                    Send(new GameCommand{kind=CommandKind.IndianCeasefire,actors=new[]{taj.id}});
            }
            if(indian&&!hostilitiesPaused&&!world.CeasefireActive&&soldierCount>=4)
            {
                var tower=Find(own,World.TowerOfVictory);
                if(tower?.Complete==true&&world.InspirationReason(player,tower)==""&&
                    (underAttack||combatEnemies.Exists(enemy=>army.Exists(unit=>
                        !unit.def.waterborne&&unit.garrisonedIn==0&&(unit.position-enemy.position).sqrMagnitude<=18*18))))
                    Send(new GameCommand{kind=CommandKind.IndianInspiration,actors=new[]{tower.id}});
            }
            foreach(var e in own)if(!World.IsCeremonyPlaza(e.def.id)&&e.def.garrison>0&&e.occupants.Count>0&&economicThreats.Find(x=>(x.position-e.position).sqrMagnitude<24*24)==null)Send(new GameCommand{kind=CommandKind.Ungarrison,actors=new[]{e.id}});
            bool medicalPriority=!saveForAge&&!underAttack&&medicalSupport.YieldNoncriticalMosqueResearch(own,workers.Count,soldierCount);
            Cost civilizationResearchReserve=civilizationEconomy.TechnologyReserve(own,saveForAge,underAttack,medicalPriority);
            civilizationEconomy.Tick(own,workers,economicThreats,continuity.Evaluate().ProtectedReserve(workerReserve+bankReserve+progressReserve),saveForAge,underAttack,medicalPriority);
            bool riverInvestment=workers.Count>=12&&(commerce||soldierCount>=4&&own.Exists(e=>e.def.id==infantryBuilding&&e.Complete));
            waterEconomy.Tick(own,workers,combatEnemies,continuity.Evaluate().ProtectedReserve(workerReserve+bankReserve+specialReserve+progressReserve),saveForAge||!riverInvestment,underAttack,economicThreats);
            // Once basic land defense is established, ordinary recruitment and
            // optional research must leave funds for the next planned vessel or
            // dock. Forecasting demand alone did not stop those purchases from
            // repeatedly spending its wood before water construction could start.
            var waterReserve=riverInvestment&&!saveForAge&&!underAttack?waterEconomy.Forecast(own,false):new Cost();
            var independenceBuilding=!saveForAge&&!underAttack&&!advancing&&workers.Count>=20&&soldierCount>=8
                ?SpecialMilitaryConstructionTarget(own,workers.Count,soldierCount):null;
            var independenceReserve=independenceBuilding==null?new Cost():world.EntityCost(player,independenceBuilding);
            // Protect the first siege purchase so repeated infantry or camel
            // orders cannot spend its budget while the economy is gathering it.
            string siegeUnit=p.civilization==World.Inca?World.IncaWallCrew:
                p.civilization==World.Haudenosaunee?World.HaudTradeGun:p.civilization==World.Aztec?World.AztecSapper:
                indian?World.SiegeElephant:japanese?World.FlamingArrow:portuguese?"organ_gun":swedish&&p.age==2?"leather_cannon":"cannon";
            int siegeCount=world.UnitCountIncludingProduction(player,siegeUnit);
            bool planSiege=!chinese&&trainArmy&&(p.age>=3||swedish&&p.age>=2)&&Find(own,artilleryBuilding)!=null&&siegeCount<(indian?1:2)&&
                (!indian||!saveForAge&&(!underAttack||soldierCount>=8));
            var siegeReserve=planSiege?world.UnitCost(player,world.Rules.Entity(siegeUnit)):new Cost();
            var contractHouse=world.Rules.Entity(World.ContractHouseFor(p.civilization));
            if(trainArmy&&!saveForAge&&!underAttack&&workers.Count>=12&&Find(own,infantryBuilding)?.Complete==true&&
                world.EntityAvailable(player,contractHouse)&&Find(own,contractHouse.id)==null)
            {
                var reserve=workerReserve+progressReserve+waterReserve+siegeReserve+independenceReserve;
                bool britishReform=p.technologies.Contains(World.BlackWatchTechnology);
                bool canHire=p.age>=3&&world.ContractRoster(player).Any(unit=>unit.age>=3&&unit.age<=p.age&&
                    CanSpend(world.EntityCost(player,contractHouse)+world.UnitCost(player,unit),reserve));
                var arms=world.Rules.Tech(World.EmbassyArmsTrade);
                bool nativeBudget=contractHouse.id==World.NativeEmbassy&&p.age>=3&&arms!=null&&
                    (p.technologies.Contains(arms.id)||CanSpend(world.EntityCost(player,contractHouse)+arms.cost,reserve));
                if((canHire||britishReform||nativeBudget)&&CanSpend(world.EntityCost(player,contractHouse),reserve))
                    Build(own,workers,contractHouse.id);
            }
            var strategyDefense=!saveForAge&&!underAttack&&!advancing?StrategyDefenseNeeded(own,town):null;
            var strategyDefenseCost=strategyDefense==null?new Cost():world.EntityCost(player,strategyDefense);
            var harborDefense=trainArmy&&!saveForAge&&!advancing&&!underAttack&&gatheringWorkforce>=10&&soldierCount>=4
                ?PlanHarborDefense(own,town,economicThreats):default;
            var harborDefenseCost=harborDefense.definition==null?new Cost():world.EntityCost(player,harborDefense.definition);
            var breach=!commerce&&!saveForAge&&!advancing&&!underAttack?PlanPalisadeRebuild(own,town,economicThreats):default;
            var landDefense=!breach.line.Valid&&!commerce&&p.age>=2&&!saveForAge&&!advancing&&!underAttack&&gatheringWorkforce>=12&&soldierCount>=6&&
                armyPlan.ActiveStrategy!=AllyStrategy.Rush&&(soldierCount>=10||raiders>0||treaty||armyPlan.ActiveStrategy==AllyStrategy.Turtle)
                ?PlanTownPalisade(own,town,combatEnemies,economicThreats):default;
            var economyTarget=EconomyTarget(own,workers,enemies,saveForAge,investWorkers,firstBank,trainArmy,expandTown,politicalReserve,trainingBias)+
                continuity.Evaluate().ResourceNeed+monopolyReserve+independenceReserve+hausaReserve+ethiopianReserve+strategyDefenseCost+harborDefenseCost+landDefense.line.Cost+breach.line.Cost+
                (indian||russian||p.civilization is World.Aztec or World.Haudenosaunee or World.Inca?siegeReserve:new Cost())+
                (hausa?HausaHerdForecast(own,saveForAge):new Cost())+world.TeamAgeGatheringTarget(player);
            if(development!=null)economyTarget+=world.ResearchCost(development,player);
            ChooseFactoryProduction(own,army,economyTarget,dt);
            if(world.HasTexasFortDrill(player))
                foreach(var fort in own)
                    if(fort.def.id==World.IndependenceFort&&fort.Complete&&string.IsNullOrEmpty(fort.texasMusterUnit))
                        Send(new GameCommand{kind=CommandKind.TexasFortMuster,actors=new[]{fort.id},
                            item=rangedRaid?World.TexasSharpshooter:World.TexasRegular});
            var coinCapacity=workforce.Assign(workers,economyTarget,economicThreats,workingMine,p.age==1?1:p.age==2?2:3);
            if(ethiopian)AssignEthiopianAbun(own,workingMine,ethiopianRoutes);
            revolution.CollectCrates(army,economicThreats);
            EnsureSustainableEconomy(own,workers,p,underAttack,coinCapacity);
            if(continuity.Evaluate().TradeBootstrap||p.age>=2&&!underAttack&&!saveForAge&&workers.Count>=16)
                InvestInRoute(own,workers,economicThreats,monopoly);
            foreach(var post in own)if(post.def.id=="trade_post"&&post.Complete&&world.CanSelectTradeResources(player))
            {
                var supply=continuity.Evaluate();
                var wanted=supply.NeedsWood?ResourceKind.Wood:supply.CoinChannelNeeded?ResourceKind.Coin:
                    p.resources.food<500?ResourceKind.Food:p.resources.coin<500?ResourceKind.Coin:
                    world.CanSelectTradeInfluence(player)&&p.influence<700?ResourceKind.Influence:ResourceKind.Wood;
                if(post.tradeMode!=wanted)Send(new GameCommand{kind=CommandKind.TradeMode,actors=new[]{post.id},index=(int)wanted});
            }
            var routeReserve=workerReserve+bankReserve+specialReserve+civilizationResearchReserve;
            if(monopoly&&!underAttack&&world.TradeMonopolyReason(player)==""&&CanSpend(World.TradeMonopolyCost,routeReserve+advancementReserve)&&
                Send(new GameCommand{kind=CommandKind.StartTradeMonopoly}).accepted)progressReserve=advancementReserve;
            // Emergency medical and repair support must not wait for a peacetime shopping decision.
            if(p.age>=3)
                foreach(var state in world.NeutralAllies)
                    if(state.owner==player&&world.Time>=state.supportReadyAt&&
                        world.NeutralCommandReason(player,state.site,CommandKind.SettlementSupport)=="")
                        Send(new GameCommand{kind=CommandKind.SettlementSupport,target=state.site});
            if(p.age>=2&&!underAttack&&!saveForAge)UseNeutralSettlement(own,routeReserve+progressReserve);
            if(japanese&&p.shipments.Count>0)
                SetJapaneseShipmentDestination(p,own,army,economicThreats,world.Rules.Card(p.shipments[0].card));
            bool reserveIndustrialRevoltShipment=p.civilization==World.Mexico&&p.politicalPhase==PoliticalPhase.Empire&&world.WorkerSourcesClosed(player);
            if(p.shipmentTokens>(reserveIndustrialRevoltShipment?1:0))
            {
                CardDef chosen=null;float best=-10000;var supply=continuity.Evaluate();
                int room=Math.Min(p.populationCap,world.Rules.populationLimit)-p.usedPopulation-p.reservedPopulation;
                bool budgetShipmentPopulation=german||indian||russian||hausa||ethiopian||p.civilization==World.Poland||World.IsMexicanIndustrialRevolt(p.revolutionId);
                int mercenaryRoom=room;
                foreach(var pending in p.shipments)
                    mercenaryRoom-=world.ShipmentPopulation(player,world.Rules.Card(pending.card),pending);
                if(budgetShipmentPopulation)room=mercenaryRoom;
                bool african=hausa||ethiopian;
                float influenceShortfall=african?Math.Max(0,(p.age>=4?1700:p.age>=3?1000:700)-p.influence-
                    own.FindAll(entity=>entity.def.id==World.InfluenceCrate).Sum(entity=>entity.remaining)):0;
                bool tokensInTransit=african&&p.shipments.Exists(job=>World.ShipmentInfluenceTokens(job.card)>0);
                int palaceInfluenceReserve=african&&own.Exists(site=>site.Complete&&site.def.id==(hausa?World.HausaPalace:World.EthiopianPalace))?
                    (p.age>=4?180:90):0;
                foreach(string id in world.ActiveShipmentCards(player))
                {
                    if(id==World.IncaRavineCompany&&!incaGunRaid&&p.age<4)continue;
                    if(id==World.SpanishReconquistaCard&&(world.ReconquistaCargo(player)<2&&
                        !enemies.Exists(unit=>(unit.def.tags&Tags.Cavalry)!=0)||
                        world.ShipmentPopulation(player,world.Rules.Card(id))>room))continue;
                    if(world.ShipmentReason(player,id)!="")continue;var card=world.Rules.Card(id);
                    if(id==World.BankWagonCard&&(underAttack||bankWagonPending||
                        own.FindAll(unit=>unit.def.id=="bank").Count>=world.CountingHouseLimit(player)))continue;
                    if(id==World.PortugueseRoadCharterCard&&(underAttack||world.TradeRouteTier>=2||
                        world.TradeSockets.Count<2||world.TradeMonopolyPosts(player)==0))continue;
                    if(commerce&&world.ShipmentUnit(player,card) is EntityDef militaryCargo&&militaryCargo.damage>0&&
                        !militaryCargo.fishingBoat&&(militaryCargo.tags&Tags.Villager)==0)continue;
                    int shipmentPopulation=budgetShipmentPopulation?world.ShipmentPopulation(player,card):0;
                    if(shipmentPopulation>0&&shipmentPopulation>room)continue;
                    bool mercenary=World.IsPaidMercenaryShipment(card);
                    int influencePrice=world.ShipmentInfluencePrice(player,id);
                    int tokens=World.ShipmentInfluenceTokens(id);
                    if(tokens>0&&(tokensInTransit||influenceShortfall<=90))continue;
                    if(influencePrice>0&&p.influence<influencePrice+palaceInfluenceReserve)continue;
                    if(mercenary&&world.ShipmentPopulation(player,card)>mercenaryRoom)continue;
                    var shipmentPrice=world.ShipmentPrice(player,card);
                    if(!shipmentPrice.Equals(default(Cost)))
                    {
                        if(!CanSpend(shipmentPrice,workerReserve+bankReserve+specialReserve+civilizationResearchReserve+progressReserve))continue;
                        var unit=world.ShipmentUnit(player,card);
                        if(unit!=null&&world.PopulationCost(player,unit)*world.ShipmentCargoCount(player,card)>p.populationCap-p.usedPopulation-p.reservedPopulation)continue;
                        if(card.id=="river_port_flotilla_2")
                        {
                            var fishing=new AiWaterInvestment084(world,player);
                            if(fishing.FishingFleetSize()+card.count>fishing.Evaluate(own).fishingTarget)continue;
                        }
                    }
                    float score=card.repeatable?0:8;score+=card.age*2;
                    if(card.musterCap>0)
                    {
                        int extra=world.ShipmentCargoCount(player,card)-card.count;
                        score+=(extra==card.musterCap?24:underAttack?12:extra>0?4:-18);
                    }
                    if(card.teamTech&&!underAttack&&Array.Exists(world.Players,ally=>ally.id!=player&&
                        world.AreAllies(player,ally.id)&&world.IsPlayerActive(ally.id)))score+=32;
                    if(card.folwarkBonusCap>0)score+=8*(world.ShipmentCargoCount(player,card)-card.count);
                    if(mercenary&&(underAttack||trainArmy))score+=World.MercenaryShipmentCount(card)*5;
                    if(influencePrice>0)score-=influencePrice*.02f;
                    if(tokens>0&&!underAttack)score+=Math.Min(tokens,influenceShortfall)*.045f;
                    if(id==World.ShipLoyalWarriors&&!underAttack&&p.age>=3)score+=30;
                    if(card.id==World.ShipMercenaryLoyalty&&!underAttack&&p.deck.Exists(candidate=>
                        World.IsPaidMercenaryShipment(world.Rules.Card(candidate))))score+=25;
                    // Route cards influence the first shipments. A town under attack
                    // can still choose immediate reinforcements over research.
                    if(card.id.StartsWith("routes_",StringComparison.Ordinal))
                    {
                        if(card.age==1&&p.age==1&&!underAttack)score+=36;
                        if(!string.IsNullOrEmpty(card.unit)&&soldierCount<8)score+=30;
                        if(p.age>=2&&!underAttack&&card.id.StartsWith("routes_technology_",StringComparison.Ordinal))score+=26;
                    }
                    if(card.tech is World.ReservoirGardens or World.RelayCouriers or World.RoadStations)
                    {
                        bool active=card.tech switch
                        {
                            World.ReservoirGardens=>own.Exists(e=>e.Complete&&e.def.id==World.AztecChinampa&&!world.ChinampaIrrigated(e.position)),
                            World.RelayCouriers=>world.LandShipmentRelay(player)!=null,
                            _=>world.IncaRoads.Any(road=>road.Owner==player)
                        };
                        if(!active)continue;
                        score+=30;
                    }
                    score+=ShipmentStrategyBonus(card,own,enemies,supply,underAttack,rangedRaid,soldierCount,workers.Count)-(shipmentPrice.food+shipmentPrice.wood+shipmentPrice.coin)*.025f;
                    if((card.unit=="cannon"||card.unit=="organ_gun"||card.unit==World.FlamingArrow||card.unit=="flying_crow")&&p.age>=3)score+=40;
                    else if(!string.IsNullOrEmpty(card.unit)&&(world.Rules.Entity(card.unit).tags&Tags.Villager)!=0&&workers.Count<workerGoal)score+=20;
                    else if(!string.IsNullOrEmpty(card.unit)&&card.unit!=World.BankWagon&&!World.IsEdibleLivestock(card.unit)&&soldierCount<12)score+=15;
                    if(id is World.TexasSettlementCard or World.CaliforniaGoldRush)score+=120;
                    if(id==World.CaliforniaRanchos&&workers.Count<=12)score+=65;
                    if(id==World.CaliforniaBearFlagCard)
                    {
                        if(p.politicalPhase!=PoliticalPhase.CivilianRebuilt||workers.Count<18||p.resources.food-shipmentPrice.food<600)continue;
                        if(underAttack||trainArmy)score+=144;
                    }
                    if(id==World.CaliforniaHaciendas&&Find(own,World.MexicanHacienda)!=null)score+=22;
                    if(id==World.CaliforniaStatehoodCard&&workers.Count>=12 ||
                        id==World.TexasStatehoodCard&&!underAttack&&p.politicalPhase==PoliticalPhase.CivilianRebuilt)score+=48;
                    if(id==World.TexasFortCard&&workers.Count>=8)score+=65;
                    if(id==World.TexasBurnetCard&&Find(own,World.TexasInspiringFlag)!=null)score+=75;
                    if(id==World.TexasMarinesCard&&(Find(own,World.TexasMinuteman)!=null||Find(own,"dock")!=null))score+=80;
                    if(id==World.TexasAlamoCard&&underAttack)score+=90;
                    if(id==World.TexasGonzalesCard)score+=28*world.ShipmentCargoCount(player,card);
                    if(id==World.GulfOfMexico)
                    {
                        if(Find(own,"dock")!=null||Find(own,World.DockWagon)!=null)continue;
                        score+=55;
                    }
                    if(id==World.MichoacanFishermen)
                    {
                        if(world.MichoacanBoatCount(player)<=1&&Find(own,"dock")!=null)continue;
                        score+=45;
                    }
                    if(id==World.MichoacanCollege)score+=34;
                    if(id==World.TexasNavyCard)
                    {
                        if(Find(own,"dock")==null||!own.Exists(ship=>ship.Alive&&ship.def.id is "frigate" or World.TexasIronclad))continue;
                        score+=95;
                    }
                    if(World.IsIronclad(card.unit)&&combatEnemies.Exists(enemy=>enemy.def.waterborne&&enemy.def.damage>0))score+=75;
                    if(World.PairedFleetSteamer(id)!=null)
                    {
                        if(world.ShipmentPopulation(player,card)>room)continue;
                        score+=40;
                    }
                    if(id==World.MississippiSteamersCard)
                    {
                        if(!own.Exists(ship=>ship.Alive&&ship.def.id==World.AmericanSteamer))continue;
                        score+=70;
                    }
                    if(id==World.TexasFortifiedHaciendasCard&&workers.Count>=8&&underAttack)score+=65;
                    if(id==World.BankWagonCard)score+=Find(own,"bank")==null?85:64;
                    if(id==World.DutchBranchCharterCard&&own.FindAll(unit=>unit.def.id=="bank").Count>=world.CountingHouseLimit(player))score+=45;
                    if(card.tech=="bank_charter"&&world.CountingHouseLimit(player)>0)score+=15;
                    if(card.unit=="factory_wagon"&&p.age>=4&&(world.ClassicIndustryAvailable(player)||id==World.TexasRobberBaronsCard))
                    {
                        int industry=own.FindAll(e=>e.Alive&&(e.def.id=="factory"||e.def.id=="factory_wagon")).Count;
                        foreach(var pending in p.shipments)if(world.Rules.Card(pending.card)?.unit=="factory_wagon")industry++;
                        score+=underAttack?(industry==0?20:10):(industry==0?70:35);
                        if(supply.NeedsWood&&industry==0)score+=180;
                    }
                    if(supply.NeedsWood&&supply.HasReceiver&&card.crates.wood>0)score+=200+Math.Min(card.crates.wood,Math.Max(0,supply.ResourceNeed.wood-p.resources.wood))*.1f;
                    if(supply.NeedsWood&&supply.HasReceiver&&card.tech=="cargo_ledgers"&&!world.CanSelectTradeResources(player)&&
                        own.Exists(e=>e.Alive&&e.def.id=="trade_post"))score+=240;
                    if(saveForAge)
                    {
                        var need=progressReserve;
                        float useful=Math.Min(card.crates.food,Math.Max(0,need.food-p.resources.food))+Math.Min(card.crates.wood,Math.Max(0,need.wood-p.resources.wood))+Math.Min(card.crates.coin,Math.Max(0,need.coin-p.resources.coin));
                        score+=useful*.04f;
                        if(politicalReserve.food+politicalReserve.wood+politicalReserve.coin>0&&useful>0)score+=80;
                    }
                    if(score>best){best=score;chosen=card;}
                }
                if(chosen!=null)
                {
                    if(japanese&&p.shipments.Count==0)SetJapaneseShipmentDestination(p,own,army,economicThreats,chosen);
                    Send(new GameCommand{kind=CommandKind.Ship,item=chosen.id});
                }
            }
            var defenseReserve=workerReserve+bankReserve+specialReserve+civilizationResearchReserve+progressReserve+siegeReserve+hausaReserve+ethiopianReserve+waterReserve;
            if(indian&&!saveForAge&&!underAttack&&workers.Count>=10&&town?.Complete==true&&town.queue.Count==0&&
                world.ProductionReason(player,town,World.Brahmin)==""&&CanSpend(world.UnitCost(player,world.Rules.Entity(World.Brahmin)),defenseReserve))
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item=World.Brahmin});
            if(japanese&&!treaty&&!underAttack&&enemies.Count<3&&soldierCount>=8)
            {
                var buddha=own.Find(e=>e.def.id==World.GreatBuddha&&e.Complete);
                if(buddha!=null&&world.InformersReason(player,buddha)==""&&CanSpend(World.InformersCost,defenseReserve))
                    Send(new GameCommand{kind=CommandKind.Informers,actors=new[]{buddha.id}});
            }
            if(independenceBuilding!=null&&CanSpend(independenceReserve,defenseReserve)&&Build(own,workers,independenceBuilding.id))
                independenceReserve=new Cost();
            if(strategyDefense!=null)
                DevelopStrategyDefenses(own,workers,town,strategyDefense,strategyDefenseCost,defenseReserve+independenceReserve);
            if(harborDefense.definition!=null)
            {
                if(CanSpend(harborDefenseCost,defenseReserve+independenceReserve)&&
                    Build(own,workers,harborDefense.definition.id,plannedSites:harborDefense.sites))
                {
                    var defense=own.FindLast(site=>site.def==harborDefense.definition);
                    world.Emit("AIHarborDefense",player,defense.id,"Defending the harbor from shore",1,harborDefense.dock.id,defense.position);
                }
                else defenseReserve+=harborDefenseCost;
            }
            if(breach.line.Valid)
            {
                if(CanSpend(breach.line.Cost,defenseReserve+independenceReserve))
                    RebuildPalisade(breach.source,breach.line,town,workers,economicThreats);
                else defenseReserve+=breach.line.Cost;
            }
            if(landDefense.line.Valid)
            {
                if(CanSpend(landDefense.line.Cost,defenseReserve+independenceReserve))
                    BuildTownPalisade(town,landDefense.line,landDefense.outward,workers,economicThreats);
                else defenseReserve+=landDefense.line.Cost;
            }
            // This approved income startup remains eligible while age saving;
            // ordinary research below keeps its existing saving/defense gate.
            var ledgerPlan=continuity.Evaluate();
            var ledgerPost=own.Find(e=>e.Alive&&e.Complete&&e.def.id=="trade_post"&&e.queue.Count==0);
            var ledgerTech=world.Rules.Tech("cargo_ledgers");
            if(ledgerPlan.LedgerBootstrap&&ledgerPost!=null&&world.ProductionReason(player,ledgerPost,ledgerTech.id,true)==""&&
                CanSpend(ledgerTech.cost,new Cost(),ledgerTech.id))
                Send(new GameCommand{kind=CommandKind.Research,actors=new[]{ledgerPost.id},item=ledgerTech.id});
            if(commerce)FundLeagueSurplus(Find(own,"market"),workerReserve+progressReserve+bankReserve+waterReserve);
            if(!underAttack&&world.HasRevolutionStatehood(player))
                CommissionCaliforniaUtilityWagon(own,combatEnemies,defenseReserve+independenceReserve);
            string focusedProducer=trainingBias switch
            {
                AllyTrainingFocus.Infantry=>infantryBuilding,
                AllyTrainingFocus.Cavalry=>chinese?infantryBuilding:cavalryBuilding,
                AllyTrainingFocus.Artillery=>artilleryBuilding,
                _ when world.ExpeditionRushActive&&soldierCount==0&&!underAttack=>infantryBuilding,
                _=>null
            };
            int Priority(EntityState e)=>e.def.id==focusedProducer?-1:
                rangedRaid&&e.def.id==cavalryBuilding||chinese&&e.def.id==infantryBuilding?0:
                e.def.id==artilleryBuilding&&(!indian||p.age>=3)?1:2;
            own.Sort((a,b)=>Priority(a).CompareTo(Priority(b)));
            foreach(var producer in own)
            {
                if(!producer.Complete||producer.queue.Count>0||waterEconomy.IsAssignedToAllyNavalAttack(producer.id))continue;
                if(World.IsTrainingTransport(producer.def.id)&&(producer.occupants.Count>0||waterEconomy.UsesTransportHull(producer.id)||
                    combatEnemies.Exists(enemy=>enemy.def.damage>0&&world.CanAttackTarget(enemy,producer)&&world.EdgeDistance(producer,enemy)<=world.RangedRange(enemy,producer)+2)))
                    continue;
                if(producer.def.id=="dock"&&world.HasTexasNavy(player))
                {
                    string tech=Find(own,World.TexasIronclad)!=null&&world.ProductionReason(player,producer,World.TexasImperialIronclads,true)==""?
                        World.TexasImperialIronclads:Find(own,"frigate")!=null&&world.ProductionReason(player,producer,World.TexasImperialFrigates,true)==""?
                        World.TexasImperialFrigates:null;
                    if(tech!=null&&Send(new GameCommand{kind=CommandKind.Research,actors=new[]{producer.id},item=tech}).accepted)continue;
                }
                if(producer.def.id==World.NativeEmbassy&&trainArmy&&!saveForAge&&!underAttack)
                {
                    var arms=world.Rules.Tech(World.EmbassyArmsTrade);
                    if(arms!=null&&world.ProductionReason(player,producer,arms.id,true)==""&&
                        CanSpend(arms.cost,defenseReserve+independenceReserve+progressReserve+siegeReserve+waterReserve)&&
                        Send(new GameCommand{kind=CommandKind.Research,actors=new[]{producer.id},item=arms.id}).accepted)continue;
                }
                bool artillery=producer.def.id==artilleryBuilding;
                if(hausa&&producer.def.id==World.HausaPalace&&trainArmy&&TryRecruitHausaPalace(producer,enemies,underAttack,trainingBias))
                    continue;
                if(ethiopian&&producer.def.id==World.EthiopianPalace&&trainArmy&&
                    TryRecruitEthiopianPalace(producer,enemies,underAttack&&soldierCount<8,trainingBias))continue;
                if(ethiopian&&producer.def.id==World.MountainMonastery&&
                    DevelopEthiopianMonastery(producer,workingMine,soldierCount,defenseReserve,underAttack))continue;
                if(hausa&&producer.def.id=="town"&&workers.Count>=16&&!underAttack&&!saveForAge&&
                    TryTrainKingdomBuilder(producer,own))continue;
                if(hausa&&producer.def.id=="town"&&!underAttack&&!saveForAge)
                {
                    if(TryTrainHausaBuilder(producer,own))continue;
                    if(world.ProductionReason(player,producer,World.HausaArsenalWagon)==""&&
                        Send(new GameCommand{kind=CommandKind.Train,actors=new[]{producer.id},item=World.HausaArsenalWagon}).accepted)continue;
                    if(workers.Count>=12&&world.ProductionReason(player,producer,World.MoroccanMosqueWagon)==""&&
                        Send(new GameCommand{kind=CommandKind.Train,actors=new[]{producer.id},item=World.MoroccanMosqueWagon}).accepted)continue;
                }
                if(hausa&&!underAttack&&!saveForAge&&RecruitBerberEconomy(producer,workers.Count,
                    workerReserve+defenseReserve+progressReserve+siegeReserve+waterReserve))continue;
                if((hausa||ethiopian)&&!underAttack&&ResearchAllianceUpgrade(producer,workers.Count))continue;
                if(russian&&producer.def.id==World.Blockhouse&&p.age>=3&&!saveForAge&&soldierCount>=8&&
                    TryResearchRussianBlockhouse(producer,defenseReserve+independenceReserve))continue;
                if(producer.def.id=="barracks"&&world.HasSpanishPapalGuard(player)&&(!underAttack||soldierCount>=8)&&
                    TryResearchSpanishGuard(producer,defenseReserve+independenceReserve))continue;
                if(chinese&&(artillery||producer.def.id==infantryBuilding)&&trainArmy&&(!saveForAge||underAttack))
                {
                    var reserve=workerReserve+bankReserve+specialReserve+civilizationResearchReserve+progressReserve+independenceReserve+waterReserve;
                    var banner=BestChineseBanner(producer,enemies,reserve,requireReady:true,focus:trainingBias);
                    if(banner!=null&&Send(new GameCommand{kind=CommandKind.Train,actors=new[]{producer.id},item=banner.id}).accepted)
                    {rotation++;continue;}
                }
                var choices=new List<EntityDef>();foreach(var d in world.Rules.entities)
                    if(d.kind==EntityKind.Unit&&!d.civilian&&!d.scout&&!d.healer&&!d.waterborne&&(d.tags&Tags.Villager)==0&&
                        world.EntityAvailable(player,d)&&world.MinimumTrainingAge(player,d,producer.def.id)<=p.age&&
                        world.InfluenceCost(player,d.id)==0)choices.Add(d);
                if(artillery&&indian&&planSiege)choices.Sort((a,b)=>(a.id==siegeUnit?0:1).CompareTo(b.id==siegeUnit?0:1));
                else if(artillery&&!indian&&!portuguese&&!japanese)
                {
                    string preferred=p.civilization is World.Aztec or World.Haudenosaunee or World.Inca?siegeUnit:"cannon";
                    choices.Sort((a,b)=>(a.id==preferred?0:1).CompareTo(b.id==preferred?0:1));
                }
                else choices.Sort((a,b)=>ArmyTrainingScore(b,enemies,trainingBias).CompareTo(ArmyTrainingScore(a,enemies,trainingBias)));
                if(trainArmy&&p.age>=2&&(!saveForAge||underAttack))for(int i=0;i<choices.Count;i++)
                {
                    var d=choices[i];
                    int minimum=world.TrainingBatchSize(player,d.id);
                    if(world.ProductionReason(player,producer,d.id,count:minimum)!="")continue;
                    bool reinforceRunners=incaGunRaid&&d.id==World.IncaRavineRunner;
                    int intendedBatch=reinforceRunners?3:japanese&&p.technologies.Contains(World.BushidoPrinciples)?4:p.age>=3?2:1;
                    if(!reinforceRunners&&MatchesTrainingFocus(d,trainingBias))intendedBatch++;
                    int batch=Math.Max(minimum,Math.Min(world.TrainingBatchLimit(player,d),intendedBatch));bool queued=false;
                    for(int n=batch;n>=minimum;n--)
                    {
                        var cost=world.UnitCost(player,d)*n;
                        bool urgentCounter=reinforceRunners||underAttack&&rangedRaid&&soldierCount<6&&producer.def.id==cavalryBuilding;
                        var protectedSiege=artillery&&(!indian||d.id==siegeUnit)?new Cost():siegeReserve;
                        if(!CanSpend(cost,workerReserve+bankReserve+specialReserve+civilizationResearchReserve+progressReserve+hausaReserve+ethiopianReserve+waterReserve+
                            protectedSiege+independenceReserve,urgentDefense:urgentCounter))continue;
                        if(producer.def.id==World.Atakebune&&!world.FindSpawnPositions(producer,n,d,out _))continue;
                        var result=Send(new GameCommand{kind=CommandKind.Train,actors=new[]{producer.id},item=d.id,count=n});
                        if(result.accepted){rotation++;queued=true;break;}
                    }
                    if(queued)break;
                }
                if(producer.queue.Count>0||saveForAge||underAttack&&soldierCount<6||medicalPriority&&producer.def.id=="mosque")continue;
                foreach(var t in world.Rules.techs)
                {
                    if(World.IsCivicOrder(t.id)||World.DevelopmentResearch(t.id)||t.healing>0||t.healerTrainSpeed>0||world.InfluenceCost(t.id)>0)continue; // Support budgets fund their own research.
                    if(t.id==World.IncaTerraceFestival&&(workers.Count<12||underAttack))continue;
                    if(world.ProductionReason(player,producer,t.id,true)!="")continue;
                    // Unit upgrades need a meaningful existing force; economy can invest sooner.
                    if(t.units!=null&&t.units.Length>0&&!World.IsPalaceResearch(t.id))
                    {
                        int units=t.id==World.PalisadeMasonry?own.FindAll(e=>e.Alive&&World.IsPalisade(e.def.id)).Count:
                            world.UnitCountIncludingProduction(player,t.units[0]);
                        if(t.units[0]=="longbow")units+=world.UnitCountIncludingProduction(player,World.BritishRanger);
                        int threshold=p.civilization==World.Italian&&workers.Count<30&&world.AttractsApprentice(player,t)?2:4;
                        if(units<threshold)continue;
                    }
                    var techReserve=defenseReserve+independenceReserve;
                    if(t.id=="cargo_ledgers"&&continuity.Evaluate().LedgerBootstrap)techReserve=new Cost();
                    if(!CanSpend(world.ResearchCost(t,player),techReserve,t.id))continue;
                    Send(new GameCommand{kind=CommandKind.Research,actors=new[]{producer.id},item=t.id});break;
                }
            }
            // Optional investment follows military production and preserves
            // the same economic, political and siege commitments.
            var supportReserve=defenseReserve+independenceReserve;
            if(!saveForAge&&!underAttack&&town?.Complete==true)
            {
                var explorer=world.DownedExplorer(player);
                if(explorer!=null&&world.Time>=explorer.explorerRecoverAt+24&&
                    CanSpend(World.ExplorerRansomCost,supportReserve)&&world.ExplorerRansomReason(player,town,explorer)=="")
                    Send(new GameCommand{kind=CommandKind.RansomExplorer,actors=new[]{town.id},target=explorer.id});
            }
            if(p.civilization==World.Inca)
            {
                ReviewIncaAssembly(own,workers,economicThreats,supportReserve,!saveForAge&&!underAttack,soldierCount);
                if(!underAttack)ReviewIncaConversion(own,combatEnemies);
                ReviewIncaTerraces(own,workers,supportReserve,!saveForAge&&!underAttack&&!advancing&&soldierCount>=6);
                ReviewIncaFortifications(own,workers,army,combatEnemies,economicThreats,supportReserve,!saveForAge&&!advancing);
            }
            if(p.civilization==World.Lakota)
                ReviewLakotaPlaza(own,workers,economicThreats,supportReserve,p.age>=2&&!saveForAge&&!underAttack&&!advancing);
            if(german&&!saveForAge&&!underAttack&&p.age>=3)
                DevelopGermanWagons(own,workers,supportReserve);
            if(!underAttack&&!advancing&&world.HasPortugueseRoadCharter(player)&&
                world.TradeMonopolyPosts(player)>=world.TradeMonopolyRequiredPosts)
                DevelopTradeRoute(own,workers,economicThreats,supportReserve,monopoly);
            else if(!saveForAge&&!underAttack&&!advancing&&workers.Count>=16&&soldierCount>=6)
            {
                bool tacticalPost=!monopoly&&InvestInTacticalAlliance(own,workers,economicThreats,supportReserve);
                if(!tacticalPost)DevelopTradeRoute(own,workers,economicThreats,supportReserve,monopoly);
            }
            bool investMedical=!saveForAge&&!underAttack;
            if(investMedical&&medicalSupport.NeedsBuilding(own,workers.Count,soldierCount))
            {
                var medicalBuilding=world.Rules.Entity(medicalSupport.Building);
                if(medicalBuilding!=null&&CanSpend(world.EntityCost(player,medicalBuilding),supportReserve))Build(own,workers,medicalBuilding.id);
            }
            medicalSupport.TryInvest(own,workers.Count,soldierCount,supportReserve,investMedical);
            if(!saveForAge&&!underAttack&&workers.Count>=12&&world.HasSpanishReconquista(player)&&
                (world.ReconquistaCargo(player)>=2||enemies.Exists(unit=>(unit.def.tags&Tags.Cavalry)!=0)))
            {
                var mission=Find(own,World.SpanishRecruitmentMission);
                var rider=world.Rules.Entity(World.SpanishConquistador);
                if(world.UnitCountIncludingProduction(player,rider.id)<4)
                {
                    if(mission==null)
                    {
                        var definition=world.Rules.Entity(World.SpanishRecruitmentMission);
                        if(CanSpend(world.EntityCost(player,definition),supportReserve))Build(own,workers,definition.id);
                    }
                    else if(mission.Complete&&mission.queue.Count==0&&CanSpend(world.UnitCost(player,rider),supportReserve)&&
                        world.ProductionReason(player,mission,rider.id,count:1)=="")
                        Send(new GameCommand{kind=CommandKind.Train,actors=new[]{mission.id},item=rider.id,count=1});
                }
            }
            var supportingMarch=!hostilitiesPaused&&!underAttack&&armyPlan.Phase==AiArmyPhase072.March&&world.HasSpanishUnction(player)
                ?armyPlan.WaveMembers:null;
            medicalSupport.ReviewSupport(own,army,economicThreats,home,supportingMarch);
            if(hausa)ReviewHausaGriots(own,combatEnemies,economicThreats,soldierCount,supportReserve,investMedical);
            // Support scouting spends only after military queues and research,
            // so an Envoy cannot consume the first available skirmisher budget.
            ReviewScouts075(own,workers,economicThreats,progressReserve+workerReserve+bankReserve+specialReserve+civilizationResearchReserve+siegeReserve,!saveForAge&&!underAttack&&workers.Count>=12);
            foreach(var unit in army)
                if((unit.def.tags&Tags.Explorer)!=0&&!LeadLakotaArmy(unit)&&!LeadIncaArmy(unit,enemies))Explore(unit);
            if(p.civilization==World.Spanish&&!underAttack&&armyPlan.Phase!=AiArmyPhase072.March)
                SupportSpanishPathfinder(own,workers.Count,supportReserve,!saveForAge&&!advancing);
            // Memory remains observations at their original position; the army
            // planner owns cohorts, defense, rally and transport-compatible dispatch.
            Vector2 destination=enemyStart;float nearest=float.MaxValue;int removeId=0;bool knownTarget=false;
            foreach(var pair in memory)
            {
                bool empty=world.Fog.At(player,pair.Value)==VisibilityState.Visible&&enemies.Find(x=>x.id==pair.Key)==null;
                if(empty){removeId=pair.Key;continue;}
                float distance=(pair.Value-home).sqrMagnitude;
                if(distance<nearest){nearest=distance;destination=pair.Value;knownTarget=true;}
            }
            if(removeId!=0)ForgetMemory(removeId);
            if(!world.CeasefireActive)
                armyPlan.Review(own,army,combatEnemies,destination,knownTarget,search,waterEconomy,revolution,civilizationEconomy,medicalSupport);
            else armyPlan.FinishAllyTactic("Ally support ended with the ceasefire");
        }
        private void ProtectRegent(EntityState regent,List<EntityState> visibleThreats)
        {
            var armed=new List<(EntityState enemy,float reach)>();
            foreach(var enemy in visibleThreats)
                if(enemy.Complete&&world.CanAttackTarget(enemy,regent))
                    armed.Add((enemy,AiArmyPlan072.RegentThreatReach(world,regent,enemy)));
            float Clearance(Vector2 point)
            {
                float result=float.PositiveInfinity;
                foreach(var threat in armed)
                {
                    var enemy=threat.enemy;
                    float edge=enemy.def.kind==EntityKind.Building?world.BuildingFootprintDistance(enemy.def,enemy.position,point):
                        Vector2.Distance(enemy.position,point)-enemy.def.radius;
                    result=Mathf.Min(result,edge-regent.def.radius-threat.reach);
                }
                return result;
            }
            float current=Clearance(regent.position);
            var order=regent.orders.Count>0?regent.orders.Peek():null;
            if(current>=0)
            {
                if(order==null&&!regent.hold)
                    Send(new GameCommand{kind=CommandKind.Order,actors=new[]{regent.id},order=OrderKind.Hold});
                return;
            }
            var navigation=world.Navigation;
            if(order?.kind==OrderKind.Move&&Clearance(order.point)>=0&&
                Clearance((regent.position+order.point)*.5f)>=current&&
                navigation.ClearLine(regent.position,order.point,regent.def.radius))return;
            float spacing=Mathf.Max(1.8f,regent.def.radius*4+.3f);
            Vector2 best=regent.position;float score=current;
            for(int ring=1;ring<=3;ring++)for(int direction=0;direction<8;direction++)
            {
                float angle=direction*Mathf.PI/4;
                Vector2 point=regent.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*ring*8;
                float candidate=Mathf.Min(8,Clearance(point))-ring;
                if(candidate<=score||!navigation.IsWalkable(point,spacing*.38f)||
                    !navigation.ClearLine(regent.position,point,regent.def.radius)||
                    Clearance((regent.position+point)*.5f)<current)continue;
                score=candidate;best=point;
            }
            if(best!=regent.position&&(order?.kind!=OrderKind.Move||(order.point-best).sqrMagnitude>1))
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{regent.id},order=OrderKind.Move,point=best});
        }
        private void UseNeutralSettlement(List<EntityState> own,Cost reserve)
        {
            var embassy=own.Find(entity=>entity.def.id==World.NativeEmbassy&&entity.Alive&&entity.Complete);
            var leader=world.Players[player];
            bool CanFundService(Cost ordinary,bool recruitment=false)
            {
                int influence=world.SettlementInfluenceCost(player,ordinary,recruitment);
                int palaceReserve=leader.age>=4?200:90;
                return influence>0?leader.influence>=influence+palaceReserve:CanSpend(ordinary,reserve);
            }
            foreach(var state in world.NeutralAllies)
            {
                var site=world.Get(state.site);
                if(!world.IsVisible(player,site)&&!(embassy!=null&&world.ActiveEmbassyTreaty(player,state)))continue;
                var definition=world.NeutralDefinition(state.id);
                if(world.NeutralCommandReason(player,state.site,CommandKind.NeutralAlliance)==""&&CanSpend(definition.allianceCost,reserve))
                {Send(new GameCommand{kind=CommandKind.NeutralAlliance,target=state.site});return;}
                if(state.owner!=player)continue;
                var units=World.NeutralOptions(definition,CommandKind.NeutralRecruit);
                var techs=World.NeutralOptions(definition,CommandKind.NeutralResearch);
                int total=0;var counts=new Dictionary<string,int>();
                foreach(string id in units)
                {
                    int count=own.FindAll(e=>e.Alive&&e.owner==player&&e.def.id==id).Count;
                    counts[id]=count;total+=count;
                }
                // Research only for allied units already fielded: two matching
                // troops make both distinct service branches worth investing in.
                foreach(string id in techs)
                {
                    var tech=world.Rules.Tech(id);if(tech==null)continue;
                    int beneficiaries=own.FindAll(e=>e.Alive&&e.owner==player&&counts.ContainsKey(e.def.id)&&
                        (tech.units==null||tech.units.Length==0||Array.IndexOf(tech.units,e.def.id)>=0)&&
                        (tech.tags==Tags.None||(tech.tags&e.def.tags)!=0)).Count;
                    if(beneficiaries>=2&&world.NeutralCommandReason(player,state.site,CommandKind.NeutralResearch,id)==""&&CanFundService(tech.cost))
                    {Send(new GameCommand{kind=CommandKind.NeutralResearch,target=state.site,item=id});return;}
                }
                if(total>=5)continue;
                // Prefer the least numerous available ally so new options are
                // actually used; equal counts retain the declared option order.
                string choice=null;int fewest=int.MaxValue,receiver=0;
                foreach(string id in units)
                {
                    var unit=world.Rules.Entity(id);if(unit==null||counts[id]>=fewest||!CanFundService(world.UnitCost(player,unit),recruitment:true))continue;
                    int destination=embassy?.id??0;
                    if(destination!=0&&world.NeutralCommandReason(player,state.site,CommandKind.NeutralRecruit,id,destination)!="")destination=0;
                    if(destination==0&&world.NeutralCommandReason(player,state.site,CommandKind.NeutralRecruit,id)!="")continue;
                    choice=id;fewest=counts[id];receiver=destination;
                }
                if(choice!=null)
                {
                    Send(new GameCommand{kind=CommandKind.NeutralRecruit,target=state.site,item=choice,
                        actors=receiver==0?Array.Empty<int>():new[]{receiver}});
                    return;
                }
            }
        }
        private void ForgetMemory(int id)
        {
            if(memory.Remove(id))CompactMemory();
        }
        private void CompactMemory()
        {
            // A checkpoint retains entries, not Dictionary's deleted slots.
            // Compact after removal so later sightings append in the same order
            // in both the live controller and a controller restored from JSON.
            var retained=new List<KeyValuePair<int,Vector2>>(memory);memory.Clear();
            foreach(var item in retained)memory.Add(item.Key,item.Value);
        }
        private bool DevelopPortugueseSettlement(List<EntityState> own,List<EntityState> visibleEnemies)
        {
            var wagon=own.Find(e=>e.Alive&&e.Complete&&e.def.id==World.CoveredWagon&&e.garrisonedIn==0&&
                (e.orders.Count==0||e.orders.Peek().kind==OrderKind.DeployTown));
            if(wagon==null)return false;
            if(wagon.orders.Count>0)
            {
                if(AiResourceContinuity072.SegmentSafe(world,player,wagon.position,wagon.orders.Peek().point,visibleEnemies))return true;
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{wagon.id},order=OrderKind.Stop});
            }
            // A separate site extends useful shelter without moving a slow
            // wagon to another land region or through an observed attack.
            var towns=own.FindAll(e=>e.Alive&&e.def.id=="town");
            int region=world.Layout.LandRegion(wagon.position);
            for(int ring=0;ring<4;ring++)for(int n=0;n<20;n++)
            {
                float angle=(n+buildSerial)*Mathf.PI*2/20;
                Vector2 point=wagon.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(9+ring*5);
                point=new Vector2(Mathf.Round(point.x),Mathf.Round(point.y));
                if(towns.Exists(e=>(e.position-point).sqrMagnitude<14*14)||
                    world.Fog.At(player,point)!=VisibilityState.Visible||world.Layout.LandRegion(point)!=region||
                    !AiResourceContinuity072.SegmentSafe(world,player,wagon.position,point,visibleEnemies)||
                    world.CoveredWagonDeploymentReason(player,point,wagon.id)!="")continue;
                if(!Send(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item="town",point=point}).accepted)continue;
                buildSerial+=3;
                return true;
            }
            return false;
        }

        private void RecruitExtraTownWorkers(List<EntityState> own,EntityState mainTown,EntityDef worker,int goal)
        {
            int remaining=goal-world.WorkerCountIncludingProduction(player);
            int batch=world.TrainingBatchSize(player,worker.id);
            var cost=world.UnitCost(player,worker)*batch;
            foreach(var town in own)
            {
                if(remaining<=0)return;
                if(town==mainTown||town.def.id!="town"||town.queue.Count>0||world.ProductionReason(player,town,worker.id,count:batch)!="")continue;
                if(!CanSpend(cost,new Cost()))return;
                if(Send(new GameCommand{kind=CommandKind.Train,actors=new[]{town.id},item=worker.id,count=batch}).accepted)remaining-=batch;
            }
        }

        private void DevelopIndustry(List<EntityState> own,List<EntityState> visibleEnemies)
        {
            if(!world.ClassicIndustryAvailable(player)||world.Players[player].age<4)return;
            foreach(var wagon in own)
            {
                if(!wagon.Alive||wagon.def.id!="factory_wagon"||wagon.garrisonedIn!=0||wagon.orders.Count>0)continue;
                bool built=false;
                // Search current vision around the home, then the delivered wagon;
                // CanBuild still owns terrain, foundations, limits and fog authority.
                for(int center=0;center<2&&!built;center++)for(int ring=0;ring<5&&!built;ring++)for(int n=0;n<20;n++)
                {
                    float angle=(n+buildSerial)*Mathf.PI*2/20;
                    Vector2 point=(center==0?home:wagon.position)+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(10+ring*5);
                    point=new Vector2(Mathf.Round(point.x),Mathf.Round(point.y));
                    if(!AiResourceContinuity072.Safe(world,player,point,visibleEnemies))continue;
                    if(world.CanBuild(player,"factory",point)!=""||world.IndustrialDeploymentReason(player,point,wagon.id)!="")continue;
                    if(!Send(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item="factory",point=point}).accepted)continue;
                    buildSerial+=3;built=true;break;
                }
            }
        }
        private EntityDef SpecialMilitaryConstructionTarget(List<EntityState> own,int workers,int soldiers)
        {
            if(world.HasTexasFortDrill(player)&&workers>=8&&Find(own,World.IndependenceFort)==null)
                return world.Rules.Entity(World.IndependenceFort);
            if(!world.IndependenceActive||!world.ClassicIndustryAvailable(player))return null;
            int age=world.Players[player].age;
            if(age>=4&&!Unfinished(own,"factory"))
            {
                int factories=own.FindAll(e=>e.Alive&&e.def.id=="factory").Count;
                int desired=workers>=34&&soldiers>=12?World.FactoryLimit:1;
                if(factories<desired)return world.Rules.Entity("factory");
            }
            return age>=3&&Find(own,World.IndependenceFort)==null?world.Rules.Entity(World.IndependenceFort):null;
        }
        private void ChooseFactoryProduction(List<EntityState> own,List<EntityState> army,Cost target,float dt)
        {
            if(!world.ClassicIndustryAvailable(player)||world.Players[player].age<4)return;
            var artillery=world.FactoryArtilleryDefinition(player);
            var factories=own.FindAll(e=>e.def.id=="factory"&&e.Complete&&e.garrisonedIn==0);
            factories.Sort((a,b)=>a.id.CompareTo(b.id));if(factories.Count==0)return;
            var p=world.Players[player];var resources=p.resources;
            string resource="food";float deficit=target.food-resources.food;
            if(target.wood-resources.wood>deficit){resource="wood";deficit=target.wood-resources.wood;}
            if(target.coin-resources.coin>deficit)resource="coin";
            // Housing must not wait behind food or the next age's savings while a ready gun holds its progress.
            if(continuity.Evaluate().NeedsWood)resource="wood";
            if(artillery!=null&&p.populationCap-p.usedPopulation-p.reservedPopulation<world.PopulationCost(player,artillery)&&p.populationCap<world.Rules.populationLimit&&
                resources.wood<world.EntityCost(player,world.HousingDefinition(player)).wood)resource="wood";
            int guards=army.FindAll(e=>e.Complete&&e.garrisonedIn==0&&!e.def.civilian&&(e.def.tags&(Tags.Explorer|Tags.Artillery))==0).Count;
            int guns=artillery==null?0:own.FindAll(e=>e.def.id==artillery.id).Count;
            Vector2 rally=artillery==null?Vector2.zero:world.Navigation.NearestWalkable(armyPlan.RallyPoint,artillery.radius);
            for(int i=0;i<factories.Count;i++)
            {
                var factory=factories[i];if(factory.queue.Count>0)continue;
                string wanted=artillery!=null&&i>0&&guards>=6&&guns<2?"artillery":resource;
                if(factory.factoryMode=="artillery"&&wanted!="artillery"&&factory.factoryElapsed>0)
                {
                    bool justProduced=false;
                    // A gun can already have started its next cycle before this scheduled review.
                    // Only a real output since the preceding review releases that commitment.
                    float since=world.Time-Mathf.Max(Difficulty.DecisionSeconds,dt)-MatchSimulation.StepSeconds-.001f;
                    for(int n=world.Events.Count-1;n>=0&&world.Events[n].time>=since;n--)
                        if(world.Events[n].kind=="FactoryArtilleryProduced"&&world.Events[n].entity==factory.id){justProduced=true;break;}
                    if(!justProduced)continue;
                }
                if(factory.factoryMode!=wanted)Send(new GameCommand{kind=CommandKind.FactoryMode,actors=new[]{factory.id},item=wanted});
                if(wanted=="artillery"&&(factory.rallyTarget!=0||(factory.rally-rally).sqrMagnitude>.01f))
                    Send(new GameCommand{kind=CommandKind.Rally,actors=new[]{factory.id},point=rally});
            }
        }
        private void SurveyPortugueseApproach()
        {
            var explorer=world.Entities.Find(e=>world.SpyglassReason(player,e)=="");
            if(explorer==null)return;
            var navigation=world.Navigation;
            int region=world.Layout.LandRegion(explorer.position);
            if(region==0)return;
            Vector2 selected=Vector2.zero;float best=float.PositiveInfinity;

            void Consider(Vector2 point)
            {
                float distance=(point-explorer.position).sqrMagnitude;
                if(distance>=best||(point-home).sqrMagnitude<24*24||world.Fog.At(player,point)==VisibilityState.Visible||
                    world.SpyglassTargetReason(player,explorer,point)!="")return;
                var approach=navigation.NearestWalkable(point,explorer.def.radius);
                if((approach-point).sqrMagnitude>36||world.Layout.LandRegion(approach)!=region)return;
                if(!navigation.ClearLine(explorer.position,approach,explorer.def.radius))
                {
                    var path=navigation.FindPath(explorer.position,approach,explorer.def.radius);
                    if(path.Count==0||(path[path.Count-1]-approach).sqrMagnitude>.0001f)return;
                }
                selected=point;best=distance;
            }

            // Survey public route sites first. A previously seen enemy position
            // is the fallback; no current hidden position enters the decision.
            foreach(var socket in world.TradeSockets)
            {
                var site=world.Get(socket.entity);
                if(site!=null&&world.Fog.At(player,site.position)==VisibilityState.Unexplored)
                    Consider(site.position);
            }
            if(float.IsPositiveInfinity(best))
                foreach(var sighting in memory)Consider(sighting.Value);
            if(!float.IsPositiveInfinity(best))
                Send(new GameCommand{kind=CommandKind.Spyglass,actors=new[]{explorer.id},point=selected});
        }

        private void Explore(EntityState unit,bool localOnly=false)
        {
            if(unit.orders.Count>0&&unit.orders.Peek().kind!=OrderKind.Move)return;
            TreasureState chosen=null;float nearest=float.MaxValue;
            foreach(var state in world.Treasures)
            {
                var treasure=world.Get(state.entity);if(!world.IsVisible(player,treasure))continue;
                if(world.Layout.RequiresTransport&&world.Layout.LandRegion(unit.position)!=world.Layout.LandRegion(treasure.position))continue;
                if(localOnly&&(treasure.position-home).sqrMagnitude>34*34)continue;
                bool guarded=state.guards.Exists(id=>world.IsVisible(player,world.Get(id)));
                if(guarded&&unit.hp<world.MaxHp(unit)*(localOnly ? .52f : .35f))continue;
                float d=(treasure.position-unit.position).sqrMagnitude;
                var find=world.TreasureFind(player,state);
                if(find==ExpeditionFind.Rescue)d*=.48f;
                else if(find!=ExpeditionFind.None&&find!=ExpeditionFind.Provisions)d*=.70f;
                if(guarded)d+=unit.hp<world.MaxHp(unit)*.7f?100:25;
                if(d<nearest){nearest=d;chosen=state;}
            }
            if(chosen!=null)
            {
                var treasure=world.Get(chosen.entity);var guard=chosen.guards.ConvertAll(world.Get).Find(e=>world.IsVisible(player,e)&&(!world.Layout.RequiresTransport||world.Layout.LandRegion(unit.position)==world.Layout.LandRegion(e.position)));
                if(guard!=null){Send(new GameCommand{kind=CommandKind.Order,actors=new[]{unit.id},order=OrderKind.Attack,target=guard.id});return;}
                if(world.TreasureReason(player,treasure)==""){Send(new GameCommand{kind=CommandKind.Order,actors=new[]{unit.id},order=OrderKind.Claim,target=treasure.id});return;}
            }
            if(localOnly)
            {
                if((unit.position-home).sqrMagnitude>16*16)ReturnWardenHome(unit);
                return;
            }
            if(unit.orders.Count==0){Vector2 point=(unit.position-enemyStart).sqrMagnitude>200?enemyStart:new Vector2(64,64);point=waterEconomy.LandArmyDestination(unit,point);Send(new GameCommand{kind=CommandKind.Order,actors=new[]{unit.id},order=OrderKind.Move,point=point});}
        }
        private void DevelopGermanWagons(List<EntityState> own,List<EntityState> workers,Cost reserve)
        {
            const string farmers="german_germantown_farmers";
            bool unlocked=world.Players[player].technologies.Contains(farmers);
            if(!unlocked&&!world.IndependenceActive)return;
            var wagon=world.Rules.Entity(World.SettlerWagon);
            if(wagon==null||workers.Count>=Math.Min(44,world.WorkerLimit(player))||
                world.UnitCountIncludingProduction(player,wagon.id)>=8)return;
            var farm=Find(own,"farm");
            if(farm==null)
            {
                var definition=world.Rules.Entity("farm");
                if(CanSpend(world.EntityCost(player,definition),reserve))Build(own,workers,definition.id);
                return;
            }
            if(!farm.Complete||farm.queue.Count>0)return;
            if(!unlocked)
            {
                var technology=world.Rules.Tech(farmers);
                if(world.ProductionReason(player,farm,farmers,true)==""&&CanSpend(world.ResearchCost(technology,player),reserve))
                    Send(new GameCommand{kind=CommandKind.Research,actors=new[]{farm.id},item=farmers});
            }
            else if(world.ProductionReason(player,farm,wagon.id)==""&&CanSpend(world.UnitCost(player,wagon),reserve))
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{farm.id},item=wagon.id});
        }
        private void SupportSpanishPathfinder(List<EntityState> own,int workers,Cost reserve,bool recruit)
        {
            var explorer=own.Find(unit=>unit.def.id=="explorer"&&unit.garrisonedIn==0);
            if(explorer==null)return;
            var order=explorer.orders.Count>0?explorer.orders.Peek():null;
            var guard=order?.kind==OrderKind.Attack?world.Get(order.target):null;
            bool guarding=World.Guardian(guard)&&world.IsVisible(player,guard);
            var dog=world.Rules.Entity(World.WarDog);
            int dogs=world.UnitCountIncludingProduction(player,World.WarDog);
            if(recruit&&workers>=6&&dogs<(guarding&&workers>=12?2:1)&&explorer.queue.Count==0&&
                world.ProductionReason(player,explorer,World.WarDog)==""&&CanSpend(world.UnitCost(player,dog),reserve))
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{explorer.id},item=World.WarDog});
            if(!guarding)return;
            foreach(var escort in own)
                if(escort.def.id==World.WarDog&&escort.garrisonedIn==0&&
                    (escort.orders.Count==0||escort.orders.Peek().kind==OrderKind.Move)&&
                    (escort.position-guard.position).sqrMagnitude<35*35)
                    Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Attack,actors=new[]{escort.id},target=guard.id});
        }
        private bool LeadIncaArmy(EntityState warden,List<EntityState> enemies)
        {
            if(warden.def.id!=World.IncaRunner)return false;
            if(warden.hp<world.MaxHp(warden)*.48f&&(warden.position-home).sqrMagnitude>11*11)
            {
                ReturnWardenHome(warden);
                return true;
            }
            if(world.RidgeJavelinReason(player,warden)=="")
            {
                EntityState aim=null;
                int bestCount=1;
                foreach(var candidate in enemies)
                {
                    if(world.RidgeJavelinTargetReason(player,warden,candidate)!="")continue;
                    int count=0;
                    foreach(var near in enemies)
                        if((near.position-candidate.position).sqrMagnitude<2.2f*2.2f&&near.Military&&
                            !near.def.waterborne&&(near.def.tags&Tags.Explorer)==0&&near.garrisonedIn==0)count++;
                    if(count>bestCount){bestCount=count;aim=candidate;}
                }
                if(aim!=null&&Send(new GameCommand{kind=CommandKind.RidgeJavelin,actors=new[]{warden.id},target=aim.id}).accepted)
                    return true;
            }
            if(world.Players[player].age>=2&&FollowCommandCompany(warden))return true;
            Explore(warden,true);
            return true;
        }

        private void ReturnWardenHome(EntityState warden)
        {
            Vector2 destination=world.Navigation.NearestWalkable(waterEconomy.LandArmyDestination(warden,home),warden.def.radius);
            if(warden.orders.Count==1&&warden.orders.Peek().kind==OrderKind.Move&&
                (warden.orders.Peek().point-destination).sqrMagnitude<1)return;
            Send(new GameCommand{kind=CommandKind.Order,actors=new[]{warden.id},order=OrderKind.Move,point=destination});
        }

        private void ReviewScouts075(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,Cost reserve,bool recruit)
        {
            foreach(var scout in own)if(scout.Scout&&world.CanScout(scout)&&!scout.hold)
            {
                if(scout.orders.Count==0)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{scout.id},order=OrderKind.Scout,point=scout.position});
                if(scout.orders.Count!=1||scout.orders.Peek().kind!=OrderKind.Scout)continue;
                bool hide=scout.def.id!=World.IncaCourier||world.IncaCourierWantsStealth(scout,scout.orders.Peek());
                if(hide!=scout.stealth&&world.StealthReason(player,scout)=="")
                    Send(new GameCommand{kind=CommandKind.ToggleStealth,actors=new[]{scout.id}});
            }
            if(!recruit)return;
            // One dedicated scout, counting the paid queue, is enough. These
            // support units never enter counter selection or army strength.
            foreach(var definition in world.Rules.entities)if(definition.scout&&world.EntityAvailable(player,definition))
            {
                if(world.UnitCountIncludingProduction(player,definition.id)>0)continue;
                var producer=own.Find(e=>e.Alive&&e.Complete&&e.garrisonedIn==0&&e.def.id==definition.producer&&e.queue.Count==0);
                if(producer!=null&&world.ProductionReason(player,producer,definition.id)==""&&CanSpend(world.UnitCost(player,definition),reserve))
                {Send(new GameCommand{kind=CommandKind.Train,actors=new[]{producer.id},item=definition.id});return;}
            }
        }
        private void DevelopTradeRoute(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,Cost reserve,bool monopoly)
        {
            if(world.TradeRouteTier>=2||world.TradeSockets.Count<2)return;
            var next=world.TradeRouteUpgradeForPlayer(player,world.TradeRouteTier+1);
            if(world.Players[player].age<next.age||!world.HasPortugueseRoadCharter(player)&&!CanSpend(next.cost,reserve))return;
            var post=own.Find(e=>e.Alive&&e.Complete&&e.def.id=="trade_post");
            if(post==null)return;
            if(world.TradeMonopolyPosts(player)<world.TradeMonopolyRequiredPosts)
            {
                if(!monopoly)InvestInRoute(own,workers,visible,false,reserve+next.cost);
                return;
            }
            // The rival posts also benefit. Wait until our side holds most
            // of the stations, then choose an idle post that can finish safely.
            foreach(var candidate in own)
            {
                if(!candidate.Alive||!candidate.Complete||candidate.def.id!="trade_post"||candidate.queue.Count>0||
                    !AiResourceContinuity072.Safe(world,player,candidate.position,visible)||
                    world.TradeRouteUpgradeReason(player,candidate,next.tier)!="")continue;
                Send(new GameCommand{kind=CommandKind.UpgradeTradeRoute,actors=new[]{candidate.id},index=next.tier});
                return;
            }
        }
        private int TradeCommitments(out bool underConstruction)
        {
            int committed=world.TradeMonopolyPosts(player);
            underConstruction=false;
            foreach(var site in world.TradeSockets)
            {
                var post=world.TradingPostAt(site.entity);
                if(post==null||post.Complete||!world.IsPlayerActive(post.owner)||!world.AreAllies(player,post.owner))continue;
                committed++;
                underConstruction=true;
            }
            return committed;
        }

        private bool InvestInTacticalAlliance(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,Cost reserve)
        {
            if(world.Players[player].age<3||workers.Count<20||world.TreatyActive||world.CeasefireActive||
                !own.Exists(entity=>entity.Alive&&entity.Complete&&entity.def.id=="trade_post"))return false;
            int committed=TradeCommitments(out bool pending);
            if(pending||committed>=Mathf.Min(2,world.TradeMonopolyRequiredPosts))return false;
            return BuildBestTradePost(own,workers,visible,reserve,true);
        }

        private void InvestInRoute(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,bool monopoly,Cost? expansionReserve=null)
        {
            if(world.Rules.landmarks==null)return;
            bool link=world.MapId==MapTopology.TwinTrails&&own.Exists(e=>e.def.id=="trade_post"&&e.Complete)&&
                world.TradeSockets.Exists(site=>world.LinkedTrail(player,site.entity)&&world.IsVisible(player,world.Get(site.entity))&&world.TradingPostAt(site.entity)==null);
            if(!link&&!monopoly&&!expansionReserve.HasValue&&Find(own,"trade_post")!=null)return;
            if((monopoly||expansionReserve.HasValue)&&TradeCommitments(out _)>=world.TradeMonopolyRequiredPosts)return;
            var plan=continuity.Evaluate();
            var reserve=expansionReserve??(plan.TradeBootstrap?new Cost():agePlan.Reserve+revolution.Reserve);
            BuildBestTradePost(own,workers,visible,reserve,false);
        }

        private bool BuildBestTradePost(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,Cost reserve,bool tactical)
        {
            var definition=world.Rules.Entity("trade_post");
            if(definition==null)return false;
            var postCost=world.EntityCost(player,definition);
            var protectedFunds=continuity.Evaluate().ProtectedReserve(reserve,tactical?"":"trade_post");
            if(!AiResourceContinuity072.CanSpend(world,player,postCost,protectedFunds))return false;
            var origin=home;
            var state=world.Players[player];
            int room=Mathf.Min(state.populationCap,world.Rules.populationLimit)-state.usedPopulation-state.reservedPopulation;
            var candidates=new List<(EntityState socket,float score)>();
            foreach(var site in world.TradeSockets)
            {
                var socket=world.Get(site.entity);
                if(!world.IsVisible(player,socket)||world.CanBuild(player,"trade_post",socket.position)!=""||
                    !AiResourceContinuity072.Safe(world,player,socket.position,visible))continue;
                var ally=world.NeutralDefinition(world.NeutralAt(site.entity)?.id);
                float demand=AlliedCounterDemand(ally,visible,out var recruit);
                bool serviceAffordable=recruit!=null&&recruit.population<=room&&
                    AiResourceContinuity072.CanSpend(world,player,postCost+ally.allianceCost+world.UnitCost(player,recruit),protectedFunds);
                if(tactical&&(demand<2||!serviceAffordable))continue;
                // Travel cost breaks ties even when neither site opens an
                // immediate military option. Real path safety is checked below.
                float distance=Vector2.Distance(origin,socket.position);
                float bonus=world.LinkedTrail(player,site.entity)?36:
                    world.MapId==MapTopology.SaltBasin&&site.entity==world.TradeSockets[1].entity?24:0;
                candidates.Add((socket,(serviceAffordable?demand*12:0)+bonus-distance));
            }
            candidates.Sort((a,b)=>
            {
                int order=b.score.CompareTo(a.score);
                return order!=0?order:a.socket.id.CompareTo(b.socket.id);
            });
            AiGatherRoutes074 routes=null;
            foreach(var candidate in candidates)
            {
                var socket=candidate.socket;
                if(!AiResourceContinuity072.TryConstructionWorker(world,player,definition,socket.position,workers,visible,out var builder))
                {
                    if(tactical)continue;
                    routes??=new AiGatherRoutes074(world,player,visible);
                    var preview=new EntityState{def=definition,position=socket.position};
                    builder=own.Find(e=>e.Scout&&!e.hold&&world.CanConstruct(e,definition.id)&&e.orders.Count<=1&&
                        (e.orders.Count==0||e.orders.Peek().kind==OrderKind.Scout)&&routes.OrdinaryPathSafe(e,world.WorkPoint(preview,e)));
                    if(builder==null)continue;
                }
                if(!Send(new GameCommand{kind=CommandKind.Build,actors=new[]{builder.id},item="trade_post",point=socket.position}).accepted)continue;
                var foundation=world.TradingPostAt(socket.id);
                if(foundation!=null&&foundation.owner==player)own.Add(foundation);
                return true;
            }
            return false;
        }
        // Savings are inferred from actual next commands and rule costs, never awarded.
        private Cost EconomyTarget(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,bool save,bool recruit,
            bool firstBank,bool trainArmy,bool expandTown,Cost politicalReserve,AllyTrainingFocus focus)
        {
            var p=world.Players[player];Cost target=new Cost();
            var settler=world.WorkerDefinition(player);
            if(recruit&&world.AutoRecruitSeconds(player)<=0)target+=ProductionForecast(settler);
            if(agePlan.Saving)target+=agePlan.Reserve;
            else if(p.age==1&&revolution.AllowsAgeAdvance&&p.age<world.MaxAge)target+=world.AgeCommitmentCost(player,p.age+1);
            target+=politicalReserve;
            int free=p.populationCap-p.usedPopulation-p.reservedPopulation;
            if(free<12&&p.populationCap<world.Rules.populationLimit)target+=world.EntityCost(player,world.HousingDefinition(player));
            bool chinese=p.civilization==World.Chinese;
            string infantry=InfantryBuilding(p);
            string cavalry=CavalryBuilding(p);
            if(Find(own,infantry)==null)target+=world.EntityCost(player,world.Rules.Entity(infantry));
            else if(civilizationEconomy.Building!=""&&p.age>=world.UnitAge(player,world.Rules.Entity(civilizationEconomy.Building))&&Find(own,civilizationEconomy.Building)==null)target+=world.EntityCost(player,world.Rules.Entity(civilizationEconomy.Building));
            else if(firstBank)target+=world.EntityCost(player,world.Rules.Entity("bank"));
            else if(p.age>=2&&Find(own,"market")==null)target+=world.EntityCost(player,world.Rules.Entity("market"));
            else if(!chinese&&p.age>=2&&workers.Count>=16&&Find(own,cavalry)==null)target+=world.EntityCost(player,world.Rules.Entity(cavalry));
            string artillery=ArtilleryBuilding(p);
            if(NeedsArtillery(p,artillery)&&Find(own,artillery)==null)target+=world.EntityCost(player,world.Rules.Entity(artillery));
            if(!save&&trainArmy)foreach(var producer in own)
            {
                if(producer.def.kind!=EntityKind.Building||producer.def.id=="town")continue;
                if(chinese&&(producer.def.id==infantry||producer.def.id==artillery))
                {
                    var banner=BestChineseBanner(producer,visible,focus:focus);
                    if(banner!=null)target+=banner.cost*(60/banner.seconds);
                    continue;
                }
                EntityDef candidate=null;float score=float.MinValue;
                foreach(var d in world.Rules.entities)
                {
                    if(d.kind!=EntityKind.Unit||d.civilian||d.scout||d.healer||d.waterborne||(d.tags&Tags.Villager)!=0||world.MinimumTrainingAge(player,d,producer.def.id)>p.age||!world.EntityAvailable(player,d))continue;
                    float value=ArmyTrainingScore(d,visible,focus);if(value>score){score=value;candidate=d;}
                }
                if(candidate!=null)target+=ProductionForecast(candidate);
            }
            if(expandTown||Find(own,"town")==null)target+=world.EntityCost(player,world.Rules.Entity("town"));
            // Keep a modest infrastructure reserve when the next army is already funded.
            if(p.age>=2&&p.civilization!=World.Lakota)target.wood+=world.EntityCost(player,world.HousingDefinition(player)).wood;
            return target+civilizationEconomy.Forecast(own,save)+waterEconomy.Forecast(own,save)+(save?new Cost():medicalSupport.Forecast(own,workers.Count,own.FindAll(e=>e.Military&&!e.def.waterborne&&(e.def.tags&Tags.Explorer)==0).Count));
        }
        private Cost ProductionForecast(EntityDef unit)
            =>world.UnitCost(player,unit)*(world.TrainingBatchSize(player,unit.id)*60/world.TrainingDuration(player,unit));

        private bool TryResearchRussianBlockhouse(EntityState blockhouse,Cost reserve)
        {
            int infantry=world.UnitCountIncludingProduction(player,World.Strelet)+world.UnitCountIncludingProduction(player,World.RussianMusketeer);
            foreach(var technology in world.Rules.techs)
            {
                if(technology.building!=World.Blockhouse||technology.units==null||technology.units.Length==0||
                    (technology.units[0]!=World.Blockhouse&&infantry<8)||world.ProductionReason(player,blockhouse,technology.id,true)!=""||
                    !CanSpend(world.ResearchCost(technology,player),reserve,technology.id))continue;
                if(Send(new GameCommand{kind=CommandKind.Research,actors=new[]{blockhouse.id},item=technology.id}).accepted)return true;
            }
            return false;
        }
        private void EnsureSustainableEconomy(List<EntityState> ownEconomy,List<EntityState> workers,PlayerState p,
            bool underAttack,(int missingCoinPlaces,float coinPerMinute) coinCapacity)
        {
            bool foodAvailable=workforce.HasSafeSource(ResourceKind.Food);
            string foodField=world.FoodFieldDefinition(player).id;
            int farmCount=ownEconomy.FindAll(e=>e.def.id==foodField).Count;
            if(p.age>=2&&(!foodAvailable||p.age>=3&&farmCount<Math.Max(1,workers.Count/16)))
                Build(ownEconomy,workers,foodField);
            if(p.age<3)return;
            var estateCost=world.EntityCost(player,world.Rules.Entity("estate"));
            if(!world.CanAfford(player,estateCost))return;
            if(!workforce.HasSafeSource(ResourceKind.Coin))
            {
                if(continuity.Evaluate().NeedsCoin)Build(ownEconomy,workers,"estate");
                return;
            }
            if(underAttack||!agePlan.Saving||coinCapacity.missingCoinPlaces<AiWorkforce.WorkersPerSource/2)return;
            // Even at full staffing, existing safe sources must come up short.
            var supply=continuity.Evaluate();
            if(supply.TownAtRisk||p.resources.coin+coinCapacity.coinPerMinute+supply.CoinForecast60>=agePlan.Reserve.coin)return;
            var reserves=agePlan.Reserve+world.EntityCost(player,world.HousingDefinition(player))+
                world.EntityCost(player,world.Rules.Entity(foodField));
            if(!AiResourceContinuity072.CanSpend(world,player,estateCost,supply.ProtectedReserve(reserves,"estate")))return;
            if(Build(ownEconomy,workers,"estate"))
                world.Emit("AIStrategy",player,ownEconomy.FindLast(e=>e.Alive&&!e.Complete&&e.def.id=="estate")?.id??0,
                    "Expanding coin income for age "+agePlan.TargetAge);
        }
        private void DevelopConsulate(PlayerState state,List<EntityState> own,List<EntityState> workers,List<EntityState> enemies,
            AiResourceContinuity072.Plan supply,bool underAttack,bool savingForAge)
        {
            var consulate=Find(own,World.Consulate);
            if(consulate==null)
            {
                string militarySite=state.civilization==World.Chinese?World.WarAcademy:"barracks";
                if(!underAttack&&!savingForAge&&state.export>=100&&Find(own,militarySite)?.Complete==true)
                    Build(own,workers,World.Consulate);
                return;
            }
            if(!consulate.Complete)return;
            if(world.HasMeijiRestoration(player))
            {
                if(consulate.queue.Count>0)return;
                if(world.MeijiImperialReason(player,consulate)=="")
                    Send(new GameCommand{kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=World.MeijiImperialTechnology});
                else if(world.UnitCountIncludingProduction(player,World.MeijiGatlingOffer.unit)<2&&
                    world.ConsulateRecruitReason(player,consulate,World.MeijiGatlingOffer.id)=="")
                    Send(new GameCommand{kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=World.MeijiGatlingOffer.id});
                return;
            }
            bool saveForRestoration=state.civilization==World.Japanese&&world.MaxAge>=4&&state.age>=3&&!underAttack;
            if(saveForRestoration&&world.MeijiRestorationReason(player,consulate)=="")
            {
                Send(new GameCommand{kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=World.MeijiRestorationTechnology});
                return;
            }
            string active=world.ActiveConsulateRelation(player);
            string desired=underAttack||saveForRestoration&&state.age>=4?"isolation":state.age==2?"portuguese":
                supply.NeedsCoin?"dutch":state.shipments.Count>=2?"spanish":"isolation";
            if(state.civilization is World.Chinese or World.Indian)
            {
                bool foreign=state.intensiveExport;
                if(underAttack||state.resources.wood<130||state.export>210)foreign=false;
                else if(state.export<90&&state.resources.wood>350&&workers.Count>=16)foreign=true;
                if(foreign!=state.intensiveExport)Send(new GameCommand{kind=CommandKind.ExportPolicy,
                    actors=new[]{consulate.id},item=foreign?"foreign":"domestic"});
                desired=underAttack?World.MissionBritain:supply.NeedsWood?World.MissionFrance:
                    state.civilization==World.Chinese?(state.age>=3?World.MissionRussia:World.MissionGermany):
                    own.Exists(e=>e.Military&&(e.def.tags&Tags.Cavalry)!=0)?World.MissionOttomans:World.MissionPortugal;
            }
            if(active!=desired&&(string.IsNullOrEmpty(active)||state.export>=225&&consulate.queue.Count==0)&&
                world.ConsulateRelationReason(player,consulate,desired)=="")
                Send(new GameCommand{kind=CommandKind.ConsulateRelation,actors=new[]{consulate.id},item=desired});
            if(consulate.queue.Count>0)return;
            string research=active switch
            {
                "isolation" when underAttack&&Find(own,World.JapaneseCastle)?.Complete==true=>World.ClanOfferings,
                "isolation" when state.age>=3=>World.BushidoPrinciples,
                World.Spanish when supply.NeedsWood||supply.NeedsCoin=>World.NanbanTrade,
                World.Spanish when state.shipments.Count>0=>World.MerchantMarine,
                _=>null
            };
            if(research!=null&&(!saveForRestoration||state.export>=World.MeijiRestorationCost+225)&&
                world.ConsulateResearchReason(player,consulate,research)==""&&
                Send(new GameCommand{kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=research}).accepted)return;
            if(saveForRestoration)return;
            var relation=World.GetConsulateRelation(active);
            if(relation==null)return;
            string selected=null;float best=float.MinValue;
            foreach(var offer in relation.offers)
            {
                if(world.ConsulateRecruitReason(player,consulate,offer.id)!="")continue;
                var unit=world.Rules.Entity(offer.unit);
                float score=CounterScore(unit,enemies)+offer.age*3;
                if(score>best){selected=offer.id;best=score;}
            }
            if(selected!=null)
                Send(new GameCommand{kind=CommandKind.ConsulateRecruit,actors=new[]{consulate.id},item=selected});
        }
        private void DevelopDojo(List<EntityState> own,List<EntityState> enemies,List<EntityState> threats)
        {
            foreach(var wagon in own)
            {
                if(wagon.def.id!=World.DojoRickshaw||wagon.garrisonedIn!=0||wagon.orders.Count>0||
                    !AiResourceContinuity072.Safe(world,player,wagon.position,threats))continue;
                bool deployed=false;
                int region=world.Layout.LandRegion(wagon.position);
                for(int ring=0;ring<4&&!deployed;ring++)for(int direction=0;direction<16;direction++)
                {
                    float angle=(direction+buildSerial)*Mathf.PI/8;
                    var point=wagon.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(7+ring*4);
                    if(world.Layout.LandRegion(point)!=region||
                        !AiResourceContinuity072.SegmentSafe(world,player,wagon.position,point,threats)||
                        world.DojoRickshawDeploymentReason(player,point,wagon.id)!="")continue;
                    if(!Send(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item=World.Dojo,point=point}).accepted)continue;
                    buildSerial+=3;deployed=true;break;
                }
            }
            foreach(var dojo in own)
            {
                if(dojo.def.id!=World.Dojo||!dojo.Complete||World.DojoDrillJob(dojo)!=null)continue;
                string selected=null;float best=float.MinValue;
                foreach(var drill in World.DojoDrills)
                {
                    if(world.DojoModeReason(player,dojo,drill.unit)!="")continue;
                    var unit=world.MeijiOutputDefinition(player,world.Rules.Entity(drill.unit));
                    float score=CounterScore(unit,enemies)-drill.seconds*.05f;
                    if(score>best){selected=drill.unit;best=score;}
                }
                if(selected!=null)Send(new GameCommand{kind=CommandKind.DojoMode,actors=new[]{dojo.id},item=selected});
            }
        }
        private BannerArmyDef BestChineseBanner(EntityState producer,List<EntityState> enemies,Cost reserve=default,bool requireReady=false,
            AllyTrainingFocus focus=AllyTrainingFocus.Balanced)
        {
            bool palace=producer.def.id==World.SummerPalace;
            int age=world.Players[player].age;
            BannerArmyDef best=null;
            float bestScore=float.MinValue;
            foreach(var banner in World.BannerArmies)
            {
                if(banner.age>age||!palace&&banner.producer!=producer.def.id)continue;
                if(requireReady&&(world.BannerArmyReason(player,producer,banner.id)!=""||!CanSpend(banner.cost,reserve)))continue;
                float value=0;
                int troops=0;
                foreach(var member in banner.units)
                {
                    value+=ArmyTrainingScore(world.Rules.Entity(member.unit),enemies,focus)*member.count;
                    troops+=member.count;
                }
                float score=value/troops+banner.age*3-(palace?banner.palaceSeconds*.025f:banner.seconds*.1f);
                if(!palace)score+=18*(world.BannerRotationRate(producer,banner.id)-1);
                if(score>bestScore){best=banner;bestScore=score;}
            }
            return best;
        }
        private void DevelopChineseWonders(List<EntityState> own,List<EntityState> army,List<EntityState> enemies,
            AiResourceContinuity072.Plan supply,bool underAttack,AllyTrainingFocus focus)
        {
            var palace=Find(own,World.SummerPalace);
            if(palace?.Complete==true)
            {
                var current=World.SummerPalaceBannerJob(palace);
                if(current==null||current.elapsed<=MatchSimulation.StepSeconds||World.SummerPalaceBannerPaused(palace))
                {
                    var banner=BestChineseBanner(palace,enemies,focus:focus);
                    if(banner!=null&&(current?.item!=banner.id||World.SummerPalaceBannerPaused(palace))&&
                        world.SummerPalaceModeReason(player,palace,banner.id)=="")
                        Send(new GameCommand{kind=CommandKind.SummerPalaceMode,actors=new[]{palace.id},item=banner.id});
                }
            }
            var tower=Find(own,World.PorcelainTower);
            if(tower?.Complete==true)
            {
                var funds=world.Players[player].resources;
                var mode=supply.NeedsWood?ResourceKind.Wood:supply.NeedsCoin||funds.coin<agePlan.Reserve.coin?ResourceKind.Coin:
                    funds.food<agePlan.Reserve.food?ResourceKind.Food:ResourceKind.None;
                if(tower.tradeMode!=mode)Send(new GameCommand{kind=CommandKind.TradeMode,actors=new[]{tower.id},index=(int)mode});
            }
            var temple=Find(own,World.TempleOfHeaven);
            if(temple?.Complete!=true||world.TempleTranscendenceReason(player,temple)!="")return;
            float healing=0;
            foreach(var unit in army)
                if(unit.Complete&&unit.garrisonedIn==0&&unit.def.canReceiveHealing)
                    healing+=Mathf.Clamp(world.MaxHp(unit)-unit.hp,0,100);
            if(healing>=(underAttack?85:160))Send(new GameCommand{kind=CommandKind.TempleTranscendence,actors=new[]{temple.id}});
        }
        private EntityState CaliforniaWagonTradeSite(Vector2 origin,List<EntityState> visible)
        {
            EntityState best=null;
            float distance=float.PositiveInfinity;
            int region=world.Layout.LandRegion(origin);
            foreach(var socket in world.TradeSockets)
            {
                var site=world.Get(socket.entity);
                if(site==null||!world.IsVisible(player,site)||world.Layout.LandRegion(site.position)!=region||
                    world.CanBuild(player,"trade_post",site.position,true)!=""||
                    !AiResourceContinuity072.Safe(world,player,site.position,visible))continue;
                float candidate=(site.position-origin).sqrMagnitude;
                if(candidate>=distance)continue;
                best=site;
                distance=candidate;
            }
            return best;
        }

        private void CommissionCaliforniaUtilityWagon(List<EntityState> own,List<EntityState> visible,Cost reserve)
        {
            var capitol=own.Find(e=>e.Alive&&e.Complete&&e.def.id==World.CaliforniaCapitol&&e.queue.Count==0);
            if(capitol==null)return;
            string unit=null;
            if(!own.Exists(e=>e.Alive&&e.def.id is "trade_post" or World.CaliforniaTradingPostWagon)&&
                CaliforniaWagonTradeSite(capitol.position,visible)!=null)
                unit=World.CaliforniaTradingPostWagon;
            else if(!own.Exists(e=>e.Alive&&e.def.id is "tower" or World.CaliforniaOutpostWagon))
                unit=World.CaliforniaOutpostWagon;
            if(unit==null||world.ProductionReason(player,capitol,unit)!=""||
                !CanSpend(world.UnitCost(player,world.Rules.Entity(unit)),reserve))return;
            Send(new GameCommand{kind=CommandKind.Train,actors=new[]{capitol.id},item=unit});
        }

        private void PlaceCaliforniaWagon(List<EntityState> own,EntityState town,List<EntityState> visible)
        {
            bool Available(EntityState unit)=>unit.Alive&&unit.Complete&&unit.garrisonedIn==0&&
                (unit.orders.Count==0||unit.orders.Count==1&&unit.orders.Peek().kind==OrderKind.Move&&
                    unit.def.id is World.CaliforniaTradingPostWagon or World.CaliforniaOutpostWagon);
            var tradeWagon=own.Find(e=>Available(e)&&e.def.id==World.CaliforniaTradingPostWagon);
            if(tradeWagon!=null&&CaliforniaWagonTradeSite(tradeWagon.position,visible) is EntityState socket&&
                Send(new GameCommand{kind=CommandKind.Build,actors=new[]{tradeWagon.id},item="trade_post",point=socket.position}).accepted)
                return;
            var wagon=own.Find(e=>Available(e)&&e.def.id!=World.CaliforniaTradingPostWagon&&
                World.CaliforniaWagonProject(e.def.id)!=null);
            if(wagon==null)return;
            string project=World.CaliforniaWagonProject(wagon.def.id);
            for(int ring=0;ring<3;ring++)for(int direction=0;direction<12;direction++)
            {
                float angle=direction*Mathf.PI/6;
                var point=world.BuildPoint(player,project,town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(9+ring*4));
                if(world.CaliforniaWagonDeploymentReason(player,point,wagon.id)!="")continue;
                if(Send(new GameCommand{kind=CommandKind.Build,actors=new[]{wagon.id},item=project,point=point}).accepted)return;
            }
        }

        private void SetJapaneseShipmentDestination(PlayerState state,List<EntityState> own,List<EntityState> army,
            List<EntityState> threats,CardDef card)
        {
            var unit=world.Rules.Entity(card?.unit);
            var daimyo=own.Find(world.IsDaimyo);
            bool reinforce=unit!=null&&!unit.waterborne&&!unit.civilian&&(unit.tags&Tags.Villager)==0&&daimyo!=null&&
                (daimyo.position-home).sqrMagnitude>18*18&&
                army.FindAll(e=>e!=daimyo&&e.garrisonedIn==0&&(e.position-daimyo.position).sqrMagnitude<World.DaimyoAuraRadius*World.DaimyoAuraRadius).Count>=4&&
                AiResourceContinuity072.Safe(world,player,daimyo.position,threats);
            if(reinforce&&state.landShipmentDaimyo!=daimyo.id)
                Send(new GameCommand{kind=CommandKind.SetShipmentReceiver,index=1,actors=new[]{daimyo.id}});
            else if(!reinforce&&state.landShipmentDaimyo!=0)
                Send(new GameCommand{kind=CommandKind.SetShipmentReceiver,index=0});
        }
        private bool TryMexicanRevolt(EntityState town,int workers,bool underAttack,int soldiers)
        {
            var state=world.Players[player];
            if(state.civilization!=World.Mexico||workers<14||state.age<2||world.MexicanRevolt(player)!=null||
                world.CanAfford(player,world.AgeCommitmentCost(player,state.age+1)))return false;
            bool military=underAttack&&soldiers<9;
            if(underAttack&&!military)return false;
            foreach(var route in world.Rules.regionalRevolts)
            {
                if(route.age!=state.age||(!string.IsNullOrEmpty(route.earlyRecruit))!=military||
                    world.RegionalRevoltReason(player,town,route)!="")continue;
                if(Send(new GameCommand{kind=CommandKind.RegionalRevolt,actors=new[]{town.id},choice=route.id}).accepted)return true;
            }
            return false;
        }
        private bool StartWonder(EntityState town,string choice,List<EntityState> workers,List<EntityState> threats)
        {
            var route=world.AgeChoices(player,world.Players[player].age+1).Find(candidate=>candidate.id==choice);
            var definition=world.Rules.Entity(route?.wonder);
            if(definition==null)return false;
            for(int ring=0;ring<3;ring++)for(int direction=0;direction<16;direction++)
            {
                float angle=(direction+buildSerial)*Mathf.PI/8;
                var point=town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(10+ring*4);
                if(world.WonderPlacementReason(player,town,choice,point)!=""||
                    !AiResourceContinuity072.TryConstructionWorker(world,player,definition,point,workers,threats,out var worker))continue;
                var crew=new List<int>{town.id,worker.id};
                var remaining=workers.FindAll(candidate=>candidate!=worker);
                while(crew.Count<4&&AiResourceContinuity072.TryConstructionWorker(world,player,definition,point,remaining,threats,out var helper))
                {crew.Add(helper.id);remaining.Remove(helper);}
                if(Send(new GameCommand{kind=CommandKind.AdvanceAge,actors=crew.ToArray(),choice=choice,point=point}).accepted)
                {buildSerial+=3;return true;}
            }
            return false;
        }
        private bool Build(List<EntityState> own,List<EntityState> workers,string id,float minimumSiteValue=0,
            Func<Vector2,bool> eligibleSite=null,IEnumerable<Vector2> plannedSites=null)
        {
            if(Unfinished(own,id)||workers.Count==0)return false;
            // A wagon in transit already funds this project, even before the foundation spawns.
            if(world.ExpeditionRushActive&&own.Exists(e=>e.def.id==World.FieldWorksWagon&&
                e.orders.Any(o=>World.FieldWorksProject(world.Players[player].civilization,o.kind,o.target)==id)))return false;
            var definition=world.Rules.Entity(id);var cost=world.EntityCost(player,definition);
            if(!world.CanAfford(player,cost))return false;
            var plan=continuity.Evaluate();
            if(plan.CoreDeferredForWood&&id==plan.CoreBuilding)return false;
            // A legal core income facility or replacement Town must be able to
            // fund the economy on which an unpaid age/political goal depends.
            var reserve=plan.IsCoreBuilding(id)?new Cost():agePlan.Reserve+revolution.Reserve;
            if(!CanSpend(cost,reserve,id))return false;
            var visible=new List<EntityState>();foreach(var enemy in world.Entities)
                if(AiResourceContinuity072.EconomicThreat(world,player,enemy))visible.Add(enemy);
            var resourceSites=id is World.Torp or World.Shrine or World.HaudRelay or World.IncaTambo||
                id==World.AztecChinampa&&world.Layout.HasWater||id==World.HausaUniversity&&world.UniversityDistrictsEnabled
                ?new List<(Vector2 point,float value)>():null;
            bool recoveryTown=id=="town"&&(plan.TownRecovery||plan.TownAtRisk);
            var threatenedTown=plan.TownAtRisk?Find(own,"town"):null;
            if(plannedSites!=null)
            {
                foreach(var point in plannedSites)
                    if(world.CanBuild(player,id,point)==""&&TryPlace(point))return true;
                return false;
            }
            if(recoveryTown&&TryTownSite())return true;
            for(int ring=0;ring<4;ring++)for(int n=0;n<20;n++)
            {
                float angle=(n+buildSerial)*Mathf.PI*2/20;Vector2 point=home+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(9+ring*5);point=new Vector2(Mathf.Round(point.x),Mathf.Round(point.y));
                if(id=="waystation"&&(point-home).sqrMagnitude<18*18)continue;
                if(eligibleSite!=null&&!eligibleSite(point))continue;
                if(world.CanBuild(player,id,point)!="")continue;
                if(resourceSites!=null)
                {
                    float value=id switch
                    {
                        World.Torp=>world.TorpSiteValue(player,point),
                        World.Shrine=>world.ShrineSiteValue(player,point),
                        World.HaudRelay=>1+Vector2.Dot(point-home,(enemyStart-home).normalized)/40,
                        World.IncaTambo=>world.PlannedIncaRoadCount(player,point)+Vector2.Dot(point-home,(enemyStart-home).normalized)/40,
                        World.HausaUniversity=>world.PreviewHausaUniversityLinks(player,point).Income,
                        _=>world.ChinampaTerrainFactor(point,player)
                    };
                    if(value>=minimumSiteValue)resourceSites.Add((point,value-(point-home).sqrMagnitude*.0001f));
                }
                else if(TryPlace(point))return true;
            }
            if(resourceSites!=null)
            {
                resourceSites.Sort((a,b)=>b.value!=a.value?b.value.CompareTo(a.value):
                    a.point.x!=b.point.x?a.point.x.CompareTo(b.point.x):a.point.y.CompareTo(b.point.y));
                foreach(var site in resourceSites)if(TryPlace(site.point))return true;
            }
            return false;

            bool TryTownSite()
            {
                // Also look near groups that retreated beyond the opening base.
                var anchors=new List<Vector2>();
                foreach(var worker in workers)
                {
                    if(worker.def.waterborne||!AiCivilizationEconomy.CanReassign(worker)||
                        !AiResourceContinuity072.Safe(world,player,worker.position,visible)||
                        anchors.Exists(anchor=>(anchor-worker.position).sqrMagnitude<9*9))continue;
                    anchors.Add(worker.position);
                    if(anchors.Count==3)break;
                }
                foreach(var anchor in anchors)
                    for(int ring=0;ring<3;ring++)for(int n=0;n<12;n++)
                    {
                        float angle=(n+buildSerial)*Mathf.PI/6;
                        float radius=6+ring*4;
                        var point=new Vector2(Mathf.Round(anchor.x+Mathf.Cos(angle)*radius),
                            Mathf.Round(anchor.y+Mathf.Sin(angle)*radius));
                        if(world.Layout.LandRegion(anchor)==world.Layout.LandRegion(point)&&
                            world.CanBuild(player,id,point)==""&&TryPlace(point))return true;
                    }
                return false;
            }

            bool TryPlace(Vector2 point)
            {
                if(id=="town"&&threatenedTown!=null&&(point-threatenedTown.position).sqrMagnitude<16*16)return false;
                if(!AiResourceContinuity072.TryConstructionWorker(world,player,definition,point,workers,visible,out var worker))return false;
                int[] crew={worker.id};
                if(recoveryTown)
                {
                    var available=workers.FindAll(candidate=>candidate!=worker);
                    var crewIds=new List<int>{worker.id};
                    while(crewIds.Count<3&&AiResourceContinuity072.TryConstructionWorker(world,player,definition,point,available,visible,out var extra))
                    {crewIds.Add(extra.id);available.Remove(extra);}
                    crew=crewIds.ToArray();
                }
                var r=Send(new GameCommand{kind=CommandKind.Build,actors=crew,item=id,point=point});
                if(r.accepted){var foundation=world.Entities.FindLast(e=>e.Alive&&e.owner==player&&e.def.id==id);if(foundation!=null&&!own.Contains(foundation))own.Add(foundation);buildSerial+=3;return true;}
                return false;
            }
        }
        private void DeployFieldWorks(List<EntityState> own,EntityState town,List<EntityState> threats,bool underAttack)
        {
            if(town?.Complete!=true)return;
            var wagon=own.Find(actor=>actor.def.id==World.FieldWorksWagon&&actor.garrisonedIn==0&&actor.orders.Count==0);
            if(wagon==null||own.Exists(actor=>actor.def.id==World.FieldWorksWagon&&actor.orders.Count>0&&
                World.IsFieldWorksOrder(actor.orders.Peek().kind)))return;
            var state=world.Players[player];
            string defense=world.FieldWorksDefense(player);
            int defenses=own.FindAll(site=>site.def.id==defense).Count;
            var projects=new List<string>();
            if(underAttack&&defenses<3)projects.Add(defense);
            string infantry=InfantryBuilding(state);
            foreach(string project in new[]{infantry,"market",CavalryBuilding(state),ArtilleryBuilding(state)})
                if(!projects.Contains(project)&&Find(own,project)==null)projects.Add(project);
            if(defenses<2&&!projects.Contains(defense))projects.Add(defense);
            var routes=new AiGatherRoutes074(world,player,threats);
            foreach(string building in projects)
            {
                var definition=world.Rules.Entity(building);
                if(definition==null||!world.CanConstruct(wagon,building)||state.age<world.FieldWorksAge(player,definition))continue;
                Vector2 facing=(new Vector2(64,64)-town.position).normalized;
                if(building=="market")facing=-facing;
                float angle=Mathf.Atan2(facing.y,facing.x);
                for(int i=0;i<16;i++)
                {
                    int offset=(i+1)/2*(i%2==0?-1:1);
                    float direction=angle+offset*Mathf.PI/8;
                    Vector2 point=world.BuildPoint(player,building,town.position+
                        new Vector2(Mathf.Cos(direction),Mathf.Sin(direction))*(building=="market"?10:15));
                    if(world.FieldWorksDeploymentReason(player,point,wagon.id,building)!=""||!routes.OrdinaryPathSafe(wagon,point))continue;
                    if(Send(new GameCommand{kind=CommandKind.Build,item=building,actors=new[]{wagon.id},point=point}).accepted)return;
                }
            }
        }
        private static string InfantryBuilding(PlayerState p)=>p.civilization switch
        {
            World.Chinese=>World.WarAcademy,
            World.Russian=>World.Blockhouse,
            World.Lakota=>World.LakotaWarHut,
            World.Aztec=>World.AztecCausewayLodge,
            World.Haudenosaunee=>World.HaudLodge,
            World.Inca=>World.IncaLodge,
            _=>"barracks"
        };
        private static string CavalryBuilding(PlayerState p)=>p.civilization switch
        {
            World.Indian=>World.Caravanserai,
            World.Lakota=>World.LakotaCorral,
            World.Aztec=>World.AztecCausewayLodge,
            World.Haudenosaunee=>World.HaudLodge,
            World.Inca=>World.IncaLodge,
            _=>"stable"
        };
        private static string ArtilleryBuilding(PlayerState p)=>p.civilization==World.Japanese?World.JapaneseCastle:
            p.civilization==World.Chinese?World.ChineseCastle:p.civilization==World.Indian?World.Caravanserai:
            p.civilization==World.Aztec?World.AztecSiegeHouse:p.civilization==World.Haudenosaunee?World.HaudYard:
            p.civilization==World.Inca?World.IncaYard:"foundry";
        private bool NeedsArtillery(PlayerState p,string building)=>(p.civilization!=World.Indian||p.age>=3)&&
            p.age>=world.UnitAge(player,world.Rules.Entity(building))&&
            (p.age>=3||world.MinimumTrainingAge(player,world.Rules.Entity("abus"),"barracks")>p.age);
        private void HerdLivestock(List<EntityState> own,EntityState town,List<EntityState> threats)
        {
            if(town?.Complete!=true||!world.MayRaiseSheep(player))return;
            var wagon=own.Find(actor=>actor.def.id==World.PastureWagon&&actor.orders.Count==0&&world.CanConstruct(actor,World.Sheepfold));
            if(wagon!=null&&!own.Exists(site=>site.def.id==World.Sheepfold||world.IsLivestockPaddock(site)))
            {
                var route=new AiGatherRoutes074(world,player,threats);
                for(int i=0;i<16;i++)
                {
                    float angle=i*Mathf.PI*.25f;
                    float distance=i<8?9:13;
                    var point=town.position+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*distance;
                    if(world.PastureWagonDeploymentReason(player,point,wagon.id)!=""||!route.OrdinaryPathSafe(wagon,point))continue;
                    if(Send(new GameCommand{kind=CommandKind.Build,item=World.Sheepfold,actors=new[]{wagon.id},point=point}).accepted)return;
                }
            }
            AiGatherRoutes074 routes=null;
            foreach(var animal in own)
            {
                float rate=world.LivestockFatteningRate(animal);
                if(rate<=0||rate>=1||own.Exists(worker=>worker.Worker&&worker.orders.Count>0&&worker.orders.Peek().kind==OrderKind.Gather&&worker.orders.Peek().target==animal.id))continue;
                int region=world.Layout.LandRegion(animal.position);
                var fold=own.Find(e=>world.PaddockSupports(e,animal.def.id)&&world.Layout.LandRegion(e.position)==region);
                var destination=fold??town;
                float radius=fold!=null?World.LivestockPaddockRadius:11;
                if((animal.position-destination.position).sqrMagnitude<=radius*radius)continue;
                var direction=(animal.position-destination.position).normalized;
                var point=world.Navigation.NearestWalkable(destination.position+direction*(radius-2),animal.def.radius);
                if((point-destination.position).sqrMagnitude>radius*radius)continue;
                routes??=new AiGatherRoutes074(world,player,threats);
                if(!routes.OrdinaryPathSafe(animal,point))continue;
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{animal.id},order=OrderKind.Move,point=point});
                return;
            }
        }

        private void ReviewIncaAssembly(List<EntityState> own,List<EntityState> workers,List<EntityState> threats,
            Cost reserve,bool mayInvest,int soldiers)
        {
            var state=world.Players[player];
            if(state.age<2)return;
            var plaza=Find(own,World.IncaPlaza);
            if(plaza==null)
            {
                if(mayInvest&&workers.Count>=13&&soldiers>=5&&
                    CanSpend(world.EntityCost(player,world.Rules.Entity(World.IncaPlaza)),reserve))
                    Build(own,workers,World.IncaPlaza);
                return;
            }
            if(!plaza.Complete)return;
            bool needPriestess=!own.Exists(e=>e.def.id==World.IncaPriestess&&e.garrisonedIn==0);
            bool needMaulguard=state.age>=3&&soldiers>=5&&
                threats.FindAll(e=>!e.def.waterborne&&(e.def.tags&Tags.Infantry)!=0&&e.def.damageKind==DamageKind.Melee).Count>=3&&
                world.UnitCountIncludingProduction(player,World.IncaMaulguard)<2;
            var mode=needPriestess?IncaCeremonyMode.Healers:needMaulguard?IncaCeremonyMode.StoneOath:
                state.age>=3&&soldiers<8?IncaCeremonyMode.Muster:IncaCeremonyMode.Timber;
            if(plaza.incaCeremony!=mode)
                Send(new GameCommand{kind=CommandKind.IncaCeremony,actors=new[]{plaza.id},index=(int)mode});
            if(!mayInvest||plaza.occupants.Count>=plaza.def.garrison)return;
            var routes=new AiGatherRoutes074(world,player,threats);
            var llama=own.Find(e=>e.def.id==World.IncaLlama&&e.garrisonedIn==0&&!e.livestockHarvesting&&
                e.orders.Count==0&&world.CanAttendIncaCeremony(e,plaza)&&routes.OrdinaryPathSafe(e,world.WorkPoint(plaza,e)));
            var attendee=llama;
            int assigned=workers.FindAll(e=>e.garrisonedIn==plaza.id||
                e.orders.Count>0&&e.orders.Peek().kind==OrderKind.Garrison&&e.orders.Peek().target==plaza.id).Count;
            int staffing=(needPriestess||needMaulguard)&&workers.Count>=16?2:1;
            if(attendee==null&&workers.Count>=13&&assigned<staffing)
                attendee=workers.Find(e=>AiCivilizationEconomy.CanReassign(e)&&world.CanAttendIncaCeremony(e,plaza)&&
                    routes.OrdinaryPathSafe(e,world.WorkPoint(plaza,e)));
            if(attendee!=null)
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{attendee.id},order=OrderKind.Garrison,target=plaza.id});
        }

        private void ReviewIncaFortifications(List<EntityState> own,List<EntityState> workers,List<EntityState> army,
            List<EntityState> enemies,List<EntityState> threats,Cost reserve,bool invest)
        {
            var state=world.Players[player];
            if(state.age<3)return;
            var hall=Find(own,World.IncaReserveHall);
            var citadel=Find(own,World.IncaRidgeCitadel);
            var pack=own.Find(e=>e.def.id==World.IncaRidgeworksTrain&&world.CanConstruct(e,World.IncaRidgeCitadel));
            if(pack!=null)DeployIncaRidgeworks(pack,Find(own,"town"),enemies,threats);
            bool homeThreat=enemies.Exists(enemy=>enemy.Military&&(enemy.position-home).sqrMagnitude<34*34);
            if(invest&&!homeThreat&&workers.Count>=14&&army.Count>=6)
            {
                bool planRidgeworks=pack!=null||state.shipments.Exists(shipment=>shipment.card==World.IncaRidgeworksCard);
                string project=hall==null?World.IncaReserveHall:citadel==null&&!planRidgeworks?World.IncaRidgeCitadel:null;
                if(project!=null&&CanSpend(world.EntityCost(player,world.Rules.Entity(project)),reserve))
                    Build(own,workers,project,eligibleSite:point=>(point-home).sqrMagnitude<(project==World.IncaRidgeCitadel?24*24:19*19));
            }
            if(citadel?.Complete==true)
            {
                bool landRaid=enemies.Exists(enemy=>enemy.def.kind==EntityKind.Unit&&!enemy.def.waterborne&&
                    enemy.Military&&world.EdgeDistance(citadel,enemy)<=world.RangedRange(citadel,enemy)+3);
                if(landRaid)Shelter(citadel,4,8,true);
                else if(citadel.occupants.Count>0&&!homeThreat)Release(citadel);
            }
            if(hall?.Complete!=true)return;
            if(homeThreat)
            {
                if(hall.occupants.Count>0)Release(hall);
            }
            else if(Math.Min(state.populationCap,world.Rules.populationLimit)-state.usedPopulation-state.reservedPopulation<=2&&army.Count>=9)
                Shelter(hall,3,10,false);

            void Release(EntityState building)=>
                Send(new GameCommand{kind=CommandKind.Ungarrison,actors=new[]{building.id}});
            void Shelter(EntityState building,int roster,float distance,bool injured)
            {
                int inbound=army.FindAll(unit=>world.IsEnteringIncaShelter(unit)&&unit.orders.Peek().target==building.id).Count;
                if(building.occupants.Count+inbound>=roster)return;
                var soldier=army.Find(unit=>unit.garrisonedIn==0&&!world.IsEnteringIncaShelter(unit)&&
                    !medicalSupport.IsRecovering(unit.id)&&!armyPlan.TransportOwns(unit.id)&&
                    (unit.orders.Count==0||unit.orders.Peek().kind!=OrderKind.Embark)&&
                    world.CanUseShelter(unit,building)&&world.EdgeDistance(unit,building)<=distance&&
                    (!injured||unit.hp<world.MaxHp(unit)*.65f));
                if(soldier!=null)Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Garrison,actors=new[]{soldier.id},target=building.id});
            }
        }

        private void DeployIncaRidgeworks(EntityState train,EntityState town,List<EntityState> enemies,List<EntityState> threats)
        {
            if(world.IncaMilitaryBuildingLimitReason(player,World.IncaRidgeCitadel)!="")return;
            var routes=new AiGatherRoutes074(world,player,threats);
            if(train.orders.Count>0)
            {
                var current=train.orders.Peek();
                if(current.kind!=OrderKind.DeployRidgeCitadel)return;
                bool atApproach=current.hasResolvedPoint&&Vector2.Distance(train.position,current.resolvedPoint)<=.3f;
                bool siteBlocked=atApproach&&world.RidgeworksDeploymentReason(player,current.point,train.id)!="";
                if(!siteBlocked&&routes.OrdinaryPathSafe(train,current.hasResolvedPoint?current.resolvedPoint:current.point))return;
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{train.id},order=OrderKind.Stop});
            }
            Vector2 anchor=town?.position??train.position;
            Vector2 approachDirection=(enemyStart-anchor).normalized;
            var immediate=enemies.Find(enemy=>enemy.Military&&(enemy.position-anchor).sqrMagnitude<36*36);
            if(immediate!=null)approachDirection=(immediate.position-anchor).normalized;
            int region=world.Layout.LandRegion(train.position);
            var sites=new List<(Vector2 point,float score)>();
            for(int ring=0;ring<3;ring++)
            for(int bearing=0;bearing<12;bearing++)
            {
                float angle=bearing*Mathf.PI/6;
                Vector2 offset=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(9+4*ring);
                Vector2 point=anchor+offset;
                point=new Vector2(Mathf.Round(point.x),Mathf.Round(point.y));
                if(world.Layout.LandRegion(point)!=region||world.RidgeworksDeploymentReason(player,point,train.id)!=""||
                    !AiResourceContinuity072.Safe(world,player,point,threats))continue;
                float score=Vector2.Dot(offset,approachDirection)*.55f-Vector2.Distance(point,train.position);
                sites.Add((point,score));
            }
            sites.Sort((a,b)=>b.score.CompareTo(a.score));
            foreach(var site in sites)
            {
                if(!routes.OrdinaryPathSafe(train,site.point))continue;
                if(Send(new GameCommand{kind=CommandKind.Build,actors=new[]{train.id},
                    item=World.IncaRidgeCitadel,point=site.point}).accepted)return;
            }
        }

        private void ReviewIncaConversion(List<EntityState> own,List<EntityState> visibleEnemies)
        {
            foreach(var priestess in own)
            {
                if(!world.CanUseIncaConversion(priestess)||priestess.orders.Count>0||priestess.healingTarget!=0||
                    priestess.healingBlockedUntil>world.Time||priestess.incaConvertReadyAt>world.Time)continue;
                var target=visibleEnemies.Find(enemy=>world.EdgeDistance(priestess,enemy)<=world.IncaConversionRange(player)&&
                    world.IncaConversionReason(player,priestess,enemy)==""&&world.Navigation.ClearLine(priestess.position,enemy.position,.10f));
                if(target==null)continue;
                Send(new GameCommand{kind=CommandKind.Order,order=OrderKind.Convert,actors=new[]{priestess.id},target=target.id});
                break;
            }
        }

        private static EntityState Find(List<EntityState> list,string id)=>list.Find(e=>e.Alive&&e.def.id==id);
        private static bool Unfinished(List<EntityState> list,string id)=>list.Exists(e=>e.Alive&&e.def.id==id&&!e.Complete);
        private void ReviewIncaTerraces(List<EntityState> own,List<EntityState> workers,Cost reserve,bool invest)
        {
            var owner=world.Players[player];
            var houses=own.FindAll(e=>e.def.id==World.IncaHouse);
            if(invest&&owner.age>=2&&workers.Count>=12&&houses.Count<2&&
                CanSpend(world.EntityCost(player,world.HousingDefinition(player)),reserve))
                Build(own,workers,World.IncaHouse);
            if(!owner.technologies.Contains(World.IncaTimberWorkshops))return;
            houses.RemoveAll(e=>!e.Complete);
            var wood=houses.FindAll(e=>World.IncaHouseResource(e)==ResourceKind.Wood);
            var stock=owner.resources;
            var next=wood.Count>0&&(stock.food<400||stock.wood>380)?wood[wood.Count-1]:null;
            var resource=ResourceKind.Food;
            if(next==null&&houses.Count>=3&&wood.Count<houses.Count/3&&stock.wood<180&&stock.food>600)
            {
                next=houses.Find(e=>World.IncaHouseResource(e)==ResourceKind.Food);
                resource=ResourceKind.Wood;
            }
            if(next!=null)Send(new GameCommand{kind=CommandKind.TradeMode,actors=new[]{next.id},index=(int)resource});
        }

        private float ShipmentStrategyBonus(CardDef card,List<EntityState> own,List<EntityState> enemies,
            AiResourceContinuity072.Plan supply,bool underAttack,bool rangedRaid,int soldiers,int workers)
        {
            if(!string.IsNullOrEmpty(card.statehood)||!string.IsNullOrEmpty(card.regionalRevolt))
            {
                var stock=world.Players[player].resources;
                if(!string.IsNullOrEmpty(card.unit))return underAttack?26:soldiers<9?16:4;
                float useful=0;
                if(card.crates.wood>0&&(supply.NeedsWood||stock.wood<300))useful+=18;
                if(card.crates.food>0&&stock.food<450)useful+=13;
                if(card.crates.coin>0&&(supply.NeedsCoin||stock.coin<260))useful+=10;
                return underAttack?useful*.4f:useful;
            }
            switch(card.id)
            {
                case World.TimbuktuUniversityCard:
                    return underAttack?-16:own.Exists(e=>e.Alive&&e.def.id==World.Griot)?26:72;
                case World.GobarauMinaretCard:
                    return !underAttack&&own.Exists(e=>e.Complete&&e.def.id==World.HausaUniversity)?30:-25;
                case World.MassinaMadrasahsCard:
                    return !underAttack&&own.Exists(e=>e.Complete&&e.def.id==World.HausaUniversity)
                        ?(supply.NeedsCoin||supply.NeedsWood?58:33):-25;
                case World.IncaRavineCompany:
                    int runners=own.FindAll(e=>e.def.id==World.IncaRavineRunner).Count;
                    bool guns=enemies.Exists(e=>(e.def.tags&Tags.Artillery)!=0&&!e.def.waterborne);
                    return runners>=6?-30:guns?115:runners==0&&soldiers>=5?20:5;
                case World.IncaRidgeworksCard:
                    return own.Exists(e=>e.def.id is World.IncaRidgeworksTrain or World.IncaRidgeCitadel)?-70:
                        underAttack&&soldiers<5?25:90;
                case World.IncaGranariesCard:
                    int terraces=own.FindAll(e=>e.def.id==World.IncaHouse&&e.Complete).Count;
                    return underAttack||terraces==0?-25:Math.Min(56,20*terraces);
                case World.IncaTimberWorkshopsCard:
                    return !underAttack&&supply.NeedsWood&&own.FindAll(e=>e.def.id==World.IncaHouse&&e.Complete).Count>=3?48:-30;
                case World.IncaReedPatrol:
                    if(underAttack&&!enemies.Exists(e=>e.def.waterborne))return -12;
                    return own.Exists(e=>e.def.id==World.IncaRaft)?16:68;
                case World.IncaTerraceHerd:
                    if(underAttack||soldiers<5)return -26;
                    if(own.Exists(e=>e.def.id==World.IncaPlaza&&e.Complete))return 55;
                    return own.Exists(e=>e.def.id==World.IncaLlama&&e.Alive)?2:35;
                case World.DroversPassage:
                case World.DownlandFlocks:
                case World.CattleDrive:
                    if(underAttack||soldiers<6||(!card.paddockWagon&&!own.Exists(world.IsLivestockPaddock)))return -28;
                    return world.Players[player].resources.food<380?25:4;
                case "france_royal_watch_2": return underAttack&&soldiers<10?32:6;
                case "france_lancer_patrol_2": return rangedRaid&&underAttack?55:rangedRaid?22:-4;
                case "card_france_remount_depots": return own.Exists(e=>e.def.id=="cuirassier")?23:-18;
                case "card_coast_provincial_mints": return workers>=12&&supply.NeedsCoin?23:2;
                case World.PalaceIntrigueCard: return !underAttack&&own.Exists(e=>e.Complete&&e.def.id=="mosque")?25:-17;
                case World.MosqueConstructionCard: return !underAttack&&world.HasPalaceIntrigue(player)?34:-10;
                case World.GloriousRevolutionCard:
                    return underAttack?-25:own.Exists(e=>e.Complete&&e.def.id=="church")?27:workers>=15&&soldiers>=6?13:-10;
                case World.BritishRangersCard:
                    int bows=own.FindAll(e=>e.Alive&&e.def.id=="longbow").Count;
                    if(world.CanTrainBritishRangers(player))bows+=own.FindAll(e=>e.Alive&&e.def.id==World.BritishRanger).Count;
                    if(bows==0)return -35;
                    if(!enemies.Exists(e=>e.Alive&&(e.def.tags&Tags.HeavyInfantry)!=0))return -12;
                    return Mathf.Min(36,3*bows)+(supply.NeedsWood?10:0);
                case World.SiegeArcheryCard:
                    if(world.CanTrainBritishRangers(player))
                        return Mathf.Min(30,6*own.FindAll(e=>e.Alive&&e.def.id==World.BritishRanger).Count)-8;
                    return own.Exists(e=>e.Alive&&e.def.id=="longbow")?
                        enemies.Exists(e=>e.Alive&&e.def.kind==EntityKind.Building)?29:5:-30;
                case "card_coast_yeomen":
                    int longbows=0;
                    foreach(var unit in own)if(unit.Alive&&(unit.def.id=="longbow"||unit.def.id==World.BritishRanger))longbows++;
                    if(longbows==0)return -24;
                    return Mathf.Min(32,4*longbows)+(enemies.Exists(e=>(e.def.tags&Tags.HeavyInfantry)!=0)?10:0);
                case "card_coast_foundry_sawmills": return own.Exists(e=>e.Complete&&e.def.id=="factory"&&e.factoryMode=="wood")?35:-22;
                case "river_port_flotilla_2": return underAttack?-20:12;
                case World.PortugueseFeitoriasCard:
                    int towns=own.FindAll(entity=>entity.def.id=="town"&&entity.Complete).Count;
                    return underAttack?-30:towns==0?-30:Math.Min(72,28+towns*20);
                case World.PortugueseTordesillasCard:
                    if(world.Players[player].age<3||underAttack)return -32;
                    return 24+Math.Min(42,world.UnitCountIncludingProduction(player,World.PortugueseCrossbowman)*7);
                case World.PortugueseCrossbowShipment:
                    return world.HasPortugueseOrdenanca(player)?32:enemies.Exists(e=>(e.def.tags&Tags.HeavyInfantry)!=0)?20:4;
                case World.PortugueseRoadCharterCard:
                    return world.TradeMonopolyPosts(player)>=world.TradeMonopolyRequiredPosts?78:28;
                case World.SpanishReconquistaCard:
                    return world.ReconquistaCargo(player)*12+(enemies.Exists(unit=>(unit.def.tags&Tags.Cavalry)!=0)?35:16);
                case World.SpanishTrastamaraCard:
                    if(underAttack)return -40;
                    var spanish=world.Players[player];
                    return (agePlan.Saving?78:54)+Math.Min(18,spanish.spanishAgeArrivals*5);
                case World.SpanishUnctionCard:
                    if(underAttack)return -35;
                    return own.Exists(entity=>entity.def.id=="missionary")?68:soldiers>=6?46:18;
                case "card_river_imperial_exchange": return own.FindAll(e=>e.Complete&&e.def.id=="bank").Count>=2?32:-20;
                case "card_river_stadswacht_charter":
                    return own.Exists(e=>e.def.id=="halberdier")&&enemies.Exists(e=>(e.def.tags&Tags.Cavalry)!=0)?32:-16;
                case "card_ottoman_flight_archery":
                    return Mathf.Min(42,world.UnitCountIncludingProduction(player,"azap")*3+
                        world.UnitCountIncludingProduction(player,World.CavalryArcher)*6);
                case "card_ottoman_akincis":
                    return world.UnitCountIncludingProduction(player,World.CavalryArcher)>=3?34:-12;
                case World.ServiceRetinuesCard:
                    int riders=world.UnitCountIncludingProduction(player,World.CavalryArcher);
                    return riders>=2?Mathf.Min(42,10*riders):-28;
                case World.SovnyaCard:
                    int meleeLine=world.UnitCountIncludingProduction(player,World.CavalryArcher)*4+
                        world.UnitCountIncludingProduction(player,World.RussianPoleGuard)*3+
                        world.UnitCountIncludingProduction(player,World.Strelet);
                    return meleeLine>=9?Mathf.Min(36,meleeLine)+(underAttack?9:0):-22;
                case "coast_royal_rocket_5":
                case "card_ottoman_matrakci_school":
                    return own.Exists(e=>e.Complete&&e.def.id=="barracks")?28:-10;
                case "card_ottoman_grenade_launchers":
                    return world.UnitCountIncludingProduction(player,World.Humbaraci)>=3?38:-16;
                case "card_ottoman_acemi_oglan":
                    return own.Exists(e=>e.Complete&&(e.def.id=="barracks"||e.def.id=="foundry"))?25:-10;
                case World.OttomanCityDefenseCard:
                case World.TownMilitiaCard: return underAttack&&soldiers<6?72:0;
                case "ottoman_imperial_foundry_4": return enemies.Exists(e=>e.def.kind==EntityKind.Building)?50:10;
                case "ottoman_field_imams_4":
                    if(own.Exists(e=>e.def.id=="imam"))return -30;
                    return own.FindAll(e=>e.Military&&e.def.canReceiveHealing&&e.hp<world.MaxHp(e)*.65f).Count>=3?37:-16;
                case "card_ottoman_siege_establishment":
                    return own.Exists(e=>e.Complete&&e.def.id=="factory"&&e.factoryMode=="artillery")?36:-22;
                case "card_spanish_gold": return underAttack?-30:42;
                case "card_german_germantown_farmers": return underAttack?-16:40;
                case "card_swedish_blueberries":case "card_swedish_engelsberg":case "card_swedish_northern_forests":
                    return underAttack?-16:Mathf.Min(40,own.FindAll(e=>e.Complete&&e.def.id==World.Torp).Count*12);
                case "japanese_renpeikan_dojo_3":case "japanese_genbukan_dojo_3":
                    return underAttack?-35:own.Exists(e=>e.def.id==World.Dojo||e.def.id==World.DojoRickshaw)?26:70;
                default: return 0;
            }
        }
        private void FundLeagueSurplus(EntityState market,Cost reserve)
        {
            if(market?.Complete!=true)return;
            int best=world.TreatyRemainingSeconds<=25?99:259;
            ResourceKind chosen=ResourceKind.None;
            foreach(var resource in new[]{ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin})
            {
                int points=world.CommerceContractQuote(player,resource);
                if(points<=best||world.CommerceContractReason(player,market,resource)!=""||
                    !CanSpend(World.CommerceContractCost(resource),reserve))continue;
                chosen=resource;
                best=points;
            }
            if(chosen!=ResourceKind.None)
                Send(new GameCommand{kind=CommandKind.FundCommerceContract,actors=new[]{market.id},item=World.CommerceContractItem(chosen)});
        }

        internal CommandResult RespondToTacticalRequest(int requester,AllyTactic tactic,EntityState building)
            =>armyPlan.AcceptAllyTactic(requester,tactic,building,medicalSupport,revolution);

        internal CommandResult RespondToNavalAttack(int requester,Vector2 point)
            =>waterEconomy.AcceptAllyNavalAttack(requester,point);

        internal CommandResult RespondToAidRequest(int recipient,ResourceKind resource,int amount)
        {
            var cost=World.ResourceCost(resource,amount);
            if(!world.CanAfford(player,cost))return CommandResult.Fail("Ally has no spare "+resource.ToString().ToLowerInvariant());
            var plan=continuity.Evaluate();
            var workerReserve=world.UnitCost(player,world.WorkerDefinition(player))*2;
            var reserve=plan.ProtectedReserve(agePlan.Reserve+revolution.Reserve+workerReserve);
            if(plan.TownRecovery||plan.TownAtRisk||!AiResourceContinuity072.CanSpend(world,player,cost,reserve))
                return CommandResult.Fail("Ally needs those resources for its own settlement");
            var transferred=world.Issue(new GameCommand{player=player,kind=CommandKind.SendAllyAid,
                target=recipient,index=(int)resource,count=amount});
            return transferred.accepted
                ?CommandResult.Ok($"Player {player+1} sent {World.AllyAidArrival(amount,world.Players[player].age)} {resource.ToString().ToLowerInvariant()}")
                :transferred;
        }

        bool TryDevelopment(List<EntityState> own,EntityDef worker,TechDef path,Cost price,Cost reserve,bool underAttack)
        {
            var town=own.Find(e=>e.def.id=="town"&&e.Alive&&e.Complete&&
                (e.queue.Count==0||e.queue.Count==1&&e.queue[0].kind=="Train"&&e.queue[0].item==worker.id));
            if(town==null)return false;
            var plan=continuity.Evaluate();
            if(plan.TownRecovery||plan.TownAtRisk)return false;
            if(underAttack)reserve+=new Cost(120,0,0);
            var budget=plan.ProtectedReserve(reserve);
            // A sheltered workforce cannot build the projected estate or trade route.
            // Let the town use stock already on hand while keeping repairs, housing
            // and a defensive unit funded. Never sell from this emergency margin.
            if(world.CanAfford(player,price)&&own.Exists(e=>e.Worker&&e.garrisonedIn!=0))
            {
                int sheltered=0,working=0;
                foreach(var settler in own)if(settler.Worker)
                {
                    if(settler.garrisonedIn!=0)sheltered++;else working++;
                }
                if(sheltered>working)
                    budget=reserve+plan.RepairReserve+new Cost(0,world.EntityCost(player,world.HousingDefinition(player)).wood,60);
            }
            // Only sell surplus when the current quote pays for the complete order.
            if(world.Players[player].resources.coin<price.coin&&world.ProductionReason(player,town,path.id,true).StartsWith("Need ",StringComparison.Ordinal))
                AiMarket073.FundResearch(world,player,own,price,budget);
            if(!AiResourceContinuity072.CanSpend(world,player,price,budget)||world.ProductionReason(player,town,path.id,true)!="")return false;
            return Send(new GameCommand{kind=CommandKind.Research,actors=new[]{town.id},item=path.id}).accepted;
        }

        private bool CanSpend(Cost cost,Cost reserve,string consumer="",bool urgentDefense=false)
        {
            if(!world.CanAfford(player,cost))return false;
            var plan=continuity.Evaluate();
            // A visible ranged raid and a weak home army may use food/coin
            // for its cavalry counter. Recovery wood remains protected, and
            // this exception never applies to construction or research.
            if(urgentDefense&&!plan.TownRecovery)
            {
                plan.Reserve.food=0;
                plan.Reserve.coin=plan.TradeBootstrap||plan.LedgerBootstrap?
                    Math.Min(plan.Reserve.coin,world.Rules.Tech("cargo_ledgers").cost.coin):0;
            }
            return AiResourceContinuity072.CanSpend(world,player,cost,plan.ProtectedReserve(reserve,consumer));
        }
        private float CounterScore(EntityDef unit,List<EntityState> visible)
        {
            float score=unit.id=="musketeer"?35:unit.id=="hussar"?25:20;
            if(unit.id=="escort"||unit.id=="shield_guard"||unit.id=="janissary")score=38;
            if(unit.id=="cuirassier")score=38;
            if(unit.id is World.PolishFrontierArcher or World.PolishOrderFootman or World.PolishLegionLine)score=42;
            if(unit.id==World.PolishLancer)score=36;
            if(unit.id==World.PolishMarksman)score=36;
            if(unit.id==World.PolishHonved)score=32+Math.Min(4,visible.FindAll(e=>(e.def.tags&Tags.Mercenary)!=0).Count)*6;
            if(unit.id is World.PolishMagyarHussar or World.PolishSharpshooter or World.PolishPulaskiUhlan)score=40;
            if(unit.id=="abus")score=36;
            if(unit.id=="azap")score=24+Math.Min(4,visible.FindAll(enemy=>(enemy.def.tags&Tags.Cavalry)!=0).Count)*10;
            if(unit.id=="deli")score=25;
            if(unit.id=="humbaraci")score=16+Math.Min(4,visible.FindAll(enemy=>enemy.def.kind==EntityKind.Building||
                (enemy.def.tags&Tags.Artillery)!=0).Count)*9;
            if(unit.id=="cassador")score=30;
            if(unit.id=="rodelero"||unit.id=="lancer")score=30;
            if(unit.id is World.SpanishCrossbowman or World.PortugueseCrossbowman)score=37;
            if(unit.id==World.PortugueseOrdinanceRifleman)score=42;
            if(unit.id=="carolean"||unit.id=="leather_cannon")score=36;
            if(unit.id=="ashigaru")score=35;
            if(unit.id=="yumi"||unit.id=="samurai"||unit.id=="naginata")score=30;
            if(unit.id==World.Yabusame||unit.id==World.CavalryArcher)score=28;
            if(unit.id=="meiji_musketeer")score=35;
            if(unit.id=="meiji_rifleman"||unit.id=="meiji_grenadier"||unit.id=="meiji_uhlan"||unit.id=="meiji_dragoon")score=30;
            if(unit.id==World.FlamingArrow)score=37;
            if(unit.id==World.Morutaru)score=17+Math.Min(4,visible.FindAll(enemy=>enemy.def.kind==EntityKind.Building).Count)*12;
            if(unit.id==World.MahoutLancer)
                score=24+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&Tags.Infantry)!=0).Count)*6;
            if(unit.id==World.Howdah)
                score=24+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&(Tags.Cavalry|Tags.Artillery))!=0).Count)*6;
            if(unit.id is World.FlailElephant or World.SiegeElephant)
                score=13+Math.Min(3,visible.FindAll(enemy=>enemy.def.kind==EntityKind.Building).Count)*13;
            if(unit.id==World.SiegeElephant)
                score+=Math.Min(3,visible.FindAll(enemy=>enemy.def.waterborne||(enemy.def.tags&Tags.Artillery)!=0).Count)*9;
            if(unit.id==World.Strelet)score=39;
            if(unit.id==World.RussianMusketeer)score=33;
            if(unit.id=="malta_warden")
                score=34+Math.Min(5,visible.FindAll(enemy=>enemy.def.damageKind==DamageKind.Ranged).Count)*3;
            if(unit.id==World.ItalianBillman)
                score=28+Math.Min(4,visible.FindAll(enemy=>(enemy.def.tags&(Tags.Cavalry|Tags.HeavyInfantry))!=0).Count)*6;
            if(unit.id==World.AztecCausewayGuard)
                score=33+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&Tags.Cavalry)!=0).Count)*7;
            if(unit.id==World.AztecLakeBowman)
                score=35+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&Tags.HeavyInfantry)!=0).Count)*5;
            if(unit.id==World.HaudGuard)
                score=34+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&Tags.Cavalry)!=0).Count)*7;
            if(unit.id is World.HaudArcher or World.HaudMarksman)
                score=(unit.id==World.HaudMarksman?38:35)+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&Tags.HeavyInfantry)!=0).Count)*5;
            if(unit.id==World.IncaGuard)
                score=34+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&Tags.Cavalry)!=0).Count)*7;
            if(unit.id==World.IncaBowman)
                score=34+Math.Min(5,visible.FindAll(enemy=>(enemy.def.tags&Tags.HeavyInfantry)!=0).Count)*5;
            if(unit.id==World.IncaSlinger)
                score=31+Math.Min(4,visible.FindAll(enemy=>(enemy.def.tags&Tags.Artillery)!=0||enemy.def.kind==EntityKind.Building).Count)*6;
            if(unit.id==World.IncaCordThrower)
            {
                int mounts=visible.FindAll(enemy=>World.IsCordBindTarget(enemy.def)).Count;
                int throwers=world.UnitCountIncludingProduction(player,unit.id);
                score=25+Math.Min(4,mounts)*17-Math.Max(0,throwers-2)*7;
            }
            if(unit.id==World.IncaMaulguard)
            {
                int infantry=visible.FindAll(enemy=>!enemy.def.waterborne&&(enemy.def.tags&Tags.Infantry)!=0&&
                    enemy.def.damageKind==DamageKind.Melee).Count;
                int maulguards=world.UnitCountIncludingProduction(player,unit.id);
                score=33+Math.Min(6,infantry)*7-Math.Max(0,maulguards-2)*8;
            }
            if(unit.id==World.IncaRavineRunner)
            {
                int runners=world.UnitCountIncludingProduction(player,unit.id);
                int guns=visible.FindAll(enemy=>(enemy.def.tags&Tags.Artillery)!=0&&!enemy.def.waterborne).Count;
                score=31+(runners<2?6:0)+Math.Min(guns,3)*(runners<7?12:4)-Math.Max(0,runners-guns*2-2)*3;
            }
            if(unit.id==World.RussianPoleGuard)
                score=27+Math.Min(4,visible.FindAll(enemy=>(enemy.def.tags&Tags.Cavalry)!=0).Count)*9;
            if(unit.id=="fulani_archer")score=37;
            if(unit.id=="hausa_raider")score=33;
            if(unit.id=="lifidi_knight")score=36;
            if(unit.id is World.LakotaCetanBow or World.LakotaAxeRider)score=35;
            if(unit.id is World.LakotaBowRider or World.LakotaClubWarrior)score=32;
            if(unit.id is World.LakotaRifleRider or World.LakotaTokala)score=38;
            if(unit.id=="maigadi")score=36;
            if(unit.id=="hausa_akan_musketeer"||unit.id=="hausa_berber_camel")score=30;
            if(unit.id==World.Gascenya)score=37;
            if(unit.id==World.ShotelWarrior)score=34;
            if(unit.id==World.Neftenya||unit.id==World.OromoWarrior)score=38;
            if(unit.id==World.EthiopianPortugueseMusketeer||unit.id==World.EthiopianSomaliJavelin)score=35;
            if(unit.id==World.SebastopolMortar)score=32;
            if(unit.id=="cossack")score=30;
            if(unit.id=="oprichnik")
                score=18+Math.Min(4,visible.FindAll(enemy=>enemy.Worker||enemy.def.kind==EntityKind.Building).Count)*7;
            if(unit.id==World.Uhlan||unit.id=="doppelsoldner"||unit.id=="war_wagon")score=30;
            if(unit.id=="convoy_gunner")score=36;
            if(unit.id=="outrider")score=30;
            if(unit.repairArtillery)score=world.UnitCountIncludingProduction(player,"cannon")+world.UnitCountIncludingProduction(player,"culverin")>0?40:8;
            bool portugueseArtillery=world.Players[player].civilization==World.Portuguese&&
                (unit.id=="cannon"||unit.id=="organ_gun"||unit.id=="mortar");
            if(portugueseArtillery)score=PortugueseArtilleryScore(unit.id,visible);
            else foreach(var enemy in visible)
            {
                if(!enemy.Military||(enemy.def.tags&Tags.Explorer)!=0)continue;
                if((unit.id=="hussar"||unit.id=="deli"||unit.id=="cuirassier"||unit.id==World.Uhlan||unit.id=="naginata"||unit.id=="meiji_uhlan"||unit.id=="cossack")&&(enemy.def.tags&Tags.LightInfantry)!=0)score+=18;
                var bonuses=unit.id is World.LakotaAxeRider or World.LakotaTokala or World.LakotaClubWarrior||unit.id=="rodelero"||unit.id=="lancer"||unit.id=="doppelsoldner"||unit.id==World.Uhlan||unit.id=="ashigaru"||unit.id=="samurai"||unit.id=="naginata"||unit.id=="meiji_musketeer"||unit.id=="meiji_uhlan"||unit.id==World.MahoutLancer||unit.id==World.RussianMusketeer||unit.id=="cossack"||unit.id=="oprichnik"||unit.id=="hausa_raider"||unit.id=="lifidi_knight"||unit.id=="hausa_akan_musketeer"||unit.id==World.Gascenya||unit.id==World.EthiopianPortugueseMusketeer?
                    unit.meleeBonuses:unit.bonuses;
                foreach(var bonus in bonuses)if((bonus.tags&enemy.def.tags)!=0)score+=8*(bonus.multiplier-1);
                foreach(var bonus in unit.rangedBonuses)if((bonus.tags&enemy.def.tags)!=0)score+=8*(bonus.multiplier-1);
            }
            return score-world.UnitCountIncludingProduction(player,unit.id)*5;
        }
        private bool TryTownLevy(EntityState town,int raiders,Cost reserve)
        {
            TechDef choice=null;
            foreach(var levy in world.TownLevyOptions(player))
            {
                if(levy.levyCount>6&&raiders<7)continue;
                if(world.ProductionReason(player,town,levy.id,research:true)==""&&
                    CanSpend(world.ResearchCost(levy,player),reserve,urgentDefense:true))choice=levy;
            }
            return choice!=null&&Send(new GameCommand{kind=CommandKind.Research,actors=new[]{town.id},item=choice.id}).accepted;
        }

        private static float PortugueseArtilleryScore(string unit,List<EntityState> visible)
        {
            int infantry=0,structures=0;
            foreach(var enemy in visible)
            {
                if(enemy.def.kind==EntityKind.Building)structures++;
                else if(enemy.Military&&(enemy.def.tags&Tags.Infantry)!=0)infantry++;
            }
            infantry=Math.Min(6,infantry);structures=Math.Min(3,structures);
            if(unit=="organ_gun")return 32+8*infantry;
            if(unit=="mortar")return 16+14*structures;
            return 34+4*infantry+5*structures;
        }

        private CommandResult Send(GameCommand c)
        {c.player=player;var result=world.Issue(c);if(result.accepted)continuity.InvalidateSourceSurvey();return result;}
    }
}
