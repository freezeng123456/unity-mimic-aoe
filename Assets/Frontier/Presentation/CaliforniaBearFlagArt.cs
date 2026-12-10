using UnityEngine;

namespace Frontier
{
    public static partial class DetailedEnvironment
    {
        internal static void BuildCaliforniaGrizzly(Transform root,UnitRig rig)
        {
            Color fur = new Color(.31f,.207f,.137f);
            Color shoulder = new Color(.39f,.281f,.177f);
            Color dark = new Color(.139f,.090f,.063f);
            var model = new Model(root,289);
            var torso = model.Layer("Grizzly coat",fur);
            torso.LoftZ(new[]
            {
                new Section(new Vector3(0,.82f,-.91f),.06f,.10f),
                new Section(new Vector3(0,.87f,-.74f),.31f,.36f),
                new Section(new Vector3(0,.96f,-.35f),.40f,.46f),
                new Section(new Vector3(0,1.06f,.12f),.47f,.57f),
                new Section(new Vector3(0,1.11f,.43f),.40f,.49f),
                new Section(new Vector3(0,1.03f,.68f),.26f,.29f),
                new Section(new Vector3(0,.98f,.77f),.15f,.18f)
            },20);
            var mantle = model.Layer("Grizzly shoulder guard hairs",shoulder);
            mantle.Ovoid(new Vector3(0,1.26f,.15f),new Vector3(.434f,.383f,.553f),18,9);
            torso.Ovoid(new Vector3(0,.91f,-.83f),new Vector3(.12f,.13f,.16f),12,6);
            model.Flush();

            rig.HorseHead = new GameObject("Grizzly head pivot").transform;
            rig.HorseHead.SetParent(root,false);
            rig.HorseHead.localPosition=new Vector3(0,1.01f,.65f);
            var head = new Model(rig.HorseHead,290);
            head.Layer("Grizzly skull",shoulder).LoftZ(new[]
            {
                new Section(new Vector3(0,.06f,-.08f),.16f,.19f),
                new Section(new Vector3(0,.09f,.17f),.277f,.249f),
                new Section(new Vector3(0,.01f,.37f),.219f,.179f),
                new Section(new Vector3(0,-.03f,.50f),.144f,.116f)
            },18);
            var face=head.Layer("Grizzly dark muzzle and ear rims",dark);
            face.Ovoid(new Vector3(0,-.025f,.503f),new Vector3(.124f,.089f,.076f),14,7);
            for(int side=-1;side<=1;side+=2)
            {
                face.Ovoid(new Vector3(side*.18f,.266f,.052f),new Vector3(.104f,.115f,.065f),12,8);
                head.Layer("Fur inside the ears",fur).Ovoid(new Vector3(side*.185f,.275f,.096f),
                    new Vector3(.067f,.074f,.028f),10,6);
                face.Ovoid(new Vector3(side*.188f,.092f,.335f),new Vector3(.038f,.035f,.038f),10,6);
            }
            head.Flush();
            rig.DogJaw=new GameObject("Grizzly jaw pivot").transform;
            rig.DogJaw.SetParent(rig.HorseHead,false);
            rig.DogJaw.localPosition=new Vector3(0,-.10f,.18f);
            var jaw=new Model(rig.DogJaw,291);
            jaw.Layer("Grizzly lower jaw",fur).Ovoid(new Vector3(0,-.045f,.15f),new Vector3(.153f,.079f,.192f),14,7);
            jaw.Flush();

            rig.LeftHorseLeg=GrizzlyLeg(root,-1,false,fur,dark);
            rig.RightHorseLeg=GrizzlyLeg(root,1,false,fur,dark);
            rig.RearLeftHorseLeg=GrizzlyLeg(root,-1,true,fur,dark);
            rig.RearRightHorseLeg=GrizzlyLeg(root,1,true,fur,dark);
        }

        private static Transform GrizzlyLeg(Transform root,int side,bool rear,Color fur,Color dark)
        {
            var pivot=new GameObject(rear?"Grizzly hind paw pivot":"Grizzly forepaw pivot").transform;
            pivot.SetParent(root,false);
            pivot.localPosition=new Vector3(side*(rear?.29f:.32f),.75f,rear?-.60f:.37f);
            float bend=rear?.11f:-.04f;
            var leg=new Model(pivot,292);
            var coat=leg.Layer("Grizzly contoured leg",fur);
            coat.Tube(new Vector3(0,.19f,0),new Vector3(0,-.31f,bend),.195f,.138f,16);
            coat.Tube(new Vector3(0,-.305f,bend),new Vector3(0,-.69f,-.047f),.138f,.103f,14);
            leg.Layer("Grizzly broad paw",dark).Ovoid(new Vector3(0,-.667f,.016f),new Vector3(.133f,.081f,.187f),14,7);
            leg.Flush();
            return pivot;
        }
    }

    public static partial class ProceduralArt
    {
        private static void BuildFieldStandard(Transform root,Color team,bool texas)
        {
            Beam(root,"Field standard pole",Vector3.zero,new Vector3(0,2.75f,0),.055f,.045f,new Color(.28f,.173f,.094f));
            Beam(root,"Standard crossbar",new Vector3(-.16f,2.54f,0),new Vector3(1.02f,2.54f,0),.036f,.03f,new Color(.30f,.21f,.13f));
            Part(root,"Field standard finial",PrimitiveType.Sphere,new Vector3(0,2.77f,0),new Vector3(.13f,.13f,.13f),new Color(.75f,.52f,.23f));
            // The project flag uses its own pennant colors and loose folds.
            var cloth=new Mesh {name=texas?"Texas field standard cloth":"Bear Flag folded cloth"};
            var vertices=new Vector3[36];
            Color cream=texas?new Color(.34f,.49f,.64f):new Color(.79f,.71f,.54f);
            Color border=Color.Lerp(texas?new Color(.75f,.59f,.31f):new Color(.56f,.18f,.125f),team,.34f);
            for(int x=0;x<6;x++)
            {
                float t=x/5f;
                for(int y=0;y<3;y++)
                {
                    var point=new Vector3(t*1.07f,2.48f-y*.295f-.16f*t*t,Mathf.Sin(t*8.7f)*.055f*y);
                    vertices[x*3+y]=point;
                    vertices[18+x*3+y]=point;
                }
            }
            cloth.vertices=vertices;
            cloth.subMeshCount=2;
            for(int band=0;band<2;band++)
            {
                var indices=new int[60];
                int n=0;
                for(int x=0;x<5;x++)
                {
                    int a=x*3+band,b=a+3,c=a+1,d=b+1;
                    indices[n++]=a;indices[n++]=c;indices[n++]=b;
                    indices[n++]=b;indices[n++]=c;indices[n++]=d;
                    indices[n++]=a+18;indices[n++]=b+18;indices[n++]=c+18;
                    indices[n++]=b+18;indices[n++]=d+18;indices[n++]=c+18;
                }
                cloth.SetTriangles(indices,band);
            }
            cloth.RecalculateNormals();cloth.RecalculateBounds();
            var surface=new GameObject("Folded field standard");
            surface.transform.SetParent(root,false);
            surface.AddComponent<MeshFilter>().sharedMesh=cloth;
            surface.AddComponent<MeshRenderer>().sharedMaterials=new[]{Mat(cream),Mat(border)};
        }
    }
}
