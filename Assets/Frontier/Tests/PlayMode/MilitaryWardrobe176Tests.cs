using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class MilitaryWardrobe176Tests
    {
        [Serializable] sealed class Subject
        {
            public string unit;
            public int renderedVertices,triangles,tailoredRenderers;
        }
        [Serializable] sealed class Review
        {
            public string unity;
            public List<Subject> subjects=new List<Subject>();
        }

        static string Output=>Environment.GetEnvironmentVariable("FRONTIER_WARDROBE176_IMAGES");

        [UnityTest] public IEnumerator CaptureCivilizationOutfitsAndTheirCombatPoses()
        {
            var catalog=Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            if(catalog==null||catalog.entries.All(entry=>entry.unit!="maigadi"))
                Assert.Ignore("Installed free troop models are required for this review");
            var stage=new GameObject("Military clothing review");
            var review=new Review{unity=Application.unityVersion};
            try
            {
                var game=stage.AddComponent<GameController>();
                game.PlayerCivilization="hausa";
                game.OpponentCivilization="ethiopia";
                game.SelectedMap=MapTopology.Frontier;
                game.MatchSeed=42;
                game.StartMatch();
                game.enabled=false;
                game.Controls.enabled=false;
                foreach(var entity in game.World.Entities.Where(e=>e.def.kind==EntityKind.Unit).ToArray())
                    game.World.Remove(entity);
                var center=HumanoidArt172Tests.FreePoint(game.World);
                game.World.Fog.Reveal(0,center,30);
                var light=new GameObject("Clothing review daylight").AddComponent<Light>();
                light.transform.SetParent(stage.transform,false);
                light.transform.rotation=Quaternion.Euler(44,-32,0);
                light.type=LightType.Directional;
                light.shadows=LightShadows.Soft;
                light.intensity=1.65f;
                foreach(var (label,ids) in new[]{
                    ("european-military",new[]{"pike","halberdier","dragoon","hussar"}),
                    ("asian-and-russian",new[]{"samurai","qiang_pikeman","sepoy","strelet"}),
                    ("african-and-plains",new[]{"maigadi","lifidi_knight","gascenya","lakota_cetan_bow"})})
                {
                    var lineup=new GameObject(label);
                    lineup.transform.SetParent(stage.transform,false);
                    var rigs=new List<UnitRig>();
                    var entities=new List<EntityState>();
                    for(int i=0;i<ids.Length;i++)
                    {
                        var def=game.World.Rules.Entity(ids[i]);
                        var entity=new EntityState{def=def,id=176+i,owner=i%2,hp=def.hp,construction=1,fireAt=-1};
                        var model=ProceduralArt.BuildEntity(entity,lineup.transform,def.civilization,4);
                        HumanoidArt172Tests.Place(model,game.World,center+Vector2.right*((i-1.5f)*2.25f));
                        model.rotation=Quaternion.Euler(0,157,0);
                        var rig=model.GetComponent<UnitRig>();
                        rigs.Add(rig);
                        entities.Add(entity);
                        UnitAnimation.Apply(rig,UnitAnimation.Evaluate(entity,0));
                        var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
                        var subject=new Subject{unit=ids[i],renderedVertices=skins.Sum(s=>s.sharedMesh.vertexCount),
                            triangles=skins.Sum(s=>Enumerable.Range(0,s.sharedMesh.subMeshCount).Sum(i=>(int)s.sharedMesh.GetIndexCount(i)/3)),
                            tailoredRenderers=skins.Count(s=>s.sharedMaterials.Any(m=>m.name.EndsWith("-tailored")))};
                        if(Environment.GetEnvironmentVariable("FRONTIER_WARDROBE176_VERIFY")=="1")
                        {
                            Assert.AreEqual(1,subject.tailoredRenderers,ids[i]);
                            Assert.IsTrue(model.GetComponentsInChildren<MeshRenderer>()
                                .Any(renderer=>renderer.transform.parent?.name=="head"),ids[i]+" headwear");
                            Assert.Less(subject.renderedVertices,26000,ids[i]);
                            foreach(var skin in model.GetComponent<SkinnedTroopPose>().Body.GetComponentsInChildren<SkinnedMeshRenderer>())
                            {
                                Assert.GreaterOrEqual(skin.bones.Length,40,ids[i]);
                                Assert.Less(skin.sharedMesh.bounds.size.y,2.3f,ids[i]);
                            }
                        }
                        review.subjects.Add(subject);
                    }
                    HumanoidArt172Tests.SetCamera(game,center,3.45f,1.45f);
                    for(int frame=0;frame<3;frame++)yield return null;
                    Capture(game.GameCamera,label+".png");
                    for(int i=0;i<rigs.Count;i++)
                    {
                        var pose=UnitAnimation.Evaluate(entities[i],0);
                        pose.state=UnitPoseState.PreparingAttack;
                        pose.melee=entities[i].def.range<4;
                        pose.actionPhase=.72f;
                        UnitAnimation.Apply(rigs[i],pose);
                    }
                    Capture(game.GameCamera,label+"-combat.png");
                    lineup.SetActive(false);
                    Object.Destroy(lineup);
                    yield return null;
                }
                if(!string.IsNullOrEmpty(Output))
                    File.WriteAllText(Path.Combine(Output,"subjects.json"),JsonUtility.ToJson(review,true));
            }
            finally {Object.Destroy(stage);}
            yield return null;
        }

        [Test] public void TailoredClothesFollowTheLiveRigWithoutInvalidOrExplodingSkinBounds()
        {
            if(Environment.GetEnvironmentVariable("FRONTIER_WARDROBE176_VERIFY")!="1")
                Assert.Ignore("This check requires the installed 176 clothing assets");
            var catalog=Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            var rules=Catalog.Load();
            var stage=new GameObject("Wardrobe animation coverage");
            var baked=new Mesh();
            int checkedModels=0;
            var fittings=new HashSet<(Mesh mesh,Material cloth)>();
            try
            {
                foreach(var entry in catalog.entries.Where(entry=>entry.tailoredUniform))
                {
                    var def=rules.Entity(entry.unit);
                    if(def==null)continue;
                    var entity=new EntityState{def=def,id=176,owner=0,hp=def.hp,construction=1,fireAt=-1};
                    var model=ProceduralArt.BuildEntity(entity,stage.transform,entry.civilization??def.civilization,4,
                        artVariant:entry.variant);
                    var clothes=model.GetComponentsInChildren<SkinnedMeshRenderer>()
                        .Where(renderer=>renderer.sharedMaterials.Any(material=>material.name.EndsWith("-tailored"))).ToArray();
                    Assert.IsNotEmpty(clothes,entry.unit);
                    // Baking the vertex buffer alone misses a truncated upper
                    // mesh with triangle indices still pointing past its end.
                    foreach(var clothing in clothes)
                    {
                        var mesh=clothing.sharedMesh;
                        fittings.Add((mesh,clothing.sharedMaterial));
                        Assert.AreEqual(clothing.sharedMaterials.Length,mesh.subMeshCount,entry.unit);
                        for(int part=0;part<mesh.subMeshCount;part++)
                        {
                            var indices=mesh.GetIndices(part);
                            Assert.IsNotEmpty(indices,entry.unit);
                            Assert.Less(indices.Max(),mesh.vertexCount,entry.unit+" has a missing garment vertex");
                            if(mesh.subMeshCount==1)Assert.AreEqual(mesh.vertexCount,indices.Distinct().Count(),entry.unit+" has stale coat vertices");
                        }
                    }
                    var rig=model.GetComponent<UnitRig>();
                    foreach(var (state,phase) in new[]{(UnitPoseState.Idle,0f),(UnitPoseState.Move,1.4f),
                        (UnitPoseState.PreparingAttack,.7f),(UnitPoseState.Fire,.4f),(UnitPoseState.Reloading,.6f)})
                    {
                        var pose=UnitAnimation.Evaluate(entity,0);
                        pose.state=state;
                        pose.actionPhase=phase;
                        pose.moving=state==UnitPoseState.Move;
                        pose.locomotionPhase=phase;
                        UnitAnimation.Apply(rig,pose);
                        foreach(var clothing in clothes)
                        {
                            // Include renderer scale when measuring metre-sized imported rigs.
                            clothing.BakeMesh(baked,true);
                            foreach(var point in baked.vertices)
                                Assert.IsTrue(!float.IsNaN(point.x)&&!float.IsInfinity(point.x)&&
                                    !float.IsNaN(point.y)&&!float.IsInfinity(point.y)&&
                                    !float.IsNaN(point.z)&&!float.IsInfinity(point.z)&&point.sqrMagnitude<36,
                                    entry.unit+" "+state+" has an invalid deformed vertex");
                            Assert.Less(baked.bounds.size.x,3,entry.unit);
                            Assert.Less(baked.bounds.size.y,3,entry.unit);
                        }
                    }
                    checkedModels++;
                    Object.DestroyImmediate(model.gameObject);
                }
                Assert.GreaterOrEqual(checkedModels,75,"All installed worker-derived military clothing");
                Assert.IsTrue(fittings.GroupBy(pair=>pair.mesh).Any(group=>group.Count()>1),
                    "Compatible regiments should reuse geometry without merging their materials");
            }
            finally
            {
                Object.DestroyImmediate(baked);
                Object.DestroyImmediate(stage);
            }
        }

        static void Capture(Camera camera,string name)
        {
            if(string.IsNullOrEmpty(Output))return;
            Directory.CreateDirectory(Output);
            CombatPresentationTests.CaptureCamera(camera,Path.Combine(Output,name));
        }
    }
}
