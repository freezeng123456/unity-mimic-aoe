using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class ClassicCivilizationArtTests
    {
        private GameObject root;private RuleCatalog rules;
        [SetUp] public void Setup(){root=new GameObject("Classic civilization art validation");rules=Catalog.Load();}
        [TearDown] public void Cleanup(){Object.DestroyImmediate(root);}
        private EntityState Entity(string id)=>new EntityState{id=19,owner=0,def=rules.Entity(id),hp=100};
        private UnitRig Rig(EntityState entity)=>ProceduralArt.BuildEntity(entity,root.transform).GetComponent<UnitRig>();
        static Vector3 RightGrip(UnitRig rig) => rig.TryGetComponent<SkinnedTroopPose>(out var skin)
            ? skin.RightGrip : rig.RightHand.position;

        static void RequireHeadwear(UnitRig rig,string imported,string fallback)
        {
            if (!rig.TryGetComponent<SkinnedTroopPose>(out var skin))
            {
                Assert.IsNotNull(rig.transform.Find(fallback));
                return;
            }
            var hat=skin.Body.GetComponentsInChildren<Transform>().Single(t=>t.name==imported);
            Assert.IsTrue(hat.GetComponentsInChildren<Renderer>().Any(r=>r.enabled), imported);
        }

        [Test] public void CoureurChangesFromGatheringToolToFirearmForRealAttackPose()
        {
            var e=Entity("coureur");var rig=Rig(e);var tree=Entity("tree");e.orders.Enqueue(new UnitOrder(OrderKind.Gather,Vector2.zero,tree.id));e.work=new WorkActivity{kind=WorkKind.Gather,target=tree.id,time=2};
            UnitAnimation.Apply(rig,UnitAnimation.Evaluate(e,2,workTarget:tree));Assert.AreEqual(WorkerTool.Axe,rig.WorkerEquipment.CurrentTool);Assert.IsFalse(rig.WorkerFirearm.gameObject.activeSelf);
            e.work=new WorkActivity();e.orders.Clear();e.fireAt=3.2f;e.shotMelee=false;var attack=UnitAnimation.Evaluate(e,3);UnitAnimation.Apply(rig,attack);
            Assert.AreEqual(UnitPoseState.PreparingAttack,attack.state);Assert.AreEqual(WorkerTool.None,rig.WorkerEquipment.CurrentTool);Assert.IsTrue(rig.WorkerFirearm.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(rig.WeaponPivot.position,RightGrip(rig)),.001f);RequireHeadwear(rig,"FurCap","Coureur fur cap");
        }
        [Test] public void JanissarySwitchesBetweenMusketAndScimitarWithoutLosingItsHandGrip()
        {
            var e=Entity("janissary");var rig=Rig(e);e.fireAt=2.2f;UnitAnimation.Apply(rig,UnitAnimation.Evaluate(e,2));Assert.IsTrue(rig.Weapon.gameObject.activeSelf);Assert.IsFalse(rig.MeleeWeapon.gameObject.activeSelf);
            // An order cannot change an attack which has already started.
            e.forceMelee=true;
            UnitAnimation.Apply(rig,UnitAnimation.Evaluate(e,2.1f));
            Assert.IsTrue(rig.Weapon.gameObject.activeSelf);
            Assert.IsFalse(rig.MeleeWeapon.gameObject.activeSelf);
            // The following committed attack uses the new preference.
            e.fireAt=5.2f;e.shotMelee=true;
            UnitAnimation.Apply(rig,UnitAnimation.Evaluate(e,5));
            Assert.IsFalse(rig.Weapon.gameObject.activeSelf);
            Assert.IsTrue(rig.MeleeWeapon.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(rig.MeleeWeapon.position,RightGrip(rig)),.001f);RequireHeadwear(rig,"TallWrap","Janissary tall felt cap");
        }
        [Test] public void AbusIsAnimatedInfantryWithHeavyHandCannonAndNoArtilleryCarriage()
        {
            var e=Entity("abus");var rig=Rig(e);Assert.IsNull(rig.Barrel);Assert.IsNull(rig.Carriage);Assert.IsNull(rig.LeftWheel);Assert.IsNotNull(rig.LeftLeg);
            var barrel=rig.Weapon.Find("Heavy hand cannon barrel");Assert.IsNotNull(barrel);Assert.Greater(barrel.GetComponent<MeshFilter>().sharedMesh.bounds.size.x,.25f);
            e.fireAt=2.2f;UnitAnimation.Apply(rig,UnitAnimation.Evaluate(e,2));Assert.Less(Vector3.Distance(rig.WeaponPivot.position,RightGrip(rig)),.001f);
            Assert.Greater(Vector3.Dot(rig.transform.InverseTransformDirection(barrel.up),Vector3.forward),.99f);
        }
        [Test] public void CuirassierHasSteelArmorAndSweepsItsSwordWithoutPoseAccumulation()
        {
            var e=Entity("cuirassier");var rig=Rig(e);Assert.IsNotNull(rig.LeftHorseLeg);Assert.IsTrue(rig.GetComponentsInChildren<Transform>().Any(t=>t.name=="French steel breastplate"));Assert.IsNotNull(rig.Weapon.Find("Straight steel blade"));
            var pose=new AnimationPose{state=UnitPoseState.Fire,melee=true,sweepingMelee=true,actionPhase=.25f};UnitAnimation.Apply(rig,pose);var first=rig.WeaponPivot.rotation;
            pose.actionPhase=.75f;UnitAnimation.Apply(rig,pose);Assert.Greater(Quaternion.Angle(first,rig.WeaponPivot.rotation),30);var final=rig.WeaponPivot.rotation;
            for(int i=0;i<25;i++)UnitAnimation.Apply(rig,pose);Assert.Less(Quaternion.Angle(final,rig.WeaponPivot.rotation),.001f);
        }
        [Test] public void SpahiHasMountedLamellarAndShieldSilhouetteDistinctFromCuirassier()
        {
            var rig=Rig(Entity("spahi"));Assert.IsNotNull(rig.LeftHorseLeg);Assert.IsNotNull(rig.Shield);RequireHeadwear(rig,"FoldedTurban","Spahi helmet finial");
            Assert.AreEqual(16,rig.GetComponentsInChildren<Transform>().Count(t=>t.name=="Spahi lamellar plate"));Assert.IsFalse(rig.GetComponentsInChildren<Transform>().Any(t=>t.name=="French steel breastplate"));
        }
        [Test] public void DutchHalberdKeepsWideAxeHeadAndPolearmThrustPose()
        {
            var e=Entity("halberdier");var rig=Rig(e);var blade=rig.WeaponPivot.Find("Dutch halberd axe blade");Assert.IsNotNull(blade);Assert.Greater(blade.GetComponent<MeshFilter>().sharedMesh.bounds.size.x,.4f);
            e.fireAt=2.2f;var pose=UnitAnimation.Evaluate(e,2);Assert.IsTrue(pose.polearm);UnitAnimation.Apply(rig,pose);
            Assert.Greater(Vector3.Dot(rig.transform.InverseTransformDirection(rig.Weapon.up),Vector3.forward),.99f);
        }
        [Test] public void MosqueHasDomedHallAndTallerMinaretInsideItsDistinctModel()
        {
            var model=ProceduralArt.BuildEntity(Entity("mosque"),root.transform);
            // The dome and spire now share a roof batch. Test the central
            // profile and the isolated peak directly in building space.
            var roof=model.GetComponent<ArchitectureModel>().Roofs;
            var filter=roof.GetComponent<MeshFilter>();
            var points=filter.sharedMesh.vertices.Select(v=>model.InverseTransformPoint(filter.transform.TransformPoint(v))).ToArray();
            float half=rules.Entity("mosque").width*.46f;
            var dome=points.Where(v=>Mathf.Abs(v.x)<half*.56f && v.y>=2.42f).ToArray();
            var spire=points.Where(v=>v.x>half*.65f && v.y>3.5f).ToArray();
            Assert.Greater(dome.Length,48);
            Assert.Greater(dome.Max(v=>v.y)-dome.Min(v=>v.y),.5f);
            Assert.Greater(spire.Length,12);
            Assert.Greater(spire.Max(v=>v.y),dome.Max(v=>v.y));
            Assert.That(model.GetComponentsInChildren<Renderer>().Length,Is.InRange(4,16),"Detailed sections are material-batched");
            Assert.Greater(model.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.vertexCount),1500,"Dome, arcade and minaret require real geometry");
        }
    }
}
