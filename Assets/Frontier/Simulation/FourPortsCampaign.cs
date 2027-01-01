using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Frontier
{
    // These chapters use the same seeded terrain, deliveries, exports, housing,
    // combat and neutral diplomacy as a skirmish. The briefing discloses the setup.
    public static class FourPortsCampaign
    {
        public const string Pelts="ports_pelts",Pass="ports_pass",Bridge="ports_bridge",Sound="ports_sound";
        public static bool Contains(string id)=>id is Pelts or Pass or Bridge or Sound;

        public static IEnumerable<GuidedPlayDefinition> Chapters()
        {
            GuidedPlayStage Step(string id,string title,string hint,int amount=1)=>new GuidedPlayStage{
                Goal=GuidedPlayGoal.FrontierContract,Id=id,Title=title,Instruction=hint,Required=amount};
            GuidedPlayDefinition Chapter(string id,string next,string previous,string map,string civ,string rival,
                string title,string description,string setup,Cost grant,params GuidedPlayStage[] steps)=>
                new GuidedPlayDefinition{Id=id,Kind=GuidedPlayKind.Campaign,Title=title,Description=description,
                    PlayerCivilization=civ,EnemyCivilization=rival,MapId=map,Seed=314159,
                    StartingAge=id==Pelts?2:3,TimeLimit=id==Sound?1200:900,ScenarioGrant=grant,
                    StartingSetupDescription=setup,NextId=next,UnlockAfterId=previous,Stages=Array.AsReadOnly(steps)};

            yield return Chapter(Pelts,Pass,"",MapTopology.BisonRange,"france","ottoman",
                "Four Ports I — The First Pelts","Drive bison toward camp and pay for the convoy with French furs.",
                "France, Age II. Three hunters are near the herd and two wait at the western stop. You have 400 extra wood. Every five food from hunting earns a pelt. The caravan pays at the trading post. Finish in 15 minutes.",
                new Cost(0,400,0),
                Step("hunt","Collect 12 pelts","Select the forward hunters and right-click bison or deer. Approach from the far side to drive the herd toward camp.",12),
                Step("post","Build the western post","Select the waiting hunters. Place a trading post on the marked route stop."),
                Step("payout","Sell the pelts","Defend the post until the caravan collects the pelts. Several deliveries count.",12));
            yield return Chapter(Pass,Bridge,Pelts,MapTopology.CedarPass,"coast","france",
                "Four Ports II — Through the Pass","Escort a British convoy, earn the rangers' trust and defend Cedar Pass.",
                "Britain, Age III. Two workers, four longbowmen and two pikemen wait at the pass. You have 350 extra food, 600 wood and 300 coin. Keep two soldiers near the post. Attackers arrive after you secure the alliance. Finish in 15 minutes.",
                new Cost(350,600,300),
                Step("post","Establish a foothold","Send the forward workers to build a trading post in the central settlement."),
                Step("treaty","Sign a mountain pact","Select the trading post, open the settlement and form an alliance. Move your troops beside the post."),
                Step("escort","Escort the caravan","Keep two soldiers within 10 of the post as the caravan arrives to earn 35 coin."),
                Step("repel","Hold Cedar Pass","Repel both attackers. Ask the local rangers to treat wounded troops.",2));
            yield return Chapter(Bridge,Sound,Pass,MapTopology.ThreeBridges,World.Chinese,"ottoman",
                "Four Ports III — Guns Across the River","Recruit foreign troops at China's consulate and take the middle bridge.",
                "China, Age III. Enemy guns cover the bridge. Crossbowmen and pikemen hold the west bank. You have a village, 600 extra wood, 300 coin and 280 export. Choose a partner and advance east with reinforcements. Finish in 15 minutes.",
                new Cost(0,600,300),
                Step("consulate","Build a consulate","Select a settler near the town and build a consulate in camp."),
                Step("mission","Choose a partner","Select the consulate, open diplomatic relations, choose a partner and wait for negotiations."),
                Step("arrivals","Await reinforcements","Spend export on a contingent at the consulate. Leave enough housing for the new troops."),
                Step("silence","Take the middle bridge","Cross the bridge and destroy the cannon. Use artillery priority or right-click the gun to focus fire."));
            yield return Chapter(Sound,"",Bridge,MapTopology.PearlSound,World.Portuguese,"france",
                "Four Ports IV — Sails in the Bay","Open a Portuguese fishery, enlist the island guards and close the final trade.",
                "Portugal, Age III. Two workers and two skirmishers hold the island. You have 500 extra food, 1,050 wood and 500 coin. Fishing boats add income to each island delivery. After the pact, enemy troops land in the south. Finish in 20 minutes.",
                new Cost(500,1050,500),
                Step("dock","Build a fishing port","Build a dock on the shore east of town."),
                Step("fish","Put a boat to work","Train a fishing boat at the dock and right-click a school of fish to start fishing."),
                Step("post","Open the island post","Use the island workers to build a trading post at the central settlement."),
                Step("treaty","Sign a harbor pact","Ally with the Pearl Sound settlement and prepare for attacks from the south."),
                Step("landing","Call the guards","Request guards at the settlement. Leave two population slots open."),
                Step("repel","Defend the island","Have the guards and skirmishers defeat both raiders.",2),
                Step("payout","Complete the crossing","Keep at least one fishing boat working until the island caravan pays six extra coin.",6));
        }
    }

    public sealed partial class GuidedPlaySession
    {
        bool IsFourPorts=>FourPortsCampaign.Contains(Definition.Id);
        Vector2 ContractPoint
        {
            get
            {
                if(Stage==null)return state.movePoint;
                if(Stage.Id=="hunt")
                {
                    var animal=World.Entities.Where(e=>e.Alive&&e.def.id==World.LakotaBison&&World.IsVisible(0,e))
                        .OrderBy(e=>(e.position-state.movePoint).sqrMagnitude).FirstOrDefault();
                    return animal?.position??state.movePoint;
                }
                return Stage.Id switch
                {
                    "consulate" or "dock"=>state.buildPoint,
                    "mission" or "arrivals"=>ContractBuilding(World.Consulate)?.position??state.buildPoint,
                    "silence"=>state.movePoint,
                    "fish"=>ContractBuilding("dock")?.position??state.buildPoint,
                    _=>state.contactPoint
                };
            }
        }
        EntityState ContractBuilding(string type)=>World.Entities.Find(e=>e.Alive&&e.owner==0&&e.def.id==type&&e.Complete);
        int ContractTarget
        {
            get
            {
                var target=Stage?.Id switch
                {
                    "hunt"=>World.Entities.FirstOrDefault(e=>e.Alive&&e.def.id==World.LakotaBison&&e.position==ContractPoint),
                    "silence"=>World.Get(state.firstTarget),
                    "mission" or "arrivals"=>ContractBuilding(World.Consulate),
                    "fish"=>ContractBuilding("dock"),
                    _=>World.Get(state.neutralSite)
                };
                return target?.Alive==true&&World.IsVisible(0,target)?target.id:0;
            }
        }
        int[] ContractActors()
        {
            string id=Stage?.Id;
            if(id is "treaty" or "landing" or "payout")
            {
                var post=World.TradingPostAt(state.neutralSite);
                if(post?.owner==0&&post.Alive)return new[]{post.id};
            }
            if(id is "mission" or "arrivals" or "fish")
                return ContractTarget>0?new[]{ContractTarget}:Array.Empty<int>();
            if(id is "silence" or "repel" or "escort")
                return World.Entities.Where(e=>e.owner==0&&e.Alive&&e.Military&&
                    (e.def.tags&Tags.Explorer)==0).Select(e=>e.id).ToArray();
            var point=ContractPoint;
            return World.Entities.Where(e=>e.owner==0&&e.Alive&&e.Worker&&!e.def.waterborne)
                .OrderBy(e=>(e.position-point).sqrMagnitude).Take(id=="hunt"?3:2).Select(e=>e.id).ToArray();
        }

        static void ConfigureFourPorts(World w,GuidedPlayDefinition chapter,GuidedPlaySnapshot s)
        {
            Vector2 town=w.Get(s.town).position;
            var team=new List<int>();
            void Crew(string type,int count,Vector2 position)
            {
                for(int i=0;i<count;i++)
                {
                    var body=Place(w,type,0,position+Vector2.up*(i*1.8f),false);
                    if(!body.Worker){body.hold=true;team.Add(body.id);}
                }
            }
            if(chapter.Id==FourPortsCampaign.Bridge)
            {
                var crossing=w.Layout.Bridges[2];
                float mouth=crossing.HalfLength+crossing.RampLength;
                var west=crossing.Point(-mouth-4,0);
                Crew("chu_ko_nu",5,west-Vector2.up*4);
                Crew("qiang_pikeman",3,west+Vector2.left*3-Vector2.up*2);
                s.firstTarget=Place(w,"cannon",1,crossing.Point(mouth+5,0)).id;
                s.movePoint=w.Get(s.firstTarget).position;
                s.contactPoint=west;
                Place(w,World.ChineseVillage,0,town+new Vector2(-9,8));
                s.buildPoint=BuildSite(w,World.Consulate,town+new Vector2(9,4));
                w.Players[0].export=280;
            }
            else
            {
                var site=w.NeutralAllies[chapter.Id==FourPortsCampaign.Pelts?0:1];
                s.neutralSite=site.site;
                var at=w.Get(site.site).position;
                s.contactPoint=s.movePoint=s.buildPoint=at;
                var labor=w.WorkerDefinition(0).id;
                Crew(labor,2,at+Vector2.left*6);
                if(chapter.Id==FourPortsCampaign.Pelts)
                {
                    var first=w.Entities.Where(e=>e.def.id==World.LakotaBison)
                        .OrderBy(e=>(e.position-town).sqrMagnitude).First();
                    s.movePoint=first.position;
                    Crew(labor,3,s.movePoint+new Vector2(-5,0));
                }
                else if(chapter.Id==FourPortsCampaign.Pass)
                {
                    Crew("longbow",4,at+new Vector2(-4,-5));
                    Crew("pike",2,at+new Vector2(4,-1));
                    s.firstTarget=Place(w,"musketeer",1,at+new Vector2(1,24)).id;
                    s.secondTarget=Place(w,"hussar",1,at+new Vector2(-1,23)).id;
                }
                else
                {
                    Crew("cassador",2,at+new Vector2(4,-1));
                    s.buildPoint=w.Layout.DockSites[0][0];
                    s.firstTarget=Place(w,"musketeer",1,at+new Vector2(-2,-28)).id;
                    s.secondTarget=Place(w,"musketeer",1,at+new Vector2(2,-28)).id;
                }
            }
            s.workers=w.Entities.Where(e=>e.owner==0&&e.Worker).Select(e=>e.id).ToArray();
            s.soldiers=team.ToArray();
            w.Fog.Tick(w.Entities);
            w.Emit("GuidedScenarioSetup",0,s.town,chapter.StartingSetupDescription);
        }

        // Recheck the evidence that exists at each checkpoint. A current garrison or
        // standing building is not evidence of its earlier state, and may since be lost.
        static void ValidatePortsProgress(World world,GuidedPlayDefinition chapter,GuidedPlaySnapshot saved)
        {
            var events=world.Events;
            int site=saved.neutralSite;
            bool raid=chapter.Stages.Take(saved.stageIndex).Any(step=>step.Id=="treaty")&&
                (saved.status!=GuidedPlayStatus.Failed||events.Any(e=>e.kind=="GuidedRaid"&&e.message==saved.attemptId));
            Require(saved.raidIssued==raid,"settlement attack");
            foreach(var proof in saved.commands)
            {
                Require(proof.stage<=saved.stageIndex&&(proof.stage==0||proof.eventIndex>saved.stageEvents[proof.stage-1])&&
                    (proof.stage==saved.stageIndex||proof.eventIndex<saved.stageEvents[proof.stage]),"contract command order");
            }
            for(int i=0;i<saved.stageIndex;i++)
            {
                int end=saved.stageEvents[i];
                bool Issued(CommandKind kind,string item=null,int target=0)=>saved.commands.Any(proof=>
                    proof.eventIndex<end&&proof.command.kind==kind&&(item==null||proof.command.item==item)&&
                    (target==0||proof.command.target==target));
                bool Witness(string kind,Func<SimEvent,bool> match)=>
                    events.FindIndex(saved.startEventIndex,end-saved.startEventIndex,e=>e.kind==kind&&match(e))>=0;
                bool Paid(string type)=>Issued(CommandKind.Build,type)&&Witness("BuildingComplete",e=>
                    e.player==0&&world.Get(e.entity)?.def.id==type&&(type!="trade_post"||
                    (world.Get(e.entity).position-world.Get(site).position).sqrMagnitude<.01f));
                bool Lost(int id)=>Witness("Death",e=>e.entity==id&&e.target==0);
                float Sales()=>events.Skip(saved.startEventIndex).Take(end-saved.startEventIndex)
                    .Where(e=>e.kind=="RegionalDividend"&&e.player==0&&e.target==site).Sum(e=>e.amount);
                var step=chapter.Stages[i];
                bool valid=step.Id switch
                {
                    "hunt"=>saved.commands.Any(p=>p.eventIndex<end&&p.command.kind==CommandKind.Order&&p.command.order==OrderKind.Gather),
                    "post"=>Paid("trade_post"),
                    "treaty"=>Issued(CommandKind.NeutralAlliance,null,site)&&Witness("NeutralAllianceComplete",e=>e.player==0&&e.entity==site),
                    "escort"=>Sales()>=35,
                    "repel"=>raid&&Lost(saved.firstTarget)&&Lost(saved.secondTarget),
                    "payout"=>Sales()>=step.Required,
                    "consulate"=>Paid(World.Consulate),
                    "mission"=>Issued(CommandKind.ConsulateRelation)&&Witness("ConsulateRelationChanged",e=>e.player==0),
                    "arrivals"=>Issued(CommandKind.ConsulateRecruit)&&Witness("ConsulateContingentArrived",e=>e.player==0),
                    "silence"=>Lost(saved.firstTarget),
                    "dock"=>Paid("dock"),
                    "fish"=>Issued(CommandKind.Train)&&Witness("Spawn",e=>e.player==0&&world.Get(e.entity)?.def.fishingBoat==true),
                    "landing"=>Issued(CommandKind.SettlementSupport,null,site)&&Witness("SettlementSupport",e=>e.player==0&&e.entity==site),
                    _=>false
                };
                Require(valid,"trade route "+step.Id);
            }
        }

        float ContractProgress(GuidedPlayStage objective)
        {
            bool Paid(string type)=>Command(c=>c.kind==CommandKind.Build&&c.item==type)&&ContractBuilding(type)!=null;
            bool Treaty()=>Command(c=>c.kind==CommandKind.NeutralAlliance&&c.target==state.neutralSite)&&World.NeutralAt(state.neutralSite)?.owner==0;
            int EnemyLoss(int id)=>World.Get(id)?.Alive==false&&World.Events.Any(e=>e.kind=="Death"&&e.entity==id&&e.target==0)?1:0;
            float Dividends()
            {
                float paid=0;
                for(int i=state.startEventIndex;i<World.Events.Count;i++)
                {
                    var e=World.Events[i];
                    if(e.kind=="RegionalDividend"&&e.player==0&&e.target==state.neutralSite)paid+=e.amount;
                }
                return paid;
            }
            switch(objective.Id)
            {
                case "hunt":return Command(c=>c.kind==CommandKind.Order&&c.order==OrderKind.Gather)?
                    Mathf.Floor(World.Players[0].rangePelts+Dividends()):0;
                case "post":return World.TradingPostAt(state.neutralSite) is EntityState post&&post.owner==0&&post.Complete&&
                    Command(c=>c.kind==CommandKind.Build&&c.item=="trade_post")?1:0;
                case "treaty":return Treaty()?1:0;
                case "escort":return Dividends()>=35&&Treaty()?1:0;
                case "repel":return state.raidIssued&&Treaty()?EnemyLoss(state.firstTarget)+EnemyLoss(state.secondTarget):0;
                case "payout":return Dividends();
                case "consulate":return Paid(World.Consulate)?1:0;
                case "mission":return Command(c=>c.kind==CommandKind.ConsulateRelation)&&World.ActiveConsulateRelation(0)!=""?1:0;
                case "arrivals":return Command(c=>c.kind==CommandKind.ConsulateRecruit)&&
                    World.Events.Any(e=>e.kind=="ConsulateContingentArrived"&&e.player==0)?1:0;
                case "silence":return EnemyLoss(state.firstTarget);
                case "dock":return Paid("dock")?1:0;
                case "fish":return World.PearlCatch(0)>0&&Command(c=>c.kind==CommandKind.Train&&World.Rules.Entity(c.item)?.fishingBoat==true)?1:0;
                case "landing":return Command(c=>c.kind==CommandKind.SettlementSupport&&c.target==state.neutralSite)&&
                    World.Events.Any(e=>e.kind=="SettlementSupport"&&e.player==0&&e.entity==state.neutralSite)?1:0;
                default:return 0;
            }
        }
    }
}
