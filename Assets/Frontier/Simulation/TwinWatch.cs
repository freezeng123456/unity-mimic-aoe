using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // An ordinary editable scenario. Hosts send this exact document; guests do
    // not generate their own map or execute any mission logic independently.
    public static class TwinWatch
    {
        public const string Id="twin-watch-335",Title="Twin Watch",Guard="both-towns";
        public const int Duration=360;
        static readonly int[] waves={50,125,200,280};
        public static int NextWave(float time)=>Array.Find(waves,at=>at>time);
        public static bool IsMission(ScenarioDocument doc)=>doc?.id==Id&&doc.starts?.Length==4&&
            doc.objectives?.Length==3&&doc.objectives[0].id==Guard&&doc.regions?.Length==2;

        public static ScenarioDocument Create(RuleCatalog rules)
        {
            var doc=ScenarioEditorSession.FromMap(rules,MapTopology.GeneratedRiver,314159,4);
            doc.id=Id;doc.name=Title;
            doc.description="Defend both original towns for six minutes or destroy both enemy towns. Hold a bridge with three allies for twenty seconds to supply both defenders.";
            doc.victoryPlayer=0;
            string[] nations={"coast","ottoman","france","swedish"};
            for(int i=0;i<4;i++)
            {
                var slot=doc.starts[i];
                slot.civilization=nations[i];slot.team=i%2;slot.age=i%2==0?3:2;
                slot.initialResources=i%2==0?new Cost(1400,1000,900):new Cost(450,310,200);
            }
            var objectives=new List<ScenarioObjective>
            {
                new ScenarioObjective{id=Guard,title="Protect both towns",description=doc.description,kind="manual"}
            };
            var triggers=new List<ScenarioTrigger>();
            ScenarioCondition Lost(int player)=>new ScenarioCondition{kind="object_dead",objectId=ScenarioCodec.StartTownId(player)};
            // Loss has precedence if both sides break on the same simulation tick.
            triggers.Add(new ScenarioTrigger{id="last-bell",matchAny=true,conditions=new[]{Lost(0),Lost(2)},
                actions=new[]{new ScenarioAction{kind="lose",message="An allied town fell"}}});
            triggers.Add(new ScenarioTrigger{id="counterstroke",conditions=new[]{Lost(1),Lost(3)},
                actions=new[]{new ScenarioAction{kind="complete_objective",objectiveId=Guard}}});
            triggers.Add(Timed("sunrise",Duration,new ScenarioAction{kind="complete_objective",objectiveId=Guard}));
            triggers.Add(Timed("vanguard",0,
                Deploy(0,"west-bow","longbow",3,doc.starts[0].town+Vector2.right*7),
                Deploy(2,"west-shot","skirmisher",3,doc.starts[2].town+Vector2.right*7)));

            var bridges=(ScenarioBridge[])doc.bridges.Clone();
            Array.Sort(bridges,(a,b)=>a.center.y.CompareTo(b.center.y));
            doc.regions=new ScenarioRegion[2];
            for(int i=0;i<2;i++)
            {
                bool north=i==1;
                string key=north?"north":"south";
                var bridge=bridges[north?bridges.Length-1:0];
                doc.regions[i]=new ScenarioRegion{id=key,center=bridge.center,size=new Vector2(17,15)};
                string goal="secure-"+key;
                objectives.Add(new ScenarioObjective{id=goal,title=north?"North bridge":"South bridge",required=false,
                    description=north?"Both allies receive 350 coin.":"Both allies receive 400 wood.",
                    player=0,regionId=key,kind="hold_region",holdSeconds=20,amount=3});
                var resource=north?ResourceKind.Coin:ResourceKind.Wood;
                int amount=north?350:400;
                triggers.Add(new ScenarioTrigger{id=key+"-convoy",
                    conditions=new[]{new ScenarioCondition{kind="objective_complete",objectiveId=goal}},
                    actions=new[]{Grant(0,resource,amount),Grant(2,resource,amount)}});
            }
            for(int i=0;i<waves.Length;i++)
            {
                AddAssault(doc,triggers,i,1,i%2==0?0:2,i==1?"deli":"janissary",i==1?4:6+i);
                AddAssault(doc,triggers,i,3,i%2==0?2:0,i==2?"leather_cannon":"carolean",i==2?3:6+i);
            }
            doc.objectives=objectives.ToArray();doc.triggers=triggers.ToArray();
            return doc;
        }

        static ScenarioTrigger Timed(string id,int seconds,params ScenarioAction[] orders)=>new ScenarioTrigger
        {id=id,conditions=new[]{new ScenarioCondition{kind="time",time=seconds}},actions=orders};
        static ScenarioAction Grant(int owner,ResourceKind kind,int amount)=>new ScenarioAction
        {kind="grant_resource",player=owner,resource=kind,amount=amount};
        static ScenarioAction Deploy(int player,string id,string unit,int count,Vector2 point)=>new ScenarioAction
        {kind="spawn",player=player,objectId=id,definition=unit,count=count,point=point};
        static ScenarioAction March(int player,string group,Vector2 point)=>new ScenarioAction
        {kind="order_attack_move",player=player,objectId=group,point=point};

        static void AddAssault(ScenarioDocument doc,List<ScenarioTrigger> triggers,int wave,int side,int target,string unit,int count)
        {
            var town=doc.starts[target].town;
            var muster=Vector2.Lerp(doc.starts[side].town,town,.19f);
            string name="column-"+wave+"-"+side;
            var orders=new List<ScenarioAction>{Deploy(side,name,unit,count,muster),March(side,name,town)};
            if(wave==waves.Length-1)
            {
                orders.Add(Deploy(side,name+"-guns","cannon",2,muster));
                orders.Add(March(side,name+"-guns",town));
            }
            triggers.Add(Timed("attack-"+name,waves[wave],orders.ToArray()));
        }
    }
}
