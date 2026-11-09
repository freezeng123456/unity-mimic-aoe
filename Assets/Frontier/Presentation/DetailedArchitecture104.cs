using UnityEngine;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void GermanTown104()
            {
                float height=2.47f+age*.075f;
                var hall=new Vector3(-w*.16f,0,d*.11f);
                float hallWidth=w*.68f,hallDepth=d*.74f;
                Hall(hall,hallWidth,hallDepth,height,true);
                GermanTimber104(hall,hallWidth,hallDepth,height);
                ReadableEaves085(hall+Vector3.up*(height+.275f),hallWidth+.065f,hallDepth+.065f);

                var tower=new Vector3(w*.57f,.23f,-d*.34f);
                float towerWidth=w*.249f,towerDepth=d*.29f,towerHeight=height+.72f;
                wall.Box(tower+Vector3.up*(towerHeight*.5f),new Vector3(towerWidth*2,towerHeight,towerDepth*2),facade);
                Cornice(tower+Vector3.up*.18f,towerWidth+.055f,towerDepth+.055f,.16f,stone);
                Cornice(tower+Vector3.up*(towerHeight-.10f),towerWidth+.06f,towerDepth+.063f,.13f,wood);
                Door(tower+new Vector3(0,0,-towerDepth-.021f),.60f,1.34f,0,true);
                var clockwork=new ArchitecturalGeometry();
                float front=-towerDepth-.037f,clockHeight=towerHeight-.55f;
                clockwork.Cylinder(tower+new Vector3(0,clockHeight,front),.255f,.046f,dark,24,Quaternion.Euler(90,0,0));
                clockwork.Cylinder(tower+new Vector3(0,clockHeight,front-.030f),.209f,.023f,trim,24,Quaternion.Euler(90,0,0));
                clockwork.Beam(tower+new Vector3(0,clockHeight,front-.048f),tower+new Vector3(0,clockHeight+.156f,front-.048f),.026f,.022f,iron);
                clockwork.Beam(tower+new Vector3(0,clockHeight,front-.048f),tower+new Vector3(.111f,clockHeight-.057f,front-.048f),.028f,.021f,iron);
                for(int mark=0;mark<4;mark++)
                {
                    float theta=mark*Mathf.PI*.5f;
                    clockwork.Box(tower+new Vector3(Mathf.Cos(theta)*.178f,clockHeight+Mathf.Sin(theta)*.178f,front-.051f),new Vector3(.026f,.026f,.016f),brass);
                }
                Feature(clockwork,"German civic tower clock",3);
                var roofBase=tower+Vector3.up*towerHeight;
                HipRoof(roofBase,towerWidth+.075f,towerDepth+.075f,.75f,.23f,roofMat);
                if(age>=2)Finial(roofBase+Vector3.up*.78f);
                Flag(new Vector3(w*.75f,2.95f,d*.39f));
                Steps(hall+new Vector3(0,.22f,-hallDepth-.06f),.79f,.46f);
            }

            void GermanTimber104(Vector3 hall,float halfWidth,float halfDepth,float height)
            {
                var timber=new ArchitecturalGeometry();
                float baseY=.23f+height*.53f,topY=.23f+height-.12f,z=-(halfDepth+.054f);
                timber.Box(hall+new Vector3(0,baseY,z),new Vector3(halfWidth*1.98f,.092f,.098f),wood);
                foreach(int side in new[]{-1,1})
                {
                    float outer=side*(halfWidth-.053f);
                    timber.Box(hall+new Vector3(outer,(baseY+topY)*.5f,z),new Vector3(.11f,topY-baseY,.102f),wood);
                    timber.Beam(hall+new Vector3(outer,baseY+.05f,z),hall+new Vector3(side*halfWidth*.37f,topY,z),.104f,.089f,wood);
                    timber.Beam(hall+new Vector3(side*halfWidth*.39f,baseY+.05f,z),hall+new Vector3(outer,topY,z),.083f,.071f,wood);
                }
                timber.Box(hall+new Vector3(0,topY,z),new Vector3(halfWidth*1.98f,.086f,.098f),wood);
                Feature(timber,"German half-timber framing",3);
            }
        }
    }
}
