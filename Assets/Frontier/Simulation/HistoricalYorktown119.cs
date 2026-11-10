using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static class HistoricalYorktown119
    {
        public const string Id="history_yorktown_1781";
        public const string ArmyGroup="allied-column", Guns="siege-battery";
        public const string Deployment="deploy-battery", Nine="redoubt-nine", Ten="redoubt-ten";
        public const string FirstTarget="redoubt-9", SecondTarget="redoubt-10";
        public const int Seed=9021192;
        private static readonly Vector2 BatteryPosition=new Vector2(61,68);
        private static readonly Vector2 RedoubtNinePosition=new Vector2(84,70);
        private static readonly Vector2 RedoubtTenPosition=new Vector2(89,44);
        private const string BatteryRegion="first-parallel";
        private const string DeploymentTitle="部署围城炮";
        private const string NineTitle="攻破 9 号堡垒";
        private const string TenTitle="攻破 10 号堡垒";
        private const string DeploymentText="选中重炮，将至少一门移入第一道围城线的标记。让步兵走在炮组前方。";
        private const string NineText="由北侧炮位轰击 9 号堡垒，步兵掩护。";
        private const string TenText="挡住英军反击，沿南侧道路推进，侦察并摧毁 10 号堡垒。保住营地和至少一门起始重炮。";

        // An adaptation of the Franco-American assault of October 14, 1781.
        public static GuidedPlayDefinition Definition()=>new GuidedPlayDefinition
        {
            Id=Id,AuthoredScenarioId=Id,MapId=MapTopology.Scenario,Seed=Seed,
            PlayerCivilization="france",EnemyCivilization="coast",StartingAge=4,
            Kind=GuidedPlayKind.HistoricalBattle,TimeLimit=420,
            Title="1781 · 约克镇围城",
            Description="指挥法美联军部署围城炮，突破英军的 9 号和 10 号堡垒。关卡将夜间突袭与随后英军反击改编为一次连续攻坚。",
            StartingSetupDescription="时代 IV。两门重炮、两列联军步兵与前方侦察员已经就位。先部署炮兵，再逐个攻破堡垒。营地或两门起始重炮全部损失会导致失败。",
            NextId="",UnlockAfterId="",
            Stages=Array.AsReadOnly(new[]{
                Stage(Deployment,DeploymentTitle,DeploymentText),
                Stage(Nine,NineTitle,NineText),
                Stage(Ten,TenTitle,TenText)
            })
        };

        public static ScenarioDocument Build(RuleCatalog rules)
        {
            var document=new ScenarioDocument
            {
                id=Id,name="约克镇围城",seed=Seed,rulesHash=SnapshotCodec.RulesHash(rules),
                description="法美联军向约克河岸的英国堡垒推进。两列步兵掩护重炮，通过第一道围城线，再摧毁两座堡垒。",
                enableElimination=false,
                starts=new[]{
                    new ScenarioStart{player=0,team=0,age=4,civilization="france",initialResources=new Cost(),
                        town=new Vector2(29,58),explorer=new Vector2(61,70)},
                    new ScenarioStart{player=1,team=1,age=4,civilization="coast",initialResources=new Cost(),
                        town=new Vector2(99,66),explorer=new Vector2(99,78)}
                },
                regions=new[]{new ScenarioRegion{id=BatteryRegion,center=BatteryPosition,size=new Vector2(9,10)}},
                objectives=new[]{
                    new ScenarioObjective{id=Deployment,title=DeploymentTitle,description=DeploymentText,kind="reach_region",
                        objectId=Guns,regionId=BatteryRegion,deadline=110},
                    new ScenarioObjective{id=Nine,title=NineTitle,description=NineText,kind="destroy_object",
                        objectId=FirstTarget,prerequisites=new[]{Deployment},deadline=135},
                    new ScenarioObjective{id=Ten,title=TenTitle,description=TenText,kind="destroy_object",
                        objectId=SecondTarget,prerequisites=new[]{Nine},deadline=155}
                },
                triggers=new[]{
                    Trigger("battery-in-position",new ScenarioCondition{kind="objective_complete",objectiveId=Deployment},
                        Message("围城炮已进入射程。北侧是法军历史上进攻的 9 号堡垒。")),
                    Trigger("british-sortie",new ScenarioCondition{kind="objective_complete",objectiveId=Nine},
                        new ScenarioAction{kind="spawn",player=1,objectId="sortie-infantry",definition="musketeer",
                            count=4,point=new Vector2(87,57)},
                        new ScenarioAction{kind="spawn",player=1,objectId="sortie-cavalry",definition="hussar",
                            count=2,point=new Vector2(84,53)},
                        new ScenarioAction{kind="order_attack_move",player=1,objectId="sortie-cavalry",point=BatteryPosition},
                        new ScenarioAction{kind="order_attack_move",player=1,objectId="sortie-infantry",point=BatteryPosition},
                        Message("英军从两座堡垒之间反击。挡住冲向炮位的骑兵，再向 10 号堡垒推进。")),
                    Trigger("battery-lost",new ScenarioCondition{kind="object_dead",objectId=Guns},
                        new ScenarioAction{kind="lose",message="两门起始重炮均已损失，围城无法继续。"}),
                    Trigger("camp-lost",new ScenarioCondition{kind="object_dead",objectId="start-0-town"},
                        new ScenarioAction{kind="lose",message="法美联军的后方营地失守。"})
                }
            };

            ShapeTerrain(document);
            PlaceForces(document);
            string reason=ScenarioCompiler.Validate(document,rules,2);
            if(reason!="")throw new InvalidOperationException(Id+": "+reason);
            return document;
        }

        private static void PlaceForces(ScenarioDocument document)
        {
            var units=new List<ScenarioPlacement>
            {
                Place("allied-supply","house",0,new Vector2(24,65)),
                Place("allied-shelter","house",0,new Vector2(32,66)),
                Place("gun-a","heavy_cannon",0,new Vector2(47,68)),
                Place("gun-b","heavy_cannon",0,new Vector2(47,72)),
                Place(FirstTarget,"tower",1,RedoubtNinePosition),
                Place(SecondTarget,"fort",1,RedoubtTenPosition),
                Place("north-sentry-a","musketeer",1,new Vector2(86,74)),
                Place("north-sentry-b","musketeer",1,new Vector2(89,72)),
                Place("south-sentry-a","musketeer",1,new Vector2(89,50)),
                Place("south-sentry-b","musketeer",1,new Vector2(93,48)),
                Place("british-store","house",1,new Vector2(103,58)),
                Place("allied-blockade","frigate",0,new Vector2(122,25))
            };
            var infantry=new string[12];
            for(int i=0;i<infantry.Length;i++)
            {
                infantry[i]="allied-infantry-"+i;
                bool north=i<6;
                int columnIndex=i%6;
                string definition=columnIndex<4?"musketeer":north?"skirmisher":"pike";
                var point=new Vector2(52+columnIndex%3*2,north?62+columnIndex/3*2:48+columnIndex/3*2);
                units.Add(Place(infantry[i],definition,0,point));
            }
            document.objects=units.ToArray();
            document.groups=new[]{
                new ScenarioGroup{id=ArmyGroup,objectIds=infantry},
                new ScenarioGroup{id=Guns,objectIds=new[]{"gun-a","gun-b"}}
            };

            var timber=new List<ScenarioPlacement>();
            for(int i=0;i<14;i++)
            {
                timber.Add(Place("north-grove-"+i,"tree",-1,new Vector2(28+i%7*3,87+i/7*3)));
                timber.Add(Place("south-grove-"+i,"tree",-1,new Vector2(31+i%7*3,31+i/7*3)));
            }
            document.resources=timber.ToArray();
        }

        private static void ShapeTerrain(ScenarioDocument document)
        {
            var points=new[]{new Vector2(125,-8),new Vector2(122,24),new Vector2(128,57),
                new Vector2(126,89),new Vector2(124,136)};
            var widths=new[]{13f,14f,17f,15f,15f};
            document.rivers=new[]{new ScenarioRiver{id="york-river",points=points,halfWidths=widths}};
            var river=MapLayout.Sample(points,widths);
            var layout=new MapLayout(MapTopology.Scenario,new[]{river},Array.Empty<BridgeSpan>(),
                Array.Empty<Vector2>(),Array.Empty<Vector2>(),Array.Empty<Vector2>(),scenario:document);
            for(int z=0;z<=128;z++)for(int x=0;x<=128;x++)
            {
                var point=new Vector2(x,z);
                float bank=layout.SignedBankDistance(point);
                float rampart=Mathf.Max(Rampart(point,RedoubtNinePosition),Rampart(point,RedoubtTenPosition));
                document.heightsCm[x+z*129]=Mathf.RoundToInt(bank<0?Mathf.Max(-145,bank*60):rampart*45);
                if(x==128||z==128)continue;
                bool road=x>30&&x<90&&(Mathf.Abs(z-(67+(x-60)*.12f))<1.8f||Mathf.Abs(z-(48-(x-53)*.12f))<1.7f);
                bool trench=x>=56&&x<=58&&z>=41&&z<=76;
                document.surfaces[x+z*128]=bank<=0?2:bank<3||road||trench||rampart>.22f?1:0;
            }
        }

        private static float Rampart(Vector2 point,Vector2 center)
            =>Mathf.Clamp01(1-Mathf.Abs(Vector2.Distance(point,center)-7)/2);

        private static GuidedPlayStage Stage(string id,string title,string instruction)
            =>new GuidedPlayStage{Id=id,Title=title,Instruction=instruction,Goal=GuidedPlayGoal.ScenarioObjective,Required=1};
        private static ScenarioPlacement Place(string id,string definition,int owner,Vector2 position)
            =>new ScenarioPlacement{id=id,definition=definition,owner=owner,position=position};
        private static ScenarioTrigger Trigger(string id,ScenarioCondition condition,params ScenarioAction[] actions)
            =>new ScenarioTrigger{id=id,conditions=new[]{condition},actions=actions};
        private static ScenarioAction Message(string message)=>new ScenarioAction{kind="message",message=message};
    }
}
