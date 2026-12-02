using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        static void PolishManorPig(Transform root,UnitRig rig,Color team)
        {
            var hide=new Color(.57f,.38f,.33f);
            var muzzle=new Color(.48f,.28f,.26f);
            var hoof=new Color(.18f,.13f,.12f);
            Part(root,"Rounded pig body",PrimitiveType.Sphere,new Vector3(0,.48f,-.10f),new Vector3(.77f,.67f,1.24f),hide);
            rig.HorseHead=Pivot(root,"Pig head pivot",new Vector3(0,.56f,.40f));
            var head=rig.HorseHead;
            Part(head,"Pig head",PrimitiveType.Sphere,new Vector3(0,.025f,.015f),new Vector3(.43f,.42f,.51f),hide);
            Part(head,"Flat pig snout",PrimitiveType.Sphere,new Vector3(0,-.085f,.28f),new Vector3(.33f,.22f,.27f),muzzle);
            foreach(int side in new[]{-1,1})
            {
                var ear=Part(head,"Pig ear",PrimitiveType.Sphere,new Vector3(side*.16f,.20f,-.11f),
                    new Vector3(.14f,.28f,.075f),muzzle);
                ear.transform.localRotation=Quaternion.Euler(-19,0,side*-29);
                Part(head,"Pig eye",PrimitiveType.Sphere,new Vector3(side*.185f,.048f,.17f),
                    new Vector3(.049f,.056f,.050f),hoof);
                Part(head,"Pig nostril",PrimitiveType.Sphere,new Vector3(side*.056f,-.077f,.405f),
                    new Vector3(.048f,.055f,.022f),hoof);
            }
            Transform Leg(int side,float z)
            {
                var joint=Pivot(root,"Pig walking joint",new Vector3(side*.235f,.34f,z));
                Beam(joint,"Short pig leg",Vector3.zero,new Vector3(0,-.25f,0),.17f,.16f,hide);
                Part(joint,"Pig hoof",PrimitiveType.Sphere,new Vector3(0,-.279f,.018f),new Vector3(.14f,.115f,.16f),hoof);
                return joint;
            }
            rig.LeftHorseLeg=Leg(-1,.31f);
            rig.RightHorseLeg=Leg(1,.31f);
            rig.RearLeftHorseLeg=Leg(-1,-.44f);
            rig.RearRightHorseLeg=Leg(1,-.44f);
            rig.HorseTail=Pivot(root,"Pig curled tail joint",new Vector3(0,.65f,-.64f));
            var tail=rig.HorseTail;
            Beam(tail,"Curled tail base",Vector3.zero,new Vector3(.035f,.075f,-.115f),.055f,.055f,hide);
            Beam(tail,"Curled tail bend",new Vector3(.035f,.075f,-.115f),new Vector3(.11f,.128f,-.09f),.052f,.050f,hide);
            Beam(tail,"Curled tail tip",new Vector3(.11f,.128f,-.09f),new Vector3(.08f,.14f,-.04f),.043f,.044f,hide);
            Part(head,"Herd tag",PrimitiveType.Cube,new Vector3(.207f,.14f,-.052f),new Vector3(.046f,.107f,.083f),team);
        }

        static void WingedLancerHarness(Transform root,UnitRig rig,float seat)
        {
            rig.TorsoKit=Pivot(root,"Lancer wing harness",Vector3.zero);
            var leather=new Color(.22f,.14f,.087f);
            var ivory=new Color(.83f,.77f,.63f);
            foreach(var side in new[]{-1,1})
            {
                Vector3 Rail(float height)=>new Vector3(side*(.25f+.30f*height),seat+1.00f+height*1.56f,-.22f-.46f*height*height);
                var vertices=new List<Vector3>();
                var triangles=new List<int>();
                var front=new[]{0,1,2,0,2,3,0,3,4};
                for(int i=0;i<12;i++)
                {
                    float height=i/12f;
                    var basePoint=Rail(height);
                    Beam(rig.TorsoKit,"Curved harness rail",basePoint,Rail((i+1)/12f),.041f,.047f,leather);
                    float spread=.37f+.23f*Mathf.Sin(height*Mathf.PI);
                    var feather=new Vector3(side*spread,.27f,-.13f);
                    int start=vertices.Count;
                    vertices.Add(basePoint);
                    vertices.Add(basePoint+feather*.47f+Vector3.up*.05f);
                    vertices.Add(basePoint+feather);
                    vertices.Add(basePoint+feather*.78f-Vector3.up*.055f);
                    vertices.Add(basePoint+feather*.25f-Vector3.up*.045f);
                    for(int vertex=0;vertex<5;vertex++)vertices.Add(vertices[start+vertex]+Vector3.forward*.012f);
                    for(int triangle=0;triangle<front.Length;triangle+=3)
                    {
                        triangles.Add(start+front[triangle]);
                        triangles.Add(start+front[triangle+1]);
                        triangles.Add(start+front[triangle+2]);
                        triangles.Add(start+5+front[triangle]);
                        triangles.Add(start+5+front[triangle+2]);
                        triangles.Add(start+5+front[triangle+1]);
                    }
                }
                MeshPart(rig.TorsoKit,"Tapered feathers",vertices.ToArray(),triangles.ToArray(),ivory);
            }
        }
    }
}
