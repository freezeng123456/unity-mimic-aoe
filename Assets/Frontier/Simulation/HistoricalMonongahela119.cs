using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static class HistoricalMonongahela119
    {
        public const string Id="history_monongahela_1755", ArmyGroup="withdrawal-column", Evacuees="wounded-party";
        public const string Screen="screen", Evacuate="evacuate", Withdraw="withdraw";
        public const int Seed=902119;
        const int MinimumSoldiers=5, MinimumEvacuees=3;
        const float ScreenSeconds=12;
        const string ScreenZone="east-screen", EvacuationZone="west-aid-station", WithdrawalZone="west-rally";
        static readonly Vector2 ScreenPoint=new Vector2(89,65);
        static readonly Vector2 EvacuationPoint=new Vector2(35,73);
        static readonly Vector2 WithdrawalPoint=new Vector2(39,60);

        public static GuidedPlayDefinition Definition()=>new GuidedPlayDefinition
        {
            Id=Id,AuthoredScenarioId=Id,MapId=MapTopology.Scenario,Seed=Seed,
            PlayerCivilization="coast",EnemyCivilization="france",StartingAge=3,Kind=GuidedPlayKind.HistoricalBattle,TimeLimit=300,
            Title="1755 · 莫农加希拉河撤退",
            Description="英军在林道遇袭。收拢后卫，护送伤员过河，再让后卫退回西岸。",
            StartingSetupDescription="1755 年 7 月 9 日，法国部队和原住民盟军在通往迪凯纳堡的林道击溃英军。关卡从英军撤退开始，河岸和部队配置为玩法改编。你指挥十名初始后卫和四名伤员，河西设有接应营地。",
            NextId="",UnlockAfterId="",
            Stages=Array.AsReadOnly(new[]{
                new GuidedPlayStage{Id=Screen,Title="稳住东岸",Goal=GuidedPlayGoal.ScenarioObjective,Required=ScreenSeconds,
                    Instruction="让至少五名初始后卫进入东岸标记并坚守 12 秒。敌军踏入时，坚守计时会重新开始。"},
                new GuidedPlayStage{Id=Evacuate,Title="护送伤员过河",Goal=GuidedPlayGoal.ScenarioObjective,Required=MinimumEvacuees,
                    Instruction="选中四名伤员，把至少三人经木桥送到西岸救护站。后卫可以留在东岸抵挡追兵。"},
                new GuidedPlayStage{Id=Withdraw,Title="撤回后卫",Goal=GuidedPlayGoal.ScenarioObjective,Required=MinimumSoldiers,
                    Instruction="让至少五名初始后卫过桥抵达西岸集结点，同时保住救护站旁的接应营地。"}
            })
        };

        public static ScenarioDocument Build(RuleCatalog rules)
        {
            var document=new ScenarioDocument
            {
                id=Id,seed=Seed,rulesHash=SnapshotCodec.RulesHash(rules),name="莫农加希拉河撤退",
                description="从迪凯纳堡外的林道撤退，带伤员穿过河桥，保存英军后卫。",
                enableElimination=false,
                starts=new[]{
                    new ScenarioStart{player=0,team=0,age=3,civilization="coast",initialResources=new Cost(),
                        town=new Vector2(24,65),explorer=new Vector2(84,56),workers=new[]{
                            new Vector2(91,72),new Vector2(93,72),new Vector2(91,74),new Vector2(93,74)}},
                    new ScenarioStart{player=1,team=1,age=3,civilization="france",initialResources=new Cost(),
                        town=new Vector2(113,114),explorer=new Vector2(112,103)}
                },
                rivers=new[]{new ScenarioRiver{id="monongahela",points=new[]{
                    new Vector2(74,-8),new Vector2(73,18),new Vector2(60,35),new Vector2(63,52),new Vector2(64,65),
                    new Vector2(63,79),new Vector2(73,98),new Vector2(69,115),new Vector2(60,136)},
                    halfWidths=new[]{7f,7f,8f,8f,7f,8f,9f,8f,7f}}},
                bridges=new[]{new ScenarioBridge{id="retreat-crossing",center=new Vector2(64,65),
                    halfLength=11,halfWidth=4.8f,rampLength=8,height=3.2f}},
                regions=new[]{Region(ScreenZone,ScreenPoint,12,14),Region(EvacuationZone,EvacuationPoint,12,10),
                    Region(WithdrawalZone,WithdrawalPoint,12,12)},
                objectives=new[]{
                    new ScenarioObjective{id=Screen,title="稳住东岸",description="五名初始后卫守住东岸集结点 12 秒。",
                        kind="hold_region",objectId=ArmyGroup,regionId=ScreenZone,amount=MinimumSoldiers,holdSeconds=ScreenSeconds,deadline=90},
                    new ScenarioObjective{id=Evacuate,title="护送伤员过河",description="至少三名指定伤员抵达西岸救护站。",
                        kind="reach_region",objectId=Evacuees,regionId=EvacuationZone,amount=MinimumEvacuees,deadline=100,prerequisites=new[]{Screen}},
                    new ScenarioObjective{id=Withdraw,title="撤回后卫",description="至少五名初始后卫抵达西岸集结点。",
                        kind="reach_region",objectId=ArmyGroup,regionId=WithdrawalZone,amount=MinimumSoldiers,deadline=100,prerequisites=new[]{Evacuate}}
                },
                triggers=new[]{
                    Trigger("woods-pursuit",new ScenarioCondition{kind="time",time=6},
                        Spawn("woods-rifles","skirmisher",3,111,82),Advance("woods-rifles",ScreenPoint),
                        Message("法国追兵正从东北林缘逼近。让火枪兵掩护撤退路线。")),
                    Trigger("crossing-pursuit",new ScenarioCondition{kind="objective_complete",objectiveId=Screen},
                        Spawn("crossing-riders","hussar",2,110,51),Advance("crossing-riders",WithdrawalPoint),
                        Message("东岸阵线已稳住。带伤员过桥，注意东南侧赶来的骑兵。")),
                    Trigger("wounded-loss",new ScenarioCondition{kind="units_lost",objectId=Evacuees,amount=2},
                        Lose("生还的伤员不足三人，救护队未能撤出。")),
                    Trigger("rear-guard-loss",new ScenarioCondition{kind="units_lost",objectId=ArmyGroup,amount=6},
                        Lose("生还的初始后卫不足五人，撤退失败。")),
                    Trigger("camp-loss",new ScenarioCondition{kind="object_dead",objectId="start-0-town"},
                        Lose("西岸接应营地已失守。"))
                }
            };

            var column=new string[10];
            var placements=new ScenarioPlacement[column.Length];
            for(int i=0;i<column.Length;i++)
            {
                column[i]="rear-guard-"+i;
                placements[i]=new ScenarioPlacement{id=column[i],definition=i<6?"musketeer":"pike",owner=0,
                    position=new Vector2(96+i%5*2,60+i/5*3)};
            }
            document.objects=placements;
            document.groups=new[]{new ScenarioGroup{id=ArmyGroup,objectIds=column},new ScenarioGroup{id=Evacuees,
                objectIds=new[]{"start-0-worker-0","start-0-worker-1","start-0-worker-2","start-0-worker-3"}}};
            ShapeTerrain(document);
            document.resources=Woodlands(ScenarioCompiler.Compile(document,rules,2),rules.Entity("tree").radius);

            string reason=ScenarioCompiler.Validate(document,rules,2);
            if(reason!="")throw new InvalidOperationException(Id+": "+reason);
            return document;
        }

        static void ShapeTerrain(ScenarioDocument document)
        {
            var river=document.rivers[0];
            var layout=new MapLayout(MapTopology.Scenario,new[]{MapLayout.Sample(river.points,river.halfWidths)},
                Array.Empty<BridgeSpan>(),Array.Empty<Vector2>(),Array.Empty<Vector2>(),Array.Empty<Vector2>(),scenario:document);
            for(int z=0;z<=128;z++)for(int x=0;x<=128;x++)
            {
                float bank=layout.SignedBankDistance(new Vector2(x,z));
                float slope=Mathf.Clamp01((Mathf.Abs(z-65)-16)/24);
                float height=bank>=0?Mathf.SmoothStep(0,1.75f,slope)*Mathf.Clamp01(bank/8):Mathf.Max(-1.2f,bank*.55f);
                document.heightsCm[x+z*129]=Mathf.RoundToInt(height*100);
                if(x==128||z==128)continue;
                bool road=x>17&&x<113&&Mathf.Abs(z-65)<3;
                document.surfaces[x+z*128]=bank<0?2:road||bank<2.5f?1:0;
            }
        }

        static ScenarioPlacement[] Woodlands(MapLayout layout,float treeRadius)
        {
            var trees=new List<ScenarioPlacement>();
            var navigation=new GridNavigation();
            navigation.ConfigureTerrain(p=>layout.IsTerrainBlocked(p)||layout.IsWater(p)&&!layout.IsBridge(p)||layout.IsBridgeSideBarrierCell(p));
            var groves=new[]{new Vector2(23,40),new Vector2(39,89),new Vector2(84,28),new Vector2(97,86),new Vector2(98,37)};
            for(int grove=0;grove<groves.Length;grove++)for(int i=0;i<18;i++)
            {
                float x=i%6*2.2f+(i/6%2)*.7f;
                float z=i/6*3.2f+Mathf.Sin(i*2.7f)*1.1f;
                var point=groves[grove]+new Vector2(x,z);
                if(!navigation.IsWalkable(point,treeRadius))continue;
                trees.Add(new ScenarioPlacement{id="woods-"+grove+"-"+i,definition="tree",owner=-1,remaining=250,
                    position=point});
            }
            return trees.ToArray();
        }

        static ScenarioRegion Region(string id,Vector2 center,float width,float depth)
            =>new ScenarioRegion{id=id,center=center,size=new Vector2(width,depth)};
        static ScenarioTrigger Trigger(string id,ScenarioCondition condition,params ScenarioAction[] actions)
            =>new ScenarioTrigger{id=id,conditions=new[]{condition},actions=actions};
        static ScenarioAction Spawn(string id,string definition,int count,float x,float z)
            =>new ScenarioAction{kind="spawn",player=1,objectId=id,definition=definition,count=count,point=new Vector2(x,z)};
        static ScenarioAction Advance(string id,Vector2 point)
            =>new ScenarioAction{kind="order_attack_move",player=1,objectId=id,point=point};
        static ScenarioAction Message(string text)=>new ScenarioAction{kind="message",message=text};
        static ScenarioAction Lose(string text)=>new ScenarioAction{kind="lose",message=text};
    }
}
