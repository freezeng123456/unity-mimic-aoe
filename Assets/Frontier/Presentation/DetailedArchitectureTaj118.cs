using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        private sealed partial class Builder
        {
            void TajMahal118()
            {
                var marble=ArchitecturalMaterials.Get(S.Porcelain,new Color(.93f,.92f,.85f));
                var trimMarble=ArchitecturalMaterials.Get(S.Plaster,new Color(.81f,.82f,.76f));
                var inlay=ArchitecturalMaterials.Get(S.Stone,new Color(.42f,.50f,.47f));
                var recess=ArchitecturalMaterials.Get(S.Plaster,new Color(.19f,.25f,.22f));
                var lawn=ArchitecturalMaterials.Get(S.Earth,new Color(.31f,.40f,.24f));
                var pool=ArchitecturalMaterials.Get(S.Glass,new Color(.34f,.63f,.66f));
                const float hallZ=.48f;

                ground.Box(new Vector3(0,.27f,hallZ),new Vector3(w*1.57f,.10f,d*1.38f),trimMarble);
                ground.Box(new Vector3(0,.355f,hallZ),new Vector3(w*1.44f,.10f,d*1.25f),marble);
                ground.Box(new Vector3(0,.40f,hallZ),new Vector3(w*1.40f,.055f,d*1.20f),trimMarble);
                ground.Box(new Vector3(0,.267f,-d*.57f),new Vector3(w*.48f,.076f,d*.69f),marble);
                ground.Box(new Vector3(0,.314f,-d*.58f),new Vector3(w*.34f,.024f,d*.57f),inlay);
                ground.Box(new Vector3(0,.33f,-d*.58f),new Vector3(w*.27f,.012f,d*.51f),pool);
                for(int side=-1;side<=1;side+=2)
                {
                    ground.Box(new Vector3(side*w*.51f,.249f,-d*.59f),new Vector3(w*.44f,.043f,d*.61f),lawn);
                    for(int row=0;row<3;row++)
                    {
                        var p=new Vector3(side*w*.45f,.30f,-d*(.37f+.205f*row));
                        detail.Cylinder(p,.078f,.09f,lawn,8);
                    }
                    for(int end=-1;end<=1;end+=2)
                        TajMinaret118(new Vector3(side*w*.79f,.30f,end*d*.79f),marble,trimMarble);
                }

                var hall=new Vector3(0,.43f,hallZ);
                const float hallHeight=1.70f;
                float halfX=w*.44f,halfZ=d*.37f,chamfer=.24f;
                var rim=new[]{
                    new Vector3(-halfX+chamfer,0,-halfZ),new Vector3(-halfX,0,-halfZ+chamfer),
                    new Vector3(-halfX,0,halfZ-chamfer),new Vector3(-halfX+chamfer,0,halfZ),
                    new Vector3(halfX-chamfer,0,halfZ),new Vector3(halfX,0,halfZ-chamfer),
                    new Vector3(halfX,0,-halfZ+chamfer),new Vector3(halfX-chamfer,0,-halfZ)};
                for(int i=0;i<rim.Length;i++)
                {
                    var a=hall+rim[i];
                    var b=hall+rim[(i+1)%rim.Length];
                    var up=Vector3.up*hallHeight;
                    wall.Quad(b,b+up,a+up,a,marble,.76f);
                    detail.Beam(a+Vector3.up*.09f,a+Vector3.up*(hallHeight-.09f),.04f,.04f,trimMarble);
                    roof.Triangle(hall+up,a+up,b+up,marble);
                }

                for(int direction=0;direction<4;direction++)
                {
                    var rotation=Quaternion.Euler(0,90*direction,0);
                    float depth=direction%2==0?halfZ:halfX;
                    var facadePoint=hall+rotation*new Vector3(0,0,-depth-.012f);
                    TajPortal118(facadePoint,rotation,.84f,1.00f,.37f,marble,recess);
                    foreach(int side in new[]{-1,1})
                    {
                        var panel=facadePoint+rotation*new Vector3(side*.61f,.80f,-.024f);
                        detail.Box(panel,new Vector3(.15f,.47f,.021f),trimMarble,rotation);
                        detail.Box(panel+rotation*new Vector3(0,0,-.014f),new Vector3(.08f,.33f,.020f),inlay,rotation);
                    }
                }

                var roofCenter=hall+Vector3.up*hallHeight;
                roof.Lathe(roofCenter,new[]{new Vector2(.55f,0),new Vector2(.62f,.08f),new Vector2(.60f,.13f),
                    new Vector2(.51f,.17f),new Vector2(.51f,.43f),new Vector2(.56f,.46f)},marble,20);
                IndiaCanopy117(roofCenter+Vector3.up*.46f,.79f,1.14f,marble);
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})
                    TajChhatri118(roofCenter+new Vector3(side*halfX*.75f,.02f,end*halfZ*.74f),.18f,.20f,marble,trimMarble);
                Steps(new Vector3(0,.28f,hallZ-halfZ-.13f),w*.34f,.35f);
                Flag(new Vector3(w*.64f,.42f,hallZ-d*.40f));
            }

            void TajMinaret118(Vector3 center,Material marble,Material trimMarble)
            {
                wall.Lathe(center,new[]{new Vector2(.23f,0),new Vector2(.23f,.13f),new Vector2(.17f,.23f),
                    new Vector2(.139f,1.12f),new Vector2(.117f,1.97f),new Vector2(.097f,2.54f)},marble,12);
                foreach(float y in new[]{1.10f,1.95f,2.54f})
                    roof.Lathe(center+Vector3.up*y,new[]{new Vector2(.13f,-.045f),new Vector2(.178f,.02f),
                        new Vector2(.178f,.075f),new Vector2(.111f,.09f)},trimMarble,12);
                TajChhatri118(center+Vector3.up*2.61f,.13f,.23f,marble,trimMarble);
            }

            void TajChhatri118(Vector3 center,float radius,float height,Material marble,Material trimMarble)
            {
                roof.Lathe(center,new[]{new Vector2(radius*.91f,0),new Vector2(radius,.033f),
                    new Vector2(radius*.85f,.065f)},trimMarble,10);
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})
                {
                    var foot=center+new Vector3(side*radius*.46f,.05f,end*radius*.46f);
                    wall.Beam(foot,foot+Vector3.up*height,.035f,.035f,marble);
                }
                roof.Lathe(center+Vector3.up*(height+.04f),new[]{new Vector2(radius*.81f,0),
                    new Vector2(radius*1.04f,.033f),new Vector2(radius*.96f,.087f),
                    new Vector2(radius*.60f,.153f),new Vector2(radius*.16f,.212f),
                    new Vector2(.010f,.249f),new Vector2(0,.277f)},marble,12);
            }

            void TajPortal118(Vector3 center,Quaternion rotation,float width,float spring,float rise,Material marble,Material inlay)
            {
                float radius=width*.5f;
                Vector3 Point(float x,float y,float z)=>center+rotation*new Vector3(x,y,z);
                var recess=Point(0,spring,-.035f);
                detail.Quad(Point(-radius,0,-.035f),Point(-radius,spring,-.035f),
                    Point(radius,spring,-.035f),Point(radius,0,-.035f),inlay);
                const int segments=16;
                for(int i=0;i<segments;i++)
                {
                    float a=i*Mathf.PI/segments,b=(i+1)*Mathf.PI/segments;
                    Vector3 Arch(float t,float edge,float z)=>Point(Mathf.Cos(t)*(radius+edge),spring+
                        Mathf.Sin(t)*(rise+edge)+Mathf.Sin(t)*.082f*(1-Mathf.Abs(Mathf.Cos(t))),z);
                    var innerA=Arch(a,0,-.102f);
                    var innerB=Arch(b,0,-.102f);
                    wall.Quad(innerB,Arch(b,.093f,-.102f),Arch(a,.093f,-.102f),innerA,marble);
                    wall.Quad(innerA,Arch(a,0,-.035f),Arch(b,0,-.035f),innerB,marble);
                    detail.Triangle(recess,Arch(b,0,-.035f),Arch(a,0,-.035f),inlay);
                }
                foreach(int side in new[]{-1,1})
                    wall.Box(Point(side*(radius+.045f),spring*.5f,-.063f),new Vector3(.09f,spring,.088f),marble,rotation);
            }
        }
    }
}
