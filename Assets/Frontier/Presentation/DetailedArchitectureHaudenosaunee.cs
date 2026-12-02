using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void HaudBarkHall()
            {
                bool relay=entity.def.id==World.HaudRelay;
                bool yard=entity.def.id==World.HaudYard;
                bool civic=entity.def.id=="town";
                float halfWidth=w*(yard?.63f:.84f);
                float halfDepth=d*(relay?.61f:yard?.54f:.86f);
                float centerZ=relay||yard?d*.25f:0;
                float eave=civic?1.48f:relay?1.05f:1.32f;
                float rise=civic?1.26f:relay?.72f:1.02f;
                float front=centerZ-halfDepth,rear=centerZ+halfDepth;
                var bark=BuildingMaterial(S.Wood,new Color(.49f,.39f,.29f));
                var barkPale=BuildingMaterial(S.Wood,new Color(.59f,.48f,.35f));
                var elm=BuildingMaterial(S.Wood,new Color(.31f,.24f,.17f));

                Vector3 Curve(float theta,float z)=>new Vector3(Mathf.Cos(theta)*halfWidth,eave+Mathf.Sin(theta)*rise,z);
                const int ribs=12;
                for(int segment=0;segment<ribs;segment++)
                {
                    float a=segment*Mathf.PI/ribs,b=(segment+1)*Mathf.PI/ribs;
                    for(int panel=0;panel<5;panel++)
                    {
                        float near=Mathf.Lerp(front-.08f,rear+.08f,panel/5f);
                        float far=Mathf.Lerp(front-.08f,rear+.08f,(panel+1)/5f);
                        roof.Quad(Curve(a,near),Curve(b,near),Curve(b,far),Curve(a,far),
                            (panel+segment)%3==0?barkPale:bark);
                        if(panel==0||panel==4)
                        {
                            float end=panel==0?front:rear;
                            var edge=new Vector3(0,eave,end);
                            if(panel==0)wall.Triangle(edge,Curve(b,end),Curve(a,end),bark);
                            else wall.Triangle(edge,Curve(a,end),Curve(b,end),bark);
                        }
                    }
                    for(int i=0;i<4;i++)
                    {
                        float z=Mathf.Lerp(front-.075f,rear+.075f,i/3f);
                        roof.Beam(Curve(a,z),Curve(b,z),.047f,.052f,elm);
                    }
                }

                float wallHeight=eave-.23f;
                foreach(int side in new[]{-1,1})
                {
                    float x=halfWidth*side;
                    wall.Box(new Vector3(x,.23f+wallHeight*.5f,centerZ),new Vector3(.12f,wallHeight,halfDepth*2),bark);
                    for(int i=0;i<7;i++)
                    {
                        float z=Mathf.Lerp(front,rear,i/6f);
                        detail.Beam(new Vector3(x,.24f,z),new Vector3(x,eave,z),.055f,.045f,elm);
                    }
                    float zEnd=side<0?front:rear;
                    wall.Box(new Vector3(0,.23f+wallHeight*.5f,zEnd),
                        new Vector3(halfWidth*2,wallHeight,.12f),barkPale);
                    float doorHeight=Mathf.Min(1.17f,wallHeight);
                    detail.Box(new Vector3(0,.23f+doorHeight*.5f,zEnd+.072f*side),
                        new Vector3(.63f,doorHeight,.027f),dark);
                    foreach(int upright in new[]{-1,1})
                        detail.Beam(new Vector3(upright*.39f,.23f,zEnd+.091f*side),
                            new Vector3(upright*.39f,eave+.04f,zEnd+.091f*side),.09f,.09f,elm);
                }

                if(relay||yard)
                {
                    ground.Box(new Vector3(0,.25f,-d*.66f),new Vector3(w*1.65f,.105f,d*.63f),elm);
                    Crate(new Vector3(-w*.55f,.30f,-d*.60f),.47f,.39f,.44f);
                    Barrel(new Vector3(w*.51f,.30f,-d*.67f),.17f,.49f);
                    detail.Box(new Vector3(-w*.58f,eave+.19f,front-.08f),new Vector3(.33f,.34f,.045f),team);
                }
                else if(civic||entity.def.id==World.HaudLodge)
                {
                    Flag(new Vector3(halfWidth*.73f,eave+.46f,front+.06f));
                    detail.Beam(new Vector3(-w*.83f,.28f,front-.13f),new Vector3(-w*.83f,1.02f,front-.13f),.08f,.08f,elm);
                }
                AddHallConstruction(new Vector3(0,0,centerZ),halfWidth,halfDepth,wallHeight,rise);
                highest=Mathf.Max(highest,eave+rise+.17f);
            }
        }
    }
}
