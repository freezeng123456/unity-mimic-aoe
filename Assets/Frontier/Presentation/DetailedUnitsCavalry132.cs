using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static partial class DetailedUnits
    {
        // These mounted figures use the ordinary horse rig. Keep the authored
        // camel/elephant/cart rigs and all gameplay transforms outside this pass.
        static void CavalryForms132(Transform root,UnitRig rig,EntityState e,Color team,bool skinnedRider=false)
        {
            string id=e.def.id;
            bool extended=skinnedRider&&id is (World.CavalryArcher or "carabineer" or "lancer" or "uhlan" or "cossack" or "oprichnik"
                or "hausa_raider" or World.YorubaEsoRider or "lifidi_knight" or "oromo_warrior" or "outrider"
                or "lakota_war_chief" or "lakota_bow_rider" or "lakota_axe_rider" or "lakota_rifle_rider" or "lakota_tokala");
            if(!extended&&id is not ("hussar" or "cuirassier" or "spahi" or "deli" or "dragoon" or World.SpanishConquistador))return;
            var torso=root.Find("Horse torso");
            if(torso==null||rig.HorseHead==null||rig.HorseTail==null||
               rig.LeftHorseLeg==null||rig.RightHorseLeg==null||
               rig.RearLeftHorseLeg==null||rig.RearRightHorseLeg==null)return;

            // A single ring surface joins the round croup, barrel, chest and rising
            // neck. There are no overlapping shoulder balls or a separate neck beam.
            float breadth=id=="cuirassier"?1.04f:id=="spahi"||id=="deli"?.97f:1f;
            HorseSweep132(torso,root,new[]
            {
                H132(.985f,-.69f,.025f,.045f),H132(1.00f,-.60f,.23f,.21f),
                H132(1.015f,-.43f,.355f,.285f),H132(.995f,-.22f,.36f,.285f),
                H132(.99f,.025f,.35f,.275f),H132(1.02f,.24f,.335f,.285f),
                H132(1.10f,.415f,.29f,.285f),H132(1.245f,.535f,.235f,.245f),
                H132(1.405f,.635f,.187f,.205f),H132(1.55f,.705f,.148f,.168f),
                H132(1.655f,.745f,.108f,.115f)
            },18,breadth);
            Hide085(root.Find("Horse neck"));
            Replace(root.Find("Horse shoulder haunch and saddle tack"),CavalryTack132);

            // Keep the head joint at its original position: stamp/bite poses and
            // ranged rider muzzle heights continue to use the unmodified rig.
            HorseSweep132(rig.HorseHead.Find("Horse skull"),rig.HorseHead,new[]
            {
                H132(.115f,-.12f,.075f,.10f),H132(.075f,-.025f,.135f,.155f),
                H132(.012f,.105f,.165f,.157f),H132(-.045f,.215f,.130f,.115f),
                H132(-.125f,.325f,.118f,.082f),H132(-.168f,.405f,.137f,.084f),
                H132(-.177f,.467f,.105f,.061f)
            },16);
            Hide085(rig.HorseHead.Find("Horse muzzle"));
            foreach(Transform ear in rig.HorseHead)
            {
                if(ear.name!="Pointed ear")continue;
                HorseSweep132(ear,ear,new[]
                {
                    H132(-.13f,.012f,.042f,.046f),H132(-.025f,0,.043f,.039f),
                    H132(.085f,-.014f,.025f,.021f),H132(.15f,-.025f,.003f,.004f)
                },10);
            }
            Replace(rig.HorseHead.Find("Horse eyes nostrils and headstall"),CavalryFace132);
            Hide085(rig.HorseHead.Find("Bridle noseband"));

            CavalryLeg132(rig.LeftHorseLeg,false);
            CavalryLeg132(rig.RightHorseLeg,false);
            CavalryLeg132(rig.RearLeftHorseLeg,true);
            CavalryLeg132(rig.RearRightHorseLeg,true);
            HorseSweep132(root.Find("Dark mane"),root,new[]
            {
                H132(1.225f,.235f,.028f,.035f),H132(1.365f,.345f,.060f,.055f),
                H132(1.52f,.475f,.058f,.055f),H132(1.665f,.58f,.048f,.045f),
                H132(1.76f,.675f,.025f,.025f)
            },10);
            HorseSweep132(rig.HorseTail.Find("Horse tail"),rig.HorseTail,new[]
            {
                H132(.015f,0,.065f,.07f),H132(-.12f,-.105f,.075f,.07f),
                H132(-.30f,-.20f,.095f,.060f),H132(-.49f,-.29f,.075f,.045f),
                H132(-.57f,-.35f,.018f,.018f)
            },12);
            CavalryBlanket132(root.Find("Team saddle blanket"),root);
        }

        // Position and the two elliptical cross-section radii, in an explicit rig
        // coordinate frame. The sweep itself never moves or rescales a rig node.
        struct HorseRing132
        {
            public Vector3 p;
            public float width,depth;
            public HorseRing132(Vector3 position,float w,float d){p=position;width=w;depth=d;}
        }
        static HorseRing132 H132(float y,float z,float w,float d)=>new HorseRing132(new Vector3(0,y,z),w,d);

        static void CavalryLeg132(Transform leg,bool rear)
        {
            // A hind leg bends forward at the stifle and back at the hock; the
            // front cannon is straighter. Each entire leg still follows one joint.
            var rings=rear?new[]
            {
                H132(.14f,-.035f,.12f,.16f),H132(-.055f,.025f,.137f,.14f),
                H132(-.205f,.08f,.102f,.105f),H132(-.36f,-.055f,.066f,.077f),
                H132(-.43f,-.08f,.069f,.075f),H132(-.57f,-.035f,.046f,.055f),
                H132(-.675f,.005f,.065f,.066f),H132(-.755f,.035f,.062f,.066f)
            }:new[]
            {
                H132(.12f,0,.11f,.13f),H132(-.075f,.005f,.105f,.112f),
                H132(-.245f,.018f,.069f,.079f),H132(-.365f,.025f,.074f,.081f),
                H132(-.445f,.005f,.053f,.062f),H132(-.585f,-.008f,.045f,.052f),
                H132(-.68f,.013f,.062f,.066f),H132(-.755f,.035f,.062f,.066f)
            };
            HorseSweep132(leg.Find("Horse upper leg"),leg,rings,12);
            Hide085(leg.Find("Horse lower leg"));
            // Separate dark hoof material, with a rounded toe and a narrower crown.
            HorseSweep132(leg.Find("Hoof"),leg,new[]
            {
                H132(-.855f,.045f,.095f,.112f),H132(-.825f,.045f,.096f,.115f),
                H132(-.755f,.030f,.078f,.087f),H132(-.715f,.020f,.061f,.065f)
            },12,1,false);
            // The old spherical knee/fetlock overlays are now part of the leg mesh.
            Replace(leg.Find("Knee fetlock and horseshoe"),s=>
                s.Band(new Vector3(0,-.853f,.042f),.095f,.111f,.009f,Steel*.48f));
        }

        static void CavalryFace132(Surface face)
        {
            foreach(float side in new[]{-1f,1f})
            {
                face.Ellipsoid(new Vector3(side*.155f,.040f,.12f),new Vector3(.018f,.024f,.032f),Dark,10,5);
                face.Ellipsoid(new Vector3(side*.123f,-.150f,.426f),new Vector3(.014f,.024f,.022f),Dark,8,5);
                face.Beam(new Vector3(side*.151f,.135f,-.015f),new Vector3(side*.139f,-.123f,.365f),.025f,.023f,Leather);
                face.Ellipsoid(new Vector3(side*.141f,-.195f,.325f),new Vector3(.026f,.031f,.026f),Brass,8,5);
                face.Beam(new Vector3(side*.138f,-.12f,.36f),new Vector3(side*.14f,-.195f,.325f),.022f,.022f,Leather);
            }
            face.Beam(new Vector3(-.146f,.143f,.009f),new Vector3(.146f,.143f,.009f),.033f,.026f,Leather);
            // The noseband crosses the sloping bridge and wraps down both cheeks.
            face.Beam(new Vector3(-.12f,-.065f,.397f),new Vector3(.12f,-.065f,.397f),.026f,.026f,Leather);
            foreach(float side in new[]{-1f,1f})
                face.Beam(new Vector3(side*.12f,-.065f,.397f),new Vector3(side*.137f,-.195f,.374f),.024f,.025f,Leather);
        }

        static void CavalryTack132(Surface body)
        {
            // Preserve the saddle, stirrups and bags while replacing the former
            // shoulder/haunch overlay geometry with the continuous body surface.
            foreach(float side in new[]{-1f,1f})
            {
                body.Beam(new Vector3(side*.32f,1.10f,.23f),new Vector3(side*.28f,.83f,.33f),.055f,.030f,Leather);
                body.Beam(new Vector3(side*.28f,.83f,.33f),new Vector3(0,.755f,.34f),.055f,.030f,Leather);
                body.Beam(new Vector3(side*.235f,1.47f,.13f),new Vector3(side*.52f,1.06f,.23f),.035f,.031f,Leather);
                body.Beam(new Vector3(side*.52f,1.06f,.23f),new Vector3(side*.52f,.90f,.23f),.025f,.022f,Steel);
                body.Beam(new Vector3(side*.52f,.90f,.23f),new Vector3(side*.52f,.90f,.38f),.024f,.024f,Steel);
                body.Beam(new Vector3(side*.52f,.90f,.38f),new Vector3(side*.52f,1.04f,.34f),.024f,.024f,Steel);
                body.Box(new Vector3(side*.413f,1.115f,-.39f),new Vector3(.16f,.33f,.32f),Leather);
                body.Box(new Vector3(side*.508f,1.17f,-.39f),new Vector3(.04f,.19f,.34f),Leather*.78f);
                body.Box(new Vector3(side*.535f,1.12f,-.39f),new Vector3(.025f,.045f,.040f),Brass);
            }
            body.Beam(new Vector3(-.25f,1.45f,-.29f),new Vector3(.25f,1.45f,-.29f),.13f,.10f,Leather);
            body.Beam(new Vector3(-.24f,1.46f,.22f),new Vector3(.24f,1.46f,.22f),.095f,.085f,Leather);
        }

        static void HorseSweep132(Transform target,Transform frame,HorseRing132[] control,int sides,float widthScale=1,bool smooth=true)
        {
            if(target==null)return;
            var rings=new List<HorseRing132>();
            // Mid-rings soften the silhouette without inflating the hoof crown.
            for(int row=0;row<control.Length-1;row++)
            {
                rings.Add(control[row]);
                if(!smooth)continue;
                var a=control[Mathf.Max(0,row-1)];var b=control[row];var c=control[row+1];var d=control[Mathf.Min(control.Length-1,row+2)];
                rings.Add(new HorseRing132(Catmull132(a.p,b.p,c.p,d.p,.5f),
                    Mathf.Lerp(b.width,c.width,.5f),Mathf.Lerp(b.depth,c.depth,.5f)));
            }
            rings.Add(control[control.Length-1]);
            var vertices=new List<Vector3>();var triangles=new List<int>();
            var matrix=target.worldToLocalMatrix*frame.localToWorldMatrix;
            for(int row=0;row<rings.Count;row++)
            {
                Vector3 axis=(rings[Mathf.Min(row+1,rings.Count-1)].p-rings[Mathf.Max(0,row-1)].p).normalized;
                Vector3 perpendicular=Vector3.Cross(axis,Vector3.right).normalized;
                for(int i=0;i<sides;i++)
                {
                    float angle=2*Mathf.PI*i/sides;
                    vertices.Add(matrix.MultiplyPoint3x4(rings[row].p+Vector3.right*(Mathf.Cos(angle)*rings[row].width*widthScale)+perpendicular*(Mathf.Sin(angle)*rings[row].depth)));
                    if(row==0)continue;
                    int a=(row-1)*sides+i,b=(row-1)*sides+(i+1)%sides,c=row*sides+(i+1)%sides,d=row*sides+i;
                    triangles.AddRange(new[]{a,b,c,a,c,d});
                }
            }
            // Cap each end using the ring's existing boundary vertices.
            int first=vertices.Count;vertices.Add(matrix.MultiplyPoint3x4(rings[0].p));
            int last=vertices.Count;vertices.Add(matrix.MultiplyPoint3x4(rings[rings.Count-1].p));
            int finalRing=(rings.Count-1)*sides;
            for(int i=0;i<sides;i++)triangles.AddRange(new[]{first,(i+1)%sides,i,last,finalRing+i,finalRing+(i+1)%sides});
            HorseMesh132(target,vertices,triangles);
        }

        static Vector3 Catmull132(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)=>
            .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*(t*t)+(-a+3*b-3*c+d)*(t*t*t));

        static void CavalryBlanket132(Transform target,Transform frame)
        {
            if(target==null)return;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            var matrix=target.worldToLocalMatrix*frame.localToWorldMatrix;
            float[] xs={-.475f,-.43f,-.34f,-.20f,0,.20f,.34f,.43f,.475f};
            float[] ys={1.025f,1.13f,1.255f,1.305f,1.32f,1.305f,1.255f,1.13f,1.025f};
            for(int layer=0;layer<2;layer++)for(int z=0;z<2;z++)for(int x=0;x<xs.Length;x++)
                vertices.Add(matrix.MultiplyPoint3x4(new Vector3(xs[x],ys[x]-.028f*layer,z==0?-.385f:.315f)));
            const int n=9;
            for(int i=0;i<n-1;i++)
            {
                triangles.AddRange(new[]{i,n+i,n+i+1,i,n+i+1,i+1});
                triangles.AddRange(new[]{2*n+i,2*n+i+1,3*n+i+1,2*n+i,3*n+i+1,3*n+i});
                triangles.AddRange(new[]{i,i+1,2*n+i+1,i,2*n+i+1,2*n+i});
                triangles.AddRange(new[]{n+i,3*n+i,3*n+i+1,n+i,3*n+i+1,n+i+1});
            }
            triangles.AddRange(new[]{0,2*n,3*n,0,3*n,n,n-1,2*n-1,4*n-1,n-1,4*n-1,3*n-1});
            HorseMesh132(target,vertices,triangles);
        }

        static void HorseMesh132(Transform target,List<Vector3> vertices,List<int> triangles)
        {
            var mesh=new Mesh{name=target.name+" connected cavalry form 132"};
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var life=target.GetComponent<ProceduralMeshLifetime>();
            if(life==null)life=target.gameObject.AddComponent<ProceduralMeshLifetime>();
            var old=life.OwnedMesh;life.OwnedMesh=mesh;target.GetComponent<MeshFilter>().sharedMesh=mesh;
            if(old!=null){if(Application.isPlaying)Object.Destroy(old);else Object.DestroyImmediate(old);}
        }
    }
}
