using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static partial class DetailedUnits
    {
        static readonly float[] CoatY132={.55f,.60f,.70f,.82f,.92f,1.06f,1.20f,1.285f,1.325f};
        static readonly float[] KaftanY132={.535f,.585f,.69f,.82f,.92f,1.06f,1.20f,1.285f,1.325f};
        static readonly float[] CoatX132={.30f,.302f,.286f,.245f,.247f,.278f,.315f,.293f,.145f};
        static readonly float[] CoatZ132={.207f,.212f,.215f,.188f,.191f,.218f,.228f,.207f,.135f};
        // Run after the classic costume pass and before the joint-aware bake.
        // Replace the large forms rather than placing another costume over them.
        static void InfantryForms132(Transform root,UnitRig rig,EntityState e,Color team)
        {
            string id=e.def.id;
            if(id!="skirmisher"&&id!="janissary"&&id!="abus")return;
            bool eastern=id!="skirmisher",janissary=id=="janissary";
            foreach(string name in new[]{"Coat skirts","Coat front facing","Tailoring and facial anatomy",
                "085 Janissary team kaftan panels","085 Abus team kaftan panels","Janissary broad waist belt"})
                RetireInfantry132(root.Find(name));
            foreach(Transform part in root)if(part.name=="Janissary coat braid")RetireInfantry132(part);

            // One connected shell runs from the collar to the hem. The raised front
            // hem exposes the stride; the rear notch reads as two tailored tails.
            var coat=new InfantryMesh132();
            coat.Rings(9,32,(row,a)=>CoatPoint132(row,a,eastern),Color.white);
            coat.Replace(root.Find("Tailored coat"));
            if(eastern)Tint085(root.Find("Tailored coat"),Color.Lerp(team,janissary?Linen:new Color(.35f,.17f,.12f),.24f));

            var sash=new InfantryMesh132();
            float[] sashY={.825f,.846f,.908f,.927f},sashX={.251f,.258f,.263f,.259f},sashZ={.197f,.205f,.211f,.203f};
            sash.Rings(4,24,(row,a)=>
            {
                return new Vector3(Mathf.Cos(a)*sashX[row],sashY[row]+.012f*Mathf.Sin(a),Mathf.Sin(a)*sashZ[row]);
            },Color.white);
            sash.Replace(root.Find("Waist sash"));
            Tint085(root.Find("Waist sash"),eastern?new Color(.52f,.24f,.17f):Leather);

            InfantryFaceAndFacings132(root,eastern,team);
            var hair=new InfantryMesh132();
            float[] hairY={1.48f,1.52f,1.59f,1.65f,1.69f},hairX={.105f,.137f,.157f,.150f,.111f};
            float[] hairZ={.045f,.058f,.064f,.057f,.039f};
            hair.Rings(5,16,(row,a)=>new Vector3(Mathf.Cos(a)*hairX[row],hairY[row],-.132f+Mathf.Sin(a)*hairZ[row]),Color.white);
            hair.Replace(root.Find("Hair at nape"));
            InfantryLimbs132(rig,eastern,team);
            if(janissary)JanissaryCap132(root);
            else if(eastern)AbusTurban132(root);
            else SkirmisherHat132(root);
            InfantryFirearm132(rig,eastern&&!janissary);
            if(janissary)InfantrySatchel132(root.Find("Janissary cartridge pouch"),new Vector3(-.365f,.86f,.06f),new Vector3(.115f,.14f,.085f));
            else if(eastern)InfantrySatchel132(root.Find("Abus powder satchel"),new Vector3(-.35f,.94f,-.08f),new Vector3(.14f,.21f,.13f));
        }

        static Vector3 CoatPoint132(int row,float a,bool eastern)
        {
            float[] y=eastern?KaftanY132:CoatY132;
            float front=Mathf.Max(0,Mathf.Sin(a)),back=Mathf.Max(0,-Mathf.Sin(a));
            float hem=(eastern?.09f:.18f)*Mathf.Pow(front,12)+.075f*Mathf.Pow(back,18);
            float fold=(row<3?1-row/3f:0)*.011f*Mathf.Cos(8*a);
            return new Vector3(Mathf.Cos(a)*(CoatX132[row]+fold),y[row]+hem*Mathf.Max(0,1-row/3f),
                Mathf.Sin(a)*(CoatZ132[row]+fold)+(row<3?-.016f:0));
        }

        static void InfantryFaceAndFacings132(Transform root,bool eastern,Color team)
        {
            var face=new Surface();
            face.Ellipsoid(new Vector3(0,1.47f,.207f),new Vector3(.041f,.062f,.055f),Skin,10,6);
            face.Ellipsoid(new Vector3(0,1.405f,.163f),new Vector3(.064f,.029f,.027f),Skin*.88f,10,5);
            foreach(float side in new[]{-1f,1f})
            {
                face.Ellipsoid(new Vector3(side*.073f,1.547f,.183f),new Vector3(.017f,.012f,.009f),Dark,8,4);
                face.Ellipsoid(new Vector3(side*.165f,1.516f,.018f),new Vector3(.030f,.052f,.028f),Skin,8,5);
                face.Beam(new Vector3(side*.044f,1.569f,.174f),new Vector3(side*.11f,1.568f,.153f),.012f,.014f,Leather);
            }
            face.Finish(root,"132 infantry facial anatomy");

            var facings=new InfantryMesh132();
            // Facings follow the actual chest curvature. Their edges are the colour
            // breaks; no floating rectangular panels obscure the shoulder/waist cut.
            foreach(float side in new[]{-1f,1f})
            {
                facings.Patch(5,5,(row,col)=>
                {
                    int coatRow=row+3;
                    float width=eastern?.13f:Mathf.Lerp(.13f,.32f,row/4f);
                    float a=Mathf.PI*.5f+side*Mathf.Lerp(.11f,width+.11f,col/4f);
                    var p=CoatPoint132(coatRow,a,eastern);p.z+=.008f;return p;
                },eastern?Linen:new Color(.74f,.70f,.55f));
            }
            // A continuous collar flares from the neck instead of a cube under the chin.
            float[] collarX={.151f,.154f,.137f},collarY={1.306f,1.354f,1.375f},collarZ={.144f,.146f,.129f};
            facings.Rings(3,20,(row,a)=>new Vector3(Mathf.Cos(a)*collarX[row],collarY[row],Mathf.Sin(a)*collarZ[row]),eastern?Linen:team);
            // Broad cloth crossbelt is conformed to the rounded chest and back.
            foreach(float side in new[]{-1f,1f})facings.Patch(9,2,(row,col)=>
            {
                float t=row/8f,x=Mathf.Lerp(-.235f,.215f,t)+(col==0?-.026f:.026f);
                float y=Mathf.Lerp(1.27f,.94f,t),rx=.25f,rz=.196f;
                for(int ring=3;ring<7;ring++)
                {
                    var lower=CoatPoint132(ring,0,eastern);var upper=CoatPoint132(ring+1,0,eastern);
                    if(y<lower.y||y>upper.y)continue;
                    float amount=(y-lower.y)/(upper.y-lower.y);
                    rx=Mathf.Lerp(lower.x,upper.x,amount);
                    rz=Mathf.Lerp(CoatPoint132(ring,Mathf.PI*.5f,eastern).z,CoatPoint132(ring+1,Mathf.PI*.5f,eastern).z,amount);
                    break;
                }
                float z=Mathf.Sqrt(Mathf.Max(.004f,1-x*x/(rx*rx)))*rz+.009f;
                return new Vector3(x,y,z*side);
            },Linen);
            facings.Finish(root,"132 curved collar facings and crossbelt");
            if(!eastern)
            {
                var pouch=new InfantryMesh132();
                float[] px={.075f,.103f,.109f,.103f,.078f},py={.78f,.80f,.91f,.98f,1.00f},pz={.055f,.076f,.083f,.080f,.061f};
                pouch.Rings(5,16,(row,a)=>new Vector3(.32f+Mathf.Cos(a)*px[row],py[row],-.13f+Mathf.Sin(a)*pz[row]),Leather);
                pouch.Finish(root,"132 skirmisher leather cartridge pouch");
            }
            var buckle=new Surface();
            buckle.Plate(new[]{new Vector3(-.058f,.852f,.212f),new Vector3(.058f,.852f,.212f),
                new Vector3(.058f,.904f,.218f),new Vector3(-.058f,.904f,.218f)},.012f,Brass);
            for(int i=0;i<4;i++)buckle.Ellipsoid(new Vector3(0,1.26f-i*.075f,.237f),new Vector3(.014f,.014f,.010f),Brass,8,4);
            buckle.Finish(root,"132 garment fastening");
        }

        static void InfantryLimbs132(UnitRig rig,bool eastern,Color team)
        {
            float[] sleeveY={-.36f,-.31f,-.19f,-.075f,.006f,.035f},sleeveR={.078f,.089f,.103f,eastern?.129f:.116f,.109f,.064f};
            foreach(var shoulder in new[]{rig.LeftShoulder,rig.RightShoulder})
            {
                var sleeve=new InfantryMesh132();
                sleeve.Rings(6,16,(row,a)=>
                {
                    return new Vector3(Mathf.Cos(a)*sleeveR[row],sleeveY[row],Mathf.Sin(a)*sleeveR[row]*.95f);
                },Color.white);sleeve.Replace(shoulder.Find("Coat sleeve"));
            }
            float[] armY={-.33f,-.30f,-.24f,-.15f,-.055f,.005f},armR={.071f,.075f,.083f,.090f,.093f,.079f};
            float[] cuffX={.073f,.082f,.087f,.085f},cuffY={-.325f,-.31f,-.255f,-.242f},cuffZ={.080f,.089f,.095f,.094f};
            foreach(var elbow in new[]{rig.LeftElbow,rig.RightElbow})
            {
                RetireInfantry132(elbow.Find("Turned cuff and cuff fasteners"));
                var forearm=new InfantryMesh132();
                forearm.Rings(6,16,(row,a)=>
                {
                    return new Vector3(Mathf.Cos(a)*armR[row],armY[row],Mathf.Sin(a)*armR[row]*1.06f);
                },Color.white);forearm.Replace(elbow.Find("Forearm"));
                var cuff=new InfantryMesh132();
                cuff.Rings(4,16,(row,a)=>new Vector3(Mathf.Cos(a)*cuffX[row],cuffY[row],Mathf.Sin(a)*cuffZ[row]),eastern?Linen:team);
                cuff.Finish(elbow,"132 shaped turned cuff");
            }
            float[] bootY={-.335f,-.315f,-.275f,-.215f,-.13f,-.045f,.015f},bootX={.102f,.112f,.106f,.088f,.085f,.107f,.108f};
            float[] bootZ={.153f,.166f,.155f,.111f,.096f,.106f,.110f},bootCenter={.045f,.055f,.068f,.031f,.004f,0,0};
            foreach(var knee in new[]{rig.LeftKnee,rig.RightKnee})
            {
                RetireInfantry132(knee.Find("Boot toe"));RetireInfantry132(knee.Find("Boot sole seam and spur"));
                var boot=new InfantryMesh132();
                boot.Rings(7,20,(row,a)=>
                {
                    return new Vector3(Mathf.Cos(a)*bootX[row],bootY[row],Mathf.Sin(a)*bootZ[row]+bootCenter[row]);
                },Color.white);boot.Replace(knee.Find("Boot shaft"));
                Tint085(knee.Find("Boot shaft"),new Color(.115f,.082f,.058f));
            }
        }

        static void SkirmisherHat132(Transform root)
        {
            var brim=new InfantryMesh132();
            brim.Rings(4,32,(row,a)=>
            {
                float fold=Mathf.Pow(Mathf.Max(0,Mathf.Cos(3*a)),2);
                float r=row==0||row==3?.179f:.367f*(1-.16f*fold);
                return new Vector3(Mathf.Cos(a)*r,1.73f+(row==1||row==2?fold*.12f:0)+(row<2?-.017f:.017f),Mathf.Sin(a)*r*.85f);
            },Color.white,false);brim.Replace(root.Find("Hat brim"));
            var crown=new InfantryMesh132();
            float[] y={1.747f,1.79f,1.856f,1.897f,1.908f},r={.189f,.188f,.173f,.145f,.095f};
            crown.Rings(5,24,(row,a)=>
            {
                return new Vector3(Mathf.Cos(a)*r[row],y[row]-.012f*Mathf.Cos(a*2)*row/4f,Mathf.Sin(a)*r[row]*.93f-.012f*row/4f);
            },Color.white);crown.Replace(root.Find("Hat crown"));
            var ribbon=new InfantryMesh132();ribbon.Rings(2,24,(row,a)=>new Vector3(Mathf.Cos(a)*.190f,1.784f+row*.045f,Mathf.Sin(a)*.178f-.002f),Color.white);
            ribbon.Replace(root.Find("Hat team ribbon"));
        }

        static void JanissaryCap132(Transform root)
        {
            var cap=new InfantryMesh132();
            float[] capY={1.725f,1.78f,1.87f,1.99f,2.10f,2.175f,2.195f},capX={.177f,.194f,.210f,.231f,.230f,.210f,.167f};
            float[] capZ={.160f,.176f,.171f,.146f,.115f,.094f,.075f};
            cap.Rings(7,24,(row,a)=>
            {
                return new Vector3(Mathf.Cos(a)*capX[row],capY[row],Mathf.Sin(a)*capZ[row]-.019f*row/6f);
            },Color.white);cap.Replace(root.Find("Janissary tall felt cap"));
            var flap=new InfantryMesh132();
            // Model the hanging felt as a curved, thickness-bearing cloth volume.
            float[] flapY={1.455f,1.50f,1.63f,1.80f,1.97f,2.12f},flapX={.121f,.153f,.169f,.175f,.177f,.171f};
            float[] flapZ={-.232f,-.255f,-.267f,-.244f,-.186f,-.122f};
            flap.Rings(6,16,(row,a)=>
            {
                return new Vector3(Mathf.Cos(a)*flapX[row],flapY[row]+.018f*Mathf.Cos(a*2)*(1-row/5f),flapZ[row]+Mathf.Sin(a)*.025f);
            },Color.white);flap.Replace(root.Find("Janissary hanging cap cloth"));
            var badge=new InfantryMesh132();
            float[] badgeX={.034f,.042f,.029f,.031f,.012f},badgeY={1.79f,1.84f,1.95f,2.07f,2.12f},badgeZ={.181f,.184f,.162f,.125f,.111f};
            badge.Rings(5,12,(row,a)=>new Vector3(Mathf.Cos(a)*badgeX[row],badgeY[row],badgeZ[row]+Mathf.Sin(a)*.012f),Color.white);
            badge.Replace(root.Find("Janissary brass cap badge"));
        }

        static void AbusTurban132(Transform root)
        {
            foreach(Transform part in root)if(part.name=="Turban cloth fold")RetireInfantry132(part);
            var wrap=new InfantryMesh132();
            float[] wrapY={1.645f,1.67f,1.71f,1.75f,1.79f,1.83f,1.87f,1.905f,1.925f};
            float[] wrapX={.192f,.252f,.297f,.319f,.328f,.314f,.278f,.220f,.155f};
            wrap.Rings(9,32,(row,a)=>
            {
                float fold=.007f*Mathf.Cos(3*a+row*2.5f)*Mathf.Sin(row*Mathf.PI/8);
                return new Vector3(Mathf.Cos(a)*(wrapX[row]+fold),wrapY[row]+.013f*Mathf.Sin(a*2)*Mathf.Sin(row*Mathf.PI/8),Mathf.Sin(a)*(wrapX[row]*.85f+fold));
            },Color.white);wrap.Replace(root.Find("Ottoman wrapped turban"));
            var crown=new InfantryMesh132();
            float[] crownX={.152f,.151f,.132f,.106f,.062f},crownY={1.88f,1.94f,2.00f,2.055f,2.085f},crownZ={.140f,.14f,.123f,.103f,.061f};
            crown.Rings(5,20,(row,a)=>new Vector3(Mathf.Cos(a)*crownX[row],crownY[row],Mathf.Sin(a)*crownZ[row]),Color.white);
            crown.Replace(root.Find("Ottoman cloth crown"));
        }

        static void InfantryFirearm132(UnitRig rig,bool abus)
        {
            RetireInfantry132(rig.Weapon.Find("Weapon fittings"));
            RetireInfantry132(rig.Weapon.Find("085 Abus broad shoulder stock and barrel bed"));
            var stock=new InfantryMesh132();
            float[] z=abus?new[]{-.60f,-.56f,-.40f,-.22f,-.08f,.09f,.29f,.47f,.63f}:new[]{-.445f,-.415f,-.31f,-.19f,-.07f,.08f,.26f,.48f,.68f};
            float[] rx=abus?new[]{.098f,.112f,.108f,.080f,.075f,.094f,.089f,.076f,.058f}:new[]{.061f,.074f,.070f,.047f,.041f,.058f,.050f,.043f,.035f};
            float[] ry=abus?new[]{.120f,.128f,.115f,.084f,.069f,.071f,.060f,.052f,.035f}:new[]{.100f,.104f,.083f,.057f,.041f,.043f,.036f,.031f,.020f};
            float[] y=abus?new[]{-.026f,-.023f,-.003f,.005f,-.014f,-.037f,-.048f,-.050f,-.048f}:new[]{-.018f,-.014f,.010f,.016f,-.010f,-.027f,-.028f,-.030f,-.028f};
            stock.Rings(9,12,(row,a)=>
            {
                return new Vector3(Mathf.Cos(a)*rx[row],y[row]-Mathf.Sin(a)*ry[row],z[row]);
            },Color.white);stock.Replace(rig.Weapon.Find(abus?"Hand cannon stock":"Wooden stock"));
            var lockShape=new InfantryMesh132();
            float[] lockZ={-.065f,-.04f,.04f,.105f,.13f};
            lockShape.Rings(5,12,(row,a)=>new Vector3((abus?.16f:.085f)+Mathf.Cos(a)*(abus?.045f:.035f),
                (abus?.10f:.06f)+Mathf.Sin(a)*(abus?.052f:.040f),lockZ[row]),Color.white,reverse:true);
            lockShape.Replace(rig.Weapon.Find(abus?"Cannon lock":"Gun lock"));
            // The authored muzzle endpoints remain .96m (musket) and .955m (Abus).
            // Existing hollow Abus barrel/bore nodes and the melee toggle are untouched.
            var fittings=new InfantryMesh132();
            float[] bandZ={-.021f,-.014f,.014f,.021f};
            foreach(float bandCenter in abus?new[]{.07f,.52f}:new[]{.22f,.65f})
            {
                float radius=abus?.145f:.045f,cy=abus?.105f:.065f;
                fittings.Rings(4,16,(row,a)=>new Vector3(Mathf.Cos(a)*(radius+(row==1||row==2?.008f:0)),
                    cy-Mathf.Sin(a)*(radius+(row==1||row==2?.008f:0)),bandCenter+bandZ[row]),Brass);
            }
            fittings.Finish(rig.Weapon,"132 rounded firearm bands");
            var metal=new Surface();
            if(!abus)
            {
                metal.Beam(new Vector3(0,-.065f,-.08f),new Vector3(0,-.065f,.80f),.016f,.016f,Steel);
                metal.Beam(new Vector3(.079f,.08f,.025f),new Vector3(.105f,.166f,.018f),.024f,.021f,Steel);
                metal.Ellipsoid(new Vector3(.105f,.167f,.037f),new Vector3(.023f,.018f,.035f),Steel,8,4);
                metal.Plate(new[]{new Vector3(-.026f,.090f,.79f),new Vector3(.026f,.090f,.79f),new Vector3(0,.132f,.80f)},.025f,Steel);
            }
            metal.Finish(rig.Weapon,"132 firearm ramrod lock and sight");
        }

        static void InfantrySatchel132(Transform target,Vector3 center,Vector3 radius)
        {
            var bag=new InfantryMesh132();
            float[] y={-1f,-.84f,-.10f,.79f,1f},r={.60f,.91f,1f,.94f,.68f};
            bag.Rings(5,16,(row,a)=>
            {
                return center+new Vector3(Mathf.Cos(a)*radius.x*r[row],y[row]*radius.y,Mathf.Sin(a)*radius.z*r[row]);
            },Color.white);bag.Replace(target);
        }

        static void RetireInfantry132(Transform part)
        {
            if(part==null)return;
            var renderer=part.GetComponent<MeshRenderer>();if(renderer==null)return;
            renderer.enabled=false;
            // Previous passes' temporary atlas buffers are no longer baked. Release
            // those buffers here, while keeping every authored source node intact.
            if(renderer.sharedMaterial==material)
            {
                part.GetComponent<ProceduralMeshLifetime>()?.ReleaseOwnedMesh();
                if(Application.isPlaying)UnityEngine.Object.Destroy(part.gameObject);
                else UnityEngine.Object.DestroyImmediate(part.gameObject);
            }
        }

        // Shared vertices give the broad garment/stock forms smooth normals. The
        // final bake still uses the existing atlas, material cache and rig groups.
        sealed class InfantryMesh132
        {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> triangles=new List<int>();

            public void Rings(int rows,int sides,Func<int,float,Vector3> point,Color color,bool cap=true,bool reverse=false)
            {
                int start=vertices.Count;
                for(int row=0;row<rows;row++)for(int i=0;i<sides;i++)Add(point(row,2*Mathf.PI*i/sides),color);
                for(int row=0;row<rows-1;row++)for(int i=0;i<sides;i++)
                {
                    int a=start+row*sides+i,d=start+row*sides+(i+1)%sides,b=a+sides,c=d+sides;
                    Face(a,b,c,reverse);Face(a,c,d,reverse);
                }
                if(!cap)return;
                foreach(int row in new[]{0,rows-1})
                {
                    // Separate cap vertices preserve the rim instead of averaging
                    // the end-face normal into the body of a coat, cuff or stock.
                    Vector3 center=Vector3.zero;
                    for(int i=0;i<sides;i++)center+=point(row,2*Mathf.PI*i/sides);
                    int n=vertices.Count;Add(center/sides,color);
                    for(int i=0;i<sides;i++)Add(point(row,2*Mathf.PI*i/sides),color);
                    for(int i=0;i<sides;i++)Face(n,n+1+i,n+1+(i+1)%sides,(row>0)^reverse);
                }
            }
            public void Patch(int rows,int columns,Func<int,int,Vector3> point,Color color)
            {
                // Independent back vertices keep RecalculateNormals from cancelling
                // the front normals of these thin, two-sided cloth ribbons.
                for(int side=0;side<2;side++)
                {
                    int start=vertices.Count;
                    for(int r=0;r<rows;r++)for(int c=0;c<columns;c++)Add(point(r,c),color);
                    for(int r=0;r<rows-1;r++)for(int c=0;c<columns-1;c++)
                    {
                        int a=start+r*columns+c,b=a+columns;
                        Face(a,b,b+1,side==1);Face(a,b+1,a+1,side==1);
                    }
                }
            }
            void Add(Vector3 p,Color color){vertices.Add(p);uv.Add(PaletteUV(color));}
            void Face(int a,int b,int c,bool reverse){triangles.Add(a);triangles.Add(reverse?c:b);triangles.Add(reverse?b:c);}
            Mesh Mesh(string name,Transform target=null)
            {
                var mesh=new Mesh{name=name};var output=new List<Vector3>(vertices);
                if(target!=null)
                {
                    var matrix=Matrix4x4.TRS(target.localPosition,target.localRotation,target.localScale).inverse;
                    for(int i=0;i<output.Count;i++)output[i]=matrix.MultiplyPoint3x4(output[i]);
                }
                mesh.SetVertices(output);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
            }
            public void Replace(Transform target)
            {
                if(target==null)return;
                var life=target.GetComponent<ProceduralMeshLifetime>();if(life==null)life=target.gameObject.AddComponent<ProceduralMeshLifetime>();
                var old=life.OwnedMesh;var mesh=Mesh(target.name+" continuous 132 surface",target);
                life.OwnedMesh=mesh;target.GetComponent<MeshFilter>().sharedMesh=mesh;
                if(old!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(old);else UnityEngine.Object.DestroyImmediate(old);}
            }
            public void Finish(Transform parent,string name)
            {
                var go=new GameObject(name);go.transform.SetParent(parent,false);var mesh=Mesh(name);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
                go.AddComponent<ProceduralMeshLifetime>().OwnedMesh=mesh;
            }
        }
    }
}
