using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frontier;
using UnityEngine;

// An explicit fixture followed only by normal orders and MatchSimulation steps.
// The scheduler never grants income, advances construction, or edits HP during play.
[DefaultExecutionOrder(1000)]
public sealed class NativeCoureurWork149 : MonoBehaviour
{
    const int Width=1280,Height=720,Fps=30,Frames=1620;
    static readonly Vector3 CameraOffset=new Vector3(-12,22,-20);
    static readonly Rect GameplayFrame=Rect.MinMaxRect(.10f,.28f,.90f,.84f);
    public SkinnedUnitCatalog sourceCatalog,reviewCatalog;
    public SkinnedUnitAsset expectedWorker;
    public Font font;
    public string toolSha256,catalogEvidence;
    readonly List<int> workers=new List<int>(),raiders=new List<int>(),attackers=new List<int>();
    readonly Dictionary<int,SkinnedUnitAnimation> actors=new Dictionary<int,SkinnedUnitAnimation>();
    readonly Dictionary<int,Transform[]> equipment=new Dictionary<int,Transform[]>();
    readonly Dictionary<int,Vector2> starts=new Dictionary<int,Vector2>();
    readonly Dictionary<int,float> displacement=new Dictionary<int,float>(),lastFire=new Dictionary<int,float>(),lastHit=new Dictionary<int,float>(),deathAt=new Dictionary<int,float>();
    readonly Dictionary<int,bool> lastMelee=new Dictionary<int,bool>();
    readonly Dictionary<string,int> poses=new Dictionary<string,int>();
    readonly Receipt receipt=new Receipt();
    HashSet<Mesh> workerMeshes;
    GameController game; MatchSimulation simulation;
    string output,catalogBefore,caption;
    int frame,eventCursor,wood,coin,food,builder,repairer,defender,victim,tree,mine,berries,builtHouse,repairHouse,duelist;
    int stage=-1;bool recording,completed;
    Vector3 focus;Cost initialBalance,initialGathered,initialSpent,initialPassive,initialTrade,initialRefunded;
    readonly Vector2 constructionPoint=new Vector2(25,105);

    [Serializable] sealed class Receipt
    {
        public string schema="coureur149-work-native-v1",status="RECORDING",buildGuid,toolSha256,unityVersion,gpu,rulesSha256,initialWorldSha256,finalWorldSha256;
        public string scope="54-second scripted fixture using legal World.Issue, normal WorldView and MatchSimulation. Seven workers, three resource sites, a completed repair house, enemies, age II and starting funds are fixture setup. No natural training, human mouse-input, autonomous AI or crowd/performance claim.";
        public string catalogScope="Only france/coureur Ages I-V uses the review asset; all existing infantry entries remain unchanged.";
        public int frames,fps=Fps,width=Width,height=Height,steps,acceptedCommands,rejectedCommands,actorSamples,fallbackSamples,assetMismatchSamples,equipmentMismatchSamples,selectedPoseMismatchSamples,hpReconciliationErrors,balanceReconciliationErrors;
        public float seconds,woodGathered,coinGathered,foodGathered,repairHpRestored,repairHouseDamage,coureurRangedDamage,coureurMeleeDamage,maxWorkerDisplacement;
        public Cost initialResources,finalResources,gathered,spent,repairCost,foundationCost;
        public bool sourceCatalogUnchanged,originalResourcesRetained,ageGate,builtHouseComplete,foundationPaid,repairPaid;
        public int builtHouse,repairHouse,coureurDeaths;
        public string[] passCriteria,failures;
        public List<Setup> fixture=new List<Setup>();
        public List<Command> commands=new List<Command>();
        public List<Step> economySteps=new List<Step>();
        public List<Sample> actorStates=new List<Sample>();
        public List<PoseCount> poseCounts=new List<PoseCount>();
        public List<CameraRecord> cameras=new List<CameraRecord>();
    }
    [Serializable] sealed class Setup {public int id,owner;public string definition,role;public Vector2 position;public float hp,remaining;}
    [Serializable] sealed class Command {public int reviewCommandId,frame,player,target;public float time;public string kind,order,item,reason;public int[] actors;public Vector2 point;public bool accepted,targetVisible;public Cost before,after;}
    [Serializable] sealed class Step {public int frame;public float time,repairHpBefore,repairHpAfter,construction;public Cost before,after,gathered,spent;}
    [Serializable] sealed class Sample {public int frame,id,workTarget;public float time,hp;public Vector2 position;public string state,variant,actualWork,expectedTool;public bool alive,fallback,assetMatches,equipmentMatches,selected,poseMatches;public string[] visibleEquipment;}
    [Serializable] sealed class PoseCount {public string stateVariant;public int samples;}
    [Serializable] sealed class CameraRecord {public int frame;public string stage;public float size;public Vector3 position,euler;public int[] subjects;public bool subjectsInsideGameplayFrame;}

