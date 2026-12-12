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
        enum ClothPatch { Wool, Linen, Leather, Brass, Team, Iron, Hide, Quilt, Braid, Piping, Brocade, Serge, Hair, Felt, Madder, Steel }

        static readonly List<Mesh> sewnPatterns=new List<Mesh>();
        static RuleCatalog wardrobeRules;
        static Texture2D wardrobeColor,wardrobeNormal,wardrobeMask,wardrobeMetal;
        const string WardrobeRoot=Root+"/Wardrobe";

        static void PrepareMilitaryTextures()
        {
            sewnPatterns.Clear();
            wardrobeRules=Catalog.Load();
            Directory.CreateDirectory(WardrobeRoot);
            const int size=512,tile=128;
            var colors=new Color[size*size];
            var normals=new Color[size*size];
            var masks=new Color[size*size];
            var metals=new Color[size*size];
            var palette=new[]{new Color(.85f,.83f,.78f),new Color(.88f,.83f,.71f),
                new Color(.23f,.14f,.083f),new Color(.67f,.43f,.17f),new Color(.65f,.63f,.57f),
                new Color(.32f,.36f,.39f),new Color(.94f,.89f,.78f),new Color(.88f,.85f,.76f),
                new Color(.94f,.72f,.36f),new Color(.98f,.90f,.72f),new Color(.90f,.86f,.78f),
                new Color(.48f,.46f,.43f),new Color(.165f,.105f,.065f),
                new Color(.90f,.89f,.855f),new Color(.60f,.11f,.065f),new Color(.49f,.51f,.52f)};
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                int index=x+y*size,patch=x/tile+(y/tile)*4;
                int p=Mathf.Min(patch,palette.Length-1);
                float u=(x%tile)/(float)tile,v=(y%tile)/(float)tile;
                var fabric=(ClothPatch)p;
                float grain=Mathf.PerlinNoise(x*.53f,y*.53f)-.5f;
                float nap=Mathf.PerlinNoise(x*.087f,y*.087f)-.5f;
                float warp=Mathf.Sin(x*2.3f+y*.13f);
                float weft=Mathf.Sin(y*1.75f+x*.21f);
                float twill=Mathf.Sin((x+y)*1.55f);
                float weave=.45f*warp*weft+.55f*twill;
                float diagonal=Mathf.Cos((u+v)*Mathf.PI*12)*Mathf.Cos((u-v)*Mathf.PI*12);
                float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                float roll=Mathf.SmoothStep(0,1,Mathf.Clamp01((edge-.02f)*16));
                float seam=Mathf.Exp(-Mathf.Pow((edge-.076f)*110,2));
                float shadow=.85f+.15f*roll;
                float relief=.055f*weave;
                float shade=1+grain*.15f+nap*.14f+weave*.046f;
                bool metal=fabric is ClothPatch.Brass or ClothPatch.Iron or ClothPatch.Steel;
                switch(fabric)
                {
                    case ClothPatch.Quilt:
                        shade*=.76f+.24f*Mathf.Pow(Mathf.Abs(diagonal),.31f);
                        relief+=.16f*Mathf.Sin((u+v)*Mathf.PI*12);
                        break;
                    case ClothPatch.Wool:
                    case ClothPatch.Hide:
                    case ClothPatch.Serge:
                        // Larger bias folds stay legible after the weave has mipmapped away.
                        float crease=Mathf.Sin(50*u+2.2f*Mathf.Cos(v*9)+nap*.8f);
                        float gathering=Mathf.Sin(29*v+3.2f*Mathf.Cos(u*16));
                        shade*=1+.068f*crease+.051f*gathering-.14f*seam;
                        relief+=.084f*crease;
                        break;
                    case ClothPatch.Hair:
                        shade*=.88f+.22f*Mathf.Sin(81*u+nap*2)+.54f*grain;
                        relief+=.11f*Mathf.Sin(93*u+nap*2);
                        break;
                    case ClothPatch.Leather:
                        shade*=1+nap*.32f+grain*.17f+.50f*seam;
                        break;
                    case ClothPatch.Brocade:
                        shade*=.87f+.13f*diagonal+.40f*seam;
                        break;
                    case ClothPatch.Braid:
                    case ClothPatch.Piping:
                        shade*=.91f+.095f*Mathf.Cos((x+y)*.93f)+.11f*Mathf.Sin((x-y)*.84f);
                        break;
                }
                colors[index]=palette[p]*(shade*shadow);
                colors[index].a=1;
                normals[index]=new Color(.5f+relief,.5f+grain*.092f+.034f*weft,1,1);
                bool dyed=fabric is ClothPatch.Wool or ClothPatch.Hide or ClothPatch.Quilt or ClothPatch.Serge or ClothPatch.Felt;
                bool team=fabric is ClothPatch.Team or ClothPatch.Brocade;
                masks[index]=new Color(team?1:0,dyed?1:0,0,1);
                float shine=fabric switch{
                    ClothPatch.Braid=>.32f, ClothPatch.Leather=>.28f, ClothPatch.Brocade=>.22f,
                    _=>metal?.46f:.12f};
                metals[index]=new Color(metal?.73f:fabric==ClothPatch.Braid?.30f:0,0,0,shine+grain*.05f);
            }
            wardrobeColor=WriteWardrobeTexture("military-fabrics",colors,size,false,false);
            wardrobeNormal=WriteWardrobeTexture("military-weave-normal",normals,size,true,true);
            wardrobeMask=WriteWardrobeTexture("military-dye-mask",masks,size,true,false);
            wardrobeMetal=WriteWardrobeTexture("military-surface",metals,size,true,false);
            PrepareFoldTextures();
        }

        // Worker and regiment atlases already define the cuts and colours, but
        // some islands are a single flat fill. A pair of tileable detail maps
        // covers the imported garments without touching their source textures.
        static Texture2D foldColor,foldNormal;

        static void PrepareFoldTextures()
        {
            const int size=256;
            const float tau=Mathf.PI*2;
            var shade=new Color[size*size];
            var relief=new Color[size*size];
            var values=new float[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=tau*x/size,v=tau*y/size;
                float warp=1.31f*Mathf.Sin(2*u+v)+.86f*Mathf.Cos(3*v-u);
                float pleat=Mathf.Sin(6*u+2*v+warp);
                float bias=Mathf.Cos(3*u-11*v+Mathf.Sin(u+5*v)*.77f);
                float seam=Mathf.Pow(Mathf.Max(0,pleat),6);
                float grain=Mathf.Sin(47*u+63*v)*Mathf.Cos(85*u-7*v);
                float fleck=Mathf.Sin(117*u+31*v)*Mathf.Cos(89*v-19*u);
                float value=.57f*pleat-.90f*seam+.43f*bias+.16f*grain+.13f*fleck;
                values[x+y*size]=value;
                float light=.535f+value*.18f;
                shade[x+y*size]=new Color(light,light,light,1);
            }
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float dx=values[(x+1)%size+y*size]-values[(x+size-1)%size+y*size];
                float dy=values[x+(y+1)%size*size]-values[x+(y+size-1)%size*size];
                var n=new Vector3(-dx*.50f,-dy*.50f,1).normalized;
                relief[x+y*size]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
            }
            foldColor=WriteWardrobeTexture("linen-folds",shade,size,true,false,true);
            foldNormal=WriteWardrobeTexture("linen-relief",relief,size,true,true,true);
        }

        internal static void FinishImportedCloth(Transform root,string key)
        {
            if(foldColor==null||foldNormal==null)return;
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!skin.name.EndsWith("_Clothing",StringComparison.Ordinal))continue;
                var materials=skin.sharedMaterials;
                for(int slot=0;slot<materials.Length;slot++)
                {
                    var mat=materials[slot];
                    if(mat==null||!mat.HasProperty("_DetailAlbedoMap")||mat.name.EndsWith("-tailored",StringComparison.Ordinal))continue;
                    // Only generated outputs may be updated in place. Copy any
                    // material belonging to the original animation package.
                    if(!AssetDatabase.GetAssetPath(mat).StartsWith(Root+"/",StringComparison.Ordinal))
                        materials[slot]=mat=TintMaterial(mat,WardrobeRoot+"/"+key+"-"+slot+"-linen.mat",mat.color);
                    mat.SetTexture("_DetailAlbedoMap",foldColor);
                    mat.SetTexture("_DetailNormalMap",foldNormal);
                    mat.SetTextureScale("_DetailAlbedoMap",new Vector2(2.8f,2.8f));
                    mat.SetFloat("_DetailAlbedoMapScale",.84f);
                    mat.SetFloat("_DetailNormalMapScale",.72f);
                    mat.DisableKeyword("_DETAIL_MULX2");
                    mat.EnableKeyword("_DETAIL_SCALED");
                    EditorUtility.SetDirty(mat);
                }
                skin.sharedMaterials=materials;
            }
        }

        static Texture2D WriteWardrobeTexture(string name,Color[] pixels,int size,bool linear,bool normal,bool repeat=false)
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
            importer.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Trilinear;
            importer.anisoLevel=2;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static bool TailorMilitaryBody(Transform root,string key,string id,string sourceCloth,
            SkinnedMeshRenderer clothing,Color dye,string civilization,GarmentCut garmentCut)
        {
            if(!Legwear181.CanFit)return false;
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
            var mesh=garment.Finish(key);
            clothing.sharedMesh=SaveSewnPattern(mesh,key);
            string path=WardrobeRoot+"/"+key+"-tailored.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(Shader.Find("Frontier/SkinnedTeamLit"));
                AssetDatabase.CreateAsset(material,path);
            }
            // Retain the source hue in dark wool, avoiding a uniform grey wash.
            float baseValue=(dye.r+dye.g+dye.b)/3;
            Color clothDye=Color.LerpUnclamped(new Color(baseValue,baseValue,baseValue),dye,1.52f)
                *(cut==MilitaryCut.Coat?.65f:.71f);
            clothDye.a=1;
            if(id=="janissary")clothDye=new Color(.65f,.19f,.115f);
            else if(id=="musketeer")clothDye=new Color(.16f,.295f,.47f);
            else if(id=="cuirassier")clothDye=new Color(.155f,.235f,.35f);
            FabricMaterial(material,clothDye,true);
            clothing.sharedMaterials=new[]{material};
            clothing.localBounds=clothing.sharedMesh.bounds;
            return true;
        }

        // A cut can occur in several regiments. Share its single-submesh
        // geometry only when every output stream and the bind pose agree.
        // Each renderer keeps its original bones, colours and team material.
        static Mesh SaveSewnPattern(Mesh draft,string key)
        {
            foreach(var pattern in sewnPatterns)
            {
                if(pattern.vertexCount!=draft.vertexCount||pattern.GetIndexCount(0)!=draft.GetIndexCount(0))continue;
                if(!pattern.bindposes.SequenceEqual(draft.bindposes)||
                   !pattern.vertices.SequenceEqual(draft.vertices)||!pattern.boneWeights.SequenceEqual(draft.boneWeights)||
                   !pattern.uv.SequenceEqual(draft.uv)||!pattern.triangles.SequenceEqual(draft.triangles)||
                   !pattern.normals.SequenceEqual(draft.normals)||!pattern.tangents.SequenceEqual(draft.tangents))continue;
                UnityEngine.Object.DestroyImmediate(draft);
                return pattern;
            }
            var saved=SaveMesh(draft,WardrobeRoot+"/"+key+"-garment.asset");
            sewnPatterns.Add(saved);
            return saved;
        }

        static void FabricMaterial(Material material,Color clothDye,bool teamFacings)
        {
            material.shader=Shader.Find("Frontier/SkinnedTeamLit");
            material.SetTexture("_BaseMap",wardrobeColor);
            material.SetTexture("_BumpMap",wardrobeNormal);
            material.SetTexture("_TeamMaskMap",wardrobeMask);
            material.SetTexture("_MetallicGlossMap",wardrobeMetal);
            material.SetColor("_BaseColor",Color.white);
            material.SetColor("_WardrobeDye",clothDye);
            material.SetFloat("_WardrobeDyeEnabled",1);
            material.SetFloat("_TeamMaskEnabled",teamFacings?2:0);
            material.SetFloat("_BumpScale",.84f);
            material.SetFloat("_Smoothness",1);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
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

            public static Vector2 TextureUV(ClothPatch patch,float u,float v)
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

            // Dimensions are in the shared adult bind frame. The same section
            // drives the hem, lining, seams and straps, so they bend together.
            readonly List<(int a,int b)> seams=new List<(int,int)>();
            readonly List<(float h,float rx,float rz)> profile=new List<(float,float,float)>();
            MilitaryCut pattern;
            const int Sides=36;
            const float Tau=Mathf.PI*2;

            Vector3 Section(float h,float angle,float allowance=0)
            {
                int k=1;
                while(k<profile.Count-1&&profile[k].h<h)k++;
                var a=profile[k-1];var b=profile[k];
                float f=Mathf.InverseLerp(a.h,b.h,h);
                float waist=Mathf.Clamp01(1-Mathf.Abs(h-1.15f)*8);
                float skirt=Mathf.Clamp01((1.16f-h)*4);
                float fold=(.002f+.008f*skirt+.004f*waist)*Mathf.Cos(10*angle+h*4)
                    +.0045f*waist*Mathf.Cos(49*h+Mathf.Cos(angle*3));
                float front=Mathf.Cos(angle);
                float vent=pattern==MilitaryCut.Coat?.051f*Mathf.Pow(Mathf.Abs(front),24)*
                    Mathf.Clamp01(1-(h-profile[0].h)*6):0;
                return new Vector3(Mathf.Sin(angle)*(Mathf.Lerp(a.rx,b.rx,f)+fold+allowance),
                    h+vent,-.036f+front*(Mathf.Lerp(a.rz,b.rz,f)+fold+allowance));
            }

            void CloseRow(int start,int row,int sides)
            {
                int first=start+row*(sides+1);
                seams.Add((first,first+sides));
                JoinRings(start,row,sides+1);
            }

            public void Tunic(MilitaryCut cut,float hem)
            {
                pattern=cut;
                bool coat=cut==MilitaryCut.Coat;
                float width=cut==MilitaryCut.Quilted?.316f:coat?.264f:.286f;
                profile.Add((hem,width,.17f));
                profile.Add((hem+.034f,width-.003f,.17f));
                if(hem<.85f)profile.Add((.914f,.262f,.164f));
                if(hem<.94f)profile.Add((.998f,.248f,.16f));
                profile.AddRange(new[]{
                    (1.084f,.233f,.147f),(1.143f,.229f,.144f),(1.169f,.237f,.154f),
                    (1.192f,.232f,.15f),(1.235f,.225f,.148f),(1.31f,.232f,.151f),
                    (1.408f,.252f,.163f),(1.486f,.251f,.151f),(1.536f,.254f,.141f),
                    (1.58f,.209f,.123f),(1.605f,.143f,.104f),(1.621f,.082f,.074f)});
                var patch=cut switch{MilitaryCut.Quilted=>ClothPatch.Quilt,MilitaryCut.Hide=>ClothPatch.Hide,_=>ClothPatch.Wool};
                int start=vertices.Count;
                for(int row=0;row<profile.Count;row++)
                {
                    for(int i=0;i<=Sides;i++)
                    {
                        float u=i/(float)Sides;
                        var point=Section(profile[row].h,u*Tau);
                        Vertex(point,BodyWeight(point),patch,u,(point.y-hem)/(1.64f-hem));
                    }
                    CloseRow(start,row,Sides);
                }

                Band(hem,.028f,cut==MilitaryCut.Hide?ClothPatch.Leather:ClothPatch.Serge);
                if(!coat)Band(hem+.023f,.012f,ClothPatch.Braid);
                // Double the lip under the skirt. A visible underside matters
                // when climbing a bank or sitting high in a saddle.
                start=vertices.Count;
                for(int row=0;row<2;row++)
                {
                    for(int side=0;side<=Sides;side++)
                    {
                        float u=side/(float)Sides;
                        var point=Section(hem,u*Tau,row==0?-.045f:.005f);
                        Vertex(point,BodyWeight(point),ClothPatch.Serge,u,row);
                    }
                    CloseRow(start,row,Sides);
                }
                Collar(cut);
            }

            void Collar(MilitaryCut cut)
            {
                bool wrapped=cut==MilitaryCut.Wrapped;
                var rows=new[]{(1.586f,.139f,.112f),(1.605f,.122f,.101f),
                    (1.625f,.110f,.094f),(1.651f,.103f,.089f),(1.659f,.098f,.086f),(1.657f,.074f,.068f)};
                int start=vertices.Count;
                for(int row=0;row<rows.Length;row++)
                {
                    var (h,rx,rz)=rows[row];
                    for(int i=0;i<=Sides;i++)
                    {
                        float u=i/(float)Sides,angle=u*Tau;
                        float crease=.014f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(angle)),6);
                        var point=new Vector3(Mathf.Sin(angle)*rx,h-crease,-.034f+Mathf.Cos(angle)*rz);
                        Vertex(point,BodyWeight(point),wrapped?ClothPatch.Linen:ClothPatch.Brocade,u,row/5f);
                    }
                    CloseRow(start,row,Sides);
                }
            }

            public void Sleeves(MilitaryCut cut)
            {
                foreach(string side in new[]{"l","r"})
                {
                    string upper="upperarm_"+side,lower="lowerarm_"+side;
                    var shoulder=Bone(upper);var elbow=Bone(lower);var wrist=Bone("hand_"+side);
                    var upperAxis=(elbow-shoulder).normalized;
                    var lowerAxis=(wrist-elbow).normalized;
                    var cloth=cut==MilitaryCut.Quilted?ClothPatch.Quilt:cut==MilitaryCut.Hide?ClothPatch.Hide:ClothPatch.Wool;
                    // Round the sleeve cap back into the shoulder. Keep the first
                    // rings weighted to the arm so a raised hand never opens a hole.
                    void Sleeve((float t,float r)[] rings,ClothPatch patch)
                    {
                        int start=vertices.Count;
                        const int sides=20;
                        for(int row=0;row<rings.Length;row++)
                        {
                            var (t,r)=rings[row];
                            var axis=Vector3.Slerp(upperAxis,lowerAxis,Mathf.InverseLerp(.36f,.6f,t));
                            var radiusX=Vector3.Cross(Vector3.forward,axis).normalized;
                            var radiusZ=Vector3.Cross(axis,radiusX);
                            var center=t<.5f?Vector3.LerpUnclamped(shoulder,elbow,t*2):Vector3.LerpUnclamped(elbow,wrist,t*2-1);
                            var weight=Blend(upper,lower,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.33f,.66f,t)));
                            for(int col=0;col<=sides;col++)
                            {
                                float u=col/(float)sides,angle=u*Tau;
                                float creases=Mathf.Max(0,1-Mathf.Abs(t-.54f)*4);
                                float fold=Mathf.Sin(angle*6+t*8)*.002f+creases*Mathf.Sin(angle*3+t*50)*.006f;
                                float width=r+(cut==MilitaryCut.Overlap?.018f*Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI):0);
                                var point=center+(radiusX*Mathf.Cos(angle)+radiusZ*Mathf.Sin(angle))*(width+fold);
                                Vertex(point,weight,patch,u,row/(float)(rings.Length-1));
                            }
                            CloseRow(start,row,sides);
                        }
                    }
                    Sleeve(new[]{(-.114f,.003f),(-.105f,.036f),(-.081f,.061f),(-.048f,.081f),
                        (.005f,.099f),(.078f,.101f),(.16f,.095f),(.29f,.087f),(.372f,.083f),
                        (.403f,.089f),(.46f,.077f),(.5f,.081f),(.545f,.074f),(.588f,.079f),
                        (.639f,.073f),(.701f,.077f),(.79f,.064f),(.838f,.067f),(.915f,.056f),(.975f,.05f)},cloth);
                    Sleeve(new[]{(.801f,.064f),(.813f,.077f),(.846f,.073f),(.965f,.061f),
                        (.982f,.058f),(.987f,.034f)},ClothPatch.Brocade);
                    Sleeve(new[]{(.822f,.078f),(.842f,.076f)},ClothPatch.Piping);
                    Sleeve(new[]{(.944f,.065f),(.962f,.063f)},ClothPatch.Braid);
                    if(cut==MilitaryCut.Coat)
                        Sleeve(new[]{(.051f,.103f),(.073f,.106f),(.105f,.101f)},ClothPatch.Serge);
                }
            }

            void Band(float y,float height,ClothPatch patch,float lift=.006f)
            {
                int start=vertices.Count;
                for(int row=0;row<3;row++)
                {
                    for(int i=0;i<=Sides;i++)
                    {
                        float u=i/(float)Sides,v=row*.5f;
                        var point=Section(y+v*height,u*Tau,lift+(row==1?.003f:0));
                        Vertex(point,BodyWeight(point),patch,u,v);
                    }
                    CloseRow(start,row,Sides);
                }
            }

            // Angular coordinates follow the section at each height. A strip
            // can pass around the shoulder and down the back without hovering.
            void Facing(float low,float high,float halfWidth,ClothPatch patch,
                Func<float,float> center,float relief=.009f)
            {
                int start=vertices.Count;
                const int segments=16,cross=4;
                for(int row=0;row<=segments;row++)
                {
                    float v=row/(float)segments,h=Mathf.Lerp(low,high,v);
                    for(int col=0;col<=cross;col++)
                    {
                        float u=col/(float)cross;
                        var point=Section(h,center(v)+halfWidth*(u*2-1),relief+.002f*Mathf.Sin(u*Mathf.PI));
                        Vertex(point,BodyWeight(point),patch,u,v);
                    }
                    JoinRings(start,row,cross+1);
                }
            }

            void Button(float y,float angle,float radius,float lift)
            {
                int start=vertices.Count;
                var center=Section(y,angle,lift);
                var normal=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                var right=Vector3.Cross(Vector3.up,normal);
                Vertex(center+normal*.007f,BodyWeight(center),ClothPatch.Brass,.5f,.5f);
                const int sides=9;
                for(int i=0;i<=sides;i++)
                {
                    float a=Tau*i/sides;
                    var point=center+(right*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a))*radius;
                    Vertex(point,BodyWeight(point),ClothPatch.Braid,(Mathf.Cos(a)+1)*.5f,(Mathf.Sin(a)+1)*.5f);
                    if(i>0)faces.AddRange(new[]{start,start+i,start+i+1});
                }
            }

            public void Fastenings(MilitaryCut cut,float hem)
            {
                if(cut==MilitaryCut.Coat)
                {
                    Facing(hem+.024f,1.607f,.043f,ClothPatch.Serge,v=>0);
                    foreach(float side in new[]{-1f,1f})
                    {
                        float Lapel(float t)=>side*(.235f+.48f*t*t);
                        Facing(1.18f,1.601f,.187f,ClothPatch.Brocade,Lapel);
                        Facing(1.18f,1.601f,.045f,ClothPatch.Piping,v=>Lapel(v)-.146f*side,.016f);
                        for(int i=0;i<6;i++)
                        {
                            float h=1.207f+i*.061f;
                            Button(h,Lapel((h-1.18f)/.421f)+.062f*side,.014f,.021f);
                        }
                        Facing(hem+.038f,1.065f,.048f,ClothPatch.Braid,v=>Mathf.PI+side*(.54f-.31f*v));
                    }
                    Facing(1.10f,1.585f,.167f,ClothPatch.Linen,v=>-.87f+1.84f*v,.029f);
                    Facing(1.10f,1.585f,.166f,ClothPatch.Linen,v=>Mathf.PI+.87f-1.84f*v,.012f);
                    Band(1.085f,.071f,ClothPatch.Leather,.031f);
                    Band(1.093f,.009f,ClothPatch.Braid,.035f);
                    Button(1.124f,0,.032f,.04f);
                }
                else if(cut==MilitaryCut.Hide)
                {
                    Facing(1.36f,1.6f,.066f,ClothPatch.Piping,v=>.59f*v);
                    Facing(1.36f,1.6f,.066f,ClothPatch.Piping,v=>-.59f*v);
                    Facing(1.07f,1.59f,.126f,ClothPatch.Leather,v=>-.85f+v*1.86f,.021f);
                    for(int i=0;i<48;i++)
                    {
                        float angle=Tau*i/48;
                        int start=vertices.Count;
                        for(int row=0;row<2;row++)
                        for(int side=0;side<2;side++)
                        {
                            var point=Section(hem,angle+side*.072f,row==0?.012f:.006f);
                            point.y+=row==0?-.062f-.013f*(i%3):.014f;
                            Vertex(point,BodyWeight(point),ClothPatch.Hide,side,row);
                        }
                        JoinRings(start,1,2);
                    }
                    Band(1.083f,.063f,ClothPatch.Brocade,.022f);
                    Band(1.103f,.015f,ClothPatch.Piping,.027f);
                }
                else
                {
                    bool overlap=cut==MilitaryCut.Overlap;
                    float Diagonal(float t)=>.43f-1.025f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,t));
                    Facing(1.407f,1.602f,.096f,ClothPatch.Linen,v=>-.36f+.965f*v);
                    Facing(1.099f,1.603f,.16f,ClothPatch.Serge,Diagonal,.014f);
                    Facing(1.099f,1.603f,.054f,overlap?ClothPatch.Linen:ClothPatch.Braid,Diagonal,.019f);
                    Facing(hem+.033f,1.1f,.058f,ClothPatch.Serge,v=>.19f+.235f*v);
                    if(!overlap)for(int i=0;i<5;i++)Button(1.218f+i*.054f,.042f,.014f,.019f);
                    Band(1.083f,.107f,ClothPatch.Brocade,.021f);
                    Band(1.087f,.012f,ClothPatch.Braid,.026f);
                    Band(1.171f,.01f,ClothPatch.Braid,.026f);
                }
            }

            public Mesh Finish(string key)
            {
                var input=source.sharedMesh;
                var toRoot=root.worldToLocalMatrix*source.transform.localToWorldMatrix;
                var fromRoot=toRoot.inverse;
                // Do not splice the donor legs or loose scraps of its jacket
                // into the tunic. Legwear181 supplies the entire lower body.
                var mesh=new Mesh{name=key+" sewn military clothing",
                    vertices=vertices.Select(fromRoot.MultiplyPoint3x4).ToArray(),
                    uv=uv.ToArray(),boneWeights=weights.ToArray(),bindposes=input.bindposes,
                    triangles=faces.ToArray()};
                mesh.RecalculateNormals();
                var normals=mesh.normals;
                foreach(var (a,b) in seams)normals[a]=normals[b]=(normals[a]+normals[b]).normalized;
                mesh.normals=normals;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
