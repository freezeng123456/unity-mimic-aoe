using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void SpanishTown103()
            {
                float height=2.37f+age*.09f;
                Hall(new Vector3(0,0,d*.16f),w*.78f,d*.64f,height,true);
                Arcade(new Vector3(0,.22f,-d*.61f),w*1.56f,.65f,1.13f,3);
                var lintel=new ArchitecturalGeometry();
                var clay=ArchitecturalMaterials.Get(S.Plaster,new Color(.66f,.36f,.25f));
                lintel.Box(new Vector3(0,1.545f,-d*.61f-.34f),new Vector3(w*1.59f,.16f,.16f),clay);
                for(int x=-2;x<=2;x++)
                    lintel.Box(new Vector3(x*w*.31f,.245f,-d*.82f),new Vector3(w*.28f,.055f,d*.19f),trim);
                Feature(lintel,"Spanish civic gallery cornice and paving",1);
                foreach(int side in new[]{-1,1})
                {
                    var tower=new Vector3(side*w*.72f,.23f,d*.18f);
                    float towerWidth=w*.22f,towerDepth=d*.24f,towerHeight=height+(side<0?.72f:.32f);
                    wall.Box(tower+Vector3.up*(towerHeight*.5f),new Vector3(towerWidth*2,towerHeight,towerDepth*2),facade);
                    Cornice(tower+Vector3.up*(towerHeight-.11f),towerWidth+.05f,towerDepth+.05f,.15f,trim);
                    Window(tower+new Vector3(0,towerHeight-.50f,-towerDepth-.025f),Mathf.Min(.40f,towerWidth),.55f,0,true);
                    Roof(tower+Vector3.up*towerHeight,towerWidth+.055f,towerDepth+.055f,.38f,2);
                }
                ReadableEaves085(new Vector3(0,height+.275f,d*.16f),w*.78f+.05f,d*.64f+.05f);
                Flag(new Vector3(w*.83f,2.83f,-d*.28f));
            }

            void SpanishChurch103()
            {
                Hall(new Vector3(0,0,d*.15f),w*.66f,d*.72f,2.37f,true);
                Hall(new Vector3(0,0,d*.77f),w*.42f,d*.21f,1.84f,false);
                var front=new Vector3(0,.23f,-d*.66f);
                float width=w*.56f;
                wall.Box(front+Vector3.up*1.36f,new Vector3(width*2,2.72f,.37f),facade);
                Door(front+new Vector3(0,0,-.205f),.73f,1.46f,0,true);
                foreach(int side in new[]{-1,1})
                    wall.Box(front+new Vector3(side*width*.82f,1.18f,-.22f),new Vector3(.20f,2.34f,.22f),trim);
                var bellWall=new ArchitecturalGeometry();
                bellWall.Arch(front+new Vector3(0,2.68f,0),width*1.65f,.70f,.43f,.17f,.40f,facade,16);
                bellWall.Lathe(front+new Vector3(0,2.93f,-.02f),
                    new[]{new Vector2(.19f,0),new Vector2(.17f,.065f),new Vector2(.10f,.13f),new Vector2(.08f,.28f),new Vector2(.023f,.32f)},brass,16);
                bellWall.Beam(front+new Vector3(0,3.21f,-.02f),front+new Vector3(0,3.58f,-.02f),.045f,.045f,iron);
                Feature(bellWall,"Spanish mission bell wall",2);
                Pediment(front+new Vector3(0,3.73f,0),width*.86f,.25f,.37f);
                var cross=new ArchitecturalGeometry();
                cross.Beam(front+Vector3.up*3.99f,front+Vector3.up*4.50f,.052f,.049f,iron);
                cross.Beam(front+new Vector3(-.18f,4.31f,0),front+new Vector3(.18f,4.31f,0),.049f,.047f,iron);
                Feature(cross,"Spanish mission cross",3);
                Flag(new Vector3(w*.67f,2.82f,-d*.37f));
            }

            void SpanishRecruitmentMission279()
            {
                var lodge=new Vector3(0,0,d*.31f);
                Hall(lodge,w*.85f,d*.53f,1.85f,false);
                Arcade(new Vector3(0,.23f,-d*.24f),w*1.66f,d*.34f,1.36f,3);
                var yard=new ArchitecturalGeometry();
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*w*.66f;
                    yard.Beam(new Vector3(x,.25f,-d*.78f),new Vector3(x,.96f,-d*.78f),.13f,.13f,wood);
                    yard.Beam(new Vector3(x,.25f,-d*.46f),new Vector3(x,.96f,-d*.46f),.13f,.13f,wood);
                    yard.Beam(new Vector3(x,.83f,-d*.86f),new Vector3(x,.83f,-d*.38f),.095f,.11f,wood);
                }
                Feature(yard,"Recruitment Mission hitching rails",1);
                Flag(new Vector3(w*.75f,2.55f,d*.18f));
            }

            void SpanishHouseGrille103(Vector3 hall,float halfWidth,float halfDepth,float height)
            {
                float y=.23f+height*.61f,z=-halfDepth-.044f;
                foreach(int side in new[]{-1,1})
                {
                    float x=side*halfWidth*.66f,span=Mathf.Min(.24f,halfWidth*.27f);
                    detail.Box(hall+new Vector3(x,y-.27f,z),new Vector3(span*1.54f,.079f,.13f),trim);
                    for(int bar=-1;bar<=1;bar++)
                        detail.Box(hall+new Vector3(x+bar*span*.42f,y,z-.017f),new Vector3(.025f,.50f,.025f),iron);
                    detail.Box(hall+new Vector3(x,y,z-.025f),new Vector3(span*1.35f,.035f,.028f),iron);
                }
            }
        }
    }
}