    public static void RequireAsset(SkinnedUnitAsset asset)
    {
        Require(asset!=null&&asset.IsUsable(out _),"A complete imported worker asset is required");
        foreach(var state in new[]{UnitPoseState.Idle,UnitPoseState.Move,UnitPoseState.Death})Motion(state,SkinnedUnitAsset.Variant.Common);
        foreach(var state in new[]{UnitPoseState.PreparingAttack,UnitPoseState.Fire,UnitPoseState.Reloading})
            foreach(var variant in new[]{SkinnedUnitAsset.Variant.Ranged,SkinnedUnitAsset.Variant.Melee})Motion(state,variant);
        foreach(var variant in new[]{SkinnedUnitAsset.Variant.Axe,SkinnedUnitAsset.Variant.Pick,SkinnedUnitAsset.Variant.Basket})Motion(UnitPoseState.Gather,variant);
        Motion(UnitPoseState.Build,SkinnedUnitAsset.Variant.Hammer);Motion(UnitPoseState.Repair,SkinnedUnitAsset.Variant.Hammer);
        foreach(WorkerTool tool in Enum.GetValues(typeof(WorkerTool)))Require(asset.equipment.Any(e=>e!=null&&e.tool==tool),"Missing worker equipment "+tool);
        Require(!string.IsNullOrEmpty(asset.muzzlePath)&&asset.prefab.transform.Find(asset.muzzlePath)!=null,"Worker firearm muzzle is required");
        void Motion(UnitPoseState state,SkinnedUnitAsset.Variant variant)=>Require(asset.motions.Any(m=>m!=null&&m.clip!=null&&m.state==state&&m.variant==variant),"Missing worker motion "+state+"/"+variant);
    }

