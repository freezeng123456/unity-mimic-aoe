using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Tests
{
    // Model contracts for real static surfaces, owned mesh lifetime and animated clearance.
    public sealed class HarborSilhouette080Tests
    {
        const float Epsilon=.00005f;
        GameObject stage;World world;RuleCatalog rules;string worldBefore,rulesBefore;
        readonly List<EntityState> entities=new List<EntityState>();
        readonly List<string> entitiesBefore=new List<string>();
        struct Face {public Vector3 a,b,c;public Material material;}
        [SetUp] public void SetUp()
        {
            stage=new GameObject("080 actual maritime geometry contract");rules=Catalog.Load();
            world=new World(rules,42,"coast","ottoman",5,MapTopology.Winding);
            worldBefore=JsonUtility.ToJson(world.CaptureState());rulesBefore=JsonUtility.ToJson(rules);
        }
        [TearDown] public void TearDown()
        {
            try
            {
                Assert.AreEqual(worldBefore,JsonUtility.ToJson(world.CaptureState()),"Art/poses must not change world, fog, navigation, resources, orders or events");
                Assert.AreEqual(rulesBefore,JsonUtility.ToJson(rules),"Art must not change radii, rules or transport capacity");
                for(int i=0;i<entities.Count;i++)Assert.AreEqual(entitiesBefore[i],JsonUtility.ToJson(entities[i]),"Art must not mutate its supplied entity");
            }
            finally{if(stage!=null)UnityEngine.Object.DestroyImmediate(stage);entities.Clear();entitiesBefore.Clear();}
        }
        Transform Model(string id,string civilization="coast")
        {
            var d=rules.Entity(id);Assert.IsNotNull(d);
            var e=new EntityState{id=9000+entities.Count,def=d,owner=0,hp=d.hp,construction=1,position=new Vector2(48,64)};
            entities.Add(e);entitiesBefore.Add(JsonUtility.ToJson(e));
            return ProceduralArt.BuildEntity(e,stage.transform,civilization,2);
        }
        static IEnumerable<MeshFilter> SolidFilters(Transform root)
        {
            var wake=root.GetComponent<BoatPresentationMotion>()?.Wake;
            return root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponent<ProceduralMeshLifetime>()?.OwnedMesh==f.sharedMesh&&(wake==null||f.GetComponent<MeshRenderer>()!=wake));
        }
        static Vector3 Local(Transform root,MeshFilter filter,Vector3 p)=>root.InverseTransformPoint(filter.transform.TransformPoint(p));
        static Vector3[] Vertices(Transform root)=>SolidFilters(root).SelectMany(f=>f.sharedMesh.vertices.Select(p=>Local(root,f,p))).ToArray();
        static Bounds BoundsOf(IEnumerable<Vector3> points)
        {
            var a=points.ToArray();Assert.IsNotEmpty(a);var b=new Bounds(a[0],Vector3.zero);foreach(var p in a)b.Encapsulate(p);return b;
        }
        static bool Near(Vector3 a,Vector3 b)=>Vector3.Distance(a,b)<=Epsilon;
        static bool Inside(Bounds b,Vector3 p)=>p.x>=b.min.x-Epsilon&&p.x<=b.max.x+Epsilon&&p.y>=b.min.y-Epsilon&&p.y<=b.max.y+Epsilon&&p.z>=b.min.z-Epsilon&&p.z<=b.max.z+Epsilon;
        static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        static IEnumerable<Face> Faces(Transform root,Material only=null)
        {
            foreach(var f in SolidFilters(root))
            {
                var m=f.sharedMesh;var v=m.vertices;var materials=f.GetComponent<MeshRenderer>().sharedMaterials;
                for(int s=0;s<m.subMeshCount;s++)
                {
                    if(only!=null&&materials[s]!=only)continue;Assert.AreEqual(MeshTopology.Triangles,m.GetTopology(s));
                    var t=m.GetTriangles(s);Assert.AreEqual(0,t.Length%3);
                    for(int i=0;i<t.Length;i+=3)yield return new Face{a=Local(root,f,v[t[i]]),b=Local(root,f,v[t[i+1]]),c=Local(root,f,v[t[i+2]]),material=materials[s]};
                }
            }
        }
        static float[] Crossings(IEnumerable<Face> faces,Ray ray,float limit)
        {
            // Two-sided Moller-Trumbore against real indexed triangle surfaces,
            // then merge shared edges/double-sided cloth; no physics or labels.
            var distances=new List<float>();
            foreach(var f in faces)
            {
                var e1=f.b-f.a;var e2=f.c-f.a;var p=Vector3.Cross(ray.direction,e2);float det=Vector3.Dot(e1,p);
                if(Mathf.Abs(det)<.000001f)continue;float inv=1/det;var offset=ray.origin-f.a;
                float u=Vector3.Dot(offset,p)*inv;if(u<-.00001f||u>1.00001f)continue;
                var q=Vector3.Cross(offset,e1);float v=Vector3.Dot(ray.direction,q)*inv;if(v<-.00001f||u+v>1.00001f)continue;
                float d=Vector3.Dot(e2,q)*inv;if(d>Epsilon&&d<=limit)distances.Add(d);
            }
            distances.Sort();var merged=new List<float>();foreach(float d in distances)if(merged.Count==0||d-merged[merged.Count-1]>.0001f)merged.Add(d);return merged.ToArray();
        }
        static void MeshContract(Transform model,int renderers,int vertexBudget)
        {
            Assert.IsEmpty(model.GetComponentsInChildren<Collider>(true));var filters=model.GetComponentsInChildren<MeshFilter>(true)
                .Where(f=>f.GetComponent<ProceduralMeshLifetime>()?.OwnedMesh==f.sharedMesh).ToArray();
            Assert.AreEqual(renderers,filters.Length);
            Assert.LessOrEqual(filters.Sum(f=>f.sharedMesh.vertexCount),vertexBudget);
            foreach(var f in filters)
            {
                var m=f.sharedMesh;Assert.AreSame(m,f.GetComponent<ProceduralMeshLifetime>().OwnedMesh);
                Assert.AreEqual(m.vertexCount,m.uv.Length);Assert.AreEqual(m.vertexCount,m.normals.Length);Assert.AreEqual(m.vertexCount,m.tangents.Length);
                Assert.IsTrue(m.vertices.All(p=>Finite(p.x)&&Finite(p.y)&&Finite(p.z)));Assert.IsTrue(m.normals.All(p=>Finite(p.x)&&Finite(p.y)&&Finite(p.z)));
                var materials=f.GetComponent<MeshRenderer>().sharedMaterials;Assert.AreEqual(m.subMeshCount,materials.Length);Assert.LessOrEqual(materials.Length,8);
                foreach(var material in materials){Assert.IsNotNull(material);Assert.IsNotNull(material.shader);Assert.IsTrue(material.shader.isSupported);}
            }
            TestContext.WriteLine("Actual080 mesh budget: renderers="+filters.Length+" vertices="+filters.Sum(f=>f.sharedMesh.vertexCount));
        }
        [TestCase("france")] [TestCase("ottoman")] [TestCase("coast")] [TestCase("river")] [TestCase("japanese")]
        public void DockRealMeshBoundsAndShoreFootprintEncloseAllFourVisibleStages(string civilization)
        {
            var model=Model("dock",civilization);MeshContract(model,4,11500);var a=model.GetComponent<ArchitectureModel>();Assert.IsNotNull(a);
            var actual=BoundsOf(Vertices(model));Assert.IsTrue(Near(actual.center,a.LocalBounds.center));Assert.IsTrue(Near(actual.size,a.LocalBounds.size));
            Assert.That(actual.max.y,Is.InRange(2.7f,3.30f));Assert.Less(actual.min.y,-1.04f,"Declared bounds include real submerged piles");
            Assert.IsTrue(Vertices(model).Any(p=>p.x>1.40f&&p.y>2.28f),
                "Each quay has a visible lifting beam above its cargo area");
            Assert.IsEmpty(Crossings(Faces(model),new Ray(new Vector3(-2.1f,.67f,0),Vector3.right),2.35f),
                "Actual walls keep the central land-to-water loading doors open");
            var foundation=model.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.transform).Single(t=>t!=a.Walls&&t!=a.Roofs&&t!=a.Details);
            foreach(float angle in new[]{0f,90f,180f,270f})
            {
                model.localRotation=Quaternion.Euler(0,angle,0);
                for(int i=0;i<5;i++)
                {
                    float progress=new[]{.10f,.30f,.65f,.85f,1f}[i];int visible=new[]{1,2,3,4,4}[i];a.SetConstruction(progress);
                    Assert.IsTrue(foundation.gameObject.activeInHierarchy);Assert.AreEqual(visible,model.GetComponentsInChildren<MeshRenderer>().Length);
                    foreach(var p in Vertices(model))
                    {
                        Assert.IsTrue(Inside(a.LocalBounds,p),"Every active or hidden construction section is in actual local bounds");
                        bool shore=p.x>=-2.001f&&p.x<=2.001f&&Mathf.Abs(p.z)<=2.001f;
                        bool quay=p.x>=2&&p.x<=World.DockQuayLength+.001f&&Mathf.Abs(p.z)<=World.DockQuayHalfWidth+.001f;
                        Assert.IsTrue(shore||quay,"Real rotated dock must remain inside the unchanged authoritative footprint");
                    }
                }
            }
            a.SetConstruction(1);TestContext.WriteLine(civilization+" dock bounds="+actual);
        }
        [Test] public void TransportHasOpenSideBaysAndAnArchedCanvasRoof()
        {
            var model=Model("transport_ship");MeshContract(model,3,6500);Assert.AreEqual(14,rules.Entity("transport_ship").transportCapacity);
            var faces=Faces(model).ToArray();var canvas=ArchitecturalMaterials.Get(ArchitecturalMaterials.Surface.Cloth,new Color(.84f,.80f,.66f));
            var canvasFaces=Faces(model,canvas).ToArray();Assert.IsNotEmpty(canvasFaces);
            foreach(float z in new[]{-1.04f,-.25f})
            {
                foreach(float y in new[]{.80f,.98f,1.17f})Assert.IsEmpty(Crossings(faces,new Ray(new Vector3(-2,y,z),Vector3.right),4),"Port and starboard bays must be open in actual indexed surfaces, not just lack selected vertices");
                foreach(float x in new[]{-.30f,.30f})
                {
                    var hits=Crossings(canvasFaces,new Ray(new Vector3(x,1.12f,z),Vector3.up),1);
                    Assert.AreEqual(1,hits.Length,"An actual overhead canvas surface is present across the open bay");
                    Assert.That(1.12f+hits[0],Is.InRange(1.58f,1.74f));
                }
            }
            Assert.IsNull(model.GetComponent<UnitRig>().Barrel,"Transport remains a carrier, not a fighting-ship rig");
        }
        [Test] public void FrigateHasThreeSquareSailSurfacesAndRetainsBroadsideRecoil()
        {
            var model=Model("frigate");MeshContract(model,4,6500);
            var rig=model.GetComponent<UnitRig>();
            Assert.IsNotNull(rig.Barrel);Assert.AreEqual(.10f,rig.ArtilleryRecoil,Epsilon);
            var canvas=ArchitecturalMaterials.Get(ArchitecturalMaterials.Surface.Cloth,new Color(.84f,.80f,.66f));
            var faces=Faces(model,canvas).ToArray();
            foreach(var (station,height,width) in new[]{(-.43f,1.40f,.42f),(-.43f,1.97f,.28f),(.95f,1.57f,.38f)})
            foreach(float x in new[]{-width,0,width})
            {
                var hits=Crossings(faces,new Ray(new Vector3(x,height,station-.5f),Vector3.forward),1f);
                Assert.AreEqual(1,hits.Length,"Each yard tier must carry a real sail surface");
            }
            Assert.IsTrue(faces.Any(f=>new[]{f.a,f.b,f.c}.Min(v=>v.z)<-2f
                &&new[]{f.a,f.b,f.c}.Max(v=>v.y)>1.8f),
                "A separate aft sail must be present beyond the mainmast");
        }
        [TestCase("fishing_boat",6,.63f,1.64f,.65f)] [TestCase("gunboat",6,.76f,1.92f,.90f)]
        [TestCase("transport_ship",3,.92f,2.18f,1.05f)] [TestCase("frigate",4,1.08f,2.52f,1.25f)] [TestCase("monitor",4,1.03f,2.35f,1.20f)]
        public void EveryVesselPosePhaseRetainsRulesAndBridgeClearance(string id,int renderers,float width,float length,float radius)
        {
            var model=Model(id);MeshContract(model,renderers,6500);var rig=model.GetComponent<UnitRig>();var motion=model.GetComponent<BoatPresentationMotion>();
            Assert.IsNotNull(rig);Assert.IsNotNull(motion);Assert.IsNotNull(motion.Wake);Assert.AreEqual(length,motion.HullLength,Epsilon);Assert.AreEqual(radius,rules.Entity(id).radius,Epsilon);
            var hull=SolidFilters(model).Single(f=>f.name.EndsWith("hull and deck",StringComparison.Ordinal));
            var oldVertices=hull.sharedMesh.vertices;var oldTriangles=hull.sharedMesh.triangles;
            var hullBounds=BoundsOf(oldVertices);
            Assert.That(hullBounds.size.x,Is.InRange(width*1.6f,width*2+.10f));
            Assert.That(hullBounds.size.z,Is.InRange(length*1.8f,length*2+.12f));
            Assert.Less(hullBounds.min.y,-.20f);
            model.position=new Vector3(64,WaterPresentation.WaterLevel,64);float maximum=0;
            foreach(float heading in new[]{0f,45f,90f,180f})foreach(UnitPoseState state in Enum.GetValues(typeof(UnitPoseState)))foreach(float phase in new[]{0f,.25f,.5f,.75f,1f})
            {
                model.rotation=Quaternion.Euler(0,heading,0);rig.RestoreInitialPose();
                var pose=new AnimationPose{state=state,moving=state==UnitPoseState.Move,actionPhase=phase,locomotionPhase=phase*Mathf.PI*2,tool=WorkerTool.Basket,deployed=phase>=.5f,death=phase};
                UnitAnimation.Apply(rig,pose);motion.Apply(pose,phase);
                var worldVertices=SolidFilters(model).SelectMany(f=>f.sharedMesh.vertices.Select(p=>f.transform.TransformPoint(p))).ToArray();float high=worldVertices.Max(p=>p.y);maximum=Mathf.Max(maximum,high);
                Assert.LessOrEqual(high-WaterPresentation.WaterLevel,WaterPresentation.MaximumBoatHeight+Epsilon,id+" "+state+" phase="+phase);
                Assert.Less(high,WaterPresentation.BridgeDeckHeight-.28f,"Actual posed geometry must fit below the unchanged raised crossing");
                Assert.IsTrue(Near(model.position,new Vector3(64,WaterPresentation.WaterLevel,64)),"Boat animation never moves the unit root");
            }
            CollectionAssert.AreEqual(oldVertices,hull.sharedMesh.vertices);CollectionAssert.AreEqual(oldTriangles,hull.sharedMesh.triangles);
            Assert.IsTrue(Near(hull.transform.localPosition,Vector3.zero));Assert.Less(Quaternion.Angle(hull.transform.localRotation,Quaternion.identity),.0001f);
            TestContext.WriteLine("Actual080 "+id+": 220 pose/heading samples; maximum worldY="+maximum+"; continuous hull vertices="+oldVertices.Length);
        }
        [UnityTest] public IEnumerator AllOwnedMarineMeshesReleaseIncludingHiddenConstructionAndWake()
        {
            var models=new[]{Model("dock"),Model("fishing_boat"),Model("gunboat"),Model("transport_ship"),Model("frigate"),Model("monitor")};
            models[0].GetComponent<ArchitectureModel>().SetConstruction(.10f);
            var meshes=models.SelectMany(m=>m.GetComponentsInChildren<ProceduralMeshLifetime>(true))
                .Select(owner=>owner.OwnedMesh).Where(mesh=>mesh!=null).ToArray();
            UnityEngine.Object.Destroy(stage);yield return null;yield return null;
            foreach(var mesh in meshes)Assert.IsTrue(mesh==null,"Owned lifetime must include inactive stages, wake and cannon child meshes");
        }
    }
}
