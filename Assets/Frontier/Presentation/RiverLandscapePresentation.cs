using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    // All visible shore heights and bridge transforms come from the same layout
    // used by navigation. These meshes contain no colliders or game authority.
    public static partial class RiverLandscapePresentation
    {
        static Material Wood=>ArchitecturalMaterials.Get(Surface.Wood,new Color(.40f,.275f,.15f));
        static Material PaleWood=>ArchitecturalMaterials.Get(Surface.Wood,new Color(.63f,.47f,.28f));
        static Material DarkWood=>ArchitecturalMaterials.Get(Surface.Wood,new Color(.23f,.16f,.10f));
        static Material Stone=>ArchitecturalMaterials.Get(Surface.Stone,new Color(.46f,.45f,.39f));
        static readonly Dictionary<string,Material> groundMaterials=new Dictionary<string,Material>();

        static Material GroundMaterial(string map)
        {
            bool tropical=map==MapTopology.Tropical,winding=map==MapTopology.Winding;
            bool tributaries=map==MapTopology.Tributaries,estuary=map==MapTopology.Estuary;
            string key=tropical||winding||tributaries||estuary?map:"temperate";
            if(groundMaterials.TryGetValue(key,out var cached)&&cached!=null)return cached;
            var shader=Resources.Load<Shader>("RiverGround");if(shader==null)return LandscapePresentation.GroundMaterial();
            cached=new Material(shader){name="Frontier / continuous "+key+" riverbank layers"};
            var meadow=LandscapePresentation.GroundMaterial();var soil=ArchitecturalMaterials.Get(Surface.Earth,Color.white);
            cached.SetTexture("_GrassMap",meadow.GetTexture("_BaseMap"));cached.SetTexture("_GrassNormals",meadow.GetTexture("_BumpMap"));
            cached.SetTexture("_SoilMap",soil.GetTexture("_BaseMap"));cached.SetTexture("_SoilNormals",soil.GetTexture("_BumpMap"));
            cached.SetColor("_TurfTint",tropical?new Color(.80f,1.05f,.74f):new Color(.86f,.96f,.82f));
            cached.SetColor("_MudColor",tropical?new Color(.43f,.335f,.22f):tributaries?new Color(.37f,.355f,.28f):new Color(.39f,.352f,.265f));
            // Keep a muted dry base. The per-map shore mix and wet silt add
            // the remaining colour without a bright strip around every bend.
            cached.SetColor("_SandColor",tropical?new Color(.66f,.57f,.38f):
                winding?new Color(.74f,.67f,.48f):new Color(.62f,.555f,.37f));
            LandscapeArt085.ApplyRiver(cached);
            cached.SetFloat("_RiparianDetail",1);
            cached.SetFloat("_BrokenShore",winding?1:tropical?.84f:tributaries?.64f:estuary?.75f:0);
            groundMaterials[key]=cached;return cached;
        }

        public static Transform Build(Transform parent,World world,Material water)
        {
            var root=new GameObject("Sculpted "+world.MapId+" terrain").transform;root.SetParent(parent,false);
            BuildGround(root,world.Layout,world.Seed);
            int index=0;
            if(world.Layout.Channels.Length>1)ConfluenceWaterPresentation.Build(root,world.Layout,water);
            else foreach(var channel in world.Layout.Channels)BuildChannel(root,channel,water,index++,world.Layout.WaterHeight);
            if(world.Layout.HasWater)BuildBanks(root,world);
            if(world.MapId==MapTopology.Tropical)BuildTropicalPalms(root,world);
            BuildConfluenceLandmark082(root,world);
            if(world.Layout.HasWater)BuildBankDetail084(root,world);
            RiverLandingPresentation.Build(root,world.Layout);
            index=0;foreach(var bridge in world.Layout.Bridges)BuildBridge(root,bridge,index++);
            BridgeApproaches(root,world.Layout);
            return root;
        }

        static Transform MeshObject(Transform parent,string name,Mesh mesh,Material[] materials)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;
            go.AddComponent<ProceduralMeshLifetime>().OwnedMesh=mesh;
            return go.transform;
        }

        // The editor stores ordinary shore material as whole metres of sand
        // and silt. Blend those cells through the continuous bank weights while
        // preserving painted inland paths, soil patches and rock obstacles.
        internal static int PaintedSurface(MapLayout layout,Vector2 point)
        {
            int kind=layout.SurfaceKind(point);
            if(!layout.HasWater||kind==0||kind==3)return kind;
            float shore=layout.SignedBankDistance(point);
            return kind==1&&shore>=0&&shore<3.05f||kind==2&&shore<=.05f?0:kind;
        }

        static void BuildGround(Transform root,MapLayout layout,int visualSeed)
        {
            // The 1m triangle planes can occlude the narrow outer Winding shore
            // even when BankHeight at the water edge is submerged. Match this
            // map's .5m authority sampling without changing its height queries,
            // water strip, colliders or navigation. Other/scenario maps retain
            // their existing geometry and cost; aligned 1m vertices are kept.
            int count=layout.Id==MapTopology.Winding&&!layout.HasScenario?257:129;
            float cell=128f/(count-1);
            var vertices=new Vector3[count*count];var uv=new Vector2[vertices.Length];var layers=new Color[vertices.Length];
            var triangles=new List<int>();
            var authored=layout.HasScenario?new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()}:null;
            for(int z=0;z<count;z++)for(int x=0;x<count;x++)
            {
                int i=x+z*count;var p=new Vector2(x*cell,z*cell);
                // The bank query excludes bridges, leaving a real channel under
                // the bridge deck instead of raising the riverbed into its roof.
                vertices[i]=new Vector3(p.x,layout.BankHeight(p),p.y);uv[i]=p/128;
                // Shared map-owned bend profile: inner sediment lobes and outer
                // cut-banks agree with picking/heights, not a second shore mask.
                layers[i]=layout.HasLandRelief?LandReliefPresentation.Layers(layout,p):layout.BankLayers(p);
            }
            for(int z=0;z<count-1;z++)for(int x=0;x<count-1;x++)
            {
                int a=x+z*count,b=a+count,c=b+1,d=a+1;
                if(authored!=null)authored[PaintedSurface(layout,new Vector2((x+.5f)*cell,(z+.5f)*cell))].AddRange(new[]{a,b,c,a,c,d});
                else if(ConfluenceContent082.Applies(layout))
                {
                    // At a curved bank, a fixed diagonal can cross a submerged
                    // query with a raised 1m plane. Choose the diagonal whose
                    // midpoint best matches the same physical height authority.
                    // No special failed coordinate, extra geometry or bed offset.
                    float middle=layout.BankHeight(new Vector2(x+.5f,z+.5f));
                    float ac=Mathf.Abs((vertices[a].y+vertices[c].y)*.5f-middle);
                    float bd=Mathf.Abs((vertices[b].y+vertices[d].y)*.5f-middle);
                    triangles.AddRange(bd+.000001f<ac?new[]{a,b,d,b,c,d}:new[]{a,b,c,a,c,d});
                }
                else triangles.AddRange(new[]{a,b,c,a,c,d});
            }
            var mesh=new Mesh{name="River valley ground with submerged bed",indexFormat=IndexFormat.UInt32};
            mesh.vertices=vertices;mesh.uv=uv;mesh.colors=layers;
            if(authored!=null){mesh.subMeshCount=4;for(int i=0;i<4;i++)mesh.SetTriangles(authored[i],i);}
            else mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var materials=authored==null?new[]{layout.HasLandRelief?LandReliefPresentation.Material(layout.Id):GroundMaterial(layout.Id)}:new[]{layout.HasWater?GroundMaterial(layout.Id):LandscapeArt085.GroundMaterial(),
                ArchitecturalMaterials.Get(Surface.Earth,new Color(.62f,.555f,.37f)),
                ArchitecturalMaterials.Get(Surface.Earth,new Color(.39f,.335f,.225f)),
                ArchitecturalMaterials.Get(Surface.Stone,new Color(.42f,.45f,.43f))};
            var ground=MeshObject(root,"Continuous sculpted land and river bed",mesh,materials);
            if(authored==null)ApplyGroundDetail084(ground.GetComponent<MeshRenderer>(),layout.Id,visualSeed);
        }

        static void BuildChannel(Transform root,RiverChannel channel,Material water,int index,float waterHeight)
        {
            // Five rows provide a depth gradient and visible shallows along both
            // banks. Arc-length UVs carry moving ripples around every bend.
            const int rows=5;int samples=channel.Centers.Length;
            var vertices=new Vector3[samples*rows];var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];
            var triangles=new List<int>();float arc=0;
            for(int i=0;i<samples;i++)
            {
                var c=channel.Centers[i];if(i>0)arc+=Vector2.Distance(c,channel.Centers[i-1]);
                var tangent=(channel.Centers[Mathf.Min(samples-1,i+1)]-channel.Centers[Mathf.Max(0,i-1)]).normalized;
                var across=new Vector2(tangent.y,-tangent.x);
                for(int row=0;row<rows;row++)
                {
                    float fraction=row/(float)(rows-1),offset=(fraction*2-1)*channel.HalfWidths[i];
                    var p=c+across*offset;int v=i*rows+row;
                    vertices[v]=new Vector3(Mathf.Clamp(p.x,0,128),waterHeight,Mathf.Clamp(p.y,0,128));
                    uv[v]=new Vector2(fraction,arc/12);float depth=1-Mathf.Abs(fraction*2-1);
                    colors[v]=new Color(Mathf.Sqrt(depth),0,0,1);
                }
            }
            for(int i=0;i<samples-1;i++)for(int row=0;row<rows-1;row++)
            {
                int a=i*rows+row,b=a+rows,c=b+1,d=a+1;
                // Authored channels extend outside the map so the border is
                // natural. Collapse that extension without zero-area triangles.
                if(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).sqrMagnitude>.0000001f)triangles.AddRange(new[]{a,b,c});
                if(Vector3.Cross(vertices[c]-vertices[a],vertices[d]-vertices[a]).sqrMagnitude>.0000001f)triangles.AddRange(new[]{a,c,d});
            }
            var mesh=new Mesh{name="River channel "+index+" arc length current"};mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var surface=MeshObject(root,index==0?"Continuous navigable river":"Navigable tributary "+index,mesh,new[]{water});
            surface.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }

        static void BuildBanks(Transform root,World world)
        {
            bool winding=world.MapId==MapTopology.Winding&&!world.Layout.HasScenario;
            bool regional=RiverLandingPresentation.HasRegionalBanks(world.Layout);
            bool tropical=regional&&world.MapId==MapTopology.Tropical,estuary=regional&&world.MapId==MapTopology.Estuary;
            bool grouped=winding||regional;
            var g=new ArchitecturalGeometry();var reed=ArchitecturalMaterials.Get(Surface.Cloth,
                tropical?new Color(.34f,.50f,.19f):estuary?new Color(.42f,.475f,.34f):new Color(.37f,.41f,.205f));
            var stalk=ArchitecturalMaterials.Get(Surface.Wood,new Color(.47f,.40f,.22f));
            var pebble=ArchitecturalMaterials.Get(Surface.Stone,regional&&!tropical?
                new Color(.50f,.51f,.46f):new Color(.55f,.535f,.43f));
            float phase=LandscapeUnit084(LandscapeSeed084(world.MapId,world.Seed))*24;
            int step=estuary?3:grouped?4:7;
            int sample=0;
            foreach(var channel in world.Layout.Channels)
            {
                for(int i=3;i<channel.Centers.Length-3;i+=step)
                {
                    var c=channel.Centers[i];var tangent=(channel.Centers[i+1]-channel.Centers[i-1]).normalized;var normal=new Vector2(tangent.y,-tangent.x);
                    foreach(int side in new[]{-1,1})
                    {
                        // Group sizes vary deterministically. No Unity Random
                        // state is touched, and future docks remain game-owned.
                        float marsh=estuary?world.Layout.EstuaryMouthWeight083(c):0;
                        float growth=grouped?Mathf.PerlinNoise(i*.039f,phase+side*.79f):.5f;
                        if(grouped&&growth<.43f-marsh*.18f)continue;
                        float verge=grouped?Mathf.Lerp(.88f,1.85f+marsh*1.7f,growth):1.25f;
                        var p=c+normal*side*(channel.HalfWidths[i]+verge);
                        if(p.x<2||p.x>126||p.y<2||p.y>126||world.Layout.IsBridgeApproach(p)||NearEntity(world,p,3.5f)||NearHarbor(world.Layout,p,5.5f))continue;
                        if(grouped&&NearBridgeMouth(world.Layout,p,2f)||
                            regional&&RiverLandingPresentation.NearApproach(world.Layout,p,1.3f))continue;
                        int clump=grouped?Mathf.RoundToInt(4+7*growth):3+(sample%4);
                        sample++;
                        for(int n=0;n<clump;n++)
                        {
                            float angle=n*2.39996f+sample*.71f;
                            var spread=grouped?tangent*Mathf.Cos(angle)+normal*(Mathf.Sin(angle)*.56f):new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                            var q=p+spread*(.15f+n*.10f);
                            if(grouped&&world.Layout.SignedBankDistance(q)<.25f)continue;
                            float y=world.Layout.BankHeight(q),h=.35f+(n%3)*.13f;
                            if(grouped)h*=Mathf.Lerp(.95f,tropical?1.82f:1.62f,growth)*(1-.38f*marsh);
                            var foot=new Vector3(q.x,y,q.y);
                            if(grouped&&n%3==0)
                            {
                                SettlementPlanting.Spray(g,foot,.54f,h*.91f,sample+n,9);
                                Vector3 ear=foot+new Vector3(.04f,h,.025f);
                                g.Beam(ear-Vector3.up*.11f,ear+Vector3.up*.18f,.063f,.053f,stalk);
                            }
                            g.Beam(foot,foot+new Vector3(.04f,h,.025f),.023f,.023f,stalk);
                            for(int leaf=0;leaf<2;leaf++)
                            {
                                float sign=leaf==0?-1:1;var middle=foot+Vector3.up*h*.40f;
                                var tip=foot+new Vector3(sign*.16f,h*.82f,.06f);
                                g.Triangle(middle+Vector3.right*.027f,tip,middle-Vector3.right*.027f,reed);
                                g.Triangle(middle-Vector3.right*.027f,tip,middle+Vector3.right*.027f,reed);
                            }
                        }
                        int shingleFrequency=regional&&!tropical&&!estuary?2:3;
                        if(sample%shingleFrequency!=0||marsh>.6f)continue;
                        var stonePoint=c+normal*side*(channel.HalfWidths[i]+3.2f);
                        if(world.Layout.IsBridgeApproach(stonePoint)||NearEntity(world,stonePoint,3.5f)||NearHarbor(world.Layout,stonePoint,5.5f))continue;
                        if(grouped&&NearBridgeMouth(world.Layout,stonePoint,2f)||
                            regional&&RiverLandingPresentation.NearApproach(world.Layout,stonePoint,1.3f))continue;
                        for(int n=0;n<3;n++)
                        {
                            var q=stonePoint+new Vector2(n*.35f,(n%2)*.32f);
                            g.Box(new Vector3(q.x,world.Layout.BankHeight(q)+.08f,q.y),new Vector3(.33f,.17f,.25f),pebble,Quaternion.Euler(5,n*31,12));
                        }
                    }
                }
            }
            var vegetation=g.Create(root,"Clustered bank reeds and gravel");
            var lod=vegetation.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.035f,new[]{vegetation.GetComponent<MeshRenderer>()})});lod.RecalculateBounds();
        }

        static bool NearBridgeMouth(MapLayout layout,Vector2 point,float propMargin)
        {
            foreach(var span in layout.Bridges)
            {
                var local=span.Local(point);
                if(Mathf.Abs(local.x)<span.HalfLength+span.RampLength+6+propMargin
                    &&Mathf.Abs(local.y)<span.HalfWidth+2.5f+propMargin)return true;
            }
            return false;
        }

        static bool NearEntity(World world,Vector2 p,float radius)
        {
            foreach(var entity in world.Entities)
                if((entity.position-p).sqrMagnitude<radius*radius)return true;
            return false;
        }

        static bool NearHarbor(MapLayout layout,Vector2 p,float radius)
        {
            foreach(var bank in layout.DockSites)foreach(var site in bank)
                if((site-p).sqrMagnitude<radius*radius)return true;
            return false;
        }

        static bool NearTradeRoute(MapLayout layout,Vector2 point,float margin)
        {
            for(int i=0;i<layout.TradeRoute.Length-1;i++)
            {
                Vector2 a=layout.TradeRoute[i],delta=layout.TradeRoute[i+1]-a;
                float t=Mathf.Clamp01(Vector2.Dot(point-a,delta)/Mathf.Max(.001f,delta.sqrMagnitude));
                if((point-a-delta*t).sqrMagnitude<margin*margin)return true;
            }
            return false;
        }

        static void BuildTropicalPalms(Transform root,World world)
        {
            var visibility=root.gameObject.AddComponent<RiverSceneryVisibility>();visibility.Initialize(world);
            var bark=ArchitecturalMaterials.Get(Surface.Wood,new Color(.46f,.345f,.22f));
            var leaves=ArchitecturalMaterials.Get(Surface.Cloth,new Color(.21f,.40f,.155f));
            var sunLeaves=ArchitecturalMaterials.Get(Surface.Cloth,new Color(.37f,.50f,.205f));
            var channel=world.Layout.Channels[0];int count=BuildTropicalBayLandmarks081(root,world,visibility,bark,leaves,sunLeaves);
            // At most eight modest batches, not per-leaf GameObjects. Their map
            // sites are deterministic and give both banks a distinct silhouette.
            for(int i=16;i<channel.Centers.Length-16&&count<8;i+=23)
            {
                Vector2 c=channel.Centers[i],tangent=(channel.Centers[i+1]-channel.Centers[i-1]).normalized,normal=new Vector2(tangent.y,-tangent.x);
                foreach(int side in new[]{-1,1})
                {
                    Vector2 p=c+normal*side*(channel.HalfWidths[i]+6);
                    if(count>=8||p.x<5||p.x>123||p.y<5||p.y>123||world.Layout.IsBridgeApproach(p)||world.Layout.IsBridgeSideBarrier(p)||NearHarbor(world.Layout,p,7)||NearEntity(world,p,6)||NearTradeRoute(world.Layout,p,4)||
                        RiverLandingPresentation.NearApproach(world.Layout,p,1.7f))continue;
                    var g=new ArchitecturalGeometry();
                    Palm(g,Vector3.zero,2.75f,.2f,count*.73f,bark,leaves,sunLeaves);
                    Palm(g,new Vector3(.94f,-.02f,.64f),2.1f,-.18f,count*.73f+2,bark,leaves,sunLeaves);
                    // Low broad leaves under the palm make the understory read
                    // as humid woodland without adding a third tree silhouette.
                    for(int leaf=0;leaf<7;leaf++)
                    {
                        float angle=leaf*Mathf.PI*2/7;var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        Vector3 start=new Vector3(-.55f,.13f,.25f),tip=start+direction*.58f+Vector3.up*.32f,cross=Vector3.Cross(Vector3.up,direction)*.16f;
                        g.Triangle(start,tip+cross,tip,leaf%2==0?leaves:sunLeaves);g.Triangle(start,tip,tip-cross,leaves);
                        g.Triangle(tip,start,tip+cross,leaves);g.Triangle(tip-cross,tip,start,leaves);
                    }
                    var cluster=g.Create(root,"Tropical palm and broadleaf cluster "+count++);
                    cluster.localPosition=new Vector3(p.x,world.Layout.BankHeight(p),p.y);
                    var renderer=cluster.GetComponent<MeshRenderer>();
                    var lod=cluster.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.035f,new[]{renderer})});lod.RecalculateBounds();
                    visibility.Add(renderer,p);
                }
            }
            visibility.Refresh(true);
        }

        static void Palm(ArchitecturalGeometry g,Vector3 basePoint,float height,float lean,float phase,Material bark,Material leaves,Material lightLeaves)
        {
            Vector3 Top(float t)=>basePoint+new Vector3(lean*t*t,t*height,Mathf.Sin(phase)*t*t*.16f);
            const int sides=8, rings=7;
            var trunk=new Vector3[rings*sides];
            var normals=new Vector3[trunk.Length];
            var uv=new Vector2[trunk.Length];
            var faces=new int[(rings-1)*sides*6];
            for(int ring=0;ring<rings;ring++)
            {
                float t=ring/(rings-1f), radius=Mathf.Lerp(.135f,.065f,t)+(ring%2==0?.009f:0);
                var center=Top(t);
                for(int side=0;side<sides;side++)
                {
                    float angle=side*Mathf.PI*2/sides;
                    var outward=new Vector3(Mathf.Cos(angle),.035f,Mathf.Sin(angle));
                    int index=ring*sides+side;
                    trunk[index]=center+outward*radius;
                    normals[index]=outward.normalized;
                    uv[index]=new Vector2(outward.x*.57f+outward.z*.43f,t*.66f);
                    if(ring==rings-1)continue;
                    int next=ring*sides+(side+1)%sides, at=index*6;
                    faces[at]=next;faces[at+1]=index;faces[at+2]=index+sides;
                    faces[at+3]=next;faces[at+4]=index+sides;faces[at+5]=next+sides;
                }
            }
            g.AddSurface(trunk,normals,uv,faces,bark);
            Vector3 crown=Top(1);
            for(int frond=0;frond<9;frond++)
            {
                float angle=phase+frond*Mathf.PI*2/9+Mathf.Sin(frond*2.7f+phase)*.12f;
                var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var cross=Vector3.Cross(Vector3.up,direction);
                float length=1.24f+Mathf.Sin(angle*3)*.10f;
                float arch=.25f+(frond%3)*.085f;
                float curl=Mathf.Sin(frond*1.83f+phase)*.18f;
                Vector3 Spine(float t)=>crown+direction*t*length+cross*t*t*curl+
                    Vector3.up*(Mathf.Sin(t*Mathf.PI)*arch-t*t*.46f);
                // Narrow midribs and staggered pinnae leave spaces between
                // fronds while the nine directions still read from far above.
                for(int part=0;part<3;part++)
                {
                    float t=part/3f, next=(part+1)/3f;
                    var from=Spine(t);
                    var to=Spine(next);
                    var edge=cross*Mathf.Lerp(.034f,.011f,t);
                    if(part==2)g.Triangle(from-edge,to,from+edge,lightLeaves);
                    else g.Quad(from-edge,to-edge,to+edge,from+edge,lightLeaves);
                }
                // Ten pointed leaflets meet at six midrib vertices. Share the
                // spine on each face and retain separate normals underneath.
                const int faceSize=16;
                var blades=new Vector3[faceSize*2];
                var facing=new Vector3[blades.Length];
                var tex=new Vector2[blades.Length];
                var tris=new int[60];
                for(int joint=0;joint<=5;joint++)
                {
                    float t=.13f+joint*.148f;
                    blades[joint]=Spine(t);
                    facing[joint]=(Vector3.up+direction*(t-.42f)).normalized;
                    tex[joint]=new Vector2(.5f,t);
                }
                for(int leaf=0;leaf<10;leaf++)
                {
                    int joint=leaf/2, tip=6+leaf, side=(leaf&1)*2-1;
                    float t=.13f+joint*.148f+(side>0?.027f:0);
                    float width=(.075f+.17f*Mathf.Sin(t*Mathf.PI))*(1-.21f*t);
                    blades[tip]=Spine(t+.16f)+cross*(width*side)-Vector3.up*(.05f+.12f*t);
                    facing[tip]=(facing[joint]+cross*(side*.42f)).normalized;
                    tex[tip]=new Vector2(.5f+side*width,t+.16f);
                    int n=leaf*6;
                    tris[n]=joint;tris[n+1]=side>0?joint+1:tip;tris[n+2]=side>0?tip:joint+1;
                    for(int j=0;j<3;j++)tris[n+3+j]=tris[n+2-j]+faceSize;
                }
                for(int j=0;j<faceSize;j++)
                {
                    blades[j+faceSize]=blades[j];
                    facing[j+faceSize]=-facing[j];
                    tex[j+faceSize]=tex[j];
                }
                g.AddSurface(blades,facing,tex,tris,frond%4==0?lightLeaves:leaves);
            }
        }

        static void BuildBridge(Transform root,BridgeSpan span,int index)
        {
            var bridge=new GameObject("Raised crossing "+index+" on sculpted banks").transform;bridge.SetParent(root,false);
            bridge.localPosition=new Vector3(span.Center.x,0,span.Center.y);
            bridge.localRotation=Quaternion.Euler(0,-Mathf.Atan2(span.Direction.y,span.Direction.x)*Mathf.Rad2Deg,0);
            var g=new ArchitecturalGeometry();
            float deck=span.HalfLength,end=deck+span.RampLength,rail=span.HalfWidth-.23f;
            float Height(float x)=>span.GroundHeight(span.Point(x,0));
            var greyPlanks=ArchitecturalMaterials.Get(Surface.Wood,new Color(.51f,.45f,.34f));
            var timberIron=ArchitecturalMaterials.Get(Surface.Metal,new Color(.24f,.25f,.23f));
            var capstone=ArchitecturalMaterials.Get(Surface.Stone,new Color(.59f,.57f,.50f));
            var deckFinishes=new[]{ArchitecturalMaterials.Get(Surface.Wood,new Color(.436f,.321f,.224f)),
                ArchitecturalMaterials.Get(Surface.Wood,new Color(.462f,.377f,.274f)),
                ArchitecturalMaterials.Get(Surface.Wood,new Color(.487f,.368f,.244f))};

            // The masonry stops behind the ends of the navigable span.
            foreach(int bank in new[]{-1,1})
            {
                float abutmentDepth=Mathf.Min(1.22f,span.RampLength);
                float x=bank*(deck+abutmentDepth*.5f);
                float top=Height(x+bank*abutmentDepth*.43f)-.10f;
                float bottom=(bank<0?span.WestHeight:span.EastHeight)-.45f;
                float footingHeight=Mathf.Max(.12f,top-bottom);
                g.Box(new Vector3(x,top-footingHeight*.5f,0),new Vector3(abutmentDepth*.72f,footingHeight,rail*2),Stone);
                g.Box(new Vector3(x,top-.09f,0),new Vector3(abutmentDepth*.85f,.18f,rail*2+.19f),capstone);
                foreach(int side in new[]{-1,1})
                {
                    float z=side*rail;
                    g.Box(new Vector3(x,top-footingHeight*.38f,z),new Vector3(abutmentDepth*.94f,footingHeight*.76f,.36f),Stone);
                    g.Box(new Vector3(x,top+.11f,z),new Vector3(abutmentDepth*.94f,.24f,.40f),capstone);
                }
            }

            // Stagger the seam across each deck board with varied finishes.
            // Both pieces still follow the authoritative deck or ramp plane.
            float deckWidth=span.HalfWidth*2-.22f;
            int planks=Mathf.CeilToInt(end*4);
            for(int i=0;i<planks;i++)
            {
                float x=Mathf.Lerp(-end,end,(i+.5f)/planks),w=end*2/planks;
                float slope=x < -deck?(span.Height-span.WestHeight)/span.RampLength:x>deck?(span.EastHeight-span.Height)/span.RampLength:0;
                var rotation=Quaternion.Euler(0,0,Mathf.Atan(slope)*Mathf.Rad2Deg);
                float first=deckWidth*(.35f+.075f*((i*13+index*3)%5));
                float chord=(w-.014f)*Mathf.Sqrt(1+slope*slope);
                var surface=new Vector3(x,Height(x),0)-rotation*Vector3.up*.105f;
                g.Box(surface+Vector3.forward*((first-deckWidth)*.5f),new Vector3(chord,.21f,first-.018f),deckFinishes[(i*7+i/5)%3],rotation);
                g.Box(surface+Vector3.forward*(first*.5f),new Vector3(chord,.21f,deckWidth-first-.018f),deckFinishes[(i*5+i/8+1)%3],rotation);
            }

            bool trussed=index%2==0;
            foreach(int side in new[]{-1,1})
            {
                float z=side*rail;
                AddBridgeRailing(g,span,-end,-deck,z,false,timberIron);
                AddBridgeRailing(g,span,-deck,deck,z,trussed,timberIron);
                AddBridgeRailing(g,span,deck,end,z,false,timberIron);
            }
            BridgeJoinery(g,span,timberIron,capstone,greyPlanks);
            g.Create(bridge,"Batched valley crossing with clear water channel");
        }

        static void AddBridgeRailing(ArchitecturalGeometry geometry,BridgeSpan span,float start,float end,float z,bool trussed,Material iron)
        {
            Vector3 Point(float x,float lift)=>new Vector3(x,span.GroundHeight(span.Point(x,0))+lift,z);
            float top=trussed?1.68f:.84f;
            geometry.Beam(Point(start,-.15f),Point(end,-.15f),.20f,.24f,DarkWood);
            geometry.Beam(Point(start,top),Point(end,top),trussed?.22f:.12f,trussed?.23f:.16f,PaleWood);
            int bays=Mathf.Max(1,Mathf.CeilToInt((end-start)/(trussed?3.15f:2f)));
            for(int bay=0;bay<bays;bay++)
            {
                float left=Mathf.Lerp(start,end,bay/(float)bays),right=Mathf.Lerp(start,end,(bay+1)/(float)bays);
                float postWidth=trussed?.21f:.16f;
                geometry.Beam(Point(left,-.10f),Point(left,top+.104f),postWidth,postWidth,DarkWood);
                if(bay==bays-1)geometry.Beam(Point(right,-.10f),Point(right,top+.104f),postWidth,postWidth,DarkWood);
                if(trussed)
                {
                    geometry.Beam(Point(left,top*.53f),Point(right,top*.53f),.102f,.112f,DarkWood);
                    bool ascending=bay<bays*.5f;
                    float low=ascending?left:right,high=ascending?right:left;
                    geometry.Beam(Point(low,.12f),Point(high,top-.09f),.18f,.18f,Wood);
                    geometry.Box(Point(left,top-.13f),new Vector3(.16f,.10f,.23f),iron);
                }
                else geometry.Beam(Point(left,.36f),Point(right,.36f),.08f,.085f,Wood);
            }
        }
    }
}
