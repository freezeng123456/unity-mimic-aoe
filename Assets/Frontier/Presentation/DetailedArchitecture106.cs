using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void SwedishTorp106()
            {
                float height=1.37f;
                float halfWidth=w*.85f,halfDepth=d*.75f;
                var cottage=new Vector3(0,0,d*.09f);
                Hall(cottage,halfWidth,halfDepth,height,false,false);
                SwedishTimber106(cottage,halfWidth,halfDepth,height);
                var eaves=cottage+Vector3.up*(height+.27f);
                float rise=halfWidth*.88f;
                GableRoof(eaves,halfWidth+.12f,halfDepth+.12f,rise,roofMat);
                SwedishGableTrim106(eaves,halfWidth+.12f,halfDepth+.14f,rise);
                Chimney(cottage+new Vector3(halfWidth*.55f,height+rise*.85f,halfDepth*.37f),.22f,.62f);
                Steps(cottage+new Vector3(0,.22f,-halfDepth-.085f),.49f,.24f);

                var firewood=new ArchitecturalGeometry();
                var cut=ArchitecturalMaterials.Get(S.Wood,new Color(.72f,.58f,.39f));
                float z=cottage.z-halfDepth-.085f;
                for(int row=0;row<3;row++)for(int log=0;log<3-row;log++)
                    firewood.Cylinder(new Vector3(-halfWidth+.16f+log*.15f+row*.075f,.30f+row*.13f,z),
                        .078f,.29f,cut,8,Quaternion.Euler(90,0,0));
                Feature(firewood,"Torp split firewood",3);
            }

            void SwedishTown106()
            {
                var hall=new Vector3(0,0,d*.13f);
                float halfWidth=w*.69f,halfDepth=d*.64f,height=2.22f+age*.10f;
                Hall(hall,halfWidth,halfDepth,height,true,false);
                SwedishTimber106(hall,halfWidth,halfDepth,height);
                var eaves=hall+Vector3.up*(height+.27f);
                GableRoof(eaves,halfWidth+.16f,halfDepth+.16f,1.25f,roofMat);
                SwedishGableTrim106(eaves,halfWidth+.16f,halfDepth+.18f,1.25f);

                var bellTower=new Vector3(0,height+1.04f,d*.13f);
                float towerWidth=w*.19f;
                wall.Box(bellTower+Vector3.up*.42f,new Vector3(towerWidth*2,.84f,towerWidth*2),facade);
                foreach(int side in new[]{-1,1})
                    Window(bellTower+new Vector3(0,.41f,side*(towerWidth+.02f)),towerWidth,.49f,side==1?180:0,true);
                Cornice(bellTower+Vector3.up*.80f,towerWidth+.03f,towerWidth+.03f,.11f,trim);
                HipRoof(bellTower+Vector3.up*.90f,towerWidth+.09f,towerWidth+.09f,.65f,.14f,roofMat);
                Finial(bellTower+Vector3.up*1.57f);
                Porch(new Vector3(0,.24f,-d*.60f),w*.31f,.52f,1.4f);
                Flag(new Vector3(w*.77f,2.72f,-d*.42f));
            }

            void SwedishTimber106(Vector3 building,float halfWidth,float halfDepth,float height)
            {
                var logs=new ArchitecturalGeometry();
                float bottom=.30f,top=.23f+height-.075f;
                foreach(int side in new[]{-1,1})
                {
                    for(float y=bottom;y<top;y+=.23f)
                    {
                        float cap=(Mathf.RoundToInt(y/.23f)%2==0)?.13f:.08f;
                        logs.Box(building+new Vector3(side*(halfWidth-.01f),y,0),
                            new Vector3(.087f,.10f,halfDepth*2+cap),facade);
                    }
                    foreach(int end in new[]{-1,1})
                        logs.Box(building+new Vector3(side*halfWidth,(bottom+top)*.5f,end*halfDepth),
                            new Vector3(.099f,top-bottom+.10f,.099f),trim);
                }
                Feature(logs,"Swedish painted timber and pale corner boards",1);
            }

            void SwedishGableTrim106(Vector3 eaves,float halfWidth,float halfDepth,float rise)
            {
                var verge=new ArchitecturalGeometry();
                foreach(int side in new[]{-1,1})
                {
                    float z=side*halfDepth;
                    foreach(int slope in new[]{-1,1})
                        verge.Beam(eaves+new Vector3(slope*halfWidth,.015f,z),
                            eaves+new Vector3(0,rise+.015f,z),.095f,.070f,trim);
                }
                Feature(verge,"Pale Swedish gable verge",2);
            }
        }
    }
}
