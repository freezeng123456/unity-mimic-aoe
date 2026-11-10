using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEngine;
using UnityEngine.UI;

// A small controlled same-civilization encounter, using real commands and combat.
[DefaultExecutionOrder(1000)]
public sealed class BritishTeamReview139:MonoBehaviour
{
    GameController game;string output;
    readonly List<int>[] teams={new List<int>(),new List<int>()};
    [Serializable] sealed class Receipt
    {
        public string scope="Three British musketeers per side; actual simulation and HUD, controlled camera and commands. No full-match or crowd claim.";
        public string buildGuid;public int frames,steps,blueHits,redHits,configuredActors;
        public float simulationSeconds;public bool hudPortraitMatches,sourceMaterialUntouched;
    }
    IEnumerator Start()
    {
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-reviewOutput");if(index<0)yield break;
        output=args[index+1];Directory.CreateDirectory(Path.Combine(output,"frames"));Application.logMessageReceived+=OnLog;
        game=GetComponent<GameController>();yield return null;game.enabled=false;game.Controls.enabled=false;
        game.PlayerCivilization="coast";game.OpponentCivilization="coast";game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;game.StartMatch();
        if(game.World==null)throw new Exception(game.Notice);var world=game.World;
        foreach(var guardian in world.Entities.Where(World.Guardian).ToArray())world.Remove(guardian);
        for(int owner=0;owner<2;owner++)
        for(int n=0;n<3;n++)
        {
            var entity=world.Spawn("musketeer",owner,new Vector2(73+owner*9,24+n*2));
            entity.facing=owner==0?Vector2.right:Vector2.left;teams[owner].Add(entity.id);
            Issue(owner,OrderKind.Hold,entity.position,0,new[]{entity.id});
        }
        world.Fog.Tick(world.Entities);game.Controls.RestoreSelection(new[]{teams[0][1]});CameraAt(new Vector2(77.5f,26),8);
        Application.runInBackground=true;Application.targetFrameRate=30;QualitySettings.vSyncCount=0;Time.captureDeltaTime=1f/30;
        var service=game.GetComponent<EntityPortraits>();if(service==null)service=game.GetComponentInChildren<EntityPortraits>(true);
        if(service==null)throw new Exception("Missing live HUD portrait service");
        var definition=world.Get(teams[0][0]).def;var catalog=game.View.SkinnedUnits;
        Texture blue=null,red=null;
        world.Paused=true;
        for(int warm=0;warm<30;warm++)
        {
            blue=service.Request(definition,"coast",world.Players[0].age,0,world.MapId,catalog);
            red=service.Request(definition,"coast",world.Players[1].age,1,world.MapId,catalog);
            yield return new WaitForEndOfFrame();
        }
        if(blue==null||red==null)throw new Exception("Both team portraits must render");
        SaveTexture(blue,"portrait-blue.png");SaveTexture(red,"portrait-red.png");
        var receipt=new Receipt{buildGuid=Application.buildGUID};
        receipt.hudPortraitMatches=game.GetComponentsInChildren<RawImage>(true).Any(i=>i.gameObject.activeInHierarchy&&i.enabled&&i.texture==blue);
        if(!receipt.hudPortraitMatches)throw new Exception("The selected unit HUD did not bind the authored portrait");
        foreach(var actor in game.View.GetComponentsInChildren<SkinnedUnitAnimation>(true))
        {
            int owner=Array.FindIndex(teams,t=>t.Any(id=>actor.transform.parent.name=="Entity "+id));if(owner<0)continue;
            var jacket=actor.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name=="Jacket");
            var block=new MaterialPropertyBlock();jacket.GetPropertyBlock(block,0);
            var expected=ProceduralArt.OwnerColor(owner).linear;var actual=block.GetVector("_TeamTint");
            if(block.GetFloat("_TeamTintEnabled")!=1||Vector4.Distance(actual,expected)>.001f)throw new Exception("Wrong team tint for actor");
            if(jacket.sharedMaterial.GetFloat("_TeamTintEnabled")!=0)throw new Exception("Source material was changed by instance tint");
            receipt.configuredActors++;
        }
        if(receipt.configuredActors!=6)throw new Exception("Expected six authored models");receipt.sourceMaterialUntouched=true;
        world.Paused=false;var capture=new Texture2D(1280,720,TextureFormat.RGB24,false);
        for(int frame=0;frame<540;frame++)
        {
            if(frame==60)
            for(int owner=0;owner<2;owner++)Issue(owner,OrderKind.Attack,world.Get(teams[1-owner][1]).position,teams[1-owner][1],teams[owner].ToArray());
            if(frame==390)
                Issue(0,OrderKind.Move,new Vector2(68,26),0,teams[0].Where(id=>world.Get(id)?.Alive==true).ToArray());
            if(frame%3==0&&!game.Simulation.Step())throw new Exception("Review simulation stopped");
            // Opponent AI may retreat. Keep the actual moving encounter inside
            // the recording instead of holding an empty patch of battlefield.
            var visible=teams.SelectMany(t=>t).Select(id=>world.Get(id))
                .Where(e=>e!=null&&e.Alive&&world.IsVisible(0,e)&&(frame<390||e.owner==0)).ToArray();
            if(visible.Length>0)
            {
                var center=visible.Aggregate(Vector2.zero,(sum,e)=>sum+e.position)/visible.Length;
                float radius=visible.Max(e=>Vector2.Distance(center,e.position));
                CameraAt(center,Mathf.Max(frame>=390?10:8,radius*.8f+3));
            }
            yield return new WaitForEndOfFrame();
            capture.ReadPixels(new Rect(0,0,1280,720),0,0);capture.Apply(false);var png=capture.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(output,"frames",frame.ToString("D4")+".png"),png);
            if(frame==30||frame==180||frame==300||frame==480)File.WriteAllBytes(Path.Combine(output,"preview-"+frame+".png"),png);
        }
        receipt.frames=540;receipt.steps=game.Simulation.StepCount;receipt.simulationSeconds=world.Time;
        receipt.blueHits=world.Events.Count(e=>e.kind=="Damage"&&teams[0].Contains(e.entity)&&teams[1].Contains(e.target));
        receipt.redHits=world.Events.Count(e=>e.kind=="Damage"&&teams[1].Contains(e.entity)&&teams[0].Contains(e.target));
        File.WriteAllText(Path.Combine(output,"receipt.json"),JsonUtility.ToJson(receipt,true));
        File.WriteAllLines(Path.Combine(output,"events.jsonl"),world.Events.Select(e=>JsonUtility.ToJson(e)));
        if(receipt.blueHits==0||receipt.redHits==0)throw new Exception("Both actual sides must inflict damage");
        Destroy(capture);Debug.Log("BRITISH_TEAM139_PASS");Application.Quit(0);
    }
    void Issue(int owner,OrderKind order,Vector2 point,int target,int[] actors)
    {
        var result=game.World.Issue(new GameCommand{player=owner,kind=CommandKind.Order,actors=actors,order=order,point=point,target=target});
        if(!result.accepted)throw new Exception(result.reason);
    }
    void CameraAt(Vector2 point,float size)
    {game.Controls.RestoreCamera(point,size);game.GameCamera.orthographicSize=size;var focus=new Vector3(point.x,game.World.SurfaceHeight(point)-.6f,point.y);game.GameCamera.transform.position=focus+new Vector3(-12,22,-20);game.GameCamera.transform.LookAt(focus);}
    void SaveTexture(Texture source,string name)
    {
        var previous=RenderTexture.active;var image=new Texture2D(source.width,source.height,TextureFormat.RGB24,false);
        try{RenderTexture.active=(RenderTexture)source;image.ReadPixels(new Rect(0,0,source.width,source.height),0,0);image.Apply(false);File.WriteAllBytes(Path.Combine(output,name),image.EncodeToPNG());}
        finally{RenderTexture.active=previous;Destroy(image);}
    }
    void OnLog(string message,string stack,LogType type)
    {if(type!=LogType.Exception)return;File.WriteAllText(Path.Combine(output,"failure.txt"),message+"\n"+stack);Application.Quit(1);}
    void OnDestroy()=>Application.logMessageReceived-=OnLog;
}
