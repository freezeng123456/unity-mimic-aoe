using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static partial class SkinnedTroopBodyImport
    {
        enum HeadwearStyle { Source, WorkCap, FurCap, SunHat, StrawCone, WovenBrim, ClothWrap, TallWrap, Headband, BraidedHeadband, WovenCone, QuiltedCap, Crown,
            Biretta, RidingHat, Explorer, RifleCap, Morion, CavalryHelmet, Czapka, CockedHat, GrenadierCap, Bonnet, SlashedBeret, Shako,
            Jingasa, Kabuto, BannerHelmet, BannerCap, FoldedTurban, PatrolCap }
        enum GarmentCut { Source, LongTunic, Apron, NarrowWaist, FieldRobe, ShortTunic }
        static readonly Dictionary<(Mesh,GarmentCut),Mesh> hatlessMeshes=new Dictionary<(Mesh,GarmentCut),Mesh>();

        static void PrepareCiviliansAndSupport(SkinnedUnitCatalog sources,SkinnedUnitAsset settler,
            SkinnedUnitAsset merchant,SkinnedUnitAsset wrapped,SkinnedUnitAsset guard,List<SkinnedTroopBodies.Entry> bodies)
        {
            const string british="BritishCloth161",dutch="DutchCloth160",ottoman="OttomanCloth156",robe="Clothing146";
            hatlessMeshes.Clear();
            var french=sources.Resolve("musketeer","france",2);
            string travelCoat=french!=null?"Clothing148":dutch;
            french??=merchant;
            var workers=new List<SkinnedUnitCatalog.Entry>();
            Color flax=new Color(.72f,.53f,.29f), umber=new Color(.23f,.18f,.13f);
            Color indigo=new Color(.16f,.25f,.34f), linen=new Color(.79f,.73f,.60f);
            Color warmSkin=new Color(.83f,.70f,.61f), darkSkin=new Color(.63f,.47f,.39f);

            void Worker(string civilization,SkinnedUnitAsset source,string cloth,Color tint,HeadwearStyle hat,
                Color hatColor,Color? skin=null,GarmentCut cut=GarmentCut.Source)
            {
                string unit=civilization=="indian"?"indian_villager":"villager";
                workers.Add(new SkinnedUnitCatalog.Entry
                {
                    unitId=unit,civilization=civilization,minAge=1,maxAge=5,
                    asset=PrepareAnimatedVariant("worker-"+civilization,source,cloth,tint,hat,hatColor,skin,cut)
                });
            }
            Worker("wayfarer",merchant,dutch,new Color(.64f,.74f,.86f),HeadwearStyle.WorkCap,indigo);
            Worker("highland",settler,british,new Color(.78f,.78f,.73f),HeadwearStyle.FurCap,umber);
            Worker("portuguese",settler,british,new Color(.81f,.69f,.56f),HeadwearStyle.SunHat,flax);
            Worker("spanish",merchant,dutch,new Color(.90f,.62f,.45f),HeadwearStyle.SunHat,umber);
            Worker("german",settler,british,new Color(.73f,.68f,.52f),HeadwearStyle.WorkCap,new Color(.28f,.32f,.22f));
            Worker("swedish",settler,british,new Color(.72f,.80f,.95f),HeadwearStyle.WorkCap,indigo);
            Worker("russia",wrapped,ottoman,new Color(.82f,.62f,.49f),HeadwearStyle.FurCap,umber);
            Worker("japanese",wrapped,ottoman,new Color(.59f,.73f,.86f),HeadwearStyle.WovenBrim,flax,cut:GarmentCut.NarrowWaist);
            Worker("chinese",wrapped,ottoman,new Color(.72f,.79f,.59f),HeadwearStyle.StrawCone,flax,cut:GarmentCut.Apron);
            Worker("indian",wrapped,ottoman,new Color(.91f,.72f,.53f),HeadwearStyle.ClothWrap,new Color(.80f,.63f,.44f),warmSkin,GarmentCut.LongTunic);
            Worker("hausa",wrapped,ottoman,new Color(.62f,.73f,.91f),HeadwearStyle.ClothWrap,indigo,darkSkin,GarmentCut.FieldRobe);
            Worker("ethiopia",wrapped,ottoman,new Color(.90f,.85f,.71f),HeadwearStyle.ClothWrap,linen,darkSkin,GarmentCut.LongTunic);
            Worker("lakota",wrapped,ottoman,new Color(.84f,.68f,.49f),HeadwearStyle.Headband,umber,warmSkin,GarmentCut.ShortTunic);

            WriteAnimatedCatalog("SkinnedWorkers",workers);

            void Support(string unit,SkinnedUnitAsset source,string cloth,Color tint,HeadwearStyle hat,Color hatColor,
                string civilization=null,float scale=1,Color? skin=null)
                =>bodies.Add(PrepareBody(unit,source,cloth,tint,scale,capColor:hatColor,civilization:civilization,headwear:hat,skinTint:skin));

            Support("explorer",french,travelCoat,new Color(.81f,.62f,.40f),HeadwearStyle.Explorer,umber);
            Support("explorer",wrapped,ottoman,new Color(.75f,.69f,.56f),HeadwearStyle.ClothWrap,linen,"ottoman");
            Support("explorer",wrapped,ottoman,new Color(.59f,.72f,.82f),HeadwearStyle.WovenBrim,umber,"japanese");
            Support("explorer",wrapped,ottoman,new Color(.77f,.64f,.44f),HeadwearStyle.WorkCap,umber,"chinese");
            Support("explorer",wrapped,ottoman,new Color(.58f,.66f,.86f),HeadwearStyle.ClothWrap,indigo,"hausa",skin:darkSkin);
            Support("explorer",wrapped,ottoman,new Color(.89f,.81f,.66f),HeadwearStyle.ClothWrap,linen,"ethiopia",skin:darkSkin);
            Support("envoy",french,travelCoat,new Color(.47f,.64f,.65f),HeadwearStyle.RidingHat,indigo);
            Support("native_scout",wrapped,ottoman,new Color(.68f,.72f,.45f),HeadwearStyle.Headband,umber,scale:.96f,skin:warmSkin);
            Support("imam",guard,robe,new Color(.79f,.74f,.62f),HeadwearStyle.ClothWrap,linen);
            Support("priest",guard,robe,new Color(.34f,.35f,.39f),HeadwearStyle.Biretta,new Color(.09f,.08f,.085f));
            Support("missionary",merchant,dutch,new Color(.70f,.53f,.40f),HeadwearStyle.SunHat,umber);
            Support(World.Abun,guard,robe,new Color(.62f,.48f,.62f),HeadwearStyle.TallWrap,linen,skin:darkSkin);
            Support("skirmisher",french,travelCoat,new Color(.39f,.56f,.57f),HeadwearStyle.RifleCap,umber);
            Support("skirmisher",french,travelCoat,new Color(.52f,.65f,.77f),HeadwearStyle.WorkCap,indigo,"river");
            Debug.Log("FRONTIER_SKINNED_WORKERS "+string.Join(", ",workers.Select(entry=>entry.civilization)));
        }

        static void WriteAnimatedCatalog(string name,List<SkinnedUnitCatalog.Entry> entries)
        {
            string path=Root+"/Resources/UnitVisuals/"+name+".asset";
            var catalog=AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(path);
            if(catalog==null)
            {
                catalog=ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
                AssetDatabase.CreateAsset(catalog,path);
            }
            catalog.entries=entries.ToArray();
            catalog.Rebuild();
            EditorUtility.SetDirty(catalog);
        }

        static SkinnedUnitAsset PrepareAnimatedVariant(string key,SkinnedUnitAsset source,string clothName,Color color,
            HeadwearStyle headwear,Color hatColor,Color? skin=null,GarmentCut cut=GarmentCut.Source)
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(source.prefab);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                var garment=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Single(renderer=>renderer.sharedMaterials.Any(material=>material!=null&&material.name==clothName));
                garment.sharedMaterials=garment.sharedMaterials.Select(material=>material!=null&&material.name==clothName
                    ? TintMaterial(material,Root+"/"+key+"-cloth.mat",color):material).ToArray();
                ApplyHeadwear(instance.transform,key,headwear,hatColor,skin,garment,cut);
                Legwear181.Apply(instance.transform,key,null);
                CharacterComplexion179.Apply(instance.transform,key,null);
                FinishImportedCloth(instance.transform,key);
                var prefab=PrefabUtility.SaveAsPrefabAsset(instance,Root+"/"+key+".prefab");
                if(prefab==null)throw new InvalidOperationException("Unable to save "+key);

                string path=Root+"/"+key+".asset";
                var asset=AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(path);
                if(asset==null)
                {
                    asset=ScriptableObject.CreateInstance<SkinnedUnitAsset>();
                    AssetDatabase.CreateAsset(asset,path);
                }
                EditorUtility.CopySerialized(source,asset);
                asset.name=key;
                asset.prefab=prefab;
                if(!asset.IsUsable(out string reason))throw new InvalidOperationException(key+": "+reason);
                EditorUtility.SetDirty(asset);
                return asset;
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        static void ApplyHeadwear(Transform root,string key,HeadwearStyle style,Color? color,Color? skinTint,
            SkinnedMeshRenderer garment=null,GarmentCut cut=GarmentCut.Source)
        {
            if(style==HeadwearStyle.Source)return;
            var skins=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var face=skins.Single(renderer=>renderer.name.StartsWith("Head_",StringComparison.Ordinal));
            var head=face.bones.First(bone=>bone!=null&&bone.name=="head");
            if(skinTint.HasValue)
            {
                foreach(var skin in skins.Where(renderer=>renderer==face||renderer.name.StartsWith("Hands_",StringComparison.Ordinal)))
                    skin.sharedMaterials=skin.sharedMaterials.Select((material,slot)=>TintMaterial(material,
                        Root+"/"+key+"-"+skin.name+"-"+slot+".mat",skinTint.Value)).ToArray();
            }

            // The source clothes include headwear in their atlas. Remove only
            // triangles fully weighted to the head, preserving the original UVs,
            // rest pose and skin weights for the remaining clothing.
            foreach(var skin in skins)
            {
                if(skin==face||skin.name.StartsWith("Eyeball",StringComparison.Ordinal)||skin.name.StartsWith("Hands_",StringComparison.Ordinal))continue;
                int headIndex=Array.IndexOf(skin.bones,head);
                if(headIndex<0)continue;
                var source=skin.sharedMesh;
                var appliedCut=skin==garment?cut:GarmentCut.Source;
                if(hatlessMeshes.TryGetValue((source,appliedCut),out var shared))
                {
                    if(shared==null)UnityEngine.Object.DestroyImmediate(skin.gameObject);
                    else skin.sharedMesh=shared;
                    continue;
                }
                var weights=source.boneWeights;
                if(weights.Length!=source.vertexCount)continue;
                var headVertices=weights.Select(weight=>
                    (weight.boneIndex0==headIndex?weight.weight0:0)+(weight.boneIndex1==headIndex?weight.weight1:0)+
                    (weight.boneIndex2==headIndex?weight.weight2:0)+(weight.boneIndex3==headIndex?weight.weight3:0)>.75f).ToArray();
                var mesh=UnityEngine.Object.Instantiate(source);
                bool edited=false,remaining=false;
                for(int slot=0;slot<source.subMeshCount;slot++)
                {
                    var triangles=source.GetTriangles(slot);
                    var kept=new List<int>(triangles.Length);
                    for(int i=0;i<triangles.Length;i+=3)
                    {
                        int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                        if(headVertices[a]&&headVertices[b]&&headVertices[c]){edited=true;continue;}
                        kept.Add(a);
                        kept.Add(b);
                        kept.Add(c);
                    }
                    remaining|=kept.Count>0;
                    mesh.SetTriangles(kept,slot,false);
                }
                bool tailored=appliedCut!=GarmentCut.Source;
                if((!edited&&!tailored)||!remaining)
                {
                    UnityEngine.Object.DestroyImmediate(mesh);
                    if(edited)UnityEngine.Object.DestroyImmediate(skin.gameObject);
                    hatlessMeshes[(source,appliedCut)]=edited?null:source;
                    continue;
                }
                if(tailored)TailorWorkerClothing(mesh,root.worldToLocalMatrix*skin.transform.localToWorldMatrix,appliedCut);
                mesh.RecalculateBounds();
                string meshKey=key+"-"+skin.name;
                if(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long fileId))
                    meshKey=guid+"-"+fileId;
                skin.sharedMesh=SaveMesh(mesh,Root+"/cloth-"+meshKey+"-"+appliedCut+".asset");
                hatlessMeshes[(source,appliedCut)]=skin.sharedMesh;
            }

            var points=face.sharedMesh.vertices.Select(vertex=>root.InverseTransformPoint(face.transform.TransformPoint(vertex))).ToArray();
            var bounds=new Bounds(points[0],Vector3.zero);
            foreach(var point in points)bounds.Encapsulate(point);
            Vector3 brim=new Vector3(bounds.center.x,bounds.max.y-bounds.size.y*.23f,bounds.center.z-.01f);
            var hat=new GameObject(style.ToString());
            hat.transform.SetParent(root,false);
            hat.transform.localPosition=brim;
            hat.transform.SetParent(head,true);
            var meshPath=Root+"/"+key+"-headwear.asset";
            hat.AddComponent<MeshFilter>().sharedMesh=SaveMesh(BuildHeadwear(style,bounds.extents),meshPath);
            var materialPath=Root+"/"+key+"-headwear.mat";
            var felt=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(felt==null)
            {
                felt=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(felt,materialPath);
            }
            FabricMaterial(felt,color??Color.gray,false);
            hat.AddComponent<MeshRenderer>().sharedMaterial=felt;
            if(style==HeadwearStyle.BraidedHeadband)AddBraids(hat.transform,bounds.extents,key);
            if(style is HeadwearStyle.Kabuto or HeadwearStyle.BannerHelmet)
                AddHelmetCrest(hat.transform,style,bounds.extents);
        }


        static void AddBraids(Transform parent,Vector3 skull,string key)
        {
            string materialPath=Root+"/plains-braids.mat";
            var hair=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(hair==null)
            {
                hair=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.088f,.063f,.047f)};
                hair.SetFloat("_Smoothness",.23f);
                AssetDatabase.CreateAsset(hair,materialPath);
            }
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            const int sides=12, segments=18;
            foreach(float side in new[]{-1f,1f})
            {
                int start=vertices.Count;
                for(int ring=0;ring<=segments;ring++)
                {
                    float t=ring/(float)segments;
                    var center=new Vector3(side*skull.x*(.82f+.52f*Mathf.Sin(t*Mathf.PI*.72f)),
                        .029f-.34f*t,-skull.z*(.37f+.45f*t)+.05f*t*t);
                    float width=.030f*(1-.79f*t*t);
                    for(int i=0;i<sides;i++)
                    {
                        float a=2*Mathf.PI*i/sides;
                        float ridge=width*(.90f+.10f*Mathf.Cos(a*3-t*31f));
                        vertices.Add(center+new Vector3(Mathf.Cos(a)*ridge,0,Mathf.Sin(a)*ridge));
                        if(ring==0)continue;
                        int next=start+(ring-1)*sides+(i+1)%sides;
                        int upper=start+(ring-1)*sides+i;
                        triangles.AddRange(new[]{upper,next,upper+sides,next,next+sides,upper+sides});
                    }
                }
            }
            var mesh=new Mesh{name="Plains braided hair",vertices=vertices.ToArray(),triangles=triangles.ToArray()};
            mesh.RecalculateNormals();
            var braids=new GameObject("Braided hair");
            braids.transform.SetParent(parent,false);
            braids.AddComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,Root+"/"+key+"-braids.asset");
            braids.AddComponent<MeshRenderer>().sharedMaterial=hair;
        }

        internal static Mesh SaveMesh(Mesh mesh,string path)
        {
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            // A serialized copy can retain the previous vertex stream while
            // updating just the indices on a reimport. Refill the native mesh
            // in place to retain the prefab reference and its asset GUID.
            existing.Clear(false);
            existing.name=mesh.name;
            existing.indexFormat=mesh.indexFormat;
            existing.vertices=mesh.vertices;
            if(mesh.normals.Length>0)existing.normals=mesh.normals;
            if(mesh.tangents.Length>0)existing.tangents=mesh.tangents;
            if(mesh.colors32.Length>0)existing.colors32=mesh.colors32;
            for(int channel=0;channel<8;channel++)
            {
                var attribute=UnityEngine.Rendering.VertexAttribute.TexCoord0+channel;
                if(!mesh.HasVertexAttribute(attribute))continue;
                if(mesh.GetVertexAttributeDimension(attribute)==2)
                {
                    var coordinates=new List<Vector2>();
                    mesh.GetUVs(channel,coordinates);
                    existing.SetUVs(channel,coordinates);
                }
                else
                {
                    var coordinates=new List<Vector4>();
                    mesh.GetUVs(channel,coordinates);
                    existing.SetUVs(channel,coordinates);
                }
            }
            existing.bindposes=mesh.bindposes;
            if(mesh.boneWeights.Length>0)existing.boneWeights=mesh.boneWeights;
            existing.subMeshCount=mesh.subMeshCount;
            for(int slot=0;slot<mesh.subMeshCount;slot++)
                existing.SetIndices(mesh.GetIndices(slot),mesh.GetTopology(slot),slot,false);
            existing.bounds=mesh.bounds;
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }

        static void TailorWorkerClothing(Mesh mesh,Matrix4x4 toRoot,GarmentCut cut)
        {
            var vertices=mesh.vertices;
            var fromRoot=toRoot.inverse;
            for(int i=0;i<vertices.Length;i++)
            {
                Vector3 point=toRoot.MultiplyPoint3x4(vertices[i]);
                float hem=Mathf.Max(0,1-Mathf.Abs(point.y-.84f)/.22f);
                float waist=Mathf.Max(0,1-Mathf.Abs(point.y-1.03f)/.23f);
                if(Mathf.Abs(point.x)>.34f)continue;
                switch(cut)
                {
                    case GarmentCut.LongTunic: point.y-=hem*.16f; break;
                    case GarmentCut.Apron: point.y-=point.z>.08f?hem*.20f:hem*.04f;point.x*=1-waist*.11f;break;
                    case GarmentCut.NarrowWaist: point.x*=1-waist*.14f;point.y+=hem*.04f;break;
                    case GarmentCut.FieldRobe: point.y-=hem*.18f;point.x*=1+hem*.21f;point.z*=1+hem*.14f;break;
                    case GarmentCut.ShortTunic: point.y+=hem*.12f;point.x*=1-waist*.12f;break;
                }
                vertices[i]=fromRoot.MultiplyPoint3x4(point);
            }
            mesh.vertices=vertices;
        }

        static Mesh BuildHeadwear(HeadwearStyle style,Vector3 skull)
        {
            // Rings in metres above the brim, with width relative to the face.
            var profile=style switch
            {
                HeadwearStyle.SunHat=>new[]{(-.009f,.94f),(-.012f,1.97f),(.008f,1.99f),(.022f,1.02f),(.081f,.91f),(.095f,.70f),(.101f,0f)},
                HeadwearStyle.StrawCone=>new[]{(-.018f,.95f),(-.022f,1.93f),(-.003f,1.98f),(.050f,1.45f),(.115f,.68f),(.17f,0f)},
                HeadwearStyle.WovenBrim=>new[]{(-.012f,.95f),(-.030f,1.76f),(-.011f,1.78f),(.037f,1.38f),(.082f,.75f),(.102f,0f)},
                HeadwearStyle.ClothWrap=>new[]{(-.017f,.91f),(-.005f,1.14f),(.020f,1.16f),(.032f,1.09f),(.055f,1.15f),(.073f,1.05f),(.103f,.84f),(.122f,0f)},
                HeadwearStyle.TallWrap=>new[]{(-.018f,.92f),(-.01f,1.12f),(.038f,1.17f),(.049f,1.09f),(.067f,1.13f),(.083f,.98f),(.162f,.86f),(.20f,.73f),(.212f,.60f),(.215f,0f)},
                HeadwearStyle.Headband or HeadwearStyle.BraidedHeadband=>new[]{(-.055f,.95f),(-.050f,1.06f),(-.018f,1.06f),(-.013f,.95f)},
                HeadwearStyle.WovenCone=>new[]{(-.018f,.95f),(-.023f,1.61f),(-.003f,1.66f),(.039f,1.35f),(.099f,.84f),(.156f,.36f),(.183f,0f)},
                HeadwearStyle.QuiltedCap=>new[]{(-.029f,.93f),(-.024f,1.11f),(.005f,1.13f),(.024f,1.06f),(.042f,1.09f),(.074f,1.03f),(.119f,.88f),(.145f,.61f),(.151f,0f)},
                HeadwearStyle.Crown=>new[]{(-.018f,1.03f),(-.015f,1.16f),(.008f,1.22f),(.053f,1.16f),(.081f,1.24f),(.095f,1.15f),(.092f,1.04f)},
                HeadwearStyle.FurCap=>new[]{(-.015f,.94f),(-.013f,1.19f),(.031f,1.21f),(.043f,1.06f),(.114f,1.01f),(.148f,.72f),(.156f,0f)},
                HeadwearStyle.Biretta=>new[]{(-.005f,.94f),(.010f,1.08f),(.080f,1.08f),(.094f,.88f),(.10f,.14f),(.135f,.13f),(.142f,0f)},
                HeadwearStyle.RidingHat=>new[]{(-.015f,.94f),(-.009f,1.64f),(.011f,1.66f),(.024f,.99f),(.151f,.83f),(.168f,.70f),(.172f,0f)},
                HeadwearStyle.Explorer=>new[]{(-.013f,.94f),(-.018f,1.86f),(.007f,1.90f),(.025f,1.02f),(.091f,.86f),(.105f,.65f),(.115f,0f)},
                HeadwearStyle.RifleCap=>new[]{(-.015f,.94f),(-.012f,1.36f),(.011f,1.38f),(.026f,.96f),(.109f,.94f),(.12f,.79f),(.126f,0f)},
                HeadwearStyle.Morion=>new[]{(-.025f,.98f),(-.036f,1.60f),(-.014f,1.65f),(.011f,1.01f),(.095f,1.01f),(.142f,.75f),(.158f,.35f),(.162f,0f)},
                HeadwearStyle.CavalryHelmet=>new[]{(-.045f,.91f),(-.036f,1.13f),(-.006f,1.12f),(.034f,.96f),(.112f,.92f),(.143f,.71f),(.158f,.38f),(.161f,0f)},
                HeadwearStyle.Czapka=>new[]{(-.023f,.92f),(-.018f,1.1f),(.034f,1.04f),(.099f,.85f),(.162f,1.02f),(.182f,1.03f),(.185f,0f)},
                HeadwearStyle.CockedHat=>new[]{(-.021f,.93f),(-.019f,1.78f),(.004f,1.85f),(.022f,1.07f),(.092f,.91f),(.115f,.72f),(.12f,0f)},
                HeadwearStyle.GrenadierCap=>new[]{(-.015f,.92f),(.012f,1.09f),(.075f,1.01f),(.152f,.92f),(.225f,.71f),(.257f,.48f),(.261f,0f)},
                HeadwearStyle.Bonnet=>new[]{(-.018f,.95f),(-.006f,1.02f),(.018f,1.14f),(.044f,1.37f),(.070f,1.36f),(.092f,1.09f),(.097f,0f)},
                HeadwearStyle.SlashedBeret=>new[]{(-.014f,.92f),(-.002f,1.02f),(.025f,1.52f),(.061f,1.63f),(.096f,1.49f),(.134f,.90f),(.14f,0f)},
                HeadwearStyle.Shako=>new[]{(-.030f,.91f),(-.019f,1.22f),(.002f,1.19f),(.02f,1.01f),(.176f,1.07f),(.193f,.93f),(.196f,0f)},
                HeadwearStyle.Jingasa=>new[]{(-.023f,.94f),(-.036f,1.79f),(-.018f,1.82f),(.020f,1.43f),(.086f,.87f),(.106f,.41f),(.112f,0f)},
                HeadwearStyle.Kabuto=>new[]{(-.078f,1.03f),(-.058f,1.40f),(-.040f,1.39f),(-.027f,1.20f),(-.01f,1.29f),(.005f,1.28f),(.028f,1.04f),(.077f,.97f),(.132f,.77f),(.165f,.44f),(.181f,0f)},
                HeadwearStyle.BannerHelmet=>new[]{(-.042f,.92f),(-.028f,1.19f),(-.011f,1.14f),(.015f,1.04f),(.081f,.94f),(.144f,.74f),(.206f,.34f),(.216f,0f)},
                HeadwearStyle.BannerCap=>new[]{(-.028f,.92f),(-.019f,1.26f),(.009f,1.28f),(.025f,1.13f),(.07f,1.02f),(.126f,.57f),(.141f,0f)},
                HeadwearStyle.FoldedTurban=>new[]{(-.029f,.90f),(-.012f,1.22f),(.02f,1.29f),(.034f,1.18f),(.057f,1.25f),(.083f,1.15f),(.108f,1.17f),(.135f,.94f),(.166f,.66f),(.176f,0f)},
                HeadwearStyle.PatrolCap=>new[]{(-.03f,.92f),(-.018f,1.10f),(.008f,1.1f),(.02f,1.04f),(.056f,1.15f),(.089f,1.07f),(.094f,0f)},
                _=>new[]{(-.019f,.92f),(-.009f,1.04f),(.038f,1.18f),(.067f,1.15f),(.081f,.94f),(.093f,0f)}
            };
            const int sides=36;
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var faces=new List<int>();
            var seams=new List<(int,int)>();
            bool wrapped=style is HeadwearStyle.TallWrap or HeadwearStyle.FoldedTurban or HeadwearStyle.ClothWrap;
            bool brimmed=style is HeadwearStyle.CockedHat or HeadwearStyle.Explorer or HeadwearStyle.RidingHat
                or HeadwearStyle.RifleCap or HeadwearStyle.WovenBrim or HeadwearStyle.SunHat or HeadwearStyle.Jingasa
                or HeadwearStyle.Morion or HeadwearStyle.StrawCone or HeadwearStyle.WovenCone;
            bool metal=style is HeadwearStyle.Morion or HeadwearStyle.CavalryHelmet or HeadwearStyle.BannerHelmet
                or HeadwearStyle.Kabuto or HeadwearStyle.Jingasa;
            bool band=style is HeadwearStyle.Headband or HeadwearStyle.BraidedHeadband;
            Vector3 Crown(float angle,int row)
            {
                var (height,radius)=profile[row];
                bool squared=style==HeadwearStyle.Biretta||style==HeadwearStyle.Czapka&&row>=4;
                float squaring=squared?1/Mathf.Max(Mathf.Abs(Mathf.Cos(angle)),Mathf.Abs(Mathf.Sin(angle))):1;
                float wave=style switch
                {
                    HeadwearStyle.Explorer=>.037f*Mathf.Cos(angle*3)*Mathf.Max(0,radius-1),
                    HeadwearStyle.CockedHat=>.131f*(.5f-.5f*Mathf.Cos(angle*3))*Mathf.Max(0,radius-1),
                    HeadwearStyle.Morion=>.115f*Mathf.Pow(Mathf.Cos(angle),4)*Mathf.Max(0,radius-1),
                    HeadwearStyle.SlashedBeret=>.012f*Mathf.Sin(angle*6)*radius,
                    HeadwearStyle.Kabuto when row<6=>.055f*Mathf.Max(0,Mathf.Cos(angle)),
                    HeadwearStyle.Crown when row>=4=>.095f*Mathf.Pow(.5f+.5f*Mathf.Cos(angle*6),4),
                    HeadwearStyle.PatrolCap when row<3=>-.03f*Mathf.Max(0,Mathf.Cos(angle)),
                    _=>0
                };
                if(wrapped)wave+=.017f*Mathf.Sin(angle+row*.38f)*radius;
                if(style==HeadwearStyle.WorkCap)wave+=.017f*Mathf.Cos(angle+.5f)*radius;
                float depth=skull.z*(brimmed?.88f:.965f);
                float offset=style==HeadwearStyle.TallWrap?-.034f*Mathf.Clamp01(height/.195f):0;
                return new Vector3(Mathf.Sin(angle)*skull.x*radius*squaring,height+wave,
                    Mathf.Cos(angle)*depth*radius*squaring+offset);
            }

            // A split UV seam prevents interpolation across atlas swatches.
            // Merge its two normals after the final pose has been formed.
            void Strip(ClothPatch fabric,int rows,Func<float,int,Vector3> sample,int count=sides,
                float from=0,float to=2*Mathf.PI)
            {
                int start=vertices.Count;
                for(int row=0;row<rows;row++)
                {
                    for(int col=0;col<=count;col++)
                    {
                        float u=col/(float)count;
                        vertices.Add(sample(Mathf.Lerp(from,to,u),row));
                        uv.Add(MilitaryGarment.TextureUV(fabric,u,row/(float)(rows-1)));
                        if(row==0||col==0)continue;
                        int b=vertices.Count-1,a=b-count-1;
                        faces.AddRange(new[]{a-1,a,b-1,a,b,b-1});
                    }
                    if(count==sides)seams.Add((start+row*(count+1),vertices.Count-1));
                }
            }

            var cloth=style==HeadwearStyle.CavalryHelmet?ClothPatch.Steel:ClothPatch.Felt;
            Strip(cloth,profile.Length,Crown);
            if(brimmed||metal||band||wrapped||style is HeadwearStyle.Shako or HeadwearStyle.Czapka)
            {
                var binding=wrapped?ClothPatch.Madder:metal||band?ClothPatch.Braid:ClothPatch.Piping;
                Strip(binding,3,(angle,row)=>{
                    var point=Vector3.Lerp(Crown(angle,1),Crown(angle,2),.13f+row*.35f);
                    return point+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(row==1?.0038f:.002f);
                });
            }
            if(!band&&style!=HeadwearStyle.Crown)
            {
                int ring=brimmed?3:wrapped?2:1;
                var ribbon=wrapped||style==HeadwearStyle.Kabuto?ClothPatch.Braid:ClothPatch.Leather;
                Strip(ribbon,3,(angle,row)=>{
                    var point=Vector3.Lerp(Crown(angle,ring),Crown(angle,ring+1),.06f+row*.23f);
                    return point+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(row==1?.0049f:.003f);
                });
            }
            if(wrapped)
            {
                Strip(ClothPatch.Braid,profile.Length-1,(angle,row)=>{
                    var point=Crown(angle,row+1);
                    return point+Vector3.forward*.004f;
                },6,-.109f,.109f);
            }
            if(style is HeadwearStyle.CavalryHelmet or HeadwearStyle.Morion)
            {
                // A curved ridge from brow to nape, tapered at both ends.
                Strip(ClothPatch.Braid,5,(angle,row)=>{
                    float depth=(row-2)*.012f;
                    float rise=.15f+.048f*Mathf.Sin(row*Mathf.PI/4);
                    return new Vector3(depth,Mathf.Cos(angle)*rise+.02f,Mathf.Sin(angle)*.139f);
                },20,-1.43f,1.37f);
            }
            if(!wrapped)
            {
                // A shallow fringe around the temples follows the skull without
                // covering the original face or interfering with eye alignment.
                Strip(ClothPatch.Hair,7,(angle,row)=>{
                    float t=row/6f;
                    float nape=Mathf.Clamp01(.45f-.72f*Mathf.Cos(angle));
                    float curl=Mathf.Cos(19*angle+t*.95f);
                    float radius=(1+.026f*curl)*Mathf.Lerp(.77f,1.025f,Mathf.Sin(.17f+2.78f*t));
                    float h=Mathf.Lerp(-(.056f+.118f*nape)+.011f*curl,.072f,t);
                    return new Vector3(Mathf.Sin(angle)*skull.x*radius,h,
                        Mathf.Cos(angle)*skull.z*radius-.009f-.027f*nape*(1-t));
                },34,1.08f,Mathf.PI*2-1.08f);
            }
            var mesh=new Mesh{name=style+" headwear",vertices=vertices.ToArray(),uv=uv.ToArray(),triangles=faces.ToArray()};
            mesh.RecalculateNormals();
            var normals=mesh.normals;
            foreach(var (a,b) in seams)normals[a]=normals[b]=(normals[a]+normals[b]).normalized;
            mesh.normals=normals;
            mesh.RecalculateTangents();
            return mesh;
        }

        static void AddHelmetCrest(Transform hat,HeadwearStyle style,Vector3 skull)
        {
            string name=style==HeadwearStyle.Kabuto?"Kabuto gilt crest":"Banner helmet finial";
            var ornament=new GameObject(name);
            ornament.transform.SetParent(hat,false);
            ornament.transform.localPosition=new Vector3(0,style==HeadwearStyle.Kabuto?.086f:.19f,style==HeadwearStyle.Kabuto?skull.z*.99f:0);
            string stem=Root+"/"+style+"-crest";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(stem+".asset");
            if(mesh==null)
            {
                Vector3[] front=style==HeadwearStyle.Kabuto
                    ? new[]{new Vector3(-.131f,.17f,-.017f),new Vector3(-.079f,.08f,0),new Vector3(0,.036f,.005f),new Vector3(.079f,.08f,0),
                        new Vector3(.131f,.17f,-.017f),new Vector3(.105f,.031f,.006f),new Vector3(0,-.015f,.008f),new Vector3(-.105f,.031f,.006f)}
                    : new[]{new Vector3(-.042f,-.011f,0),new Vector3(-.027f,.074f,0),new Vector3(0,.167f,-.011f),
                        new Vector3(.024f,.07f,0),new Vector3(.042f,-.011f,0)};
                int[] triangles=style==HeadwearStyle.Kabuto
                    ? new[]{0,7,1,1,7,6,1,6,2,2,6,5,2,5,3,3,5,4}
                    : new[]{0,4,1,1,4,3,1,3,2};
                mesh=new Mesh{name=name,vertices=front,triangles=triangles};
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh,stem+".asset");
            }
            var material=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");
            if(material==null)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color=style==HeadwearStyle.Kabuto?new Color(.72f,.48f,.19f):new Color(.61f,.195f,.115f)
                };
                material.SetFloat("_Cull",0);
                material.SetFloat("_Smoothness",.25f);
                AssetDatabase.CreateAsset(material,stem+".mat");
            }
            ornament.AddComponent<MeshFilter>().sharedMesh=mesh;
            ornament.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
