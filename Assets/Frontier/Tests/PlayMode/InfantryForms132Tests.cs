using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class InfantryForms132Tests
    {
        GameObject stage;
        [SetUp] public void Setup(){stage=new GameObject("Infantry continuous form acceptance");}
        [TearDown] public void Cleanup(){Object.DestroyImmediate(stage);}
        UnitRig Build(string id)=>ProceduralArt.BuildEntity(new EntityState{id=31,owner=0,construction=1,
            def=Catalog.Load().Entity(id)},stage.transform).GetComponent<UnitRig>();
        static Vector3[] InParent(Transform part)=>part.GetComponent<MeshFilter>().sharedMesh.vertices
            .Select(p=>part.parent.InverseTransformPoint(part.TransformPoint(p))).ToArray();

        [TestCase("skirmisher")][TestCase("janissary")][TestCase("abus")]
        public void OneCoatSurfaceIncludesWaistShouldersAndNonFlatHem(string id)
        {
            var rig=Build(id);var source=rig.transform.Find("Tailored coat");
            var points=InParent(source);
            Assert.Less(points.Min(p=>p.y),.57f,"The actual coat surface must include the old separate skirt region");
            Assert.Greater(points.Max(p=>p.y),1.32f);
            var waist=points.Where(p=>p.y>.81f&&p.y<.94f).ToArray();
            var shoulder=points.Where(p=>p.y>1.18f&&p.y<1.22f).ToArray();
            Assert.Less(waist.Max(p=>Mathf.Abs(p.x)),shoulder.Max(p=>Mathf.Abs(p.x))*.85f,"A fitted waist must read in silhouette");
            var frontHem=points.Where(p=>p.y<.80f&&p.z>.17f&&Mathf.Abs(p.x)<.065f).Min(p=>p.y);
            var sideHem=points.Where(p=>p.y<.80f&&Mathf.Abs(p.x)>.27f).Min(p=>p.y);
            Assert.Greater(frontHem-sideHem,.04f,"The cutaway should expose the stride, not end in a flat cylinder");
            Assert.IsNotNull(rig.transform.Find("Coat skirts"),"Keep named authoring nodes available for inspection");
        }

        [TestCase("skirmisher")][TestCase("janissary")][TestCase("abus")]
        public void OneBootSurfaceBridgesAnkleAndToeWithoutMovingKneeOrHandJoints(string id)
        {
            var rig=Build(id);
            foreach(var knee in new[]{rig.LeftKnee,rig.RightKnee})
            {
                var points=InParent(knee.Find("Boot shaft"));
                Assert.Less(points.Min(p=>p.y),-.33f);Assert.Greater(points.Max(p=>p.z),.21f);
                Assert.Less(points.Max(p=>p.y),.02f);Assert.Greater(points.Max(p=>p.y),0);
                Assert.AreEqual(new Vector3(0,-.34f,0),knee.localPosition);
                Assert.IsNotNull(knee.Find("Boot toe"));
            }
            UnitAnimation.Apply(rig,new AnimationPose{state=UnitPoseState.PreparingAttack,actionPhase=.6f});
            Assert.Less(Vector3.Distance(rig.WeaponPivot.position,rig.RightHand.position),.0001f);
            Assert.IsNotNull(rig.LeftKnee.Find("Batched rig surface"));
            Assert.IsNotNull(rig.RightKnee.Find("Batched rig surface"));
        }

        [TestCase("skirmisher")][TestCase("janissary")][TestCase("abus")]
        public void ChangedMeshesKeepFiniteUnitNormalsAndSharedRigBatches(string id)
        {
            var rig=Build(id);
            foreach(var source in rig.GetComponentsInChildren<MeshFilter>(true)
                .Where(f=>f.sharedMesh!=null&&f.sharedMesh.name.Contains("continuous 132 surface")))
            {
                var mesh=source.sharedMesh;
                Assert.AreEqual(mesh.vertexCount,mesh.normals.Length,source.name);
                foreach(var normal in mesh.normals)
                {
                    Assert.IsFalse(float.IsNaN(normal.sqrMagnitude),source.name);
                    Assert.That(normal.sqrMagnitude,Is.InRange(.98f,1.02f),source.name+" has a collapsed or cancelling normal");
                }
            }
            var rendered=rig.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).ToArray();
            Assert.That(rendered.Length,Is.InRange(10,15));
            foreach(var renderer in rendered)
            {
                Assert.AreEqual("Batched rig surface",renderer.name);
                Assert.AreEqual(1,renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount);
            }
            Assert.LessOrEqual(rendered.Select(r=>r.sharedMaterial).Distinct().Count(),2);
        }

        [TestCase("skirmisher",.96f)][TestCase("janissary",.96f)][TestCase("abus",.955f)]
        public void ShapedStocksPreserveMuzzleEndpointsAndJanissaryWeaponSwitch(string id,float muzzle)
        {
            var rig=Build(id);bool abus=id=="abus";
            var barrel=rig.Weapon.Find(abus?"Reinforced hand cannon muzzle":"Gun barrel");
            Assert.That(InParent(barrel).Max(p=>p.z),Is.EqualTo(muzzle).Within(.0001f));
            var stock=rig.Weapon.Find(abus?"Hand cannon stock":"Wooden stock");
            var points=InParent(stock);
            Assert.Greater(points.Where(p=>p.z<-.30f).Max(p=>Mathf.Abs(p.x)),
                points.Where(p=>p.z>-.09f&&p.z<0).Max(p=>Mathf.Abs(p.x))*1.3f,"The stock must have a real shoulder and narrowed grip");
            if(id!="janissary")return;
            UnitAnimation.Apply(rig,new AnimationPose{state=UnitPoseState.PreparingAttack,melee=true,actionPhase=.5f});
            Assert.IsFalse(rig.Weapon.gameObject.activeSelf);Assert.IsTrue(rig.MeleeWeapon.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(rig.MeleeWeapon.position,rig.RightHand.position),.0001f);
            UnitAnimation.Apply(rig,new AnimationPose{state=UnitPoseState.PreparingAttack,melee=false,actionPhase=.5f});
            Assert.IsTrue(rig.Weapon.gameObject.activeSelf);Assert.IsFalse(rig.MeleeWeapon.gameObject.activeSelf);
        }
    }
}
