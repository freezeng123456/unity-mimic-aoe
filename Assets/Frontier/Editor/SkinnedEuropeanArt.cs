using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static partial class SkinnedTroopBodyImport
    {
        static void PrepareEuropeanTroops(SkinnedUnitCatalog sources,SkinnedUnitAsset settler,
            SkinnedUnitAsset merchant,SkinnedUnitAsset wrapped,List<SkinnedTroopBodies.Entry> bodies)
        {
            const string britishCloth="BritishCloth161",dutchCloth="DutchCloth160",wrappedCloth="OttomanCloth156";
            Color felt=new Color(.125f,.105f,.09f);
            Color navy=new Color(.14f,.17f,.22f);
            Color steel=new Color(.52f,.54f,.55f);
            Color brown=new Color(.29f,.235f,.155f);
            var french=sources.Resolve("musketeer","france",2);
            if(french!=null)
            {
                var regiments=new List<SkinnedUnitCatalog.Entry>();
                void Regiment(string civilization,Color cloth,HeadwearStyle cap,Color hat)
                {
                    const string unit="musketeer";
                    var asset=PrepareAnimatedVariant(unit+"-"+civilization,french,"Clothing148",cloth,cap,hat);
                    regiments.Add(new SkinnedUnitCatalog.Entry{unitId=unit,civilization=civilization,minAge=2,asset=asset});
                }
                Regiment("spanish",new Color(.88f,.77f,.59f),HeadwearStyle.CockedHat,brown);
                Regiment("portuguese",new Color(.59f,.67f,.76f),HeadwearStyle.CockedHat,navy);
                Regiment("german",new Color(.41f,.54f,.78f),HeadwearStyle.GrenadierCap,navy);
                Regiment("wayfarer",new Color(.51f,.76f,.75f),HeadwearStyle.RidingHat,navy);
                Regiment("highland",new Color(.60f,.69f,.49f),HeadwearStyle.FurCap,brown);
                WriteAnimatedCatalog("SkinnedRegiments",regiments);
                Debug.Log("FRONTIER_SKINNED_REGIMENTS "+string.Join(", ",regiments.Select(row=>row.civilization)));
            }
            string coatCloth=french!=null?"Clothing148":dutchCloth;
            var coat=french??merchant;

            void Troop(string unit,SkinnedUnitAsset source,string cloth,Color tint,HeadwearStyle cap,Color hat,
                float scale=1,GarmentCut cut=GarmentCut.Source,string variant=null)
                =>bodies.Add(PrepareBody(unit,source,cloth,tint,scale,capColor:hat,headwear:cap,variant:variant,cut:cut));

            Troop(World.BlackWatchHighlander,settler,britishCloth,new Color(.77f,.47f,.38f),HeadwearStyle.Bonnet,navy,cut:GarmentCut.ShortTunic);
            Troop("cuirassier",settler,britishCloth,new Color(.42f,.59f,.82f),HeadwearStyle.CavalryHelmet,steel,1.035f);
            Troop("carabineer",merchant,dutchCloth,new Color(.89f,.76f,.56f),HeadwearStyle.SunHat,brown,.99f);
            Troop("rodelero",merchant,dutchCloth,new Color(.85f,.47f,.36f),HeadwearStyle.Morion,steel);
            Troop("lancer",settler,britishCloth,new Color(.78f,.51f,.39f),HeadwearStyle.RidingHat,felt,1.015f);
            Troop("doppelsoldner",wrapped,wrappedCloth,new Color(.93f,.56f,.39f),HeadwearStyle.SlashedBeret,new Color(.35f,.115f,.085f),1.055f);
            Troop("uhlan",settler,britishCloth,new Color(.46f,.57f,.79f),HeadwearStyle.Czapka,navy);
            Troop("cassador",coat,coatCloth,new Color(.56f,.58f,.42f),HeadwearStyle.Shako,navy,.97f);
            Troop(World.BrazilVolunteer,settler,britishCloth,new Color(.65f,.72f,.52f),HeadwearStyle.SunHat,brown);
            Troop("carolean",coat,coatCloth,new Color(.40f,.57f,.86f),HeadwearStyle.CockedHat,navy);
            Troop("carolean",coat,coatCloth,new Color(.31f,.48f,.79f),HeadwearStyle.GrenadierCap,new Color(.14f,.18f,.27f),variant:"guard");
            Troop("revolutionary",settler,britishCloth,new Color(.69f,.67f,.54f),HeadwearStyle.Explorer,felt);
            Troop("russian_musketeer",coat,coatCloth,new Color(.55f,.68f,.47f),HeadwearStyle.CockedHat,felt,1.015f);
            Troop("strelet",wrapped,wrappedCloth,new Color(.91f,.48f,.40f),HeadwearStyle.FurCap,brown,.96f,GarmentCut.LongTunic);
            Troop("cossack",wrapped,wrappedCloth,new Color(.63f,.74f,.83f),HeadwearStyle.FurCap,brown,.98f);
            Troop("oprichnik",wrapped,wrappedCloth,new Color(.41f,.41f,.46f),HeadwearStyle.TallWrap,felt);
        }

        static void AddHighlandKilt(Transform model)
        {
            // The folds open around the moving leg while the waistband follows the pelvis.
            var joints=model.GetComponentsInChildren<Transform>(true);
            string[] names={"pelvis","thigh_l","thigh_r"};
            var bones=names.Select(name=>joints.First(joint=>joint.name==name)).ToArray();
            const int sides=48;
            var vertices=new List<Vector3>();
            var faces=new List<int>();
            var weights=new List<BoneWeight>();
            var uv=new List<Vector2>();
            for(int row=0;row<5;row++)
            {
                float length=row/4f;
                for(int side=0;side<=sides;side++)
                {
                    float fraction=side/(float)sides;
                    float angle=fraction*Mathf.PI*2;
                    float fold=.018f*length*Mathf.Cos(angle*16);
                    float x=Mathf.Sin(angle)*(.228f+.054f*length+fold);
                    float z=Mathf.Cos(angle)*(.159f+.053f*length+fold)+.008f;
                    vertices.Add(new Vector3(x,.892f-length*.411f,z));
                    uv.Add(new Vector2(fraction*4,length*1.25f));
                    float thigh=.69f*length;
                    float left=Mathf.SmoothStep(0,1,.5f+x/.18f);
                    weights.Add(new BoneWeight{boneIndex0=0,weight0=1-thigh,
                        boneIndex1=1,weight1=thigh*left,boneIndex2=2,weight2=thigh*(1-left)});
                    if(row==0||side==sides)continue;
                    int a=(row-1)*(sides+1)+side;
                    int b=a+sides+1;
                    faces.AddRange(new[]{a,b,a+1,a+1,b,b+1});
                }
            }
            var mesh=new Mesh{name="Pleated Highland kilt",vertices=vertices.ToArray(),uv=uv.ToArray(),triangles=faces.ToArray()};
            mesh.bindposes=bones.Select(bone=>bone.worldToLocalMatrix*model.localToWorldMatrix).ToArray();
            mesh.boneWeights=weights.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var kilt=new GameObject("Black Watch pleated tartan");
            kilt.transform.SetParent(model,false);
            var renderer=kilt.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=SaveMesh(mesh,Root+"/black-watch-kilt.asset");
            renderer.bones=bones;
            renderer.rootBone=bones[0];
            renderer.localBounds=new Bounds(new Vector3(0,.67f,0),new Vector3(1,1.25f,1));
            renderer.sharedMaterial=HighlandTartan();
        }

        static Material HighlandTartan()
        {
            string materialPath=Root+"/black-watch-tartan.mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(existing!=null)return existing;
            const int size=96;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true){name="Green and blue woven sett",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color32[size*size];
            Color green=new Color(.18f,.31f,.25f),blue=new Color(.115f,.18f,.27f),black=new Color(.072f,.10f,.13f);
            Color Thread(int at)=>at is >43 and <52 or >61 and <68?black:at>30?blue:green;
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                Color warp=Thread(x),weft=Thread(y);
                pixels[y*size+x]=Color.Lerp(warp,weft,(x+y)%4<2?.35f:.65f);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            AssetDatabase.CreateAsset(texture,Root+"/black-watch-tartan.asset");
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap",texture);
            material.SetFloat("_Smoothness",.08f);
            material.SetFloat("_Cull",0);
            AssetDatabase.CreateAsset(material,materialPath);
            return material;
        }
    }
}
