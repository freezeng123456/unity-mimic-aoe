using UnityEngine;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void DanishCustomsHall()
            {
                var hall=new Vector3(0,0,d*.21f);
                Hall(hall,w*.79f,d*.65f,1.64f);
                var platform=new ArchitecturalGeometry();
                platform.Box(new Vector3(0,.25f,-d*.56f),new Vector3(w*1.62f,.12f,d*.63f),wood);
                for(int i=-1;i<=1;i++)
                    platform.Box(new Vector3(i*.18f,.23f,-d*.87f),new Vector3(.16f,.065f,.33f),trim);
                Feature(platform,"Customs receiving deck",0);
                var post=new Vector3(-w*.54f,.31f,-d*.63f);
                detail.Beam(post,post+Vector3.up*1.6f,.095f,.095f,wood);
                detail.Beam(post+Vector3.up*1.54f,post+new Vector3(.64f,1.54f,0),.061f,.072f,wood);
                detail.Box(post+new Vector3(.40f,1.33f,0),new Vector3(.48f,.23f,.049f),team);
                Barrel(new Vector3(-w*.61f,.32f,-d*.49f),.18f,.56f);
                Crate(new Vector3(w*.54f,.31f,-d*.61f),.48f,.38f,.41f);
            }

            void DanishFortifiedRoundChurch()
            {
                float radius=Mathf.Min(w,d)*.79f;
                var center=new Vector3(0,0,.17f);
                wall.Cylinder(center+Vector3.up*.43f,radius+.11f,.39f,stone,24);
                wall.Cylinder(center+Vector3.up*1.20f,radius,1.46f,facade,24);
                wall.Cylinder(center+Vector3.up*1.96f,radius+.07f,.15f,trim,24);
                roof.Lathe(center,new[]
                {
                    new Vector2(radius+.13f,1.95f),
                    new Vector2(radius+.12f,2.06f),
                    new Vector2(radius*.74f,2.26f),
                    new Vector2(radius*.38f,2.64f),
                    new Vector2(.074f,2.97f)
                },roofMat,28);
                var cross=center+Vector3.up*3.10f;
                roof.Box(cross,new Vector3(.055f,.31f,.055f),iron);
                roof.Box(cross+Vector3.up*.05f,new Vector3(.22f,.055f,.053f),iron);
                float front=center.z-radius-.02f;
                float door=.27f;
                wall.Box(new Vector3(0,.66f,front),new Vector3(door*2,.77f,.048f),dark);
                foreach(int side in new[]{-1,1})
                    detail.Box(new Vector3(side*(door+.047f),.67f,front-.012f),new Vector3(.09f,.85f,.067f),trim);
                detail.Box(new Vector3(0,1.10f,front-.012f),new Vector3(.72f,.145f,.067f),trim);
                for(int i=0;i<6;i++)
                {
                    float angle=(i+.5f)*Mathf.PI/3;
                    var direction=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    var rotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
                    var window=center+direction*(radius+.012f)+Vector3.up*1.55f;
                    detail.Box(window,new Vector3(.18f,.33f,.043f),trim,rotation);
                    detail.Box(window+direction*.026f,new Vector3(.082f,.24f,.029f),dark,rotation);
                }
                highest=Mathf.Max(highest,3.28f);
            }
        }
    }
}
