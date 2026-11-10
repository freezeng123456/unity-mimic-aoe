using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEngine;

// Controlled native encounter. All attacks and damage come from the game simulation.
[DefaultExecutionOrder(1000)]
public sealed class BritishMeleeReview138:MonoBehaviour
{
    public Font font;
    GameController game;string output,caption;bool recording;
    readonly List<int> british=new List<int>();
    readonly Receipt receipt=new Receipt();
    [Serializable] sealed class OrderRecord {public float time;public string kind;public int target;public bool accepted;public int[] actors;}
    [Serializable] sealed class Sample {public int frame,id,target;public float time,hp,sole;public string state,variant;public Vector2 position;public Vector3 muzzle;}
    [Serializable] sealed class Receipt
    {
        public string scope="Spawned British/Ottoman encounter with actual commands, navigation, combat and WorldView; no full-match or crowd claim.";
        public string buildGuid;
        public int frames,steps,meleeTarget,buildingTarget,rangedTarget,meleeUnitHits,meleeBuildingHits,rangedUnitHits,britishDeaths;
        public float simulationSeconds;
        public List<OrderRecord> orders=new List<OrderRecord>();public List<Sample> samples=new List<Sample>();
    }
    IEnumerator Start()
    {
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-reviewOutput");if(index<0)yield break;
        output=args[index+1];Directory.CreateDirectory(Path.Combine(output,"frames"));Application.logMessageReceived+=OnLog;
        game=GetComponent<GameController>();yield return null;
        game.enabled=false;game.Controls.enabled=false;
        game.PlayerCivilization="coast";game.OpponentCivilization="ottoman";game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;game.StartMatch();
        if(game.World==null)throw new Exception(game.Notice);var world=game.World;
        foreach(var guard in world.Entities.Where(World.Guardian).ToArray())world.Remove(guard);
        foreach(var point in world.Navigation.FormationSlots(new Vector2(69,25),3,1.7f))british.Add(world.Spawn("musketeer",0,point).id);
        var enemy=world.Spawn("janissary",1,new Vector2(83,25));receipt.meleeTarget=enemy.id;
        var house=world.Spawn("house",1,new Vector2(84,31));receipt.buildingTarget=house.id;
        EntityState distant=null;
        world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{enemy.id},order=OrderKind.Hold,point=enemy.position});
        world.Fog.Tick(world.Entities);game.Controls.RestoreSelection(british.ToArray());CameraAt(new Vector2(78,27),10);
        receipt.buildGuid=Application.buildGUID;
        Application.runInBackground=true;Application.targetFrameRate=30;QualitySettings.vSyncCount=0;Time.captureDeltaTime=1f/30;
        world.Paused=true;for(int warm=0;warm<15;warm++)yield return new WaitForEndOfFrame();world.Paused=false;
        var capture=new Texture2D(1280,720,TextureFormat.RGB24,false);var mesh=new Mesh();recording=true;
        for(int frame=0;frame<1200;frame++)
        {
            if(frame==0){caption="BRITISH INFANTRY / RANGED AND CLOSE COMBAT";Order(OrderKind.Hold,Vector2.zero);}
            if(frame==60){caption="RANGED ATTACK ON THE SELECTED JANISSARY";Order(OrderKind.Attack,enemy.position,enemy.id);}
            if(frame==180){caption="CLOSE COMBAT / APPROACH AND STRIKE";Toggle();CameraAt(new Vector2(81,26),7);}
            if(frame==360){caption="CLOSE COMBAT AGAINST THE BUILDING";Order(OrderKind.Attack,house.position,house.id);CameraAt(new Vector2(83,29),7);}
            if(frame==720){caption="DISENGAGE AND SWITCH BACK TO RANGED";Toggle();Order(OrderKind.Move,new Vector2(77,27));CameraAt(new Vector2(81,28),9);}
            if(frame==780)
            {
                // A fresh reinforcement cannot have been moved into contact by the AI
                // during the preceding building attack. The opponent AI remains active.
                distant=world.Spawn("janissary",1,new Vector2(90,29));receipt.rangedTarget=distant.id;
                world.Issue(new GameCommand{player=1,kind=CommandKind.Order,actors=new[]{distant.id},order=OrderKind.Hold,point=distant.position});
                caption="RANGED FIRE ON THE NEW REINFORCEMENT";Order(OrderKind.Attack,distant.position,distant.id);CameraAt(new Vector2(83,29),10);
            }
            if(frame==990){caption="RETREAT";Order(OrderKind.Move,new Vector2(67,25));CameraAt(new Vector2(79,28),12);}
            if(frame%3==0&&!game.Simulation.Step())throw new Exception("Review simulation stopped");
            yield return new WaitForEndOfFrame();
            if(frame%3==0)
            foreach(int id in british)
            {
                var entity=world.Get(id);var actor=game.View.GetComponentsInChildren<SkinnedUnitAnimation>(true).FirstOrDefault(a=>a.transform.parent.name=="Entity "+id);
                if(entity==null||actor==null||!actor.gameObject.activeInHierarchy)continue;
                if(actor.UsingFallbackIdle)throw new Exception("Unconfigured motion for "+id);
                var shoes=actor.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name=="Shoes");shoes.BakeMesh(mesh);
                receipt.samples.Add(new Sample{frame=frame,id=id,time=world.Time,hp=entity.hp,position=entity.position,state=actor.CurrentState.ToString(),variant=actor.CurrentVariant.ToString(),
                    target=entity.attackTarget,muzzle=actor.Muzzle.position,sole=mesh.vertices.Min(p=>shoes.transform.TransformPoint(p).y)-actor.transform.parent.position.y});
            }
            capture.ReadPixels(new Rect(0,0,1280,720),0,0);capture.Apply(false);byte[] png=capture.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(output,"frames",frame.ToString("D4")+".png"),png);
            if(frame==300||frame==510||frame==810||frame==1080)File.WriteAllBytes(Path.Combine(output,"preview-"+frame+".png"),png);
        }
        receipt.frames=1200;receipt.steps=game.Simulation.StepCount;receipt.simulationSeconds=world.Time;
        receipt.meleeUnitHits=world.Events.Count(e=>e.kind=="Damage"&&british.Contains(e.entity)&&e.target==enemy.id&&e.message=="Melee");
        receipt.meleeBuildingHits=world.Events.Count(e=>e.kind=="Damage"&&british.Contains(e.entity)&&e.target==house.id&&e.time>=12&&e.time<24);
        receipt.rangedUnitHits=world.Events.Count(e=>e.kind=="Damage"&&british.Contains(e.entity)&&e.target==distant.id&&e.message=="Ranged");
        receipt.britishDeaths=world.Events.Count(e=>e.kind=="Death"&&british.Contains(e.entity));
        File.WriteAllText(Path.Combine(output,"receipt.json"),JsonUtility.ToJson(receipt,true));File.WriteAllLines(Path.Combine(output,"events.jsonl"),world.Events.Select(e=>JsonUtility.ToJson(e)));
        if(receipt.meleeUnitHits==0||receipt.meleeBuildingHits==0||receipt.rangedUnitHits==0)throw new Exception("Expected actual melee-unit, melee-building and ranged-unit hits");
        foreach(var state in new[]{"PreparingAttack","Fire","Reloading"})if(!receipt.samples.Any(s=>s.state==state&&s.variant=="Melee"))throw new Exception("Missing melee "+state);
        Debug.Log("BRITISH_MELEE138_PASS frames="+receipt.frames+" steps="+receipt.steps);recording=false;Destroy(capture);Destroy(mesh);Application.Quit(0);
    }
    int[] Living()=>british.Where(id=>game.World.Get(id)?.Alive==true).ToArray();
    void Toggle()
    {
        var actors=Living();var result=game.Command(new GameCommand{player=0,kind=CommandKind.ToggleMode,actors=actors});
        receipt.orders.Add(new OrderRecord{time=game.World.Time,kind="ToggleMode",actors=actors,accepted=result.accepted});if(!result.accepted)throw new Exception(result.reason);
    }
    void Order(OrderKind kind,Vector2 point,int target=0)
    {
        var actors=Living();game.Controls.RestoreSelection(actors);int cursor=game.World.Events.Count;game.Controls.IssueOrder(kind,point,target);
        bool accepted=game.World.Events.Skip(cursor).Any(e=>e.kind=="Command"&&e.player==0&&e.target==target&&e.message.StartsWith(kind.ToString()));
        receipt.orders.Add(new OrderRecord{time=game.World.Time,kind=kind.ToString(),actors=actors,target=target,accepted=accepted});if(!accepted)throw new Exception(game.Notice);
    }
    void CameraAt(Vector2 point,float size)
    {game.Controls.RestoreCamera(point,size);var focus=new Vector3(point.x,game.World.SurfaceHeight(point)+.8f,point.y);game.GameCamera.transform.position=focus+new Vector3(-12,22,-20);game.GameCamera.transform.LookAt(focus);}
    void OnLog(string message,string stack,LogType type)
    {if(type!=LogType.Exception)return;File.WriteAllText(Path.Combine(output,"failure.txt"),message+"\n"+stack);Application.Quit(1);}
    void OnDestroy()=>Application.logMessageReceived-=OnLog;
    void OnGUI(){if(!recording)return;var style=new GUIStyle(GUI.skin.label){font=font,fontSize=17};style.normal.textColor=Color.white;GUI.Label(new Rect(24,110,1100,30),caption,style);}
}
