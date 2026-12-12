using System.Collections.Generic;
using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public sealed partial class WorldView : MonoBehaviour
    {
        private GameController game;
        [SerializeField] private SkinnedUnitCatalog skinnedUnits;
        public SkinnedUnitCatalog SkinnedUnits { get=>skinnedUnits; set=>skinnedUnits=value; }
        private BattlefieldLighting lighting;
        private Transform terrain,entityRoot,effectsRoot,caravan;
        private Transform tradeRoad,tradeRail,secondTrail,secondCarrier,secondRail;
        private readonly Transform[] caravanModels=new Transform[3];
        private int caravanVisualTier=-1;
        private CombatFeedback combatFeedback;
        private int animationEventCursor;
        private readonly Dictionary<int,EntityVisual> visuals=new Dictionary<int,EntityVisual>();
        private readonly List<SettlementStreets> settlementStreets = new List<SettlementStreets>();
        private readonly Dictionary<string,Stack<EntityVisual>> pool=new Dictionary<string,Stack<EntityVisual>>();
        private readonly List<SimEvent> pendingMuzzleEvents=new List<SimEvent>();
        private readonly Dictionary<(int source,float time),MuzzleShot> muzzleShots=new Dictionary<(int,float),MuzzleShot>();
        private readonly List<(int source,float time)> expiredMuzzleShots=new List<(int,float)>();
        private readonly List<LineRenderer> projectiles=new List<LineRenderer>();
        private readonly List<LineRenderer> rallyFlags=new List<LineRenderer>();
        private readonly List<PulseVisual> pulses=new List<PulseVisual>();
        private Texture2D fogTexture;
        private readonly FogVeil113 fogVeil=new FogVeil113();
        private Mesh flatFogMesh;
        private ProceduralMeshLifetime fogMeshOwner;
        public Texture2D Minimap { get; private set; }
        private Color32[] fogPixels=new Color32[128*128];
        private float nextFog;
        private Material fogMaterial,bridgeFogMaterial,lineMaterial;
        private LineRenderer preview,previewJetty,spyglassAim,selectionRadius,impactAim;
        private readonly LineRenderer[] spyglassRings=new LineRenderer[4];
        private readonly Vector2[] spyglassRingCenters=new Vector2[4];
        private readonly LineRenderer[] regentMarkers=new LineRenderer[4];
        private static readonly Color32 AlliedRegentColor=new Color32(255,214,108,255);
        private static readonly Color32 RivalRegentColor=new Color32(255,138,102,255);
        private static readonly Color HealthyBarColor=new Color(.3f,.74f,.34f);
        private static readonly Color RivalBarColor=new Color(.88f,.245f,.17f);
        private static readonly Color WoundBarColor=new Color(.91f,.64f,.21f);
        private static readonly Color SlowedBarColor=new Color(.52f,.71f,.96f);
        private enum HealthBarStatus { Normal, Rival, Wounded, Slowed }
        private static readonly string[] RegentCrownPixels={".o.o.o.","oxoxoxo","oxxxxxo",".oxxxo.",".oxxxo.","..ooo.."};
        private Vector2 spyglassAimCenter;
        private int[] treatyBorderPixels;
        private int treatyBorderObserver=-1;
        private List<GameObject> rocks=new List<GameObject>();
        private readonly List<Mesh> outcropMeshes=new List<Mesh>();
        private MaterialPropertyBlock terrainTint;
        public const float OffscreenPoseInterval=.2f;
        public float LastFrameMs { get; private set; }
        public float LastFogMs { get; private set; }
        public int LastPoseApplications { get; private set; }
        public int LastOffscreenPoseSkips { get; private set; }
        public int LastCameraRelevantUnits { get; private set; }
        public void Initialize(GameController controller)
        {
            if(skinnedUnits==null)skinnedUnits=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            lighting=new BattlefieldLighting();
            game=controller;terrainTint=new MaterialPropertyBlock();terrain=new GameObject("Authored Frontier Terrain").transform;terrain.SetParent(transform);
            entityRoot=new GameObject("Simulation Entity Views").transform;entityRoot.SetParent(transform);
            rememberedBuildingsRoot=new GameObject("Last known map objects").transform;
            rememberedBuildingsRoot.SetParent(entityRoot,false);
            effectsRoot=new GameObject("Transient Effects").transform;effectsRoot.SetParent(transform);combatFeedback=effectsRoot.gameObject.AddComponent<CombatFeedback>();
            var mesh=new Mesh{name="128 metre frontier",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            var vertices=new List<Vector3>();var triangles=new List<int>();var colors=new List<Color>();
            for(int z=0;z<128;z+=4)for(int x=0;x<128;x+=4)
            {
                int start=vertices.Count;vertices.Add(new Vector3(x,0,z));vertices.Add(new Vector3(x,0,z+4));vertices.Add(new Vector3(x+4,0,z+4));vertices.Add(new Vector3(x+4,0,z));
                triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
                float v=Mathf.PerlinNoise(x*.09f,z*.09f);Color c=Color.Lerp(new Color(.25f,.33f,.16f),new Color(.44f,.45f,.25f),v);
                // Vertex colors are authored terrain tint; a separate texture drives the same tint in URP.
                colors.AddRange(new[]{c,c,c,c});
            }
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetColors(colors);mesh.RecalculateNormals();
            var ground=new GameObject("Ground");ground.transform.SetParent(terrain,false);ground.AddComponent<MeshFilter>().sharedMesh=mesh;
            ground.AddComponent<ProceduralMeshLifetime>().OwnedMesh=mesh;
            var uv=new Vector2[vertices.Count];for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(vertices[i].x/128,vertices[i].z/128);mesh.uv=uv;mesh.RecalculateTangents();
            var groundRenderer=ground.AddComponent<MeshRenderer>();groundRenderer.sharedMaterial=LandscapeArt085.GroundMaterial();
            var meadow=new MaterialPropertyBlock();meadow.SetColor("_TurfTint",new Color(.86f,.96f,.91f));groundRenderer.SetPropertyBlock(meadow);
            fogTexture=new Texture2D(FogVeil113.Resolution,FogVeil113.Resolution,TextureFormat.RGBA32,false);
            fogTexture.filterMode=FilterMode.Bilinear;fogTexture.wrapMode=TextureWrapMode.Clamp;
            Minimap=MinimapCartography.CreateTexture("Tactical cartography");
            var fog=GameObject.CreatePrimitive(PrimitiveType.Quad);fog.name="Three-state visibility surface";fog.transform.SetParent(terrain,false);fog.transform.position=new Vector3(64,.08f,64);fog.transform.rotation=Quaternion.Euler(90,0,0);fog.transform.localScale=new Vector3(128,128,1);Destroy(fog.GetComponent<Collider>());
            flatFogMesh=fog.GetComponent<MeshFilter>().sharedMesh;fogMeshOwner=fog.AddComponent<ProceduralMeshLifetime>();
            fogMaterial=new Material(Shader.Find("Frontier/Fog"));fogMaterial.mainTexture=fogTexture;fog.GetComponent<Renderer>().sharedMaterial=fogMaterial;
            lineMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));lineMaterial.color=Color.white;
            preview=NewLine("Building footprint",.12f);preview.loop=true;preview.positionCount=4;preview.gameObject.SetActive(false);
            previewJetty=NewLine("Dock quay footprint",.12f);previewJetty.loop=true;previewJetty.positionCount=4;previewJetty.gameObject.SetActive(false);
            HidePreviousVisibility();
        }

        public void ResetWorld()
        {
            lighting.Apply(game.World?.MapId);
            ResetIncaRoadView();
            ResetStandard();
            if(footprintRenderer!=null)footprintRenderer.enabled=false;
            ShowTraditionLinks(0);
            if(supportRadius!=null)SetActive(supportRadius.gameObject,false);
            RaidAlerts090.Clear();
            HidePreviousVisibility();
            treatyBorderPixels=null;treatyBorderObserver=-1;
            if(spyglassAim!=null)SetActive(spyglassAim.gameObject,false);
            if(selectionRadius!=null)SetActive(selectionRadius.gameObject,false);
            if(impactAim!=null)SetActive(impactAim.gameObject,false);
            HidePatrolRoute();
            foreach(var ring in spyglassRings)if(ring!=null)SetActive(ring.gameObject,false);
            foreach(var marker in regentMarkers)if(marker!=null)SetActive(marker.gameObject,false);
            pendingMuzzleEvents.Clear();muzzleShots.Clear();expiredMuzzleShots.Clear();
            ClearRememberedBuildings();
            combatFeedback.Bind(game.World,game.ObserverPlayer,effectsRoot,ResolveMuzzleOrigin);animationEventCursor=game.World?.Events.Count??0;
            foreach(var visual in visuals.Values)Release(visual);visuals.Clear();
            // Building variants are tied to a match's civilizations and ages.
            // Do not retain whole previous towns when switching civilizations.
            var oldBuildingKeys=new List<string>();
            foreach(var entry in pool)
            {
                if(entry.Value.Count==0||entry.Value.Peek().architecture==null)continue;
                while(entry.Value.Count>0)Destroy(entry.Value.Pop().root.gameObject);
                oldBuildingKeys.Add(entry.Key);
            }
            foreach(string key in oldBuildingKeys)pool.Remove(key);
            ClearRegionalSettlements();
            foreach(var streets in settlementStreets)streets.Dispose();
            settlementStreets.Clear();
            if(game.World!=null)
                for(int owner=0;owner<game.World.Players.Length;owner++)
                    settlementStreets.Add(new SettlementStreets(owner,game.World.Players[owner].civilization));
            ClearOutcrops();
            if(riverTerrain!=null)Destroy(riverTerrain.gameObject);
            // Curved maps own a bank-height terrain mesh; the legacy maps keep
            // their original ground. Never place a flat plane over a carved bank.
            terrain.Find("Ground").GetComponent<MeshRenderer>().enabled=game.World==null||!game.World.Layout.HasScenario&&!game.World.Layout.HasLandRelief&&(!game.World.Layout.HasWater||game.World.MapId==MapTopology.River);
            riverTerrain=WaterPresentation.BuildTerrain(terrain,game.World);
            ResetCover();
            RefreshLandscapeEdge(game.World);
            ResetTerrainFog();
            ResetSignalBeacon(game.World);
            ResetMinimap(game.World);
            AddRaisedSceneryFog();
            foreach(var line in projectiles)line.gameObject.SetActive(false);
            foreach(var line in rallyFlags)line.gameObject.SetActive(false);
            foreach(var p in pulses)Destroy(p.line.gameObject);pulses.Clear();preview.gameObject.SetActive(false);previewJetty.gameObject.SetActive(false);nextFog=0;
            if(caravan!=null)Destroy(caravan.gameObject);if(tradeRoad!=null)Destroy(tradeRoad.gameObject);
            if(tradeRail!=null)Destroy(tradeRail.gameObject);
            if(secondTrail!=null)Destroy(secondTrail.gameObject);
            secondTrail=secondCarrier=secondRail=null;
            caravan=null;tradeRoad=null;tradeRail=null;caravanVisualTier=-1;
            System.Array.Clear(caravanModels,0,caravanModels.Length);
            if(game.World?.Rules.landmarks!=null)CreateTradeViews();
            if(game.World!=null)foreach(var r in game.World.TerrainObstacles)
            {
                var footprint=GridNavigation.BlockedFootprint(new Vector2(r.x,r.y),r.z);
                var rock=new GameObject("Navigation outcrop");rock.transform.SetParent(terrain,false);
                rock.transform.localPosition=new Vector3(footprint.center.x,game.World.SurfaceHeight(footprint.center),footprint.center.y);
                var mesh=OutcropArt.CreateMesh(footprint.width*.5f,rocks.Count);outcropMeshes.Add(mesh);
                rock.AddComponent<MeshFilter>().sharedMesh=mesh;
                rock.AddComponent<MeshRenderer>().sharedMaterial=RockSurfaceArt.MaterialFor(RockSurfaceArt.Finish.Outcrop);
                rocks.Add(rock);
            }
        }
        private Transform riverTerrain;
        private void HidePreviousVisibility()
        {
            System.Array.Fill(fogPixels,FogVeil113.Colour);
            fogVeil.Upload(fogTexture,fogPixels);
            ClearMinimap();
        }
        private void ResetTerrainFog()
        {
            var fog=terrain.Find("Three-state visibility surface");
            if(fogMeshOwner.OwnedMesh!=null)Destroy(fogMeshOwner.OwnedMesh);fogMeshOwner.OwnedMesh=null;
            var layout=game.World?.Layout;
            bool coverWaterEdge=layout!=null&&layout.HasWater&&!layout.HasScenario&&!layout.HasLandRelief;
            fogMaterial.SetFloat("_WorldSpace",coverWaterEdge?1:0);
            fogMaterial.SetFloat("_MapEdgeFade",coverWaterEdge?2.5f:0);
            if(layout==null||!layout.HasScenario&&!layout.HasLandRelief)
            {
                // The fog plane sits above the water and submerged bed. From
                // an oblique camera their borders project beyond a 128m quad.
                // Extend the veil over that gap while keeping its world UVs.
                float veilWidth=coverWaterEdge?136:128;
                fog.GetComponent<MeshFilter>().sharedMesh=flatFogMesh;
                fog.localPosition=new Vector3(64,.08f,64);fog.localRotation=Quaternion.Euler(90,0,0);fog.localScale=new Vector3(veilWidth,veilWidth,1);return;
            }
            const int size=129;var vertices=new Vector3[size*size];var uv=new Vector2[vertices.Length];var triangles=new int[128*128*6];
            for(int z=0;z<size;z++)for(int x=0;x<size;x++)
            {
                var p=new Vector2(x,z);float height=layout.BankHeight(p);if(layout.IsWater(p))height=Mathf.Max(height,layout.WaterHeight);
                int i=x+z*size;vertices[i]=new Vector3(x,height+.08f,z);uv[i]=p/128;
                if(x==128||z==128)continue;int at=(x+z*128)*6,a=i,b=i+size,c=b+1,d=a+1;
                triangles[at]=a;triangles[at+1]=b;triangles[at+2]=c;triangles[at+3]=a;triangles[at+4]=c;triangles[at+5]=d;
            }
            var mesh=new Mesh{name="Terrain conforming visibility",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateBounds();
            fog.localPosition=Vector3.zero;fog.localRotation=Quaternion.identity;fog.localScale=Vector3.one;
            fog.GetComponent<MeshFilter>().sharedMesh=mesh;fogMeshOwner.OwnedMesh=mesh;
        }
        private void ClearOutcrops()
        {
            foreach(var mesh in outcropMeshes)if(mesh!=null)Destroy(mesh);outcropMeshes.Clear();
            foreach(var rock in rocks)if(rock!=null)Destroy(rock);rocks.Clear();
        }
        private void OnDestroy()
        {
            lighting?.Apply(null);
            if(groundCover!=null)Destroy(groundCover);
            if(footprintMaterial!=null)Destroy(footprintMaterial);
            ClearOutcrops();
            if(fogTexture!=null)Destroy(fogTexture);if(Minimap!=null)Destroy(Minimap);
            if(fogMaterial!=null)Destroy(fogMaterial);if(bridgeFogMaterial!=null)Destroy(bridgeFogMaterial);if(lineMaterial!=null)Destroy(lineMaterial);
        }
        private void AddRaisedSceneryFog()
        {
            if(riverTerrain==null)return;
            if(bridgeFogMaterial==null)
            {
                bridgeFogMaterial=new Material(fogMaterial){name="World-space bridge visibility"};
                bridgeFogMaterial.SetFloat("_WorldSpace",1);
                bridgeFogMaterial.SetFloat("_MapEdgeFade",0);
            }
            foreach(Transform crossing in riverTerrain)
            {
                // Individual palms and dressing use RiverSceneryVisibility.
                // The continuous reeds share a mesh across both banks, so
                // their visibility has to be sampled per fragment.
                bool shore=crossing.name=="Clustered bank reeds and gravel";
                if(!shore && !crossing.name.StartsWith("Raised crossing"))continue;
                foreach(var source in crossing.GetComponentsInChildren<MeshFilter>())
                {
                    var overlay=new GameObject(shore?"Bank visibility overlay":"Bridge visibility overlay");
                    overlay.transform.SetParent(source.transform,false);
                    // Share the source geometry. Only the original owns the mesh.
                    overlay.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
                    var renderer=overlay.AddComponent<MeshRenderer>();var materials=new Material[source.sharedMesh.subMeshCount];
                    for(int i=0;i<materials.Length;i++)materials[i]=bridgeFogMaterial;renderer.sharedMaterials=materials;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                    if(shore && source.TryGetComponent<LODGroup>(out var group))
                    {
                        var levels=group.GetLODs();
                        levels[0].renderers=new Renderer[]{source.GetComponent<MeshRenderer>(),renderer};
                        group.SetLODs(levels);
                    }
                }
            }
        }
        // A small presentation-only rounding keeps the visual track close to the
        // simulated caravan path. Bridge approaches retain their authored shape.
        private static List<Vector2> RoadCenterline087(World world,Vector2[] route)
        {
            var result=new List<Vector2>();
            if(route.Length==0)return result;
            result.Add(route[0]);
            for(int i=1;i<route.Length-1;i++)
            {
                Vector2 corner=route[i],before=corner-route[i-1],after=route[i+1]-corner;
                float beforeLength=before.magnitude,afterLength=after.magnitude;
                if(beforeLength<.01f||afterLength<.01f){result.Add(corner);continue;}
                before/=beforeLength;after/=afterLength;
                // Tight turns, including reversals, stay on the original route.
                if(Vector2.Dot(before,after)<-.35f){result.Add(corner);continue;}
                float radius=Mathf.Min(.7f,Mathf.Min(beforeLength,afterLength)*.2f);
                Vector2 entry=corner-before*radius,exit=corner+after*radius;
                bool clear=true;
                for(int step=0;step<=4&&clear;step++)
                {
                    float t=step/4f;
                    Vector2 p=(1-t)*(1-t)*entry+2*(1-t)*t*corner+t*t*exit;
                    // Leave room for the road width near water and bridge ramps.
                    foreach(var offset in new[]{Vector2.zero,Vector2.right,Vector2.left,Vector2.up,Vector2.down})
                    {
                        var probe=p+offset*1.1f;
                        if(world.IsWater(probe)||world.IsBridgeApproach(probe)||world.Layout.IsBridgeSideBarrier(probe)){clear=false;break;}
                    }
                }
                if(!clear){result.Add(corner);continue;}
                result.Add(entry);
                for(int step=1;step<=4;step++)
                {
                    float t=step/4f;
                    result.Add((1-t)*(1-t)*entry+2*(1-t)*t*corner+t*t*exit);
                }
            }
            if(route.Length>1)result.Add(route[route.Length-1]);
            return result;
        }

        private static void AppendRoadRun087(World world,List<Vector2> run,List<Vector3> vertices,List<Color> colors,List<int> indices)
        {
            if(run.Count<2)return;
            int first=vertices.Count;
            for(int i=0;i<run.Count;i++)
            {
                Vector2 incoming=i==0?run[1]-run[0]:run[i]-run[i-1];
                Vector2 outgoing=i==run.Count-1?run[i]-run[i-1]:run[i+1]-run[i];
                if(incoming.sqrMagnitude<.000001f)incoming=outgoing;
                if(outgoing.sqrMagnitude<.000001f)outgoing=incoming;
                if(incoming.sqrMagnitude<.000001f)incoming=outgoing=Vector2.right;
                incoming.Normalize();outgoing.Normalize();
                Vector2 leftA=new Vector2(-incoming.y,incoming.x),leftB=new Vector2(-outgoing.y,outgoing.x);
                Vector2 join=leftA+leftB;
                if(join.sqrMagnitude<.000001f)join=leftB;else join.Normalize();
                float width=Mathf.Min(.86f,.6f/Mathf.Max(.7f,Mathf.Abs(Vector2.Dot(join,leftB))));
                Vector2 left=run[i]+join*width,right=run[i]-join*width;
                Vector2 outerLeft=run[i]+join*(width+.30f),outerRight=run[i]-join*(width+.30f);
                // Never grow the soft shoulder over navigable water, a bridge
                // ramp, or a bridge-side barrier. The simulation is unchanged.
                bool Safe(Vector2 p)=>!world.IsWater(p)&&!world.IsBridgeApproach(p)&&!world.Layout.IsBridgeSideBarrier(p);
                if(!Safe(outerLeft))outerLeft=left;if(!Safe(outerRight))outerRight=right;
                float end=(i==0||i==run.Count-1)?.38f:1f;
                foreach(var point in new[]{outerLeft,left,right,outerRight})
                    vertices.Add(new Vector3(point.x,world.SurfaceHeight(point)+.025f,point.y));
                // The red channel follows the cross-section, including both soft shoulders.
                colors.Add(new Color(0,1,1,0));colors.Add(new Color(.16f,1,1,end));
                colors.Add(new Color(.84f,1,1,end));colors.Add(new Color(1,1,1,0));
            }
            for(int i=0;i<run.Count-1;i++)
            {
                int n=first+i*4;
                for(int lane=0;lane<3;lane++)
                    indices.AddRange(new[]{n+lane,n+lane+4,n+lane+1,n+lane+1,n+lane+4,n+lane+5});
            }
        }

        private void CreateTradeViews()
        {
            var world=game.World;
            if(world.TradeRoute.Length<2)return;
            var route=RoadCenterline087(world,world.TradeRoute);
            var vertices=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();var run=new List<Vector2>();
            void Flush(){AppendRoadRun087(world,run,vertices,colors,indices);run.Clear();}
            for(int i=1;i<route.Count;i++)
            {
                var start=route[i-1];var end=route[i];
                int pieces=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(start,end)*2));
                for(int piece=0;piece<pieces;piece++)
                {
                    var a=Vector2.Lerp(start,end,piece/(float)pieces);var b=Vector2.Lerp(start,end,(piece+1)/(float)pieces);
                    // Timber decks and ramps already provide the road surface.
                    if(world.IsBridgeApproach((a+b)*.5f)){Flush();continue;}
                    if(run.Count==0)run.Add(a);
                    if((b-run[run.Count-1]).sqrMagnitude>.000001f)run.Add(b);
                }
            }
            Flush();
            tradeRoad=ProceduralArt.MeshPart(terrain,"Caravan road",vertices.ToArray(),indices.ToArray(),new Color(.52f,.43f,.27f)).transform;
            var roadMesh=tradeRoad.GetComponent<MeshFilter>().sharedMesh;roadMesh.uv=vertices.ConvertAll(v=>new Vector2(v.x,v.z)).ToArray();roadMesh.colors=colors.ToArray();roadMesh.RecalculateTangents();
            var roadRenderer=tradeRoad.GetComponent<Renderer>();
            roadRenderer.sharedMaterial=LandscapePresentation.RoadMaterial();
            var roadWear=new MaterialPropertyBlock();
            roadWear.SetFloat("_WheelTracks",1);
            roadRenderer.SetPropertyBlock(roadWear);
            roadRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(world.MapId==MapTopology.TwinTrails)
            {
                secondTrail=new GameObject("Returning trade road").transform;
                secondTrail.SetParent(terrain,false);
                secondTrail.localPosition=new Vector3(128,0,128);
                secondTrail.localRotation=Quaternion.Euler(0,180,0);
                Instantiate(tradeRoad,secondTrail,false);
            }
            caravan=new GameObject("Neutral caravan").transform;caravan.SetParent(terrain,false);var caravanStart=world.CaravanPosition;
            caravan.position=new Vector3(caravanStart.x,world.SurfaceHeight(caravanStart),caravanStart.y);
            RefreshTradeRouteArt(world);
            caravan.gameObject.SetActive(false);
        }

        private void RefreshTradeRouteArt(World world)
        {
            int tier=world.TradeRouteTier;
            if(tier==caravanVisualTier)return;
            if(caravanModels[tier]==null)
            {
                if(tier==0)caravanModels[tier]=LandscapePresentation.BuildNeutralCaravan(caravan);
                else if(tier==1)caravanModels[tier]=LandscapePresentation.BuildStagecoach(caravan);
                else caravanModels[tier]=LandscapePresentation.BuildTradeLocomotive(caravan);
            }
            if(caravanVisualTier>=0)SetActive(caravanModels[caravanVisualTier].gameObject,false);
            SetActive(caravanModels[tier].gameObject,true);
            if(tier==2&&tradeRail==null)tradeRail=BuildTradeRail(world);
            if(tradeRail!=null)SetActive(tradeRail.gameObject,tier==2);
            if(secondTrail!=null)
            {
                if(secondCarrier!=null)Destroy(secondCarrier.gameObject);
                secondCarrier=Instantiate(caravan,secondTrail,false);
                secondCarrier.gameObject.SetActive(false);
                if(tradeRail!=null&&secondRail==null)secondRail=Instantiate(tradeRail,secondTrail,false);
                if(secondRail!=null)SetActive(secondRail.gameObject,tier==2);
            }
            caravanVisualTier=tier;
        }

        private Transform BuildTradeRail(World world)
        {
            var samples=new List<Vector2>{world.TradeRoute[0]};
            for(int i=1;i<world.TradeRoute.Length;i++)
            {
                var from=world.TradeRoute[i-1];var to=world.TradeRoute[i];
                float distance=Vector2.Distance(from,to);
                if(distance<.01f)continue;
                int spans=Mathf.CeilToInt(distance/.8f);
                for(int step=1;step<=spans;step++)samples.Add(Vector2.Lerp(from,to,step/(float)spans));
            }

            var track=new ArchitecturalGeometry();
            var iron=ArchitecturalMaterials.Get(Surface.Metal,new Color(.38f,.40f,.37f));
            var wood=ArchitecturalMaterials.Get(Surface.Wood,new Color(.36f,.29f,.18f));
            Vector3 previousLeft=default,previousRight=default;
            for(int i=0;i<samples.Count;i++)
            {
                var point=samples[i];
                var forward=(samples[Mathf.Min(i+1,samples.Count-1)]-samples[Mathf.Max(i-1,0)]).normalized;
                if(forward.sqrMagnitude<.01f&&i>0)forward=(point-samples[i-1]).normalized;
                if(forward.sqrMagnitude<.01f)continue;
                float height=world.SurfaceHeight(point);
                var center=new Vector3(point.x,height+.055f,point.y);
                var side=new Vector3(forward.y,0,-forward.x);
                var left=center-side*.62f;var right=center+side*.62f;
                track.Box(new Vector3(point.x,height+.025f,point.y),new Vector3(1.58f,.043f,.19f),
                    wood,Quaternion.LookRotation(new Vector3(forward.x,0,forward.y)));
                if(i>0)
                {
                    track.Beam(previousLeft,left,.064f,.041f,iron);
                    track.Beam(previousRight,right,.064f,.041f,iron);
                }
                previousLeft=left;previousRight=right;
            }
            return track.Create(terrain,"Trade railroad");
        }
        private void Release(EntityVisual visual)
        {
            if(visual.boatMotion?.Wake!=null)visual.boatMotion.Wake.enabled=false;
            visual.root.gameObject.SetActive(false);visual.root.name="Pooled "+visual.key;if(!pool.TryGetValue(visual.key,out var stack)){stack=new Stack<EntityVisual>();pool[visual.key]=stack;}
            if(visual.architecture!=null&&stack.Count>=8){Destroy(visual.root.gameObject);return;}stack.Push(visual);
        }
        private EntityVisual Acquire(EntityState entity)
        {
            string key=VisualKey(entity);EntityVisual v;
            if(pool.TryGetValue(key,out var stack)&&stack.Count>0)v=stack.Pop();
            else
            {
                var root=new GameObject("Entity "+entity.id).transform;root.SetParent(entityRoot,false);
                var player=entity.owner>=0&&entity.owner<game.World.Players.Length?game.World.Players[entity.owner]:null;
                var skinnedAsset=ResolveSkinnedAsset(entity);
                var skinned=skinnedAsset!=null?skinnedAsset.Create(root,entity.owner):null;
                string artVariant=entity.def.id==World.AztecChinampa&&game.World.ChinampaIrrigated(entity.position)
                    ?"irrigated":World.IsPalisade(entity.def.id)&&game.World.HasPalisadeMasonry(entity.owner)
                    ?"masonry":SkinnedTroopBodies.VariantFor(entity.def.id,player);
                var model=skinned!=null?skinned.ModelRoot:ProceduralArt.BuildEntity(entity,root,player?.civilization,
                    player?.age??1,game.World.MapId,artVariant);
                var architecture=model.GetComponent<ArchitectureModel>();
                var circle=NewLine("Selection",.055f,root);circle.useWorldSpace=false;circle.loop=true;circle.positionCount=32;
                float radius=entity.def.kind==EntityKind.Building?Mathf.Max(entity.def.width,entity.def.depth)*.7f:entity.def.radius+ .35f;
                for(int i=0;i<32;i++)circle.SetPosition(i,new Vector3(Mathf.Sin(i*Mathf.PI/16)*radius,.12f,Mathf.Cos(i*Mathf.PI/16)*radius));
                var health=new GameObject("Health").transform;health.SetParent(root,false);health.localPosition=new Vector3(0,architecture!=null?architecture.LocalBounds.max.y+.35f:2.8f,0);
                if(entity.def.kind==EntityKind.Unit && !entity.def.waterborne &&
                    (entity.def.tags & (Tags.Cavalry|Tags.Artillery))==0)
                    health.localScale=new Vector3(.77f,1,1);
                ProceduralArt.Part(health,"Health backing",PrimitiveType.Cube,Vector3.zero,new Vector3(1.65f,.16f,.035f),new Color(.12f,.15f,.12f));
                var bar=ProceduralArt.Part(health,"Health remaining",PrimitiveType.Cube,new Vector3(0,0,-.04f),new Vector3(1.55f,.11f,.045f),HealthyBarColor).transform;
                v=new EntityVisual{key=key,root=root,model=model,circle=circle,health=health,bar=bar,barRenderer=bar.GetComponent<Renderer>(),rig=model.GetComponent<UnitRig>(),skinned=skinned,animalWalk=model.GetComponent<QuadrupedWalk>(),boatMotion=model.GetComponent<BoatPresentationMotion>(),architecture=architecture,roleMarker=BuildRoleMarker(entity,root)};
            }
            v.root.gameObject.SetActive(true);v.root.name="Entity "+entity.id;v.root.position=EntityPosition(entity);v.model.localScale=Vector3.one;v.model.localPosition=Vector3.zero;
            v.firedAt=v.hurtAt=v.deathAt=-1000;v.navalSinking=false;v.firedMelee=false;v.pickReady=false;v.pickRootPosition=v.root.position;v.poseSeen=false;v.nextOffscreenPose=0;v.ringTintReady=false;v.healthFraction=-1;v.healthBarStatus=null;v.facing=CanShowMedicalActivity076(game.World,game.ObserverPlayer,entity)&&entity.facing.sqrMagnitude>.001f?Quaternion.LookRotation(new Vector3(entity.facing.x,0,entity.facing.y)):Quaternion.identity;if(entity.def.id=="dock"){var direction=game.World.DockWaterDirection(entity.position);v.facing=Quaternion.Euler(0,-Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,0);}
            if(v.roleMarker!=null)TintLine(v.roleMarker,game.World.AreAllies(game.ObserverPlayer,entity.owner)?new Color(.16f,.78f,.89f):new Color(.98f,.96f,.78f));
            v.model.rotation=v.facing;v.animalWalk?.ResetMotion(v.root.position,entity.id);v.rig?.RestoreInitialPose();v.rig?.ResetStride();v.skinned?.SetOwner(entity.owner);v.skinned?.ResetPlayback(game.World.Time,entity.id);
            SettlementBuildingGround.Attach(game.World,entity,v.root,v.architecture);
            return v;
        }
        private SkinnedUnitAsset ResolveSkinnedAsset(EntityState entity)
        {
            if(entity.def.kind!=EntityKind.Unit)return null;
            var player=entity.owner>=0&&entity.owner<game.World.Players.Length?game.World.Players[entity.owner]:null;
            return SkinnedUnitCatalog.ResolveForPresentation(skinnedUnits,entity.def.id,player?.civilization,player?.age??1);
        }
        private string VisualKey(EntityState entity)
        {
            string key=entity.def.id+"_"+entity.owner;
            if(World.IsPalisade(entity.def.id)&&game.World.HasPalisadeMasonry(entity.owner))key+="_masonry";
            var skinnedAsset=ResolveSkinnedAsset(entity);
            if(skinnedAsset!=null)return key+"_skin_"+skinnedAsset.CacheKey;
            if(entity.def.kind==EntityKind.Unit)
            {
                var owner=entity.owner>=0&&entity.owner<game.World.Players.Length?game.World.Players[entity.owner]:null;
                var body=SkinnedTroopBodies.Resolve(entity.def.id,owner?.civilization,SkinnedTroopBodies.VariantFor(entity.def.id,owner));
                if(body!=null)return key+"_body_"+body.prefab.GetEntityId();
            }
            if(DetailedEnvironment.UsesSahelModel(entity,game.World.MapId))return key+"_sahel";
            if(entity.Worker&&entity.owner>=0&&game.World.Players[entity.owner].civilization=="lakota")return key+"_lakota";
            if(entity.def.kind!=EntityKind.Building)return key;
            var player=entity.owner>=0&&entity.owner<game.World.Players.Length?game.World.Players[entity.owner]:null;
            if(entity.def.id=="dock")return key+"_"+WaterPresentation.DockStyleFor(player?.civilization);
            int lot=DetailedArchitecture.Lot(entity);
            if(lot!=0)key+="_lot"+lot;
            return key+"_"+DetailedArchitecture.CivilizationFor(entity,player?.civilization)+"_"+(player?.age??1);
        }
        private Vector3 EntityPosition(EntityState entity)=>new Vector3(entity.position.x,game.World.SurfaceHeight(entity.position,entity.def.waterborne),entity.position.y);
        private bool MatchesBuildingVariant(EntityVisual visual,EntityState entity)
        {
            if(entity.def.id=="dock")return visual.architecture!=null;
            var player=entity.owner>=0&&entity.owner<game.World.Players.Length?game.World.Players[entity.owner]:null;
            return visual.architecture!=null&&visual.architecture.Age==(player?.age??1)
                &&visual.architecture.Civilization==DetailedArchitecture.CivilizationFor(entity,player?.civilization);
        }
        private void LateUpdate()
        {
            LastFrameMs=LastFogMs=0;LastPoseApplications=LastOffscreenPoseSkips=LastCameraRelevantUnits=0;
            long started=System.Diagnostics.Stopwatch.GetTimestamp();
            if(game.World!=null)WaterPresentation.Tick(game.World);
            UpdateGuidedMarker();
            var world=game.World;if(game.InMenu||world==null)return;ConsumeAnimationEvents(world);
            UpdateRegionalSettlements(world);
            BeginFootfalls();
            foreach(var entity in world.Entities)
            {
                bool show=entity.Alive&&world.IsVisible(game.ObserverPlayer,entity)&&
                    !(entity.def.id=="trade_socket"&&world.TradingPostAt(entity.id)!=null)&&
                    !MineCoveredByVisibleMonastery(world,game.ObserverPlayer,entity);
                bool showDowned=entity.ExplorerDowned&&world.Fog.At(game.ObserverPlayer,entity.position)==VisibilityState.Visible;
                if(!visuals.TryGetValue(entity.id,out var visual))
                {if(!show&&!showDowned)continue;visual=Acquire(entity);visuals.Add(entity.id,visual);}
                if(showDowned)
                {
                    visual.deathAt=entity.explorerRecoverAt-World.ExplorerRecoveryDelay;
                    visual.root.position=EntityPosition(entity);
                    SetActive(visual.root.gameObject,true);
                    SetActive(visual.circle.gameObject,false);
                    SetActive(visual.health.gameObject,false);
                    if(visual.roleMarker!=null)SetActive(visual.roleMarker.gameObject,false);
                    ApplyPose(visual,entity,world);
                    continue;
                }
                if(!show)
                {
                    float deathDuration=entity.def.waterborne?(visual.navalSinking?BoatPresentationMotion.SinkingSeconds:0):
                        Mathf.Max(.7f,(visual.skinned?.DeathDuration??0)+.05f);
                    if(!entity.Alive&&entity.def.kind==EntityKind.Unit&&world.Time-visual.deathAt<deathDuration&&world.Fog.At(game.ObserverPlayer,entity.position)==VisibilityState.Visible)
                    {visual.root.gameObject.SetActive(true);visual.circle.gameObject.SetActive(false);visual.health.gameObject.SetActive(false);if(visual.roleMarker!=null)SetActive(visual.roleMarker.gameObject,false);ApplyPose(visual,entity,world);continue;}
                    if(!entity.Alive){Release(visual);visuals.Remove(entity.id);}else visual.root.gameObject.SetActive(false);
                    continue;
                }
                // A stable entity ID can change its role during revolution. Only
                // visible models refresh, preserving the normal fog boundary.
                if(visual.key!=VisualKey(entity)||entity.def.kind==EntityKind.Building&&!MatchesBuildingVariant(visual,entity))
                {visual.root.gameObject.SetActive(false);Destroy(visual.root.gameObject);visual=Acquire(entity);visuals[entity.id]=visual;}
                if(World.IsPalisadeGate(entity.def.id))visual.architecture?.SetPalisadeGate(entity.palisadeGateOpen);
                bool fromFog=!visual.root.gameObject.activeSelf;
                SetActive(visual.root.gameObject,true);var targetPosition=EntityPosition(entity);
                if(visual.deathAt>=0)
                {
                    visual.deathAt=visual.firedAt=visual.hurtAt=-1000;
                    visual.navalSinking=false;
                    visual.poseSeen=false;
                    visual.root.position=targetPosition;
                }
                if(fromFog&&visual.animalWalk!=null)
                {
                    visual.root.position=targetPosition;
                    visual.animalWalk.ResetMotion(targetPosition,entity.id);
                }
                if(!game.IsPaused&&!visual.root.position.Equals(targetPosition))visual.root.position=Vector3.Lerp(visual.root.position,targetPosition,.55f);
                if((visual.root.position-targetPosition).sqrMagnitude>16)visual.root.position=targetPosition;
                if(!game.IsPaused&&world.Time-visual.firedAt>=.22f&&(entity.def.kind==EntityKind.Unit||visual.animalWalk!=null)&&CanShowMedicalActivity076(world,game.ObserverPlayer,entity)&&entity.facing.sqrMagnitude>.01f)
                {
                    var heading=Quaternion.LookRotation(new Vector3(entity.facing.x,0,entity.facing.y));
                    if(visual.boatMotion?.FiresBroadside==true&&
                        (entity.fireAt>=world.Time||entity.status=="Reloading"&&entity.attackTarget!=0))
                        heading=visual.boatMotion.GunneryHeading(heading,visual.facing);
                    visual.facing=visual.animalWalk!=null
                        ?Quaternion.RotateTowards(visual.facing,heading,Time.deltaTime*560)
                        :Quaternion.Slerp(visual.facing,heading,.35f);
                }
                if(visual.architecture!=null&&visual.constructionStage!=visual.architecture.ConstructionStage(entity.construction))
                {visual.architecture.SetConstruction(entity.construction);visual.constructionStage=visual.architecture.ConstructionStage(entity.construction);visual.pickReady=false;}
                // Units use their projected selection radius. Only static building/resource
                // models need this envelope; do not enumerate animated unit renderers.
                if(entity.def.kind!=EntityKind.Unit&&visual.animalWalk==null)
                {
                    var scale=visual.model.lossyScale;
                    if((scale-visual.pickScale).sqrMagnitude>.0001f||!visual.pickReady)
                    {visual.pickBounds=EntityPickGeometry.WorldBounds(visual.model);visual.pickScale=scale;visual.pickReady=true;}
                    else visual.pickBounds.center+=visual.root.position-visual.pickRootPosition;
                    visual.pickRootPosition=visual.root.position;
                }
                bool selected=game.Controls.Selected.Contains(entity.id);SetActive(visual.circle.gameObject,selected);
                if(selected&&(!visual.ringTintReady||visual.ringTintOwner!=entity.owner))
                {TintLine(visual.circle,world.AreEnemies(game.ObserverPlayer,entity.owner)?new Color(1,.4f,.25f):new Color(.8f,.87f,.4f));visual.ringTintReady=true;visual.ringTintOwner=entity.owner;}
                if(visual.roleMarker!=null)SetActive(visual.roleMarker.gameObject,game.Options.friendEnemyPatterns&&entity.Alive);
                var healthState=entity.hillsideWound.pulses>0?HealthBarStatus.Wounded:
                    world.MeleeSnareRemaining(entity)>0?HealthBarStatus.Slowed:HealthBarStatus.Normal;
                float maxHp=world.MaxHp(entity);bool showHealth=selected||healthState!=HealthBarStatus.Normal||entity.hp<maxHp*.97f||!entity.Complete;SetActive(visual.health.gameObject,showHealth);
                if(showHealth)
                {
                    // Relationship changes the existing bar only. A full-health
                    // rival stays unmarked, and temporary effects take priority.
                    if(healthState==HealthBarStatus.Normal && world.AreEnemies(game.ObserverPlayer,entity.owner))
                        healthState=HealthBarStatus.Rival;
                    var cameraRotation=game.GameCamera.transform.rotation;if(!visual.health.rotation.Equals(cameraRotation))visual.health.rotation=cameraRotation;
                    float health=Mathf.Clamp01(entity.hp/maxHp);
                    if(health!=visual.healthFraction){visual.bar.localScale=new Vector3(1.55f*health,.11f,.045f);visual.bar.localPosition=new Vector3((health-1)*.775f,0,-.04f);visual.healthFraction=health;}
                    if(visual.healthBarStatus!=healthState)
                    {
                        Color color=healthState switch
                        {
                            HealthBarStatus.Rival=>RivalBarColor,
                            HealthBarStatus.Wounded=>WoundBarColor,
                            HealthBarStatus.Slowed=>SlowedBarColor,
                            _=>HealthyBarColor
                        };
                        terrainTint.SetColor("_BaseColor",color);
                        visual.barRenderer.SetPropertyBlock(terrainTint);
                        visual.healthBarStatus=healthState;
                    }
                }
                if(visual.animalWalk!=null)
                {
                    if(!game.IsPaused)
                    {
                        if(entity.livestockHarvesting)
                        {
                            visual.model.rotation=visual.facing*Quaternion.Euler(0,0,84);
                            visual.animalWalk.ResetMotion(visual.root.position,entity.id);
                            visual.model.localPosition=new Vector3(0,entity.def.id==World.BeefCattle?.40f:.31f,0);
                        }
                        else
                        {
                            visual.model.rotation=visual.facing;
                            visual.animalWalk.Observe(visual.root.position,Time.deltaTime,world.Layout);
                        }
                    }
                }
                else if(entity.def.kind==EntityKind.Unit)
                {
                    // Fog eligibility remains simulation-owned. Only the rate of
                    // bones outside a generous camera border is reduced; roots,
                    // orders, visibility and hit geometry still update normally.
                    bool relevant=selected||CameraContainsAnimation(game.GameCamera,visual.root.position+Vector3.up);
                    if(relevant)
                    {
                        LastCameraRelevantUnits++;
                        AddFootfalls(entity,visual,world);
                    }
                    if(relevant||!visual.poseSeen||Time.unscaledTime>=visual.nextOffscreenPose)
                    {int count=PoseCount(visual);ApplyPose(visual,entity,world);LastPoseApplications+=PoseCount(visual)-count;visual.poseSeen=true;visual.nextOffscreenPose=Time.unscaledTime+OffscreenPoseInterval;}
                    else LastOffscreenPoseSkips++;
                    if(relevant&&visual.boatMotion!=null&&entity.hp<maxHp*BoatPresentationMotion.DamagedThreshold)
                        combatFeedback.MarkHullDamage(entity.id,visual.model,visual.root.position,visual.boatMotion.HullLength,entity.hp/maxHp);
                }
            }
            DrawFootfalls();
            UpdateStandard(world,game.ObserverPlayer);
            UpdateRememberedBuildings(world,game.ObserverPlayer);
            UpdateRememberedResources(world,game.ObserverPlayer);
            if(Time.unscaledTime>=nextFog)
            {
                nextFog=Time.unscaledTime+.35f;
                long fogStarted=System.Diagnostics.Stopwatch.GetTimestamp();
                UpdateFog(world);
                UpdateIncaRoadView(world,game.ObserverPlayer);
                RefreshCover(world);
                LastFogMs=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-fogStarted)*1000.0/System.Diagnostics.Stopwatch.Frequency);
                foreach(var streets in settlementStreets)streets.Refresh(world,game.ObserverPlayer,terrain);
            }
            CaptureMuzzleOrigins(world);UpdateProjectiles(world);UpdateRallyFlags(world);combatFeedback.Tick();UpdatePreview();UpdateSpyglassMarkers(world);
            if(world.MapObjective?.mode==World.RegicideMode)UpdateRegentMarkers(world);
            RefreshSignalBeacon(world);
            if(caravan!=null)
            {
                RefreshTradeRouteArt(world);
                var p=world.CaravanPosition;
                SetActive(caravan.gameObject,world.Fog.At(game.ObserverPlayer,p)==VisibilityState.Visible);
                var position=new Vector3(p.x,world.SurfaceHeight(p),p.y);
                var delta=position-caravan.position;
                if(delta.sqrMagnitude>.00001f)caravan.rotation=Quaternion.LookRotation(delta);
                caravan.position=position;
                if(secondCarrier!=null)
                {
                    secondCarrier.localPosition=caravan.localPosition;
                    secondCarrier.localRotation=caravan.localRotation;
                    SetActive(secondCarrier.gameObject,world.Fog.At(game.ObserverPlayer,MapGeneration.Flip(p))==VisibilityState.Visible);
                }
            }
            for(int i=pulses.Count-1;i>=0;i--)
            {var pulse=pulses[i];float elapsed=Time.unscaledTime-pulse.time;if(elapsed>1){Destroy(pulse.line.gameObject);pulses.RemoveAt(i);continue;}SetRing(pulse.line,pulse.point,.5f+elapsed*1.3f,pulse.waterborne);}
            LastFrameMs=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency);
        }
        private static void SetActive(GameObject part,bool active){if(part.activeSelf!=active)part.SetActive(active);}
        private static bool CameraContainsAnimation(Camera camera,Vector3 point)
        {
            var p=camera.WorldToViewportPoint(point);
            // The border covers mounted figures, hulls and shadows before their
            // center enters the actual viewport. Re-entry applies this frame.
            return p.z>0&&p.x>-.15f&&p.x<1.15f&&p.y>-.15f&&p.y<1.15f;
        }
        private void ConsumeAnimationEvents(World world)
        {
            for(;animationEventCursor<world.Events.Count;animationEventCursor++)
            {
                var ev=world.Events[animationEventCursor];if((ev.visibilityMask&(1<<game.ObserverPlayer))==0)continue;
                if(ev.kind=="TraditionUsed"){RaiseFestival(world,ev);continue;}
                if(ev.kind=="TexasSaberStrike")
                {
                    if(world.Time-ev.time<.32f&&world.Fog.At(game.ObserverPlayer,ev.position)==VisibilityState.Visible)
                        Pulse(ev.position,ev.target,true);
                    continue;
                }
                if(ev.kind!="Fire"&&ev.kind!="Damage"&&ev.kind!="Death")continue;
                bool sinking=ev.kind=="Death"&&CombatFeedback.IsNavalCombatDeath(world,ev);
                int id=ev.kind=="Damage"?ev.target:ev.entity;
                if(!visuals.TryGetValue(id,out var visual))
                {
                    var entity=world.Get(id);
                    float lifetime=sinking?BoatPresentationMotion.SinkingSeconds:.7f;
                    if(entity==null||entity.def.kind!=EntityKind.Unit||world.Time-ev.time>=lifetime||world.Fog.At(game.ObserverPlayer,entity.position)!=VisibilityState.Visible)continue;
                    visual=Acquire(entity);visuals.Add(id,visual);
                }
                if(ev.kind=="Fire")
                {
                    visual.firedAt=ev.time;
                    visual.firedMelee=CombatFeedback.IsMeleeFire(ev);
                    var bearing=ev.facing.sqrMagnitude>.001f?
                        Quaternion.LookRotation(new Vector3(ev.facing.x,0,ev.facing.y)):visual.facing;
                    if(!visual.firedMelee&&visual.boatMotion?.HasMuzzle==true)
                    {
                        var hullAttitude=Quaternion.Inverse(visual.facing)*visual.model.rotation;
                        visual.facing=visual.boatMotion.GunneryHeading(bearing,visual.facing);
                        if(CombatFeedback.CanDisplay(world,game.ObserverPlayer,ev))
                        {
                            var waterline=new Vector3(ev.position.x,world.Layout.WaterHeight,ev.position.y);
                            var origin=waterline+visual.model.localPosition+
                                visual.boatMotion.ShotOffset(visual.facing,bearing,hullAttitude);
                            StoreMuzzleOrigin(world,ev,origin);
                        }
                    }
                    else visual.facing=bearing;
                    if(!visual.firedMelee&&(visual.rig?.CrossbowGuide!=null||visual.skinned?.Muzzle!=null))pendingMuzzleEvents.Add(ev);
                }
                else if(ev.kind=="Damage"&&ev.message!=World.HillsideWoundReason)visual.hurtAt=ev.time;
                else if(ev.kind=="Death"){visual.deathAt=ev.time;visual.navalSinking=sinking;}
            }
        }
        private void CaptureMuzzleOrigins(World world)
        {
            expiredMuzzleShots.Clear();
            foreach(var shot in muzzleShots)if(world.Time>shot.Value.expiresAt)expiredMuzzleShots.Add(shot.Key);
            foreach(var key in expiredMuzzleShots)muzzleShots.Remove(key);
            foreach(var ev in pendingMuzzleEvents)
            {
                var key=(ev.entity,ev.time);
                if(muzzleShots.ContainsKey(key)||!CombatFeedback.CanDisplay(world,game.ObserverPlayer,ev)||
                    !visuals.TryGetValue(ev.entity,out var visual)||!visual.root.gameObject.activeInHierarchy)continue;
                var launchPoint=visual.rig?.CrossbowGuide??visual.skinned?.Muzzle;
                if(launchPoint==null)continue;
                var entity=world.Get(ev.entity);if(entity==null)continue;
                // A fresh shot also samples offscreen bones. Preserve the event's ground
                // position and facing; later movement must never drag this shot's origin.
                int count=PoseCount(visual);ApplyPose(visual,entity,world);LastPoseApplications+=PoseCount(visual)-count;
                var facing=ev.facing.sqrMagnitude>.001f?Quaternion.LookRotation(new Vector3(ev.facing.x,0,ev.facing.y)):visual.facing;
                var offset=Quaternion.Inverse(visual.model.rotation)*(launchPoint.position-visual.root.position);
                var origin=new Vector3(ev.position.x,world.SurfaceHeight(ev.position,entity.def.waterborne),ev.position.y)+facing*offset;
                StoreMuzzleOrigin(world,ev,origin);
            }
            pendingMuzzleEvents.Clear();
        }
        private void StoreMuzzleOrigin(World world,SimEvent ev,Vector3 origin)
        {
            if(!SkinnedUnitAsset.Finite(origin.x)||!SkinnedUnitAsset.Finite(origin.y)||!SkinnedUnitAsset.Finite(origin.z)||
                world.Fog.At(game.ObserverPlayer,new Vector2(origin.x,origin.z))!=VisibilityState.Visible)return;
            float expiresAt=ev.time+2;
            foreach(var projectile in world.Projectiles)
                if(projectile.source==ev.entity&&projectile.firedAt==ev.time)expiresAt=Mathf.Max(expiresAt,projectile.hitAt+.1f);
            muzzleShots[(ev.entity,ev.time)]=new MuzzleShot{origin=origin,expiresAt=expiresAt};
        }
        private Vector3? ResolveMuzzleOrigin(int source,float time)=>muzzleShots.TryGetValue((source,time),out var shot)?shot.origin:(Vector3?)null;
        private void UpdateRallyFlags(World world)
        {
            int used=0;
            foreach(int id in game.Controls.Selected)
            {
                var building=world.Get(id);
                if(building==null||!building.Alive||building.owner!=game.ObserverPlayer)continue;
                if(building.def.kind!=EntityKind.Building&&!world.CanRallyFromPathfinder(building))continue;
                if(rallyFlags.Count<=used)rallyFlags.Add(NewLine("Owned rally intention",.09f));
                var flag=rallyFlags[used++];flag.gameObject.SetActive(true);flag.positionCount=5;
                // This is the player's remembered destination, not a query of a
                // hidden target. It remains a valid intention marker in the fog.
                Vector2 p=building.rally;float y=world.SurfaceHeight(p,building.def.id=="dock");flag.SetPosition(0,new Vector3(p.x,y+.15f,p.y));flag.SetPosition(1,new Vector3(p.x,y+3,p.y));
                flag.SetPosition(2,new Vector3(p.x+1.15f,y+2.6f,p.y));flag.SetPosition(3,new Vector3(p.x,y+2.2f,p.y));flag.SetPosition(4,new Vector3(p.x,y+3,p.y));
                TintLine(flag,building.rallyTarget==0?new Color(.95f,.79f,.3f):new Color(.3f,.92f,.8f));
            }
            for(int i=used;i<rallyFlags.Count;i++)rallyFlags[i].gameObject.SetActive(false);
        }
        public static bool CanShowMedicalActivity076(World world,int observer,EntityState actor)
        {return actor==null||!actor.Healer||actor.healingTarget==0||world.IsVisible(observer,world.Get(actor.healingTarget));}
        private static int PoseCount(EntityVisual visual)=>visual.skinned?.PoseApplicationCount??visual.rig?.PoseApplicationCount??0;
        private void ApplyPose(EntityVisual visual,EntityState entity,World world)
        {
            bool melee=entity.shotMelee||world.NizamAssaultActive(entity);
            var pose=UnitAnimation.Evaluate(entity,world.Time,visual.firedAt,visual.hurtAt,visual.deathAt,
                world.Get(entity.work.target),world.NizamAssaultActive(entity),world.WeaponWindup(entity,melee),
                world.WeaponPeriod(entity,melee,world.Get(entity.attackTarget)));
            if(pose.state==UnitPoseState.Fire)
            {
                pose.melee=visual.firedMelee;
                if(entity.def.id==World.IncaRunner)pose.polearm=pose.melee;
            }
            pose.grenadeLauncher=world.HasGrenadeLaunchers(entity);
            pose.sovnya=pose.melee&&world.UsesSovnyaSidearm(entity);
            pose.sweepingMelee=world.MeleeAreaRadius(entity)>0;
            if(pose.state==UnitPoseState.Heal&&!CanShowMedicalActivity076(world,game.ObserverPlayer,entity))
            {pose.state=UnitPoseState.Idle;pose.actionPhase=0;}
            if(visual.skinned!=null)
            {
                if(pose.state==UnitPoseState.Death)pose.death=Mathf.Clamp01((world.Time-visual.deathAt)/Mathf.Max(.01f,visual.skinned.DeathDuration));
                visual.model.localPosition=Vector3.zero;visual.model.rotation=visual.facing;
                visual.skinned.Apply(pose,world.Time);return;
            }
            visual.rig?.ApplySprintStride(ref pose,world.Time);
            UnitAnimation.Apply(visual.rig,pose,world.Time);
            if(visual.boatMotion!=null)
            {
                visual.boatMotion.Apply(pose,world.Time,World.FullSteamActive(entity,world.Time));
                visual.boatMotion.ApplyHullPose(visual.facing,pose,entity.hp/world.MaxHp(entity),world.Time-visual.deathAt,world.Time,entity.id);
                return;
            }
            float bob=pose.moving?Mathf.Abs(Mathf.Sin(pose.locomotionPhase))*.035f:0;
            var position=new Vector3(0,bob-pose.death*.28f,0);if(!visual.model.localPosition.Equals(position))visual.model.localPosition=position;
            var rotation=visual.facing*Quaternion.Euler(pose.hurt*-9,0,pose.death*84);if(!visual.model.rotation.Equals(rotation))visual.model.rotation=rotation;
        }
        private void UpdateSpyglassMarkers(World world)
        {
            bool aiming=game.Controls.TrySpyglassAimPoint(out var cursor,out string reason);
            if(aiming)
            {
                var tint=reason==""?new Color(.45f,.94f,.59f):new Color(1,.37f,.28f);
                if(spyglassAim==null)spyglassAim=NewSpyglassMarker("Spyglass targeting radius",tint);
                else if(spyglassAim.startColor!=tint)TintLine(spyglassAim,tint);
                if(!spyglassAim.gameObject.activeSelf||!spyglassAimCenter.Equals(cursor))
                {
                    DrawSpyglassMarker(world,spyglassAim,cursor);
                    spyglassAimCenter=cursor;
                }
            }
            if(spyglassAim!=null)SetActive(spyglassAim.gameObject,aiming);
            for(int source=0;source<spyglassRings.Length;source++)
            {
                bool active=world.TryGetSpyglass(game.ObserverPlayer,source,out var point);
                var ring=spyglassRings[source];
                if(active)
                {
                    if(ring==null)ring=spyglassRings[source]=NewSpyglassMarker("Team spyglass sight",new Color(.35f,.93f,.94f));
                    if(!ring.gameObject.activeSelf||!spyglassRingCenters[source].Equals(point))
                    {
                        DrawSpyglassMarker(world,ring,point);
                        spyglassRingCenters[source]=point;
                    }
                }
                if(ring!=null)SetActive(ring.gameObject,active);
            }
        }

        private LineRenderer NewSpyglassMarker(string name,Color color)
        {
            var line=NewLine(name,.12f);line.loop=true;line.positionCount=32;TintLine(line,color);line.gameObject.SetActive(false);return line;
        }

        private EntityState RegentMarkerAnchor(World world,int player,out bool allied)
        {
            int observer=game.ObserverPlayer;
            allied=world.AreAllies(observer,player);
            if(!world.IsPlayerActive(player))return null;
            var regent=world.Regent(player);
            if(regent?.Alive!=true)return null;
            if(!allied)return world.IsVisible(observer,regent)?regent:null;
            return regent.garrisonedIn==0?regent:world.Get(regent.garrisonedIn);
        }

        private void UpdateRegentMarkers(World world)
        {
            for(int player=0;player<world.Players.Length;player++)
            {
                var anchor=RegentMarkerAnchor(world,player,out bool allied);
                var marker=regentMarkers[player];
                if(anchor==null||!anchor.Alive)
                {
                    if(marker!=null)SetActive(marker.gameObject,false);
                    continue;
                }
                if(marker==null)
                {
                    marker=regentMarkers[player]=NewLine("Regent crown P"+(player+1),.12f);
                    marker.useWorldSpace=false;marker.loop=true;
                    var crown=new[]{new Vector3(-.40f,-.23f),new Vector3(-.62f,.36f),new Vector3(-.29f,.13f),
                        new Vector3(0,.47f),new Vector3(.29f,.13f),new Vector3(.62f,.36f),new Vector3(.40f,-.23f)};
                    marker.positionCount=crown.Length;marker.SetPositions(crown);
                }
                Color color=allied?AlliedRegentColor:RivalRegentColor;
                if(marker.startColor!=color)TintLine(marker,color);
                var position=visuals.TryGetValue(anchor.id,out var visual)?visual.root.position:EntityPosition(anchor);
                marker.transform.SetPositionAndRotation(position+Vector3.up*3.5f,game.GameCamera.transform.rotation);
                SetActive(marker.gameObject,true);
            }
        }

        private static Vector2 SpyglassRingPoint(Vector2 center,int step)
        {
            float angle=step*Mathf.PI/16;
            return center+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*World.SpyglassRadius;
        }

        private static void DrawSpyglassMarker(World world,LineRenderer line,Vector2 center)
        {
            for(int i=0;i<line.positionCount;i++)
            {
                var point=SpyglassRingPoint(center,i);
                point=new Vector2(Mathf.Clamp(point.x,0,128),Mathf.Clamp(point.y,0,128));
                float height=world.SurfaceHeight(point,world.IsWater(point)&&!world.IsBridge(point));
                line.SetPosition(i,new Vector3(point.x,height+.23f,point.y));
            }
        }

        private void UpdateFog(World world)
        {
            bool fogChanged=false;
            foreach(var rock in rocks)
            {
                var point=rock.transform.position;var state=world.Fog.At(game.ObserverPlayer,new Vector2(point.x,point.z));
                rock.SetActive(state!=VisibilityState.Unexplored);
                bool authored=AuthoredOutcrop140.Material!=null;
                terrainTint.SetColor("_BaseColor",authored
                    ?(state==VisibilityState.Visible?Color.white:new Color(.45f,.46f,.44f))
                    :(state==VisibilityState.Visible?new Color(.38f,.39f,.33f):new Color(.17f,.18f,.15f)));
                rock.GetComponent<Renderer>().SetPropertyBlock(terrainTint);
            }
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {
                var visibility=world.Fog.At(game.ObserverPlayer,new Vector2(x,y));int i=y*128+x;
                byte opacity=(byte)(visibility==VisibilityState.Visible?0:visibility==VisibilityState.Explored?170:255);
                fogChanged|=fogPixels[i].a!=opacity;fogPixels[i].a=opacity;
            }
            if(fogChanged)fogVeil.Upload(fogTexture,fogPixels);
            UpdateMinimap(world,game.ObserverPlayer);
        }
        private void UpdateProjectiles(World world)
        {
            int used=0;foreach(var p in world.Projectiles)
            {
                float t=Mathf.InverseLerp(p.firedAt,p.hitAt,world.Time);var target=world.Get(p.target);
                Vector2 end=!p.ridgeJavelin&&target!=null&&world.IsVisible(game.ObserverPlayer,target)?target.position:p.end;
                var source=world.Get(p.source);
                string sourceId=source?.def.id;bool naval=source?.def.waterborne==true;
                float muzzle=ProceduralArt.AuthoredMuzzleHeight(sourceId,sourceId is "gunboat" or World.DanishCutter?.83f:
                    sourceId==World.IncaRidgeCitadel?2.82f:1.25f);
                Vector3 start=new Vector3(p.start.x,world.SurfaceHeight(p.start,source?.def.waterborne??false)+muzzle,p.start.y);
                if(!p.galleassRoundel)start=ResolveMuzzleOrigin(p.source,p.firedAt)??start;
                Vector3 finish=new Vector3(end.x,world.SurfaceHeight(end,!p.ridgeJavelin&&target?.def.waterborne==true)+(p.ridgeJavelin?.12f:.8f),end.y);
                if(p.galleassRoundel)
                {
                    start.y=MapTopology.WaterHeight+.58f;
                    start+=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(finish-start,Vector3.up)*.40f,.72f);
                }
                if(sourceId==World.IncaRaft)
                {
                    DrawRaftVolley(world,start,finish,t,ref used);
                    continue;
                }
                if(sourceId==World.IncaCordThrower)
                {
                    DrawWeightedCord(world,start,finish,t,ref used);
                    continue;
                }
                bool incendiary=p.incendiary||sourceId=="flaming_arrow"||sourceId=="flying_crow";
                bool jet=sourceId=="flamethrower",javelin=p.ridgeJavelin||sourceId==World.YorubaLegionary||ProceduralArt.EthiopianJavelin122(sourceId),stone=sourceId==World.IncaSlinger;
                bool arrow=ProceduralArt.FiresArrow(sourceId)||incendiary||javelin,bolt=sourceId is World.SpanishCrossbowman or World.PortugueseCrossbowman;
                bool woundArrow=sourceId==World.IncaBowman&&p.kind==DamageKind.Ranged;
                float arc=sourceId is "morutaru" or "hand_mortar" or "sebastopol_mortar"?3.4f:p.ridgeJavelin?1.7f:p.galleassRoundel?.45f:stone?1.8f:p.launchedGrenade?1.08f:p.incendiary?.95f:jet?.13f:javelin?.66f:p.splash>0?1.5f:.15f;
                Vector3 pos=Vector3.Lerp(start,finish,t);pos.y+=Mathf.Sin(t*Mathf.PI)*arc;
                Vector3 direction=(finish-start).normalized;
                float trail=jet?1.45f:javelin?1.16f:bolt?.46f:arrow?.75f:naval?1.15f:stone?.13f:p.splash>0?.65f:.4f;
                if(naval)trail=Mathf.Clamp(Vector3.Dot(pos-start,direction),0,trail);
                Vector3 tail=pos-direction*trail;
                if(world.Fog.At(game.ObserverPlayer,new Vector2(pos.x,pos.z))!=VisibilityState.Visible||world.Fog.At(game.ObserverPlayer,new Vector2(tail.x,tail.z))!=VisibilityState.Visible)continue;
                while(projectiles.Count<=used)projectiles.Add(NewLine("Projectile",.055f));var line=projectiles[used++];line.gameObject.SetActive(true);line.positionCount=arrow?5:2;
                line.widthMultiplier=naval?.095f:stone?.13f:.055f;
                line.SetPosition(0,tail);line.SetPosition(1,pos);
                if(arrow)
                {
                    Vector3 side=Vector3.Cross(direction,Vector3.up).normalized*(bolt?.075f:.12f);
                    Vector3 headBase=pos-direction*(bolt?.13f:.2f);
                    line.SetPosition(2,headBase+side);line.SetPosition(3,pos);line.SetPosition(4,headBase-side);
                }
                TintLine(line,incendiary||jet?new Color(1,.48f,.16f):stone?new Color(.82f,.80f,.74f):javelin?new Color(.83f,.75f,.56f):
                    woundArrow?new Color(.73f,.83f,.43f):arrow?new Color(.74f,.57f,.34f):new Color(1,.83f,.4f));
            }
            for(int i=used;i<projectiles.Count;i++)projectiles[i].gameObject.SetActive(false);
        }

        private void DrawWeightedCord(World world,Vector3 start,Vector3 finish,float phase,ref int used)
        {
            Vector3 knot=Vector3.Lerp(start,finish,phase)+Vector3.up*(1.25f*Mathf.Sin(phase*Mathf.PI));
            Vector3 across=Vector3.Cross(finish-start,Vector3.up).normalized;
            if(world.Fog.At(game.ObserverPlayer,new Vector2(knot.x,knot.z))!=VisibilityState.Visible)return;
            for(int weight=0;weight<3;weight++)
            {
                float turn=(phase*1.6f+weight/3f)*2*Mathf.PI;
                Vector3 spoke=across*Mathf.Cos(turn)+Vector3.up*Mathf.Sin(turn);
                Vector3 tip=knot+spoke*.33f;
                if(world.Fog.At(game.ObserverPlayer,new Vector2(tip.x,tip.z))!=VisibilityState.Visible)continue;
                while(projectiles.Count<=used)projectiles.Add(NewLine("Projectile",.055f));
                var line=projectiles[used++];
                line.gameObject.SetActive(true);
                line.positionCount=2;
                line.widthMultiplier=.062f;
                line.SetPosition(0,knot);
                line.SetPosition(1,tip);
                TintLine(line,new Color(.82f,.65f,.39f));
            }
        }

        private void DrawRaftVolley(World world,Vector3 origin,Vector3 finish,float phase,ref int used)
        {
            var direction=(finish-origin).normalized;
            var across=Vector3.Cross(direction,Vector3.up).normalized;
            for(int dart=-1;dart<=1;dart++)
            {
                var start=origin+across*(dart*.31f);
                var end=finish+across*(dart*.13f);
                var head=Vector3.Lerp(start,end,phase)+Vector3.up*(Mathf.Sin(phase*Mathf.PI)*(1.01f+dart*.13f));
                float length=Mathf.Clamp(Vector3.Dot(head-start,direction),0,.68f);
                var tail=head-direction*length;
                if(world.Fog.At(game.ObserverPlayer,new Vector2(head.x,head.z))!=VisibilityState.Visible||
                    world.Fog.At(game.ObserverPlayer,new Vector2(tail.x,tail.z))!=VisibilityState.Visible)continue;
                while(projectiles.Count<=used)projectiles.Add(NewLine("Projectile",.055f));
                var line=projectiles[used++];
                line.gameObject.SetActive(true);
                line.positionCount=2;
                line.widthMultiplier=dart==0?.075f:.045f;
                line.SetPosition(0,tail);
                line.SetPosition(1,head);
                TintLine(line,dart==0?new Color(1,.58f,.20f):new Color(.96f,.37f,.12f));
            }
        }

        private void UpdatePreview()
        {
            var placement=game.Controls.CaptureBuildPlacementPreview079();
            game.Hud.RefreshOrderSummary079(placement);
            UpdateSelectionRadius(placement);
            UpdateImpactAim();
            UpdatePatrolRoute();
            preview.gameObject.SetActive(placement.Active);previewJetty.gameObject.SetActive(placement.Active&&placement.BuildingId=="dock");if(!placement.Active)return;
            var d=game.Rules.Entity(placement.BuildingId);var p=placement.Point;bool valid=placement.Valid;
            TintLine(preview,valid?new Color(.5f,1,.35f):new Color(1,.22f,.12f));
            var corners=game.World.BuildingFootprintCorners(d,p);
            if(placement.Line.Count>1)
            {
                var end=placement.Line.Center(placement.Line.Count-1);
                var far=game.World.BuildingFootprintCorners(d,end);
                if(end.x>p.x){corners[1]=far[1];corners[2]=far[2];}
                else if(end.x<p.x){corners[0]=far[0];corners[3]=far[3];}
                else if(end.y>p.y){corners[2]=far[2];corners[3]=far[3];}
                else {corners[0]=far[0];corners[1]=far[1];}
            }
            for(int i=0;i<4;i++)preview.SetPosition(i,new Vector3(corners[i].x,game.World.SurfaceHeight(corners[i],d.waterborne&&game.World.IsWater(corners[i]))+.2f,corners[i].y));
            if(corners.Length>4)
            {TintLine(previewJetty,valid?new Color(.5f,1,.35f):new Color(1,.22f,.12f));for(int i=0;i<4;i++)previewJetty.SetPosition(i,new Vector3(corners[i+4].x,game.World.Layout.WaterHeight+.2f,corners[i+4].y));}
        }
        private void UpdateImpactAim()
        {
            bool bombard=game.Controls.TryIroncladBombardAim(out var point);
            if(!bombard&&!game.Controls.TryRidgeJavelinAim(out point))
            {
                if(impactAim!=null)SetActive(impactAim.gameObject,false);
                return;
            }
            string name=bombard?"Ironclad bombardment impact aim":"Ridge javelin impact aim";
            if(impactAim==null)
            {
                impactAim=NewLine(name,.065f);
                impactAim.loop=true;
                impactAim.positionCount=32;
                TintLine(impactAim,new Color(1,.72f,.38f));
            }
            if(impactAim.name!=name)impactAim.name=name;
            SetActive(impactAim.gameObject,true);
            SetRing(impactAim,point,bombard?World.IroncladBombardRadius:World.RidgeJavelinRadius,false);
        }
        private void UpdateSelectionRadius(BuildPlacementPreview079 placement)
        {
            var selected=game.Controls.FirstSelected;
            string id=placement.Active?placement.BuildingId:selected?.owner==game.ObserverPlayer?selected.def.id:null;
            bool shrine=World.IsShrine(id);
            bool daimyo=id==World.Daimyo&&game.World.IsDaimyo(selected);
            bool unction=id=="missionary"&&game.World.SpanishUnctionSource(selected);
            bool karni=id==World.KarniMata, sacred=id==World.SacredField, mansabdar=id==World.SepoyMansabdar;
            float reach=game.World.TraditionRadius(game.ObserverPlayer,id,out float support);
            var origin=placement.Active?placement.Point:selected?.position??default;
            bool active=reach>0&&!placement.Active&&(game.World.TraditionSite(game.ObserverPlayer)==selected||
                selected.def.kind==EntityKind.Unit&&game.World.FederalLine(selected));
            UpdateTraditionLinks(id,origin,placement.Active?0:selected?.id??0,reach,support,active);
            if(reach==0&&!shrine&&!daimyo&&!unction&&!karni&&!sacred&&!mansabdar&&id is not (World.Torp or World.CaliforniaStandard or World.TexasInspiringFlag))
            {
                if(selectionRadius!=null)SetActive(selectionRadius.gameObject,false);
                return;
            }
            if(selectionRadius==null)
            {
                selectionRadius=NewLine("Selection radius",.10f);
                selectionRadius.loop=true;selectionRadius.positionCount=32;
            }
            string ringName=reach>0?"Civilization action radius":id switch
            {
                World.KarniMata=>"Karni Mata gathering radius",
                World.SacredField=>"Sacred Field grazing radius",
                World.SepoyMansabdar=>"Mansabdar command radius",
                World.Daimyo=>"Daimyo command radius",
                "missionary"=>"Unction support radius",
                World.Torp=>"Torp collection radius",
                World.CaliforniaStandard=>"Bear Flag support radius",
                World.TexasInspiringFlag=>"Inspiring Flag support radius",
                _=>"Shrine collection radius"
            };
            if(selectionRadius.name!=ringName)selectionRadius.name=ringName;
            TintLine(selectionRadius,reach>0?(active?new Color(.37f,.91f,.69f):new Color(1,.78f,.37f)):
                daimyo||mansabdar||unction?new Color(.79f,.67f,1f):shrine||karni||sacred?new Color(1f,.72f,.34f):new Color(.26f,.84f,.96f));
            float radius=id switch
            {
                World.KarniMata=>World.KarniGatherRadius, World.SacredField=>World.SacredFieldRadius,
                World.SepoyMansabdar=>World.MansabdarRadius, World.Daimyo=>World.DaimyoAuraRadius,
                "missionary"=>World.SpanishUnctionRadius,
                World.Torp=>World.TorpCollectionRadius, World.CaliforniaStandard=>World.BearFlagRadius,
                World.TexasInspiringFlag=>game.World.TexasFlagSupportRadius(selected?.owner??game.ObserverPlayer), _=>World.ShrineRadius
            };
            SetRing(selectionRadius,origin,reach>0?reach:radius,false);
            SetActive(selectionRadius.gameObject,true);
        }
        public void Pulse(Vector2 point,int target,bool attack)
        {
            if(game.World==null)return;bool waterborne=game.Controls.FirstSelected?.def.waterborne??false;
            if(target!=0){var e=game.World.Get(target);if(e!=null){point=e.position;waterborne=e.def.waterborne;}}
            var line=NewLine("Order acknowledged",.08f);line.loop=true;line.positionCount=32;TintLine(line,attack?new Color(1,.33f,.1f):new Color(.92f,.83f,.4f));
            pulses.Add(new PulseVisual{line=line,point=point,time=Time.unscaledTime,waterborne=waterborne});
        }
        private void TintLine(LineRenderer line,Color color){line.startColor=line.endColor=color;terrainTint.SetColor("_BaseColor",color);line.SetPropertyBlock(terrainTint);}
        private LineRenderer NewLine(string name,float width,Transform parent=null)
        {
            var go=new GameObject(name);go.transform.SetParent(parent??effectsRoot,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=lineMaterial;line.widthMultiplier=width;line.useWorldSpace=true;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;return line;
        }
        private void SetRing(LineRenderer line,Vector2 p,float radius,bool waterborne)
        {
            for(int i=0;i<line.positionCount;i++)
            {
                var point=p+new Vector2(Mathf.Sin(i*Mathf.PI/16),Mathf.Cos(i*Mathf.PI/16))*radius;
                line.SetPosition(i,new Vector3(point.x,game.World.SurfaceHeight(point,waterborne)+.16f,point.y));
            }
        }
        public static bool MineCoveredByVisibleMonastery(World world,int observer,EntityState entity)
        {
            if(entity.def.id!="mine")return false;
            var monastery=world.MonasteryAtMine(entity.id);
            return monastery!=null&&monastery.Complete&&world.IsVisible(observer,monastery);
        }
        public bool TryGetPickBounds(int id,out Bounds bounds)
        {
            if(visuals.TryGetValue(id,out var v)&&v.root.gameObject.activeInHierarchy)
            {
                // Long bodies turn and extend beyond the centre-screen radius.
                // Measure them only on a click. Boat wakes are excluded.
                if(v.boatMotion!=null||v.animalWalk!=null||v.rig?.PickBody==true){bounds=EntityPickGeometry.WorldBounds(v.model);return true;}
                if(v.pickReady){bounds=v.pickBounds;return true;}
            }
            bounds=default;return false;
        }
        private class EntityVisual {public string key;public Transform root,model,health,bar;public Renderer barRenderer;public UnitRig rig;public SkinnedUnitAnimation skinned;public QuadrupedWalk animalWalk;public BoatPresentationMotion boatMotion;public ArchitectureModel architecture;public int constructionStage=-1;public Quaternion facing;public float firedAt=-1000,hurtAt=-1000,deathAt=-1000,nextOffscreenPose,healthFraction=-1;public LineRenderer circle,roleMarker;public Bounds pickBounds;public Vector3 pickScale,pickRootPosition;public bool pickReady,poseSeen,ringTintReady,firedMelee,navalSinking;public HealthBarStatus? healthBarStatus;public int ringTintOwner;}
        private sealed class MuzzleShot {public Vector3 origin;public float expiresAt;}
        private class PulseVisual {public LineRenderer line;public Vector2 point;public float time;public bool waterborne;}
    }
}
