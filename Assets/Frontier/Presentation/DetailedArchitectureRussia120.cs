using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool Russian=>civ=="russia";
            Material RussianLog120=>ArchitecturalMaterials.Get(S.Wood,new Color(.49f,.33f,.19f));
            Material RussianEnd120=>ArchitecturalMaterials.Get(S.Wood,new Color(.67f,.51f,.33f));
            Material RussianCut120=>ArchitecturalMaterials.Get(S.Wood,new Color(.76f,.65f,.45f));
            Material RussianShingle120=>ArchitecturalMaterials.Get(S.Wood,new Color(.29f,.37f,.31f));
            Material RussianPaint120=>ArchitecturalMaterials.Get(S.Wood,new Color(.29f,.47f,.41f));

            void RussianBlockhouse120()
            {
                var tower=new Vector3(0,.23f,d*.28f);
                float towerWidth=w*.60f,towerDepth=d*.57f;
                float towerHeight=1.79f+(age>=3?.20f:0),galleryHeight=age>=4?1.04f:.87f;
                RussianLogHall120(tower,towerWidth,towerDepth,towerHeight,age>=3);
                var gallery=tower+Vector3.up*towerHeight;
                float galleryWidth=towerWidth+w*.13f,galleryDepth=towerDepth+d*.14f;
                RussianLogHall120(gallery,galleryWidth,galleryDepth,galleryHeight,false);
                Cornice(gallery+Vector3.up*.07f,galleryWidth+.045f,galleryDepth+.045f,.16f,wood);
                foreach(int side in new[]{-1,1})foreach(float offset in new[]{-.48f,.48f})
                {
                    var front=gallery+new Vector3(offset*galleryWidth,galleryHeight*.56f,side*(galleryDepth+.023f));
                    var flank=gallery+new Vector3(side*(galleryWidth+.023f),galleryHeight*.56f,offset*galleryDepth);
                    RussianLoophole120(front,side>0?180:0);
                    RussianLoophole120(flank,side>0?-90:90);
                }
                var tent=gallery+Vector3.up*galleryHeight;
                RussianTent120(tent,galleryWidth+.11f,galleryDepth+.11f,age>=4?1.27f:1.04f);
                Flag(tent+new Vector3(galleryWidth*.67f,.32f,-galleryDepth*.70f));

                var entry=new Vector3(0,.23f,-d*.36f);
                float entryWidth=w*.37f,entryDepth=d*.29f;
                RussianLogHall120(entry,entryWidth,entryDepth,1.31f,false);
                Door(entry+new Vector3(0,0,-entryDepth-.016f),w*.48f,.98f,0,false);
                RussianGable120(entry+Vector3.up*1.31f,entryWidth+.07f,entryDepth+.095f,.45f);
                Steps(entry+new Vector3(0,0,-entryDepth-.06f),w*.54f,d*.17f);

                var palisade=new ArchitecturalGeometry();
                foreach(int side in new[]{-1,1})
                {
                    for(int i=0;i<6;i++)
                    {
                        float z=Mathf.Lerp(-d*.85f,d*.16f,i/5f);
                        float top=(age>=3?1.27f:1.08f)+(i%3)*.035f;
                        var post=new Vector3(side*w*.90f,.23f,z);
                        palisade.Lathe(post,new[]{new Vector2(.079f,0),new Vector2(.084f,top-.17f),
                            new Vector2(.013f,top)},i%2==0?RussianLog120:RussianEnd120,6);
                    }
                    palisade.Beam(new Vector3(side*w*.83f,.84f,-d*.85f),new Vector3(side*w*.83f,.84f,d*.17f),.11f,.10f,wood);
                    Barrel(new Vector3(side*w*.62f,.23f,-d*.77f),.14f,.39f);
                }
                Feature(palisade,"Ostrog pointed stockade and braces",3);
            }

            void RussianTown120()
            {
                float height=1.99f+(age>=3?.28f:0);
                var hall=new Vector3(-w*.13f,.23f,d*.15f);
                float hallWidth=w*.73f,hallDepth=d*.63f;
                RussianLogHall120(hall,hallWidth,hallDepth,height,age>=3);
                RussianGable120(hall+Vector3.up*height,hallWidth+.13f,hallDepth+.14f,1.03f);
                var entrance=hall+new Vector3(0,0,-hallDepth-.015f);
                Door(entrance,w*.29f,1.23f,0,false);
                Steps(entrance,w*.38f,d*.16f);
                for(int side=-1;side<=1;side+=2)
                    RussianWindow120(entrance+new Vector3(side*w*.40f,1.29f,0),w*.25f,.55f);

                var tower=new Vector3(w*.61f,.23f,d*.34f);
                float towerWidth=w*.24f,towerDepth=d*.26f,belfryY=height+.87f;
                RussianLogHall120(tower,towerWidth,towerDepth,belfryY,age>=3);
                var belfry=tower+Vector3.up*belfryY;
                roof.Box(belfry,new Vector3(towerWidth*2.24f,.15f,towerDepth*2.19f),RussianEnd120);
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                    wall.Box(belfry+new Vector3(x*towerWidth*.85f,.35f,z*towerDepth*.82f),new Vector3(.10f,.70f,.10f),RussianEnd120);
                detail.Lathe(belfry+Vector3.up*.15f,new[]{new Vector2(.17f,0),new Vector2(.16f,.085f),
                    new Vector2(.10f,.21f),new Vector2(.055f,.33f)},brass,12);
                detail.Beam(belfry+Vector3.up*.44f,belfry+Vector3.up*.69f,.038f,.038f,wood);
                RussianTent120(belfry+Vector3.up*.72f,towerWidth+.10f,towerDepth+.10f,age>=4?1.06f:.86f);
                Flag(belfry+new Vector3(-towerWidth*.62f,.28f,-towerDepth*.73f));
            }

            void RussianHouse120()
            {
                var hall=new Vector3(0,.23f,d*.13f);
                float height=1.57f+(age>=3?.12f:0),halfWidth=w*.77f,halfDepth=d*.62f;
                RussianLogHall120(hall,halfWidth,halfDepth,height,age>=3);
                RussianGable120(hall+Vector3.up*height,halfWidth+.15f,halfDepth+.16f,.81f);
                var front=hall+new Vector3(0,0,-halfDepth-.018f);
                Door(front+Vector3.left*(halfWidth*.51f),halfWidth*.61f,.93f,0,false);
                RussianWindow120(front+new Vector3(halfWidth*.46f,1.02f,0),halfWidth*.60f,.47f);
                Steps(front+Vector3.left*(halfWidth*.51f),halfWidth*.70f,d*.19f);
                Chimney(hall+new Vector3(halfWidth*.54f,height+.31f,halfDepth*.39f),.19f,.53f);
                Flag(new Vector3(-w*.76f,.44f,-d*.68f));
            }

            void RussianMarket120()
            {
                var rear=new Vector3(0,.23f,d*.39f);
                float halfWidth=w*.77f,halfDepth=d*.35f;
                RussianLogHall120(rear,halfWidth,halfDepth,1.63f,false);
                RussianGable120(rear+Vector3.up*1.63f,halfWidth+.085f,halfDepth+.12f,.76f);
                for(int side=-1;side<=1;side+=2)
                {
                    var stall=new Vector3(side*w*.47f,.23f,-d*.46f);
                    Awning(stall+Vector3.up*1.32f,w*.35f,d*.28f);
                    detail.Box(stall+Vector3.up*.51f,new Vector3(w*.69f,.13f,d*.43f),RussianEnd120);
                    Crate(stall+new Vector3(-w*.12f,.57f,0),.24f,.16f,.23f);
                    Barrel(stall+new Vector3(w*.12f,.57f,.012f),.13f,.26f);
                }
                Flag(new Vector3(-w*.72f,1.15f,d*.05f));
            }

            void RussianLogHall120(Vector3 p,float hw,float hd,float height,bool masonryFoot)
            {
                float foot=masonryFoot?.34f:0;
                var timber=RussianLog120;var cutEnd=RussianEnd120;
                wall.Box(p+Vector3.up*(height*.5f),new Vector3(hw*2,height,hd*2),timber);
                if(masonryFoot)
                    wall.Box(p+Vector3.up*(foot*.5f),new Vector3(hw*2+.06f,foot,hd*2+.06f),stone);
                int courses=Mathf.Max(2,Mathf.CeilToInt((height-foot)/.20f));
                float courseHeight=(height-foot)/courses;
                float radius=courseHeight*.49f;
                var xRotation=Quaternion.Euler(0,0,90);var zRotation=Quaternion.Euler(90,0,0);
                for(int n=0;n<courses;n++)
                {
                    float y=foot+(n+.5f)*courseHeight;
                    bool cross=n%2==0;
                    float xLength=hw+(cross?.075f:.0125f),zLength=hd+(cross?.0125f:.075f);
                    var xProfile=new[]{new Vector2(radius,-xLength),new Vector2(radius,xLength)};
                    var zProfile=new[]{new Vector2(radius,-zLength),new Vector2(radius,zLength)};
                    foreach(int side in new[]{-1,1})
                    {
                        var front=p+new Vector3(0,y,side*hd);
                        var flank=p+new Vector3(side*hw,y,0);
                        wall.Lathe(front,xProfile,timber,6,xRotation);
                        wall.Lathe(flank,zProfile,timber,6,zRotation);
                        for(int end=-1;end<=1;end+=2)
                        {
                            var cut=cross?front+Vector3.right*(end*xLength):flank+Vector3.forward*(end*zLength);
                            var normal=cross?Vector3.right*end:Vector3.forward*end;
                            var axis=cross?Vector3.up:Vector3.right;
                            var sideways=Vector3.Cross(normal,axis);
                            Vector3 Point(int i)=>cut+(axis*Mathf.Cos(i*Mathf.PI/3)+sideways*Mathf.Sin(i*Mathf.PI/3))*radius;
                            for(int i=0;i<6;i++)wall.Triangle(cut,Point(i),Point(i+1),cutEnd);
                        }
                    }
                }
            }

            void RussianTent120(Vector3 p,float hw,float hd,float rise)
            {
                var material=RussianShingle120;
                RoofFrustum(p,hw,hd,hw*.43f,hd*.43f,rise*.32f,material);
                RoofFrustum(p+Vector3.up*(rise*.32f),hw*.43f,hd*.43f,.035f,.035f,rise*.68f,material);
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    roof.Beam(p+new Vector3(x*hw,0,z*hd),p+new Vector3(x*hw*.43f,rise*.32f,z*hd*.43f),.048f,.043f,RussianEnd120);
                Finial(p+Vector3.up*rise);
            }

            void RussianGable120(Vector3 p,float hw,float hd,float rise)
            {
                GableRoof(p,hw,hd,rise,RussianShingle120);
                highest=Mathf.Max(highest,p.y+rise+.09f);
                foreach(int end in new[]{-1,1})foreach(int side in new[]{-1,1})
                {
                    float z=end*(hd+.019f);
                    roof.Beam(p+new Vector3(side*hw,.025f,z),p+new Vector3(0,rise+.035f,z),.093f,.071f,RussianCut120);
                    roof.Beam(p+new Vector3(side*hw*.90f,.072f,z+end*.04f),p+new Vector3(0,rise-.035f,z+end*.04f),.034f,.039f,RussianPaint120);
                }
            }

            void RussianWindow120(Vector3 p,float width,float height)
            {
                Window(p,width,height,0,false);
                foreach(int side in new[]{-1,1})
                    detail.Box(p+new Vector3(side*(width*.61f+.043f),0,-.085f),new Vector3(width*.20f,height*.91f,.047f),RussianPaint120);
                roof.Triangle(p+new Vector3(-width*.70f,height*.57f,-.115f),p+new Vector3(0,height*.86f,-.115f),
                    p+new Vector3(width*.70f,height*.57f,-.115f),RussianCut120);
            }

            void RussianLoophole120(Vector3 p,float yaw)
            {
                var rotation=Quaternion.Euler(0,yaw,0);
                detail.Box(p,new Vector3(.18f,.36f,.048f),dark,rotation);
                detail.Box(p+rotation*new Vector3(0,-.20f,-.038f),new Vector3(.29f,.077f,.102f),RussianEnd120,rotation);
            }
        }
    }
}
