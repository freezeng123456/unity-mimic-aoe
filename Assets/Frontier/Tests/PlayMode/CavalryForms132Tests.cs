using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class CavalryForms132Tests
    {
        GameObject stage;
        RuleCatalog rules;
        [SetUp] public void Setup(){stage=new GameObject("Cavalry continuous surface checks");rules=Catalog.Load();}
        [TearDown] public void Cleanup(){Object.DestroyImmediate(stage);}
        UnitRig Build(string id)
        {
            var def=rules.Entity(id);Assert.IsNotNull(def,id);
            return ProceduralArt.BuildEntity(new EntityState{id=132,owner=0,def=def,hp=def.hp,construction=1},stage.transform).GetComponent<UnitRig>();
        }

        [TestCase("hussar")][TestCase("cuirassier")][TestCase("spahi")]
        public void ChestAndNeckAreOneClosedSurfaceAndEachLegNarrowsAboveTheHoof(string id)
        {
            var rig=Build(id);var torso=rig.transform.Find("Horse torso");
            ClosedConnected(torso.GetComponent<MeshFilter>().sharedMesh);
            var torsoPoints=InFrame(torso,rig.transform);
            Assert.Greater(torsoPoints.Max(p=>p.y),1.68f,"The body surface itself must reach the poll");
            Assert.Less(torsoPoints.Min(p=>p.z),-.65f,"The same surface must include the croup");
            Assert.Less(torsoPoints.Max(p=>Mathf.Abs(p.x)),.43f,"The new horse keeps the existing lateral footprint");
            ClosedConnected(rig.HorseHead.Find("Horse skull").GetComponent<MeshFilter>().sharedMesh);
            foreach(var leg in new[]{rig.LeftHorseLeg,rig.RightHorseLeg,rig.RearLeftHorseLeg,rig.RearRightHorseLeg})
            {
                var source=leg.Find("Horse upper leg");ClosedConnected(source.GetComponent<MeshFilter>().sharedMesh);
                var points=InFrame(source,leg);
                float thigh=points.Where(p=>p.y>-.18f).Max(p=>Mathf.Abs(p.x));
                float cannon=points.Where(p=>p.y<-.50f&&p.y>-.63f).Max(p=>Mathf.Abs(p.x));
                Assert.Greater(thigh,cannon*1.6f,"Muscle must taper into a narrow cannon rather than a straight post");
                var hoof=leg.Find("Hoof");ClosedConnected(hoof.GetComponent<MeshFilter>().sharedMesh);
                Assert.That(InFrame(hoof,rig.transform).Min(p=>p.y),Is.InRange(-.015f,.01f));
            }
        }

        [TestCase("hussar")][TestCase("cuirassier")][TestCase("spahi")]
        public void GaitKeepsTheHorseAndRiderConnectedWithoutPoseAccumulation(string id)
        {
            var rig=Build(id);
            Assert.That(rig.RiderSeatHeight,Is.EqualTo(.95f).Within(.00001f));
            Assert.Less(Vector3.Distance(rig.HorseHead.localPosition,new Vector3(0,1.62f,.79f)),.00001f);
            Assert.Less(Vector3.Distance(rig.LeftHorseLeg.localPosition,new Vector3(-.28f,.85f,.43f)),.00001f);
            var imported=rig.GetComponent<SkinnedMount178>();
            if(imported!=null)
            {
                Assert.IsFalse(rig.transform.Find("Horse torso").GetComponent<MeshRenderer>().enabled);
                var foot=imported.Horse.GetComponentsInChildren<Transform>().Single(t=>t.name=="hand_L");
                var moving=new AnimationPose{state=UnitPoseState.Move,moving=true,locomotionPhase=1.1f};
                UnitAnimation.Apply(rig,moving,0);
                var began=foot.localRotation;
                UnitAnimation.Apply(rig,moving,.25f);
                var advanced=foot.localRotation;
                Assert.Greater(Quaternion.Angle(began,advanced),1);
                for(int i=0;i<30;i++)UnitAnimation.Apply(rig,moving,.25f);
                Assert.Less(Quaternion.Angle(advanced,foot.localRotation),.001f);
                Assert.Less(Vector3.Distance(rig.GetComponent<SkinnedTroopPose>().RightGrip,rig.WeaponPivot.position),.001f);
                return;
            }
            var headSurface=rig.HorseHead.Find("Batched rig surface");
            Assert.IsNotNull(headSurface);Assert.IsNotNull(rig.HorseTail.Find("Batched rig surface"));
            var legSurface=rig.LeftHorseLeg.Find("Batched rig surface");Assert.IsNotNull(legSurface);
            Vector3 hoofPoint=legSurface.GetComponent<MeshFilter>().sharedMesh.vertices.OrderBy(p=>p.y).First();
            var idle=legSurface.TransformPoint(hoofPoint);
            var pose=new AnimationPose{state=UnitPoseState.Move,moving=true,melee=true,locomotionPhase=1.1f};
            UnitAnimation.Apply(rig,pose);var stride=legSurface.TransformPoint(hoofPoint);
            Assert.Greater(Vector3.Distance(idle,stride),.15f,"Hoof geometry must follow the animated horse leg");
            for(int i=0;i<30;i++)UnitAnimation.Apply(rig,pose);
            Assert.Less(Vector3.Distance(stride,legSurface.TransformPoint(hoofPoint)),.00001f);
            var body=rig.GetComponent<SkinnedTroopPose>();
            var grip=body!=null?body.RightGrip:rig.RightHand.position;
            Assert.Less(Vector3.Distance(grip,rig.WeaponPivot.position),.001f);
            Assert.LessOrEqual(rig.GetComponentsInChildren<MeshRenderer>().Count(r=>r.enabled),22,"Refinement must keep joint-level batching");
        }

        [Test] public void DragoonUsesTheInstalledHorseOrTheContinuousFallback()
        {
            var rig=Build("dragoon");
            var mesh=rig.transform.Find("Horse torso").GetComponent<MeshFilter>().sharedMesh;
            if(rig.GetComponent<SkinnedMount178>()!=null)
            {
                Assert.IsFalse(rig.transform.Find("Horse torso").GetComponent<MeshRenderer>().enabled);
                Assert.NotNull(rig.GetComponent<SkinnedMount178>().Horse.GetComponentInChildren<SkinnedMeshRenderer>());
                return;
            }
            if(rig.GetComponent<SkinnedTroopPose>()==null)Assert.IsFalse(mesh.name.Contains("connected cavalry form 132"));
            else
            {
                StringAssert.Contains("connected cavalry form 132",mesh.name);
                ClosedConnected(mesh);
            }
        }

        [TestCase("caravan")][TestCase("mahout_lancer")]
        public void OtherMountAndVehicleSurfacesStayOutsideThisPass(string id)
        {
            var rig=Build(id);
            Assert.IsFalse(rig.GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh.name.Contains("connected cavalry form 132")));
        }

        static Vector3[] InFrame(Transform source,Transform frame)=>source.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(p=>frame.InverseTransformPoint(source.TransformPoint(p))).ToArray();

        static void ClosedConnected(Mesh mesh)
        {
            var vertices=mesh.vertices;var triangles=mesh.triangles;
            var edges=new Dictionary<(int,int),int>();var links=new List<int>[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                links[i]=new List<int>();
                Assert.IsFalse(float.IsNaN(vertices[i].sqrMagnitude)||float.IsInfinity(vertices[i].sqrMagnitude));
            }
            for(int i=0;i<triangles.Length;i+=3)for(int side=0;side<3;side++)
            {
                int a=triangles[i+side],b=triangles[i+(side+1)%3];
                var edge=a<b?(a,b):(b,a);edges.TryGetValue(edge,out int count);edges[edge]=count+1;
                links[a].Add(b);links[b].Add(a);
            }
            Assert.IsTrue(edges.Values.All(count=>count==2),"Every surface edge must have two adjoining triangles");
            var visited=new HashSet<int>();var pending=new Stack<int>();pending.Push(0);
            while(pending.Count>0){int at=pending.Pop();if(!visited.Add(at))continue;foreach(int next in links[at])pending.Push(next);}
            Assert.AreEqual(vertices.Length,visited.Count,"An anatomical surface must be connected rather than intersecting primitive shells");
        }
    }
}