    IEnumerator Start()
    {
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-reviewOutput");if(index<0)yield break;
        Require(index+1<args.Length,"-reviewOutput requires a directory");output=Path.GetFullPath(args[index+1]);
        Require(output.Replace('\\','/').Contains("/Builds/AssetResearch149/Native/"),"Use isolated AssetResearch149/Native output");
        Directory.CreateDirectory(output);Directory.CreateDirectory(Path.Combine(output,"frames"));
        Require(!Directory.EnumerateFiles(Path.Combine(output,"frames")).Any(),"Preserve existing frames; use an empty review output");
        Application.logMessageReceived+=OnLog;game=GetComponent<GameController>();yield return null;
        game.enabled=false;game.Controls.enabled=false;RequireAsset(expectedWorker);
        Require(sourceCatalog!=null&&reviewCatalog!=null&&sourceCatalog!=reviewCatalog,"Separate review catalog required");
        catalogBefore=JsonUtility.ToJson(sourceCatalog);game.View.SkinnedUnits=reviewCatalog;
        game.SelectAuthoredScenario(null);game.SkirmishMode="duel";game.PlayerCivilization="france";game.OpponentCivilization="ottoman";
        game.SelectedMap=MapTopology.Frontier;game.MatchSeed=42;game.SelectedObjective="elimination";game.AgeLimit=5;game.Autoplay=false;
        game.BenchmarkMode=false;game.OpponentDifficulty="standard";game.DeckPreset="economy";game.StartMatch();
        Require(game.World!=null,"Normal game creation failed: "+game.Notice);
        var w=game.World;simulation=new MatchSimulation(w,Array.Empty<int>(),"standard");
        // Fixture-only initial conditions are written to the initial world and receipt.
        w.Players[0].age=2;w.Players[1].age=2;w.Players[0].resources=new Cost(500,500,500);
        receipt.ageGate=Enumerable.Range(1,5).All(age=>reviewCatalog.Resolve("coureur","france",age)==expectedWorker
            &&reviewCatalog.Resolve("coureur","coast",age)==sourceCatalog.Resolve("coureur","coast",age)
            &&reviewCatalog.Resolve("musketeer","france",age)==sourceCatalog.Resolve("musketeer","france",age)
            &&reviewCatalog.Resolve("musketeer","coast",age)==sourceCatalog.Resolve("musketeer","coast",age)
            &&reviewCatalog.Resolve("janissary","ottoman",age)==sourceCatalog.Resolve("janissary","ottoman",age));
        Require(receipt.ageGate,"Unexpected catalog selection");File.WriteAllText(Path.Combine(output,"catalog.json"),catalogEvidence);
        var originals=w.Entities.Where(e=>e.def.kind==EntityKind.Resource).ToDictionary(e=>e.id,e=>(e.position,e.remaining));
        tree=Spawn("tree",-1,new Vector2(23,94),"wood site");mine=Spawn("mine",-1,new Vector2(32,94),"coin site");berries=Spawn("berry",-1,new Vector2(41,94),"food site");
        wood=Worker(new Vector2(23,90),"woodcutter");coin=Worker(new Vector2(32,90),"miner");food=Worker(new Vector2(41,90),"forager");
        builder=Worker(new Vector2(25,101),"paid constructor");repairer=Worker(new Vector2(38,101),"repairer");
        defender=Worker(new Vector2(23,116),"self-defence");victim=Worker(new Vector2(43,116),"casualty");
        repairHouse=Spawn("house",0,new Vector2(38,105),"completed house before real enemy damage");
        for(int i=0;i<3;i++)raiders.Add(Spawn("janissary",1,new Vector2(70,104+i*2),"repair-house raider"));
        duelist=Spawn("janissary",1,new Vector2(75,120),"self-defence opponent");
        for(int i=0;i<3;i++)attackers.Add(Spawn("janissary",1,new Vector2(88+i*2,120),"casualty attacker"));
        receipt.originalResourcesRetained=originals.All(p=>w.Get(p.Key)!=null&&w.Get(p.Key).position==p.Value.position&&w.Get(p.Key).remaining==p.Value.remaining);
        foreach(int id in workers.Concat(Enemies()))Issue(w.Get(id).owner,CommandKind.Order,OrderKind.Hold,w.Get(id).position,0,new[]{id});
        w.Fog.Tick(w.Entities);Require(w.CanBuild(0,"house",constructionPoint)=="","Construction fixture location: "+w.CanBuild(0,"house",constructionPoint));
        workerMeshes=new HashSet<Mesh>(expectedWorker.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>s.sharedMesh));
        Application.runInBackground=true;Application.targetFrameRate=Fps;QualitySettings.vSyncCount=0;Time.captureDeltaTime=1f/Fps;
        Screen.SetResolution(Width,Height,FullScreenMode.Windowed);w.Paused=true;SetStage(0);
        for(int n=0;n<30;n++)yield return new WaitForEndOfFrame();
        foreach(int id in workers)Require(FindActor(id)!=null,"No imported worker in WorldView: "+id);
        receipt.buildGuid=Application.buildGUID;receipt.toolSha256=toolSha256;receipt.unityVersion=Application.unityVersion;receipt.gpu=SystemInfo.graphicsDeviceName;receipt.rulesSha256=SnapshotCodec.RulesHash(w.Rules);
        string initial=JsonUtility.ToJson(w.CaptureState());receipt.initialWorldSha256=SnapshotCodec.Hash(initial);File.WriteAllText(Path.Combine(output,"initial-world.json"),initial);
        var p=w.Players[0];initialBalance=p.resources;initialGathered=p.gathered;initialSpent=p.spent;initialPassive=p.passiveIncome;initialTrade=p.tradeIncome;initialRefunded=p.refunded;receipt.initialResources=initialBalance;
        var capture=new Texture2D(Width,Height,TextureFormat.RGB24,false);eventCursor=w.Events.Count;recording=true;w.Paused=false;
        for(frame=0;frame<Frames;frame++)
        {
            Direct();if(frame%3==0)StepAndRecord();UpdateCamera(false);yield return new WaitForEndOfFrame();
            Require(Screen.width==Width&&Screen.height==Height,"Expected native 1280x720 framebuffer");SampleActors(frame%15==0);if(frame%30==0)RecordCamera();
            capture.ReadPixels(new Rect(0,0,Width,Height),0,0);capture.Apply(false);byte[] png=capture.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(output,"frames",frame.ToString("D4")+".png"),png);
            if(new[]{180,360,540,720,840,990,1140,1530}.Contains(frame))File.WriteAllBytes(Path.Combine(output,"preview-"+frame+".png"),png);
            receipt.frames=frame+1;
        }
        recording=false;Destroy(capture);w.FlushEconomyLog();receipt.steps=simulation.StepCount;receipt.seconds=w.Time;receipt.sourceCatalogUnchanged=JsonUtility.ToJson(sourceCatalog)==catalogBefore;
        string final=JsonUtility.ToJson(w.CaptureState());receipt.finalWorldSha256=SnapshotCodec.Hash(final);File.WriteAllText(Path.Combine(output,"final-world.json"),final);
        File.WriteAllLines(Path.Combine(output,"events.jsonl"),w.Events.Select(e=>JsonUtility.ToJson(e)));Finish();completed=true;
        Debug.Log("COUREUR149_NATIVE_"+receipt.status+" frames="+receipt.frames+" receipt="+Path.Combine(output,"receipt.json"));Application.Quit(receipt.status=="PASS"?0:1);
    }

    int Worker(Vector2 position,string role){int id=Spawn("coureur",0,position,role);workers.Add(id);starts[id]=position;displacement[id]=0;return id;}
    int Spawn(string definition,int owner,Vector2 position,string role)
    {
        var w=game.World;Require(w.Navigation.IsWalkable(position),"Blocked fixture spawn: "+role+" "+position);
        if(w.Rules.Entity(definition).kind==EntityKind.Building)Require(w.Navigation.IsAreaFree(position,4,4),"Blocked building fixture footprint");
        var e=w.Spawn(definition,owner,position);receipt.fixture.Add(new Setup{id=e.id,owner=owner,definition=definition,role=role,position=e.position,hp=e.hp,remaining=e.remaining});return e.id;
    }
    IEnumerable<int> Enemies()=>raiders.Concat(new[]{duelist}).Concat(attackers);
    void Direct()
    {
        var w=game.World;
        // This unattended fixture has its own clock. The normal controller
        // can still receive macOS focus notifications while disabled.
        if(w.Paused&&game.PausedForFocusLoss)game.TogglePause();
        if(frame==0)
        {
            Gather(wood,tree);Gather(coin,mine);Gather(food,berries);
            var before=new HashSet<int>(w.Entities.Select(e=>e.id));
            Issue(0,CommandKind.Build,OrderKind.Build,constructionPoint,0,new[]{builder},"house");
            builtHouse=w.Entities.Single(e=>!before.Contains(e.id)&&e.def.id=="house"&&e.owner==0).id;
            receipt.foundationCost=w.Get(builtHouse).paidConstruction;receipt.builtHouse=builtHouse;receipt.repairHouse=repairHouse;
            Issue(0,CommandKind.Order,OrderKind.Move,new Vector2(26,116),0,new[]{defender});
        }
        if(frame==300)for(int i=0;i<raiders.Count;i++)Move(raiders[i],new Vector2(52,104+i*1.4f));
        if(frame>=300&&frame<660)foreach(int id in raiders)VisibleAttack(id,repairHouse);
        if(frame==660)foreach(int id in raiders)Move(id,new Vector2(90,104+raiders.IndexOf(id)*2));
        if(frame==720)Issue(0,CommandKind.Order,OrderKind.Repair,w.Get(repairHouse).position,repairHouse,new[]{repairer});
        if(frame==540)Move(duelist,new Vector2(39,116));
        if(frame>=540&&w.Get(defender).Alive)VisibleAttack(duelist,defender);
        if(frame==900)
        {
            VisibleAttack(defender,duelist);
            for(int i=0;i<attackers.Count;i++)Move(attackers[i],new Vector2(54+i,116+i));
        }
        if(frame>=900&&w.Get(defender).Alive)VisibleAttack(defender,duelist);
        if(frame==1020&&w.Get(defender).Alive&&!w.Get(defender).forceMelee)Issue(0,CommandKind.ToggleMode,OrderKind.Stop,Vector2.zero,0,new[]{defender});
        if(frame>=900&&w.Get(victim).Alive)foreach(int id in attackers)VisibleAttack(id,victim);
        if(!w.Get(defender).Alive)Retreat(duelist,new Vector2(90,120));
        if(!w.Get(victim).Alive)foreach(int id in attackers)Retreat(id,new Vector2(94,116+attackers.IndexOf(id)*2));
        int next=frame<90?0:frame<270?1:frame<450?2:frame<630?3:frame<780?4:frame<960?5:frame<1260?6:frame<1470?7:8;
        if(next!=stage)SetStage(next);
    }
    void Gather(int actor,int target)=>Issue(0,CommandKind.Order,OrderKind.Gather,game.World.Get(target).position,target,new[]{actor});
    void Move(int actor,Vector2 point){var e=game.World.Get(actor);if(e?.Alive==true)Issue(e.owner,CommandKind.Order,OrderKind.Move,point,0,new[]{actor});}
    void Retreat(int actor,Vector2 point)
    {var e=game.World.Get(actor);if(e?.Alive==true&&(e.orders.Count==0||e.orders.Peek().kind!=OrderKind.Move))Move(actor,point);}
    void VisibleAttack(int actor,int target)
    {
        var w=game.World;var e=w.Get(actor);var t=w.Get(target);
        if(e?.Alive!=true||t?.Alive!=true||!w.IsVisible(e.owner,t))return;
        var order=e.orders.Count==0?null:e.orders.Peek();if(order?.kind==OrderKind.Attack&&order.target==target)return;
        Issue(e.owner,CommandKind.Order,OrderKind.Attack,t.position,target,new[]{actor});
    }
    void Issue(int player,CommandKind kind,OrderKind order,Vector2 point,int target,int[] ids,string item="")
    {
        var w=game.World;Cost before=w.Players[player].resources;var targetEntity=w.Get(target);
        var result=w.Issue(new GameCommand{player=player,kind=kind,order=order,point=point,target=target,actors=ids,item=item});
        receipt.commands.Add(new Command{reviewCommandId=receipt.commands.Count+1,frame=frame,time=w.Time,player=player,kind=kind.ToString(),order=order.ToString(),item=item,point=point,target=target,actors=ids,accepted=result.accepted,reason=result.reason,before=before,after=w.Players[player].resources,targetVisible=targetEntity!=null&&w.IsVisible(player,targetEntity)});
        if(result.accepted)receipt.acceptedCommands++;else{receipt.rejectedCommands++;throw new InvalidOperationException("Review command rejected: "+result.reason);}
    }

    void StepAndRecord()
    {
        var w=game.World;var p=w.Players[0];Cost before=p.resources,gathered=p.gathered,spent=p.spent;
        var healthIds=workers.Concat(Enemies()).Concat(new[]{repairHouse}).ToArray();var hp=healthIds.ToDictionary(id=>id,id=>w.Get(id).Alive?w.Get(id).hp:0);
        Require(simulation.Step(),"Simulation stopped at frame "+frame+" paused="+w.Paused+" focusLoss="+game.PausedForFocusLoss+" winner="+w.Winner);var events=w.Events.Skip(eventCursor).ToArray();
        foreach(var e in events)
        {
            if(e.kind=="Fire"){lastFire[e.entity]=e.time;lastMelee[e.entity]=e.hasFireMode&&e.fireMelee;}
            if(e.kind=="Damage")
            {
                lastHit[e.target]=e.time;
                if(e.target==repairHouse)receipt.repairHouseDamage+=e.amount;
                if(workers.Contains(e.entity)&&Enemies().Contains(e.target)){if(e.message=="Melee")receipt.coureurMeleeDamage+=e.amount;else if(e.message=="Ranged")receipt.coureurRangedDamage+=e.amount;}
            }
            if(e.kind=="Death")deathAt[e.entity]=e.time;
            if(e.hasEconomy&&e.economy!=null&&e.economy.hasRepair&&e.economy.healthTarget==repairHouse)
            {receipt.repairHpRestored+=e.economy.hpAfter-e.economy.hpBefore;receipt.repairCost+=e.economy.actualDelta*-1;receipt.repairPaid=true;}
        }
        foreach(int id in healthIds)
        {
            float damage=events.Where(e=>e.kind=="Damage"&&e.target==id).Sum(e=>e.amount);
            float healing=events.Where(e=>e.hasEconomy&&e.economy!=null&&e.economy.hasRepair&&e.economy.healthTarget==id).Sum(e=>e.economy.hpAfter-e.economy.hpBefore);
            float after=w.Get(id).Alive?w.Get(id).hp:0;if(Mathf.Abs(Mathf.Max(0,hp[id]-damage+healing)-after)>.02f)receipt.hpReconciliationErrors++;
        }
        foreach(int id in workers)displacement[id]=Mathf.Max(displacement[id],Vector2.Distance(starts[id],w.Get(id).position));
        Cost expected=initialBalance+Sub(p.gathered,initialGathered)+Sub(p.passiveIncome,initialPassive)+Sub(p.tradeIncome,initialTrade)+Sub(p.refunded,initialRefunded)+Sub(initialSpent,p.spent);
        if(!Near(expected,p.resources,.025f))receipt.balanceReconciliationErrors++;
        receipt.economySteps.Add(new Step{frame=frame,time=w.Time,before=before,after=p.resources,gathered=Sub(p.gathered,gathered),spent=Sub(p.spent,spent),repairHpBefore=hp[repairHouse],repairHpAfter=w.Get(repairHouse).hp,construction=w.Get(builtHouse)?.construction??0});eventCursor=w.Events.Count;
    }

    SkinnedUnitAnimation FindActor(int id)
    {
        if(actors.TryGetValue(id,out var actor)&&actor!=null&&actor.transform.parent.name=="Entity "+id)return actor;
        var root=game.View.transform.Find("Simulation Entity Views/Entity "+id);actor=root==null?null:root.GetComponentInChildren<SkinnedUnitAnimation>(true);
        if(actor!=null){actors[id]=actor;var originalRoot=actor.GetComponentInChildren<Animator>(true).transform;equipment[id]=expectedWorker.equipment.Select(e=>originalRoot.Find(e.path)).ToArray();}return actor;
    }
    void SampleActors(bool detail)
    {
        var w=game.World;
        foreach(int id in workers)
        {
            var e=w.Get(id);var actor=FindActor(id);if(actor==null||!actor.gameObject.activeInHierarchy)continue;
            var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>();bool matches=actor.name==expectedWorker.name+" skinned model"&&skins.Length>0&&skins.All(s=>workerMeshes.Contains(s.sharedMesh));
            var pose=UnitAnimation.Evaluate(e,w.Time,Get(lastFire,id),Get(lastHit,id),Get(deathAt,id),w.Get(e.work.target));if(pose.state==UnitPoseState.Fire&&lastMelee.TryGetValue(id,out bool melee))pose.melee=melee;
            WorkerTool visible=actor.CurrentVariant switch{SkinnedUnitAsset.Variant.Axe=>WorkerTool.Axe,SkinnedUnitAsset.Variant.Pick=>WorkerTool.Pick,SkinnedUnitAsset.Variant.Hammer=>WorkerTool.Hammer,SkinnedUnitAsset.Variant.Basket=>WorkerTool.Basket,SkinnedUnitAsset.Variant.Melee=>WorkerTool.Axe,_=>WorkerTool.None};
            bool toolsMatch=true;var nodes=equipment[id];for(int i=0;i<nodes.Length;i++)toolsMatch&=nodes[i]!=null&&nodes[i].gameObject.activeSelf==(expectedWorker.equipment[i].tool==visible);
            bool selected=game.Controls.Selected.Contains(id),poseMatch=actor.CurrentState==pose.state&&visible==pose.tool;
            receipt.actorSamples++;if(!matches)receipt.assetMismatchSamples++;if(actor.UsingFallbackIdle)receipt.fallbackSamples++;if(!toolsMatch)receipt.equipmentMismatchSamples++;if(selected&&!poseMatch)receipt.selectedPoseMismatchSamples++;
            string key=actor.CurrentState+"/"+actor.CurrentVariant;poses[key]=poses.TryGetValue(key,out int count)?count+1:1;
            if(detail)receipt.actorStates.Add(new Sample{frame=frame,id=id,time=w.Time,hp=e.hp,alive=e.Alive,position=e.position,state=actor.CurrentState.ToString(),variant=actor.CurrentVariant.ToString(),actualWork=e.IsWorkingAt(w.Time)?e.work.kind.ToString():"None",workTarget=e.work.target,expectedTool=pose.tool.ToString(),assetMatches=matches,equipmentMatches=toolsMatch,selected=selected,poseMatches=poseMatch,fallback=actor.UsingFallbackIdle,visibleEquipment=nodes.Where(n=>n!=null&&n.gameObject.activeSelf).Select(n=>n.name).ToArray()});
        }
    }
    static float Get(Dictionary<int,float> values,int id)=>values.TryGetValue(id,out float value)?value:-1000;

    void SetStage(int next)
    {
        stage=next;caption=next switch{1=>"WOODCUTTING / ACTUAL WOOD INCOME",2=>"MINING / ACTUAL COIN INCOME",3=>"FORAGING / ACTUAL FOOD INCOME",4=>"BUILDING / PAID HOUSE FOUNDATION",5=>"REPAIR / ENEMY DAMAGE AND PAID RESTORATION",6=>"SELF-DEFENCE / RANGED FIRE AND MELEE",7=>"CASUALTIES / NORMAL COMBAT DAMAGE",_=>"FRENCH COUREURS / WORKING SETTLEMENT"};
        int[] select=next switch{1=>new[]{wood},2=>new[]{coin},3=>new[]{food},4=>new[]{builder},5=>new[]{repairer},6=>new[]{defender},7=>new[]{victim},_=>new[]{wood,coin,food,builder,repairer}};
        game.Controls.RestoreSelection(select.Where(id=>game.World.Get(id)?.Alive==true).ToArray());
        game.GameCamera.orthographic=true;game.GameCamera.aspect=Width/(float)Height;game.GameCamera.transform.rotation=Quaternion.LookRotation(-CameraOffset,Vector3.up);UpdateCamera(true);
    }
    EntityState[] Subjects()
    {
        int[] ids=stage switch{1=>new[]{wood,tree},2=>new[]{coin,mine},3=>new[]{food,berries},4=>new[]{builder,builtHouse},5=>new[]{repairer,repairHouse},6=>new[]{defender,duelist},7=>new[]{victim}.Concat(attackers).ToArray(),_=>new[]{wood,coin,food,builder,repairer,builtHouse,repairHouse}};
        return ids.Select(id=>game.World.Get(id)).Where(e=>e!=null&&(e.Alive||workers.Contains(e.id))&&game.World.IsVisible(game.ObserverPlayer,e)).ToArray();
    }
    Vector3[] BoundsPoints(EntityState[] subjects)=>subjects.SelectMany(e=>
    {
        var foot=new Vector3(e.position.x,game.World.SurfaceHeight(e.position),e.position.y);float width=e.def.kind==EntityKind.Building?e.def.width*.65f:e.def.kind==EntityKind.Resource?1.5f:1.1f;
        // Tree framing includes the worker/trunk contact, not the whole upper crown.
        float height=e.def.kind==EntityKind.Building?5:3.2f;
        return new[]{foot-game.GameCamera.transform.right*width,foot+game.GameCamera.transform.right*width,foot+Vector3.up*height-game.GameCamera.transform.right*width,foot+Vector3.up*height+game.GameCamera.transform.right*width};
    }).ToArray();
    void UpdateCamera(bool snap)
    {
        var camera=game.GameCamera;var points=BoundsPoints(Subjects());if(points.Length==0)return;var right=camera.transform.right;var up=camera.transform.up;var forward=camera.transform.forward;
        float minX=points.Min(p=>Vector3.Dot(p,right)),maxX=points.Max(p=>Vector3.Dot(p,right)),minY=points.Min(p=>Vector3.Dot(p,up)),maxY=points.Max(p=>Vector3.Dot(p,up));
        var center=right*((minX+maxX)*.5f)+up*((minY+maxY)*.5f)+forward*points.Average(p=>Vector3.Dot(p,forward));
        float minimum=stage==0||stage==8?16:4.3f,desired=Mathf.Max(minimum,(maxX-minX)/(2*.76f*camera.aspect),(maxY-minY)/(2*.48f));
        var target=center-up*(.10f*desired);float blend=snap?1:1-Mathf.Exp(-1f/(Fps*.28f));focus=Vector3.Lerp(focus,target,blend);float size=Mathf.Lerp(camera.orthographicSize,desired,blend);
        foreach(var p in points){var d=p-focus;size=Mathf.Max(size,Mathf.Abs(Vector3.Dot(d,right))/(.78f*camera.aspect),Vector3.Dot(d,up)/.62f,-Vector3.Dot(d,up)/.42f);}
        camera.orthographicSize=Mathf.Max(minimum,size);camera.transform.position=focus+CameraOffset;
    }
    void RecordCamera()
    {
        var subjects=Subjects();var c=game.GameCamera;receipt.cameras.Add(new CameraRecord{frame=frame,stage=caption,size=c.orthographicSize,position=c.transform.position,euler=c.transform.eulerAngles,subjects=subjects.Select(e=>e.id).ToArray(),subjectsInsideGameplayFrame=BoundsPoints(subjects).All(p=>{var v=c.WorldToViewportPoint(p);return v.z>0&&GameplayFrame.Contains(new Vector2(v.x,v.y));})});
    }
    void Finish()
    {
        var w=game.World;var p=w.Players[0];receipt.finalResources=p.resources;receipt.gathered=Sub(p.gathered,initialGathered);receipt.spent=Sub(p.spent,initialSpent);
        receipt.woodGathered=Income(wood,tree);receipt.coinGathered=Income(coin,mine);receipt.foodGathered=Income(food,berries);receipt.builtHouseComplete=w.Get(builtHouse)?.Complete==true;
        receipt.foundationPaid=receipt.commands.Any(c=>c.accepted&&c.kind=="Build"&&c.item=="house"&&Near(Sub(c.before,c.after),receipt.foundationCost,.001f))&&Sum(receipt.foundationCost)>0;
        receipt.coureurDeaths=w.Events.Count(e=>e.kind=="Death"&&workers.Contains(e.entity));receipt.maxWorkerDisplacement=displacement.Values.Max();receipt.poseCounts=poses.OrderBy(pose=>pose.Key).Select(pose=>new PoseCount{stateVariant=pose.Key,samples=pose.Value}).ToList();
        bool Pose(string name)=>poses.TryGetValue(name,out int count)&&count>0;
        var checks=new List<KeyValuePair<string,bool>>{
            Check("1620 native frames, 540 normal steps and 54 simulated seconds",receipt.frames==Frames&&receipt.steps==540&&Mathf.Abs(receipt.seconds-54)<.02f),
            Check("Only France/coureur Ages I-V override and source catalog remains unchanged",receipt.ageGate&&receipt.sourceCatalogUnchanged),
            Check("Original map resources retained in fixture setup",receipt.originalResourcesRetained),
            Check("All explicit review commands accepted",receipt.rejectedCommands==0&&receipt.acceptedCommands>10),
            Check("New worker skins and equipment render without fallback",receipt.actorSamples>0&&receipt.assetMismatchSamples==0&&receipt.fallbackSamples==0&&receipt.equipmentMismatchSamples==0&&receipt.selectedPoseMismatchSamples==0),
            Check("Specific workers earn wood, coin and food from actual resource depletion",receipt.woodGathered>5&&receipt.coinGathered>5&&receipt.foodGathered>5&&Depleted(tree)>5&&Depleted(mine)>5&&Depleted(berries)>5),
            Check("Player resource balances reconcile with actual income and spending",receipt.balanceReconciliationErrors==0),
            Check("Legal house foundation paid and single-worker construction completed",receipt.foundationPaid&&receipt.builtHouseComplete&&w.Events.Any(e=>e.kind=="BuildingComplete"&&e.entity==builtHouse)),
            Check("Repair restores real enemy damage and pays resources",receipt.repairHouseDamage>0&&receipt.repairHpRestored>0&&receipt.repairPaid&&Sum(receipt.repairCost)>0&&w.Events.Any(e=>e.kind=="Damage"&&e.target==repairHouse&&raiders.Contains(e.entity))),
            Check("Damage and paid repair reconcile with actual per-step HP",receipt.hpReconciliationErrors==0),
            Check("Wood, mine, food, construction and repair variants are all observed",Pose("Gather/Axe")&&Pose("Gather/Pick")&&Pose("Gather/Basket")&&Pose("Build/Hammer")&&Pose("Repair/Hammer")),
            Check("Worker move, ranged fire, reload, melee and death are observed",receipt.maxWorkerDisplacement>2&&Pose("Move/Common")&&Pose("Fire/Ranged")&&Pose("Reloading/Ranged")&&Pose("Fire/Melee")&&Pose("Death/Common")),
            Check("Coureur ranged and melee attacks cause actual enemy damage",receipt.coureurRangedDamage>0&&receipt.coureurMeleeDamage>0&&receipt.coureurDeaths>0),
            Check("Close and normal framing keeps visible subjects in the gameplay area",receipt.cameras.Count>10&&receipt.cameras.All(c=>c.subjectsInsideGameplayFrame))};
        receipt.passCriteria=checks.Select(c=>c.Key).ToArray();receipt.failures=checks.Where(c=>!c.Value).Select(c=>c.Key).ToArray();receipt.status=receipt.failures.Length==0?"PASS":"FAIL";
        WriteReceipt();var read=JsonUtility.FromJson<Receipt>(File.ReadAllText(Path.Combine(output,"receipt.json")));Require(read.frames==Frames&&read.commands.Count==receipt.commands.Count&&read.status==receipt.status,"Receipt readback mismatch");
        File.WriteAllText(Path.Combine(output,"acceptance.json"),JsonUtility.ToJson(new Summary{status=receipt.status,buildGuid=receipt.buildGuid,frames=receipt.frames,steps=receipt.steps,seconds=receipt.seconds,acceptedCommands=receipt.acceptedCommands,rejectedCommands=receipt.rejectedCommands,wood=receipt.woodGathered,coin=receipt.coinGathered,food=receipt.foodGathered,foundationCost=receipt.foundationCost,builtHouseComplete=receipt.builtHouseComplete,repairHpRestored=receipt.repairHpRestored,repairCost=receipt.repairCost,coureurRangedDamage=receipt.coureurRangedDamage,coureurMeleeDamage=receipt.coureurMeleeDamage,coureurDeaths=receipt.coureurDeaths,fallbackSamples=receipt.fallbackSamples,equipmentMismatchSamples=receipt.equipmentMismatchSamples,failures=receipt.failures},true));
        float Income(int worker,int resource)=>w.Events.Where(e=>e.kind=="Gather"&&e.entity==worker&&e.target==resource).Sum(e=>e.amount);
        float Depleted(int resource)=>receipt.fixture.Single(e=>e.id==resource).remaining-w.Get(resource).remaining;
    }
    [Serializable] sealed class Summary{public string status,buildGuid;public int frames,steps,acceptedCommands,rejectedCommands,coureurDeaths,fallbackSamples,equipmentMismatchSamples;public float seconds,wood,coin,food,repairHpRestored,coureurRangedDamage,coureurMeleeDamage;public Cost foundationCost,repairCost;public bool builtHouseComplete;public string[] failures;}
    static Cost Sub(Cost a,Cost b)=>new Cost(a.food-b.food,a.wood-b.wood,a.coin-b.coin);
    static float Sum(Cost c)=>c.food+c.wood+c.coin;
    static bool Near(Cost a,Cost b,float tolerance)=>Mathf.Abs(a.food-b.food)<=tolerance&&Mathf.Abs(a.wood-b.wood)<=tolerance&&Mathf.Abs(a.coin-b.coin)<=tolerance;
    static KeyValuePair<string,bool> Check(string label,bool pass)=>new KeyValuePair<string,bool>(label,pass);
    void WriteReceipt(){if(!string.IsNullOrEmpty(output))File.WriteAllText(Path.Combine(output,"receipt.json"),JsonUtility.ToJson(receipt,true));}
    void OnLog(string message,string stack,LogType type){if(type!=LogType.Exception||completed||string.IsNullOrEmpty(output))return;receipt.status="FAIL";receipt.failures=new[]{message};WriteReceipt();File.WriteAllText(Path.Combine(output,"failure.txt"),message+"\n"+stack);Application.Quit(1);}
    void OnDestroy(){Application.logMessageReceived-=OnLog;if(game!=null&&game.View!=null&&sourceCatalog!=null)game.View.SkinnedUnits=sourceCatalog;}
    void OnGUI(){if(!recording)return;var style=new GUIStyle(GUI.skin.label){font=font,fontSize=15};style.normal.textColor=Color.white;GUI.Label(new Rect(22,104,1220,26),caption,style);}
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
