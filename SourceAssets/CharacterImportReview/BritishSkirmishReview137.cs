using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEngine;

// Opt-in recording of actual WorldView, navigation and combat. Normal launch
// remains playable; only -reviewOutput activates the scripted encounter.
[DefaultExecutionOrder(1000)]
public sealed class BritishSkirmishReview137 : MonoBehaviour
{
    public Font font;
    GameController game;
    string output,caption;
    bool recording;
    readonly List<int> british=new List<int>();
    readonly List<int> enemies=new List<int>();
    readonly Receipt receipt=new Receipt();
    [Serializable] sealed class OrderRecord
    { public float time;public string order,reason;public int target;public int[] actors;public bool accepted;public Vector2 point; }
    [Serializable] sealed class ActorSample
    { public int frame,id,target;public float time,hp,soleAboveRoot;public string state,order;public Vector2 position;public Vector3 muzzle; }
    [Serializable] sealed class Receipt
    {
        public string scope="Controlled spawned British versus Ottoman encounter; real commands, navigation, simulation damage and WorldView. No paid production, full-match or crowd-performance claim.";
        public string buildGuid;
        public int frames,steps,unitTarget,buildingTarget,unitHits,buildingHits,britishDeaths,meleeShots;
        public float simulationSeconds,pauseMaxDelta;
        public List<OrderRecord> orders=new List<OrderRecord>();
        public List<ActorSample> samples=new List<ActorSample>();
    }
    IEnumerator Start()
    {
        var args=Environment.GetCommandLineArgs();int argument=Array.IndexOf(args,"-reviewOutput");
        if(argument<0)yield break;
        output=args[argument+1];Directory.CreateDirectory(Path.Combine(output,"frames"));
        Application.logMessageReceived+=OnLog;
        game=GetComponent<GameController>();
        // Allow the normal controller to apply isolated user-data CLI paths first.
        yield return null;
        game.enabled=false;game.Controls.enabled=false;
        game.PlayerCivilization="coast";game.OpponentCivilization="ottoman";game.SelectedMap=MapTopology.Frontier;
        game.MatchSeed=42;game.StartMatch();
        if(game.World==null)throw new Exception("Could not start review: "+game.Notice);
        var world=game.World;
        foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
        foreach(var point in world.Navigation.FormationSlots(new Vector2(69,25),6,1.7f))
            british.Add(world.Spawn("musketeer",0,point).id);
        foreach(var point in world.Navigation.FormationSlots(new Vector2(83,26),2,2.1f))
            enemies.Add(world.Spawn("janissary",1,point).id);
        var house=world.Spawn("house",1,new Vector2(87,35));
        receipt.unitTarget=enemies[0];receipt.buildingTarget=house.id;receipt.buildGuid=Application.buildGUID;
        HoldEnemies();world.Fog.Tick(world.Entities);
        game.Controls.RestoreSelection(british.ToArray());SetCamera(new Vector2(76,28),12);
        Application.runInBackground=true;Application.targetFrameRate=30;QualitySettings.vSyncCount=0;Time.captureDeltaTime=1f/30;
        world.Paused=true;
        for(int warm=0;warm<15;warm++)yield return new WaitForEndOfFrame();
        var capture=new Texture2D(1280,720,TextureFormat.RGB24,false);var scratch=new Mesh();
        Dictionary<Transform,Vector3> frozen=null;
        recording=true;
        for(int frame=0;frame<1200;frame++)
        {
            bool pause=frame>=480&&frame<540;
            world.Paused=pause;
            if(frame==0){caption="BRITISH INFANTRY / MOVE, TARGET AND RETREAT";Order(OrderKind.Hold,Vector2.zero);}
            if(frame==60){caption="MOVE TO THE FIRING LINE";Order(OrderKind.Move,new Vector2(74,25));}
            if(frame==180){caption="ATTACK THE SELECTED JANISSARY";Order(OrderKind.Attack,world.Get(receipt.unitTarget).position,receipt.unitTarget);SetCamera(new Vector2(77,27),9.5f);}
            if(frame==360){caption="SWITCH TARGET TO THE ENEMY BUILDING";Order(OrderKind.Attack,house.position,house.id);}
            if(frame==480)
            {
                caption="PAUSED";
                frozen=game.View.GetComponentsInChildren<SkinnedUnitAnimation>().SelectMany(a=>a.GetComponentsInChildren<Transform>()).ToDictionary(t=>t,t=>t.position);
            }
            if(frame==540)caption="RESUME THE BUILDING ATTACK";
            if(frame==600)SetCamera(new Vector2(79,29),12);
            if(frame==660)
            {
                caption="OTTOMAN REINFORCEMENTS";
                foreach(var point in world.Navigation.FormationSlots(new Vector2(82,29),8,1.7f))
                {
                    var enemy=world.Spawn("janissary",1,point);enemies.Add(enemy.id);
                    int target=british.FirstOrDefault(id=>world.Get(id)?.Alive==true);
                    if(target!=0)world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{enemy.id},order=OrderKind.Attack,target=target,point=world.Get(target).position});
                }
            }
            if(frame==960){caption="RETREAT SURVIVING INFANTRY";Order(OrderKind.Move,new Vector2(67,25));SetCamera(new Vector2(74,27),13);}
            if(!pause&&frame%3==0&&!game.Simulation.Step())throw new Exception("Simulation stopped before the review ended");
            yield return new WaitForEndOfFrame();
            if(pause&&frozen!=null)
                foreach(var pair in frozen)if(pair.Key!=null)receipt.pauseMaxDelta=Mathf.Max(receipt.pauseMaxDelta,Vector3.Distance(pair.Value,pair.Key.position));
            if(frame%9==0)
                foreach(int id in british)
                {
                    var entity=world.Get(id);
                    var actor=game.View.GetComponentsInChildren<SkinnedUnitAnimation>(true).FirstOrDefault(a=>a.transform.parent.name=="Entity "+id);
                    if(entity==null||actor==null||!actor.gameObject.activeInHierarchy)continue;
                    var shoes=actor.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name=="Shoes");shoes.BakeMesh(scratch);
                    var order=entity.orders.Count>0?entity.orders.Peek():null;
                    receipt.samples.Add(new ActorSample{frame=frame,id=id,time=world.Time,hp=entity.hp,position=entity.position,state=actor.CurrentState.ToString(),
                        order=order?.kind.ToString()??"",target=order?.target??0,muzzle=actor.Muzzle.position,
                        soleAboveRoot=scratch.vertices.Min(p=>shoes.transform.TransformPoint(p).y)-actor.transform.parent.position.y});
                }
            capture.ReadPixels(new Rect(0,0,1280,720),0,0);capture.Apply(false);
            byte[] png=capture.EncodeToPNG();File.WriteAllBytes(Path.Combine(output,"frames",frame.ToString("D4")+".png"),png);
            if(frame==240||frame==420||frame==780||frame==1050)File.WriteAllBytes(Path.Combine(output,"preview-"+frame+".png"),png);
        }
        receipt.frames=1200;receipt.steps=game.Simulation.StepCount;receipt.simulationSeconds=world.Time;
        receipt.unitHits=world.Events.Count(e=>e.kind=="Damage"&&british.Contains(e.entity)&&e.target==receipt.unitTarget);
        receipt.buildingHits=world.Events.Count(e=>e.kind=="Damage"&&british.Contains(e.entity)&&e.target==receipt.buildingTarget);
        receipt.britishDeaths=world.Events.Count(e=>e.kind=="Death"&&british.Contains(e.entity));
        receipt.meleeShots=world.Events.Count(e=>e.kind=="Fire"&&british.Contains(e.entity)&&e.message=="Melee");
        File.WriteAllText(Path.Combine(output,"receipt.json"),JsonUtility.ToJson(receipt,true));
        File.WriteAllLines(Path.Combine(output,"events.jsonl"),world.Events.Select(e=>JsonUtility.ToJson(e)));
        if(receipt.unitHits==0||receipt.buildingHits==0)throw new Exception("A requested target did not receive actual damage");
        if(receipt.pauseMaxDelta>.0001f)throw new Exception("Model moved during pause");
        if(!receipt.samples.Any(s=>s.state=="Move")||!receipt.samples.Any(s=>s.state=="Reloading"))throw new Exception("Move/reload playback was not observed");
        Debug.Log("BRITISH_SKIRMISH137_PASS "+JsonUtility.ToJson(new {receipt.frames,receipt.steps}));
        recording=false;Destroy(capture);Destroy(scratch);Application.Quit(0);
    }
    void HoldEnemies()
    {
        foreach(int id in enemies)game.World.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{id},order=OrderKind.Hold,point=game.World.Get(id).position});
    }
    void Order(OrderKind order,Vector2 point,int target=0)
    {
        int[] actors=british.Where(id=>game.World.Get(id)?.Alive==true).ToArray();
        game.Controls.RestoreSelection(actors);
        int cursor=game.World.Events.Count;
        game.Controls.IssueOrder(order,point,target);
        bool accepted=game.World.Events.Skip(cursor).Any(e=>e.kind=="Command"&&e.player==0&&e.target==target&&e.message.StartsWith(order.ToString()));
        receipt.orders.Add(new OrderRecord{time=game.World.Time,actors=actors,target=target,point=point,order=order.ToString(),accepted=accepted,reason=game.Notice});
        if(!accepted)throw new Exception("Order failed: "+order+" / "+game.Notice);
    }
    void SetCamera(Vector2 point,float size)
    {
        game.Controls.RestoreCamera(point,size);
        Vector3 focus=new Vector3(point.x,game.World.SurfaceHeight(point)+.8f,point.y);
        game.GameCamera.transform.position=focus+new Vector3(-12,22,-20);
        game.GameCamera.transform.LookAt(focus);
    }
    void OnLog(string message,string stack,LogType type)
    {
        if(type!=LogType.Exception)return;
        File.WriteAllText(Path.Combine(output,"failure.txt"),message+"\n"+stack);
        Application.Quit(1);
    }
    void OnDestroy()=>Application.logMessageReceived-=OnLog;
    void OnGUI()
    {
        if(!recording)return;
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=17};style.normal.textColor=Color.white;
        GUI.Label(new Rect(24,110,1100,30),caption,style);
    }
}
