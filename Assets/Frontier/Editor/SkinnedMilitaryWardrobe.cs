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
        enum MilitaryCut { Coat, Wrapped, Overlap, Hide, Quilted }
        enum ClothPatch { Wool, Linen, Leather, Brass, Team, Iron, Hide, Quilt }

        static RuleCatalog wardrobeRules;
        static Texture2D wardrobeColor,wardrobeNormal,wardrobeMask,wardrobeMetal;
        const string WardrobeRoot=Root+"/Wardrobe";

        static void PrepareMilitaryTextures()
        {
            wardrobeRules=Catalog.Load();
            Directory.CreateDirectory(WardrobeRoot);
            const int size=512,tile=128;
            var colors=new Color[size*size];
            var normals=new Color[size*size];
            var masks=new Color[size*size];
            var metals=new Color[size*size];
            var palette=new[]{new Color(.85f,.83f,.78f),new Color(.88f,.83f,.71f),
                new Color(.23f,.14f,.083f),new Color(.67f,.43f,.17f),new Color(.65f,.63f,.57f),
                new Color(.32f,.36f,.39f),new Color(.94f,.89f,.78f),new Color(.88f,.85f,.76f)};
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                int index=x+y*size,patch=x/tile+(y/tile)*4;
                int p=Mathf.Min(patch,palette.Length-1);
                float u=(x%tile)/(float)tile,v=(y%tile)/(float)tile;
                float grain=Mathf.PerlinNoise(x*.53f,y*.53f)-.5f;
                float weave=Mathf.Sin(x*Mathf.PI*.5f)*Mathf.Sin(y*Mathf.PI*.5f);
                float diamond=Mathf.Pow(Mathf.Abs(Mathf.Sin((u+v)*Mathf.PI*5)*
                    Mathf.Sin((u-v)*Mathf.PI*5)),.12f);
                float shading=p==(int)ClothPatch.Quilt?.76f+.24f*diamond:1;
                colors[index]=palette[p]*(shading+grain*.065f+weave*.012f);
                colors[index].a=1;
                float relief=p==(int)ClothPatch.Quilt?.12f*Mathf.Sin((u+v)*Mathf.PI*10):weave*.035f;
                normals[index]=new Color(.5f+relief,.5f+grain*.055f,1,1);
                bool dyed=p is (int)ClothPatch.Wool or (int)ClothPatch.Hide or (int)ClothPatch.Quilt;
                masks[index]=new Color(p==(int)ClothPatch.Team?1:0,dyed?1:0,0,1);
                bool metal=p is (int)ClothPatch.Brass or (int)ClothPatch.Iron;
                metals[index]=new Color(metal?.78f:0,0,0,metal?.41f:.12f);
            }
            wardrobeColor=WriteWardrobeTexture("military-fabrics",colors,size,false,false);
            wardrobeNormal=WriteWardrobeTexture("military-weave-normal",normals,size,true,true);
            wardrobeMask=WriteWardrobeTexture("military-dye-mask",masks,size,true,false);
            wardrobeMetal=WriteWardrobeTexture("military-surface",metals,size,true,false);
        }

        static Texture2D WriteWardrobeTexture(string name,Color[] pixels,int size,bool linear,bool normal)
        {
            string path=WardrobeRoot+"/"+name+".png";
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,linear);
            texture.SetPixels(pixels);
            texture.Apply();
            byte[] png=texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            if(!File.Exists(path)||!File.ReadAllBytes(path).SequenceEqual(png))
            {
                File.WriteAllBytes(path,png);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!linear;
            importer.mipmapEnabled=true;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Trilinear;
            importer.anisoLevel=2;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static bool TailorMilitaryBody(Transform root,string key,string id,string sourceCloth,
            SkinnedMeshRenderer clothing,Color dye,string civilization,GarmentCut garmentCut)
        {
            if(sourceCloth is not ("BritishCloth161" or "DutchCloth160" or "OttomanCloth156"))return false;
            if(id is "villager" or "indian_villager" or "yoruk" or "coureur" or "field_engineer"
                or "explorer" or "envoy" or "imam" or "priest" or "abun" or "missionary")return false;
            if(clothing.sharedMesh.subMeshCount!=1)
                throw new InvalidOperationException(id+" requires a single source clothing atlas");
            var definition=wardrobeRules.Entity(id);
            string civ=civilization??definition?.civilization??string.Empty;
            var cut=id switch
            {
                string unit when unit.StartsWith("lakota_",StringComparison.Ordinal)=>MilitaryCut.Hide,
                "native_scout" or "guardian"=>MilitaryCut.Hide,
                World.CavalryArcher=>MilitaryCut.Wrapped,
                "maigadi" or "lifidi_knight"=>MilitaryCut.Quilted,
                _ when civ is "japanese" or "chinese"||id=="deck_japanese"=>MilitaryCut.Overlap,
                _ when civ is "indian" or "ottoman" or "hausa" or "ethiopia" or "russia"
                    ||id is "ally_berber_camel" or "ally_somali_javelineer"=>MilitaryCut.Wrapped,
                _=>MilitaryCut.Coat
            };
            var garment=new MilitaryGarment(root,clothing);
            bool mounted=definition!=null&&(definition.tags&Tags.Cavalry)!=0;
            float hem=cut switch
            {
                MilitaryCut.Hide=>.94f,
                MilitaryCut.Quilted=>.66f,
                _ when garmentCut==GarmentCut.LongTunic=>.70f,
                _=>.82f
            };
            if(mounted)hem=Mathf.Max(hem,.88f);
            if(id==World.BlackWatchHighlander)hem=1.045f;
            garment.Tunic(cut,hem);
            garment.Sleeves(cut);
            garment.Fastenings(cut,hem);
            var mesh=garment.Finish(key,hem);
            clothing.sharedMesh=SaveMesh(mesh,WardrobeRoot+"/"+key+"-garment.asset");
            string path=WardrobeRoot+"/"+key+"-tailored.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(Shader.Find("Frontier/SkinnedTeamLit"));
                AssetDatabase.CreateAsset(material,path);
            }
            material.SetTexture("_BaseMap",wardrobeColor);
            material.SetTexture("_BumpMap",wardrobeNormal);
            material.SetTexture("_TeamMaskMap",wardrobeMask);
            material.SetTexture("_MetallicGlossMap",wardrobeMetal);
            material.SetColor("_BaseColor",Color.white);
            var clothDye=new Color(dye.r*.52f,dye.g*.52f,dye.b*.52f,1);
            material.SetColor("_WardrobeDye",clothDye);
            material.SetFloat("_WardrobeDyeEnabled",1);
            material.SetFloat("_TeamMaskEnabled",2);
            material.SetFloat("_BumpScale",.55f);
            material.SetFloat("_Smoothness",1);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            clothing.sharedMaterials=new[]{clothing.sharedMaterials[0],material};
            clothing.localBounds=clothing.sharedMesh.bounds;
            return true;
        }

        sealed class MilitaryGarment
        {
            readonly Transform root;
            readonly SkinnedMeshRenderer source;
            readonly Dictionary<string,int> bones;
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<BoneWeight> weights=new List<BoneWeight>();
            readonly List<int> faces=new List<int>();

            public MilitaryGarment(Transform root,SkinnedMeshRenderer source)
            {
                this.root=root;
                this.source=source;
                bones=source.bones.Select((bone,index)=>(bone.name,index)).ToDictionary(pair=>pair.name,pair=>pair.index);
            }

            Vector3 Bone(string name)=>root.InverseTransformPoint(source.bones[bones[name]].position);
            BoneWeight Blend(string lower,string upper,float amount)=>new BoneWeight{
                boneIndex0=bones[lower],weight0=1-amount,boneIndex1=bones[upper],weight1=amount};

            BoneWeight BodyWeight(Vector3 point)
            {
                if(point.y<1.10f)
                {
                    string leg=point.x<0?"thigh_l":"thigh_r";
                    return Blend("pelvis",leg,Mathf.Clamp01((1.10f-point.y)/.45f)*.75f);
                }
                if(point.y<1.23f)return Blend("pelvis","spine_01",Mathf.InverseLerp(1.10f,1.23f,point.y));
                if(point.y<1.37f)return Blend("spine_01","spine_02",Mathf.InverseLerp(1.23f,1.37f,point.y));
                return Blend("spine_02","spine_03",Mathf.InverseLerp(1.37f,1.50f,point.y));
            }

            static Vector2 TextureUV(ClothPatch patch,float u,float v)
            {
                const float margin=.035f;
                return new Vector2(((int)patch%4+Mathf.Lerp(margin,1-margin,u))*.25f,
                    ((int)patch/4+Mathf.Lerp(margin,1-margin,v))*.25f);
            }

            void Vertex(Vector3 point,BoneWeight weight,ClothPatch patch,float u,float v)
            {
                vertices.Add(point);
                weights.Add(weight);
                uv.Add(TextureUV(patch,u,v));
            }

            void JoinRings(int start,int row,int columns)
            {
                if(row==0)return;
                for(int i=0;i<columns-1;i++)
                {
                    int a=start+(row-1)*columns+i,b=a+1,c=a+columns,d=c+1;
                    faces.AddRange(new[]{a,b,c,b,d,c});
                }
            }

            public void Tunic(MilitaryCut cut,float hem)
            {
                bool coat=cut==MilitaryCut.Coat;
                float lowerWidth=cut==MilitaryCut.Quilted?.30f:coat?.255f:.265f;
                var rows=new[]{
                    (hem,lowerWidth,.157f),(hem+.025f,lowerWidth,.157f),
                    (.99f,.235f,.145f),(1.10f,.217f,.134f),(1.18f,.205f,.132f),
                    (1.28f,.218f,.139f),(1.39f,.245f,.151f),(1.48f,.248f,.146f),
                    (1.535f,.222f,.123f),(1.575f,.157f,.095f),(1.612f,.074f,.068f)};
                // Short jackets end above the first two ordinary hip rings.
                rows=rows.Where((row,index)=>index<2||row.Item1>hem+.025f).ToArray();
                int start=vertices.Count;
                const int columns=49;
                for(int row=0;row<rows.Length;row++)
                for(int side=0;side<columns;side++)
                {
                    float u=side/(float)(columns-1),angle=u*Mathf.PI*2;
                    var (height,width,depth)=rows[row];
                    float fold=.004f*Mathf.Sin(angle*7+height*5)*Mathf.Clamp01((1.54f-height)*2);
                    float vent=coat&&row<2?.045f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(angle)),16):0;
                    var point=new Vector3(Mathf.Sin(angle)*(width+fold),height+vent,
                        -.036f+Mathf.Cos(angle)*(depth+fold));
                    ClothPatch patch=cut==MilitaryCut.Quilted?ClothPatch.Quilt:cut==MilitaryCut.Hide?ClothPatch.Hide:ClothPatch.Wool;
                    Vertex(point,BodyWeight(point),patch,u,row/(float)(rows.Length-1));
                    if(side==columns-1)JoinRings(start,row,columns);
                }
            }

            public void Sleeves(MilitaryCut cut)
            {
                foreach(string side in new[]{"l","r"})
                {
                    var shoulder=Bone("upperarm_"+side);
                    var elbow=Bone("lowerarm_"+side);
                    var wrist=Bone("hand_"+side);
                    Vector3 axis=(wrist-shoulder).normalized;
                    Vector3 radial=Vector3.Cross(Vector3.forward,axis).normalized;
                    int start=vertices.Count;
                    const int rings=19,columns=25;
                    for(int row=0;row<rings;row++)
                    for(int col=0;col<columns;col++)
                    {
                        float t=row/(float)(rings-1),u=col/(float)(columns-1),angle=u*Mathf.PI*2;
                        var center=t<.5f?Vector3.Lerp(shoulder,elbow,t*2):Vector3.Lerp(elbow,wrist,(t-.5f)*2);
                        float radius=Mathf.Lerp(.101f,.052f,t)+.008f*Mathf.Sin(t*Mathf.PI);
                        if(cut==MilitaryCut.Overlap)radius+=.022f*Mathf.Sin(t*Mathf.PI);
                        radius+=.0025f*Mathf.Sin(t*Mathf.PI*12)*Mathf.Pow(Mathf.Sin(t*Mathf.PI),2);
                        var point=center+(radial*Mathf.Cos(angle)+Vector3.forward*Mathf.Sin(angle))*radius;
                        var weight=Blend("upperarm_"+side,"lowerarm_"+side,Mathf.Clamp01((t-.33f)*3));
                        var patch=row>=rings-3?ClothPatch.Team:cut==MilitaryCut.Hide?ClothPatch.Hide:ClothPatch.Wool;
                        if(cut==MilitaryCut.Quilted&&row<11)patch=ClothPatch.Quilt;
                        Vertex(point,weight,patch,u,t);
                        if(col==columns-1)JoinRings(start,row,columns);
                    }
                }
            }

            void Ribbon(Vector3[] points,float width,ClothPatch patch)
            {
                int start=vertices.Count;
                for(int i=0;i<points.Length;i++)
                {
                    Vector3 tangent=points[Mathf.Min(points.Length-1,i+1)]-points[Mathf.Max(0,i-1)];
                    Vector3 edge=Vector3.Cross(tangent.normalized,Vector3.forward)*width*.5f;
                    Vertex(points[i]-edge,BodyWeight(points[i]),patch,0,i/(float)(points.Length-1));
                    Vertex(points[i]+edge,BodyWeight(points[i]),patch,1,i/(float)(points.Length-1));
                    if(i==0)continue;
                    int a=start+(i-1)*2;
                    faces.AddRange(new[]{a,a+1,a+2,a+1,a+3,a+2});
                }
            }

            void Belt(float y,float height,ClothPatch patch)
            {
                int start=vertices.Count;
                const int columns=49;
                for(int row=0;row<3;row++)
                for(int col=0;col<columns;col++)
                {
                    float u=col/(float)(columns-1),v=row*.5f,angle=u*Mathf.PI*2;
                    var point=new Vector3(Mathf.Sin(angle)*.228f,y+v*height,-.036f+Mathf.Cos(angle)*.145f);
                    Vertex(point,BodyWeight(point),patch,u,v);
                    if(col==columns-1)JoinRings(start,row,columns);
                }
            }

            void Button(Vector3 center)
            {
                int start=vertices.Count;
                Vertex(center+Vector3.forward*.006f,BodyWeight(center),ClothPatch.Brass,.5f,.5f);
                const int sides=12;
                for(int i=0;i<=sides;i++)
                {
                    float a=i*Mathf.PI*2/sides;
                    var point=center+new Vector3(Mathf.Sin(a)*.009f,Mathf.Cos(a)*.009f,0);
                    Vertex(point,BodyWeight(point),ClothPatch.Brass,(Mathf.Sin(a)+1)*.5f,(Mathf.Cos(a)+1)*.5f);
                    if(i>0)faces.AddRange(new[]{start,start+i,start+i+1});
                }
            }

            public void Fastenings(MilitaryCut cut,float hem)
            {
                if(cut==MilitaryCut.Coat)
                {
                    foreach(float side in new[]{-1f,1f})
                    {
                        Ribbon(new[]{new Vector3(side*.067f,1.603f,.034f),new Vector3(side*.136f,1.50f,.120f),
                            new Vector3(side*.084f,1.35f,.125f),new Vector3(side*.041f,1.20f,.108f)},.064f,ClothPatch.Linen);
                        for(int i=0;i<5;i++)Button(new Vector3(side*.065f,1.19f+i*.062f,.123f));
                    }
                    Belt(1.09f,.052f,ClothPatch.Leather);
                }
                else if(cut==MilitaryCut.Hide)
                {
                    Ribbon(new[]{new Vector3(-.06f,1.59f,.036f),new Vector3(0,1.46f,.124f),
                        new Vector3(.06f,1.59f,.036f)},.018f,ClothPatch.Leather);
                    for(int i=-9;i<=9;i++)
                    {
                        float x=i*.023f,z=-.036f+.16f*Mathf.Sqrt(Mathf.Max(0,1-x*x/(.27f*.27f)));
                        Ribbon(new[]{new Vector3(x,hem+.018f,z),new Vector3(x+.003f,hem-.09f-Mathf.Abs(i%3)*.009f,z+.008f)},.010f,ClothPatch.Hide);
                    }
                    Belt(1.085f,.048f,ClothPatch.Team);
                }
                else
                {
                    bool overlap=cut==MilitaryCut.Overlap;
                    Ribbon(new[]{new Vector3(-.065f,1.603f,.043f),new Vector3(.13f,1.45f,.123f),
                        new Vector3(.11f,1.29f,.119f),new Vector3(.055f,1.12f,.110f),
                        new Vector3(.063f,hem+.025f,.135f)},overlap?.032f:.022f,
                        overlap?ClothPatch.Linen:ClothPatch.Brass);
                    Ribbon(new[]{new Vector3(.066f,1.60f,.041f),new Vector3(-.078f,1.475f,.122f)},.025f,ClothPatch.Linen);
                    Belt(1.09f,overlap?.083f:.068f,ClothPatch.Team);
                    if(cut==MilitaryCut.Quilted)
                        for(int i=0;i<4;i++)Button(new Vector3(.018f,1.24f+i*.066f,.125f));
                }
            }

            public Mesh Finish(string key,float hem)
            {
                var input=source.sharedMesh;
                var toRoot=root.worldToLocalMatrix*source.transform.localToWorldMatrix;
                var fromRoot=toRoot.inverse;
                var oldVertices=input.vertices;
                var oldUV=input.uv;
                var oldWeights=input.boneWeights;
                var lowerFaces=new List<int>();
                var lowerVertices=new List<Vector3>();
                var lowerUV=new List<Vector2>();
                var lowerWeights=new List<BoneWeight>();
                var remap=new Dictionary<int,int>();
                var indices=input.triangles;
                for(int i=0;i<indices.Length;i+=3)
                {
                    bool keep=true;
                    for(int j=0;j<3;j++)
                    {
                        var point=toRoot.MultiplyPoint3x4(oldVertices[indices[i+j]]);
                        keep&=point.y<=Mathf.Min(1.04f,hem+.12f)&&
                            (point.y<.72f||Mathf.Abs(point.z+.036f)<.155f);
                    }
                    if(!keep)continue;
                    for(int j=0;j<3;j++)
                    {
                        int old=indices[i+j];
                        if(!remap.TryGetValue(old,out int mapped))
                        {
                            mapped=lowerVertices.Count;
                            remap.Add(old,mapped);
                            lowerVertices.Add(oldVertices[old]);
                            lowerUV.Add(oldUV[old]);
                            lowerWeights.Add(oldWeights[old]);
                        }
                        lowerFaces.Add(mapped);
                    }
                }
                int offset=lowerVertices.Count;
                lowerVertices.AddRange(vertices.Select(point=>fromRoot.MultiplyPoint3x4(point)));
                lowerUV.AddRange(uv);
                lowerWeights.AddRange(weights);
                var mesh=new Mesh{name=key+" sewn military clothing",vertices=lowerVertices.ToArray(),
                    uv=lowerUV.ToArray(),boneWeights=lowerWeights.ToArray(),bindposes=input.bindposes,subMeshCount=2};
                mesh.SetTriangles(lowerFaces,0);
                mesh.SetTriangles(faces.Select(index=>index+offset).ToArray(),1);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
