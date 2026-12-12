using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static partial class SkinnedTroopBodyImport
    {
        const string Root="Assets/LocalArt/SkinnedTroops";
        const string CatalogPath=Root+"/Resources/UnitVisuals/SkinnedTroopBodies.asset";

        [MenuItem("Frontier/Prepare Installed Skinned Troop Bodies")]
        public static void Prepare()
        {
            var sources=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            if(sources==null)return;
            var ottomanWorker=sources.Resolve(World.Yoruk,"ottoman",1);
            var settler=sources.Resolve("villager","coast",1);
            var guard=sources.Resolve("janissary","ottoman",3);
            var merchant=sources.Resolve("villager","river",1);
            if(ottomanWorker==null||settler==null||guard==null||merchant==null)return;
            Directory.CreateDirectory(Root+"/Resources/UnitVisuals");
            AssetDatabase.Refresh();

            PrepareMilitaryTextures();
            CharacterComplexion179.BeginPrepare();
            Legwear181.BeginPrepare(sources);
            var bodies=new List<SkinnedTroopBodies.Entry>
            {
                PrepareBody("azap",ottomanWorker,"OttomanCloth156",new Color(.66f,.79f,.48f),.94f,headwear:HeadwearStyle.ClothWrap),
                PrepareBody(World.Humbaraci,guard,"Clothing146",new Color(.83f,.65f,.42f),.96f,.43f,new Color(.56f,.54f,.40f)),
                PrepareBody("deli",ottomanWorker,"OttomanCloth156",new Color(.62f,.46f,.75f),.98f,headwear:HeadwearStyle.TallWrap),
                PrepareBody("spahi",ottomanWorker,"OttomanCloth156",new Color(.92f,.48f,.35f),1.01f,headwear:HeadwearStyle.FoldedTurban),
                PrepareBody("abus",guard,"Clothing146",new Color(.85f,.52f,.35f),1,.46f,new Color(.55f,.49f,.39f)),
                PrepareBody(World.Militiaman,settler,"BritishCloth161",new Color(.76f,.71f,.55f),.96f,headwear:HeadwearStyle.WorkCap),
                PrepareBody("halberdier",merchant,"DutchCloth160",new Color(.65f,.74f,.88f),1.01f,headwear:HeadwearStyle.Morion,capColor:new Color(.29f,.33f,.35f)),
                PrepareBody("pike",settler,"BritishCloth161",new Color(.63f,.73f,.61f),.99f,headwear:HeadwearStyle.Morion,capColor:new Color(.32f,.36f,.36f)),
                PrepareBody("hussar",settler,"BritishCloth161",new Color(.73f,.53f,.46f),1,headwear:HeadwearStyle.CavalryHelmet,capColor:new Color(.26f,.29f,.32f)),
                PrepareBody("dragoon",merchant,"DutchCloth160",new Color(.67f,.69f,.53f),.99f,headwear:HeadwearStyle.CockedHat,capColor:new Color(.13f,.14f,.15f))
            };
            PrepareCiviliansAndSupport(sources,settler,merchant,ottomanWorker,guard,bodies);
            PrepareEuropeanTroops(sources,settler,merchant,ottomanWorker,bodies);
            PrepareAsianTroops(sources,settler,merchant,ottomanWorker,bodies);
            PrepareFrontierTroops(settler,merchant,ottomanWorker,bodies);
            sewnPatterns.Clear();
            var catalog=AssetDatabase.LoadAssetAtPath<SkinnedTroopBodies>(CatalogPath);
            if(catalog==null)
            {
                catalog=ScriptableObject.CreateInstance<SkinnedTroopBodies>();
                AssetDatabase.CreateAsset(catalog,CatalogPath);
            }
            catalog.entries=bodies.ToArray();
            EditorUtility.SetDirty(catalog);
            CharacterComplexion179.PrepareAuthoredCatalog(sources);
            AssetDatabase.SaveAssets();
            Debug.Log("FRONTIER_SKINNED_TROOP_BODIES "+string.Join(", ",bodies.Select(b=>b.unit)));
        }

        static SkinnedTroopBodies.Entry PrepareBody(string id,SkinnedUnitAsset source,string clothName,Color tint,float scale,
            float capHeight=1,Color? capColor=null,string civilization=null,HeadwearStyle headwear=HeadwearStyle.Source,
            Color? skinTint=null,string variant=null,GarmentCut cut=GarmentCut.Source)
        {
            string key=string.IsNullOrEmpty(civilization)?id:id+"-"+civilization;
            if(!string.IsNullOrEmpty(variant))key+="-"+variant;
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(source.prefab);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                // Remove held props and baked playback. The troop's weapons and
                // hands use its existing gameplay poses on the skinned skeleton.
                foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))UnityEngine.Object.DestroyImmediate(renderer.gameObject);
                foreach(var line in instance.GetComponentsInChildren<LineRenderer>(true))UnityEngine.Object.DestroyImmediate(line.gameObject);
                foreach(var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(behaviour);
                foreach(var animator in instance.GetComponentsInChildren<Animator>(true))UnityEngine.Object.DestroyImmediate(animator);

                var skins=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(skins.Length==0)throw new InvalidOperationException(id+" has no skinned body");
                bool recolored=false;
                SkinnedMeshRenderer clothing=null;
                foreach(var skin in skins)
                {
                    var slots=skin.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)
                        if(slots[i]!=null&&slots[i].name==clothName)
                        {
                            string path=Root+"/"+key+"-cloth.mat";
                            slots[i]=TintMaterial(slots[i],path,tint);recolored=true;clothing=skin;
                        }
                    skin.sharedMaterials=slots;
                    if(skin.name=="Janissary Bork")
                    {
                        if(capHeight!=1)ReshapeCap(instance.transform,skin,id,capHeight);
                        if(capColor.HasValue)
                        {
                            var hatMaterials=skin.sharedMaterials;
                            if(hatMaterials.Length>0&&hatMaterials[0]!=null)
                            {
                                hatMaterials[0]=TintMaterial(hatMaterials[0],Root+"/"+id+"-cap.mat",capColor.Value);
                                skin.sharedMaterials=hatMaterials;
                            }
                        }
                    }
                }
                if(!recolored)throw new InvalidOperationException(id+" has no "+clothName+" material");
                foreach(string required in new[]{"pelvis","spine_02","upperarm_l","lowerarm_l","hand_l","middle_01_l",
                    "upperarm_r","lowerarm_r","hand_r","middle_01_r","thigh_l","calf_l","foot_l","thigh_r","calf_r","foot_r"})
                    if(!instance.GetComponentsInChildren<Transform>(true).Any(bone=>bone.name==required))
                        throw new InvalidOperationException(id+" skeleton is missing "+required);
                if(id=="deli")AddDeliPlume(instance.transform);
                ApplyHeadwear(instance.transform,key,headwear,capColor,skinTint,clothing,cut);
                bool tailored=TailorMilitaryBody(instance.transform,key,id,clothName,clothing,tint,civilization,cut);
                if(id==World.BlackWatchHighlander)AddHighlandKilt(instance.transform);
                Legwear181.Apply(instance.transform,id,civilization,tailored);
                CharacterComplexion179.Apply(instance.transform,id,civilization);
                if(!tailored)FinishImportedCloth(instance.transform,key);
                var prefab=PrefabUtility.SaveAsPrefabAsset(instance,Root+"/"+key+".prefab");
                if(prefab==null)throw new InvalidOperationException("Unable to save "+id+" body");
                return new SkinnedTroopBodies.Entry{unit=id,civilization=civilization,variant=variant,prefab=prefab,scale=scale,tailoredUniform=tailored};
            }
            finally{UnityEngine.Object.DestroyImmediate(instance);}
        }

        static Material TintMaterial(Material source,string path,Color tint)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(source);
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetColor("_BaseColor",tint);EditorUtility.SetDirty(material);
            return material;
        }

        static void AddDeliPlume(Transform root)
        {
            var head=root.GetComponentsInChildren<Transform>(true).Single(node=>node.name=="head");
            var objectPlume=new GameObject("Deli curved feather");
            objectPlume.transform.SetParent(root,false);
            objectPlume.transform.position=head.position+root.TransformVector(new Vector3(.08f,.09f,-.075f));
            objectPlume.transform.SetParent(head,true);
            const string path=Root+"/deli-plume.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null)
            {
                mesh=new Mesh{name="Curved feather",vertices=new[]{
                    Vector3.zero,new Vector3(.038f,.07f,.006f),new Vector3(.079f,.16f,.018f),
                    new Vector3(.123f,.23f,.055f),new Vector3(.17f,.31f,.098f),
                    new Vector3(.032f,.235f,.04f),new Vector3(-.007f,.16f,.018f),new Vector3(-.017f,.079f,.006f)},
                    triangles=new[]{0,1,7,1,2,7,2,6,7,2,3,6,3,5,6,3,4,5,7,1,0,7,2,1,7,6,2,6,3,2,6,5,3,5,4,3}};
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh,path);
            }
            objectPlume.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=objectPlume.AddComponent<MeshRenderer>();
            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/deli-plume.mat");
            if(material==null)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.64f,.61f,.51f)};
                AssetDatabase.CreateAsset(material,Root+"/deli-plume.mat");
            }
            renderer.sharedMaterial=material;
        }

        static void ReshapeCap(Transform root,SkinnedMeshRenderer skin,string id,float height)
        {
            var source=skin.sharedMesh;
            string path=Root+"/"+id+"-cap.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create=mesh==null;
            if(create)mesh=UnityEngine.Object.Instantiate(source);
            var toRoot=root.worldToLocalMatrix*skin.transform.localToWorldMatrix;
            var fromRoot=toRoot.inverse;
            var vertices=source.vertices;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            for(int i=0;i<vertices.Length;i++)
            {
                vertices[i]=toRoot.MultiplyPoint3x4(vertices[i]);
                low=Mathf.Min(low,vertices[i].y);high=Mathf.Max(high,vertices[i].y);
            }
            float band=Mathf.Lerp(low,high,.53f);
            for(int i=0;i<vertices.Length;i++)
            {
                var p=vertices[i];
                if(p.y>band)p.y=band+(p.y-band)*height;
                vertices[i]=fromRoot.MultiplyPoint3x4(p);
            }
            mesh.vertices=vertices;mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
            if(create)AssetDatabase.CreateAsset(mesh,path);
            else EditorUtility.SetDirty(mesh);
            skin.sharedMesh=mesh;
        }
    }
}
