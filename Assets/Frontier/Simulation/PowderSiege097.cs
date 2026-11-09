using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static class PowderSiege097
    {
        public const string Id="campaign_powder_siege097",ArmyGroup="siege-force";
        public const string Powder="powder-foundry";
        public const float PowderDeadline=72,HoldSeconds=34;
        public const int Seed=902097;
        private static readonly Vector2 Camp=new Vector2(24,61);
        private static readonly Vector2 Roadblock=new Vector2(46,61);

        public static GuidedPlayDefinition Definition()=>new GuidedPlayDefinition
        {
            Id=Id,AuthoredScenarioId=Id,MapId=MapTopology.Scenario,Seed=Seed,
            PlayerCivilization="france",EnemyCivilization="ottoman",StartingAge=3,Kind=GuidedPlayKind.Campaign,TimeLimit=480,
            Title="战役：断火围城",
            Description="率法国军队守住山口大道，再攻下奥斯曼堡垒。可分兵焚毁北侧火药库，阻断敌方炮兵增援。",
            StartingSetupDescription="时代 III。法国已有守军、两门野战炮和两名骠骑兵。探路者已侦察到北侧火药库；奥斯曼突击队沿大道进攻，火药库将在 72 秒派出两门敌炮。守住营地，摧毁双塔。",
            NextId="",UnlockAfterId="",
            Stages=Array.AsReadOnly(new[]{
                new GuidedPlayStage{Id="hold",Title="守住大道",Goal=GuidedPlayGoal.ScenarioObjective,Required=HoldSeconds,
                    Instruction="将至少四名初始步兵带入标记并守住 34 秒，敌人进入会清零。可同时让野战炮和骠骑兵沿北侧袭击火药库。"},
                new GuidedPlayStage{Id="fort-south",Title="攻破南瞭望塔",Goal=GuidedPlayGoal.ScenarioObjective,Required=1,
                    Instruction="用野战炮攻击东侧南塔，步兵掩护，骠骑兵可截击增援炮。"},
                new GuidedPlayStage{Id="fort-north",Title="攻破北瞭望塔",Goal=GuidedPlayGoal.ScenarioObjective,Required=1,
                    Instruction="摧毁东侧北塔。两座瞭望塔均摧毁后打通大道，后方营地必须保住。"}
            })
        };

        public static ScenarioDocument Build(RuleCatalog rules)
        {
            var d=new ScenarioDocument
            {
                id=Id,seed=Seed,rulesHash=SnapshotCodec.RulesHash(rules),name="断火围城",
                description="法国部队在山口大道迎战奥斯曼军。北侧火药库决定敌方是否能派出野战炮，东侧双塔控制通路。",
                enableElimination=false,
                starts=new[]{
                    new ScenarioStart{player=0,team=0,age=3,civilization="france",initialResources=new Cost(360,240,300),
                        town=Camp,explorer=new Vector2(48,75),workers=new[]{new Vector2(18,55),new Vector2(20,54),new Vector2(22,53),
                            new Vector2(16,57),new Vector2(16,61),new Vector2(18,64)}},
                    new ScenarioStart{player=1,team=1,age=3,civilization="ottoman",initialResources=new Cost(),
                        town=new Vector2(113,64),explorer=new Vector2(113,75)}
                }
            };
            ShapeTerrain(d);
            d.resources=Resources();

            var positions=new List<ScenarioPlacement>{
                Put("home-watch","tower",0,34,50),Put("home-barracks","barracks",0,23,72),
                Put("home-foundry","foundry",0,26,46),Put("home-house","house",0,14,67),
                Put("home-house-east","house",0,28,79),
                Put(Powder,"foundry",1,67,83),
                Put("powder-guard-a","janissary",1,69,88),Put("powder-guard-b","janissary",1,71,85),
                Put("redoubt-south","tower",1,90,57),Put("redoubt-north","tower",1,94,68),
                Put("redoubt-guard-a","janissary",1,96,57),Put("redoubt-guard-b","janissary",1,99,65),
                Put("redoubt-guard-c","pike",1,98,53),Put("redoubt-guard-d","pike",1,99,70),
                Put("siege-gun-a","cannon",0,39,76),Put("siege-gun-b","cannon",0,41,76),
                Put("flank-hussar-a","hussar",0,39,79),Put("flank-hussar-b","hussar",0,42,79)
            };
            var infantry=new string[10];
            for(int i=0;i<infantry.Length;i++)
            {
                infantry[i]="siege-infantry-"+i;
                string unit=i<5?"musketeer":i<8?"pike":"skirmisher";
                positions.Add(Put(infantry[i],unit,0,31+i%3*2,57+i/3*2));
            }
            d.objects=positions.ToArray();
            d.groups=new[]{
                Group(ArmyGroup,infantry),Group("siege-guns","siege-gun-a","siege-gun-b"),
                Group("flank-cavalry","flank-hussar-a","flank-hussar-b")
            };
            d.regions=new[]{new ScenarioRegion{id="roadblock",center=Roadblock,size=new Vector2(14,18)}};
            d.objectives=new[]{
                new ScenarioObjective{id="hold",title="守住大道",description="至少四名初始步兵坚守标记 34 秒，敌人进入会清零。",
                    kind="hold_region",objectId=ArmyGroup,regionId="roadblock",amount=4,holdSeconds=HoldSeconds,deadline=180},
                new ScenarioObjective{id="fort-south",title="攻破南瞭望塔",description="摧毁东侧较南的奥斯曼瞭望塔。",
                    kind="destroy_object",objectId="redoubt-south",prerequisites=new[]{"hold"},deadline=280},
                new ScenarioObjective{id="fort-north",title="攻破北瞭望塔",description="摧毁东侧较北的奥斯曼瞭望塔。",
                    kind="destroy_object",objectId="redoubt-north",prerequisites=new[]{"hold"},deadline=280},
                new ScenarioObjective{id="powder",title="支线：焚毁火药库",description="72 秒内摧毁北侧火药库，阻止奥斯曼野战炮出动。",
                    kind="destroy_object",objectId=Powder,required=false,deadline=PowderDeadline}
            };
            d.triggers=new[]{
                Trigger("road-attack",new ScenarioCondition{kind="time",time=9},
                    Spawn("road-infantry","janissary",4,66,62),Advance("road-infantry",Roadblock),
                    Spawn("road-cavalry","hussar",2,62,54),Advance("road-cavalry",Roadblock),
                    Message("奥斯曼步兵和骑兵正在逼近大道。长枪兵守前排，火枪兵和散兵在后方射击。")),
                Trigger("powder-denied",new ScenarioCondition{kind="objective_complete",objectiveId="powder"},
                    Message("火药库已毁。奥斯曼野战炮无法开拔。")),
                Trigger("artillery-relief",new ScenarioCondition{kind="objective_failed",objectiveId="powder"},
                    Spawn("relief-guns","cannon",2,77,60),Advance("relief-guns",Camp),
                    Message("奥斯曼两门野战炮已经出发，正沿大道向法国营地推进。可用骑兵切入。")),
                Trigger("line-secured",new ScenarioCondition{kind="objective_complete",objectiveId="hold"},
                    new ScenarioAction{kind="disable_trigger",triggerId="line-loss"},
                    Message("大道已稳住。摧毁东侧双塔，保住后方营地。")),
                Trigger("line-loss",new ScenarioCondition{kind="units_lost",objectId=ArmyGroup,amount=7},
                    new ScenarioAction{kind="lose",message="可守住大道的初始步兵已不足四名。"}),
                Trigger("camp-loss",new ScenarioCondition{kind="object_dead",objectId="start-0-town"},
                    new ScenarioAction{kind="lose",message="法国营地失守。"})
            };
            string reason=ScenarioCompiler.Validate(d,rules,2);
            if(reason!="")throw new InvalidOperationException(Id+": "+reason);
            return d;
        }

        private static void ShapeTerrain(ScenarioDocument d)
        {
            for(int z=0;z<=128;z++)for(int x=0;x<=128;x++)
            {
                float banks=Mathf.Max(Mathf.Clamp01((36-z)/30f),Mathf.Clamp01((z-99)/24f));
                float ridge=Mathf.SmoothStep(0,1,banks)*Mathf.SmoothStep(.75f,3.8f,Mathf.Clamp01((x-28)/54f));
                d.heightsCm[x+z*129]=Mathf.RoundToInt(ridge*100);
                if(x==128||z==128)continue;
                float road=61-Mathf.Clamp(x-49,0,50)*.055f;
                float serviceLane=67+Mathf.Clamp(x-45,0,22)*.72f;
                bool isRoad=x>21&&x<109&&Mathf.Abs(z-road)<2.4f;
                bool isServiceLane=x>44&&x<70&&Mathf.Abs(z-serviceLane)<1.6f;
                d.surfaces[x+z*128]=isRoad||isServiceLane?1:banks>.72f?3:0;
            }
        }

        private static ScenarioPlacement[] Resources()
        {
            var resources=new List<ScenarioPlacement>{Put("home-coin","mine",-1,15,47,1600)};
            for(int i=0;i<5;i++)resources.Add(Put("home-food-"+i,"deer",-1,9+i*2,55,300));
            for(int i=0;i<12;i++)resources.Add(Put("home-timber-"+i,"tree",-1,10+i%6*2,82+i/6*3,250));
            for(int i=0;i<9;i++)resources.Add(Put("north-timber-"+i,"tree",-1,49+i%5*2,99+i/5*3,250));
            for(int i=0;i<9;i++)resources.Add(Put("south-timber-"+i,"tree",-1,48+i%5*2,37+i/5*3,250));
            return resources.ToArray();
        }

        private static ScenarioPlacement Put(string id,string definition,int owner,float x,float z,float remaining=-1)
            =>new ScenarioPlacement{id=id,definition=definition,owner=owner,position=new Vector2(x,z),remaining=remaining};
        private static ScenarioGroup Group(string id,params string[] members)=>new ScenarioGroup{id=id,objectIds=members};
        private static ScenarioTrigger Trigger(string id,ScenarioCondition condition,params ScenarioAction[] actions)
            =>new ScenarioTrigger{id=id,conditions=new[]{condition},actions=actions};
        private static ScenarioAction Spawn(string group,string definition,int count,float x,float z)
            =>new ScenarioAction{kind="spawn",player=1,objectId=group,definition=definition,count=count,point=new Vector2(x,z)};
        private static ScenarioAction Advance(string group,Vector2 point)
            =>new ScenarioAction{kind="order_attack_move",player=1,objectId=group,point=point};
        private static ScenarioAction Message(string message)=>new ScenarioAction{kind="message",message=message};
    }
}
