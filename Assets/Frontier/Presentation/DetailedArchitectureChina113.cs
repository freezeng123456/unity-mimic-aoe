using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            private Material ChinaRed113=>ArchitecturalMaterials.Get(S.Wood,new Color(.70f,.22f,.15f));
            private Material ChinaOxide113=>ArchitecturalMaterials.Get(S.Wood,new Color(.39f,.13f,.10f));
            private Material ChinaJade113=>ArchitecturalMaterials.Get(S.Tile,new Color(.16f,.43f,.35f));
            private Material ChinaBlue113=>ArchitecturalMaterials.Get(S.Tile,new Color(.15f,.33f,.59f));
            private Material ChinaOchre113=>ArchitecturalMaterials.Get(S.Tile,new Color(.83f,.56f,.23f));
            private Material ChinaWhite113=>ArchitecturalMaterials.Get(S.Plaster,new Color(.86f,.84f,.74f));
            private Material ChinaMasonry113=>ArchitecturalMaterials.Get(S.Brick,new Color(.49f,.52f,.51f));
            private Material ChinaSlate113=>ArchitecturalMaterials.Get(S.Tile,new Color(.27f,.32f,.33f));
            private Material ChinaWarmSlate113=>ArchitecturalMaterials.Get(S.Tile,new Color(.37f,.36f,.32f));
            private Material ChinaMortar113=>ArchitecturalMaterials.Get(S.Stone,new Color(.46f,.44f,.38f));
            private Material ChinaPaving113=>ArchitecturalMaterials.Get(S.Stone,new Color(.72f,.67f,.55f));
            private Material ChinaBlueRidge113=>ArchitecturalMaterials.Get(S.Tile,new Color(.24f,.44f,.65f));

            private bool ChinaFoundation113()
            {
                if(entity.def.id==World.TempleOfHeaven)return true;
                bool authored=entity.def.id=="town"&&Chinese||entity.def.id is World.ChineseVillage or World.WarAcademy or
                    World.ChineseCastle or World.SummerPalace or World.PorcelainTower or World.ConfucianAcademy;
                if(authored)ChinaTerrace113(Vector3.zero,w,d,.23f);
                return authored;
            }

            private void ChinaTerrace113(Vector3 origin,float halfWidth,float halfDepth,float height)
            {
                float bevel=Mathf.Min(.19f,Mathf.Min(halfWidth,halfDepth)*.20f);
                var profile=new[]{new Vector2(-.055f,0),new Vector2(0,.23f),new Vector2(0,.51f),
                    new Vector2(-.044f,.66f),new Vector2(-.044f,.75f),new Vector2(-.018f,.84f),new Vector2(-.047f,1)};
                Vector3 Point(int side,int ring)
                {
                    float x=halfWidth+profile[ring].x,z=halfDepth+profile[ring].x;
                    var p=(side%8) switch
                    {
                        0=>new Vector2(-x+bevel,-z),1=>new Vector2(x-bevel,-z),2=>new Vector2(x,-z+bevel),3=>new Vector2(x,z-bevel),
                        4=>new Vector2(x-bevel,z),5=>new Vector2(-x+bevel,z),6=>new Vector2(-x,z-bevel),_=>new Vector2(-x,-z+bevel)
                    };
                    return origin+new Vector3(p.x,profile[ring].y*height,p.y);
                }
                var cap=new Vector3[9];var normals=new Vector3[9];var uv=new Vector2[9];var triangles=new int[24];
                cap[8]=origin+Vector3.up*height;normals[8]=Vector3.up;
                for(int side=0;side<8;side++)
                {
                    for(int ring=0;ring<profile.Length-1;ring++)
                        ground.Quad(Point(side,ring),Point(side,ring+1),Point(side+1,ring+1),Point(side+1,ring),
                            ring==3?ChinaMortar113:ChinaPaving113);
                    cap[side]=Point(side,profile.Length-1);normals[side]=Vector3.up;
                    uv[side]=new Vector2(cap[side].x-origin.x,cap[side].z-origin.z);
                    int face=side*3;triangles[face]=8;triangles[face+1]=(side+1)%8;triangles[face+2]=side;
                }
                ground.AddSurface(cap,normals,uv,triangles,ChinaPaving113);
            }

            private void ChinaPavers113(float width,float front,float back,int rows)
            {
                float length=(back-front)/rows;
                for(int row=0;row<rows;row++)
                for(int column=-1;column<=1;column++)
                    ChinaTerrace113(new Vector3(column*width*.63f,.235f,front+(row+.5f)*length),width*.30f,length*.45f,.038f);
            }

            private void ChinaTown113()
            {
                var center=new Vector3(0,.50f,d*.17f);
                ChinaTerrace113(new Vector3(0,.23f,d*.12f),w*.72f,d*.65f,.27f);
                ChinaHall113(center,w*.65f,d*.50f,1.68f,ChinaRed113,ChinaOchre113,ChinaJade113);
                ChinaHall113(center+new Vector3(0,1.96f,d*.045f),w*.40f,d*.27f,.70f,ChinaRed113,ChinaOchre113,brass,.61f);
                ChinaGate113(new Vector3(0,.23f,-d*.78f),w*.40f,d*.16f,1.14f,ChinaJade113);
                foreach(int side in new[]{-1,1})
                {
                    ChinaHall113(new Vector3(side*w*.76f,.23f,d*.23f),w*.16f,d*.39f,1.08f,ChinaWhite113,ChinaSlate113,wood);
                    ChinaLantern113(new Vector3(side*w*.49f,1.68f,-d*.46f));
                }
                ChinaSteps113(w*.44f,-d*.50f,.50f);
                if(age>=3)ChinaGate113(new Vector3(w*.75f,.23f,-d*.54f),w*.16f,d*.12f,.81f,ChinaJade113);
                Flag(new Vector3(w*.80f,1.52f,-d*.66f));
            }

            private void ChinaVillage113()
            {
                ChinaTerrace113(new Vector3(0,.23f,d*.40f),w*.69f,d*.35f,.12f);
                ChinaHall113(new Vector3(0,.35f,d*.40f),w*.62f,d*.28f,1.50f,ChinaWhite113,ChinaSlate113,wood);
                foreach(int side in new[]{-1,1})
                {
                    bool store=side>0;
                    ChinaHall113(new Vector3(side*w*.72f,.23f,-d*(store?.20f:.06f)),w*.18f,d*(store?.31f:.46f),
                        store?.86f:1.15f,ChinaWhite113,store?ChinaWarmSlate113:ChinaSlate113,wood);
                    ground.Box(new Vector3(side*w*.60f,.238f,-d*.63f),new Vector3(w*.43f,.018f,d*.32f),earth);
                    for(int jar=0;jar<(store?2:1);jar++)
                        detail.Lathe(new Vector3(side*w*(.52f+jar*.18f),.25f,-d*(.54f+jar*.14f)),
                            new[]{new Vector2(.09f,0),new Vector2(.15f,.09f),new Vector2(.14f,.20f),new Vector2(.087f,.28f),new Vector2(.103f,.30f)},
                            store?ChinaOxide113:ChinaPaving113,10);
                }
                ChinaPavers113(w*.30f,-d*.73f,d*.10f,4);
                ChinaGate113(new Vector3(0,.23f,-d*.81f),w*.27f,d*.12f,.84f,ChinaSlate113);
                Flag(new Vector3(w*.78f,1.17f,-d*.30f));
            }

            private void ChinaWarAcademy113()
            {
                ChinaTerrace113(new Vector3(0,.23f,d*.31f),w*.76f,d*.46f,.19f);
                ChinaHall113(new Vector3(0,.42f,d*.33f),w*.71f,d*.39f,1.79f,ChinaRed113,ChinaJade113,brass,.87f);
                ChinaGate113(new Vector3(0,.23f,-d*.79f),w*.48f,d*.17f,1.14f,ChinaJade113);
                ground.Box(new Vector3(0,.238f,-d*.27f),new Vector3(w*1.25f,.018f,d*.91f),earth);
                ChinaPavers113(w*.31f,-d*.67f,-d*.20f,3);
                ChinaSteps113(w*.35f,-d*.19f,.42f);
                foreach(int side in new[]{-1,1})
                {
                    var edge=new Vector3(side*w*.74f,.24f,-d*.23f);
                    detail.Box(edge+Vector3.up*.26f,new Vector3(.14f,.13f,d*.67f),ChinaOxide113);
                    detail.Box(edge+Vector3.up*.55f,new Vector3(.14f,.09f,d*.67f),ChinaOxide113);
                    for(int i=0;i<4;i++)
                    {
                        var butt=edge+new Vector3(0,0,(i-1.5f)*d*.16f);
                        detail.Beam(butt,butt+new Vector3(-side*.13f,1.20f,.06f),.035f,.035f,wood);
                        detail.Beam(butt+new Vector3(-side*.13f,1.20f,.06f),butt+new Vector3(-side*.15f,1.38f,.07f),.061f,.039f,iron);
                    }
                    Flag(new Vector3(side*w*.81f,1.48f,-d*.58f));
                }
            }

            private void ChinaCastle113()
            {
                var masonry=ChinaMasonry113;
                ground.Box(new Vector3(0,.43f,0),new Vector3(w*1.88f,.50f,d*1.82f),masonry);
                wall.Box(new Vector3(0,1.05f,d*.14f),new Vector3(w*1.73f,.94f,d*1.35f),masonry);
                foreach(int side in new[]{-1,1})
                {
                    float x=side*w*.72f;
                    wall.Box(new Vector3(x,1.24f,-d*.50f),new Vector3(w*.37f,1.60f,d*.52f),masonry);
                    ChinaEaves113(new Vector3(x,2.07f,-d*.50f),w*.25f,d*.32f,.51f,ChinaSlate113,brass);
                    for(int i=0;i<4;i++)
                        wall.Box(new Vector3(side*w*.78f,1.69f,d*(-.15f+i*.22f)),new Vector3(.25f,.36f,d*.13f),masonry);
                    detail.Box(new Vector3(side*w*.63f,1.21f,-d*.78f),new Vector3(.15f,.24f,.05f),dark);
                }
                ChinaHall113(new Vector3(0,1.50f,d*.22f),w*.59f,d*.43f,1.25f,ChinaRed113,ChinaSlate113,brass);
                detail.Box(new Vector3(0,.91f,-d*.58f),new Vector3(w*.45f,1.15f,.085f),dark);
                detail.Arch(new Vector3(0,.27f,-d*.62f),w*.44f,.64f,.49f,.17f,.16f,masonry,8);
                Flag(new Vector3(w*.78f,2.30f,-d*.41f));
            }

            private void ChinaSummerPalace113()
            {
                ground.Box(new Vector3(0,.40f,d*.12f),new Vector3(w*1.87f,.35f,d*1.56f),trim);
                var center=new Vector3(0,.59f,d*.26f);
                ChinaHall113(center,w*.62f,d*.42f,1.91f,ChinaRed113,ChinaJade113,brass);
                ChinaEaves113(center+new Vector3(0,2.45f,0),w*.44f,d*.31f,.78f,ChinaJade113,brass);
                foreach(int side in new[]{-1,1})
                {
                    ChinaGate113(new Vector3(side*w*.73f,.57f,-d*.43f),w*.20f,d*.23f,1.13f,ChinaJade113);
                    ChinaLantern113(new Vector3(side*w*.44f,1.86f,-d*.28f));
                    detail.Beam(new Vector3(side*w*.57f,.83f,-d*.70f),new Vector3(side*w*.90f,.83f,-d*.70f),.09f,.10f,ChinaRed113);
                }
                ChinaSteps113(w*.57f,-d*.54f,.59f);
                Flag(new Vector3(w*.81f,2.05f,-d*.59f));
            }

            private void ChinaPorcelain113()
            {
                float radius=Mathf.Min(w,d)*.87f;
                var tile=ChinaJade113;
                ground.Cylinder(new Vector3(0,.34f,0),radius*1.04f,.27f,trim,8);
                for(int level=0;level<5;level++)
                {
                    float width=radius*(1-level*.125f),y=.51f+level*.89f;
                    wall.Cylinder(new Vector3(0,y+.35f,0),width*.72f,.70f,ChinaWhite113,8);
                    for(int side=0;side<8;side++)
                    {
                        float angle=(side+.5f)*Mathf.PI/4;
                        var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        detail.Box(direction*width*.69f+Vector3.up*(y+.36f),new Vector3(width*.21f,.29f,.06f),ChinaRed113,Quaternion.LookRotation(direction));
                    }
                    roof.Lathe(new Vector3(0,y+.65f,0),new[]{new Vector2(width,.07f),new Vector2(width*.84f,.04f),new Vector2(width*.60f,.22f),new Vector2(width*.47f,.32f)},tile,8);
                    roof.Cylinder(new Vector3(0,y+.695f,0),width*.97f,.07f,brass,8);
                }
                roof.Lathe(new Vector3(0,4.97f,0),new[]{new Vector2(.17f,0),new Vector2(.16f,.14f),new Vector2(.105f,.27f),new Vector2(.055f,.58f),new Vector2(0,.65f)},brass,10);
                Flag(new Vector3(w*.81f,1.20f,-d*.49f));
            }

            private void ChinaConfucian113()
            {
                ground.Box(new Vector3(0,.35f,d*.11f),new Vector3(w*1.79f,.28f,d*1.54f),trim);
                ChinaHall113(new Vector3(0,.49f,d*.23f),w*.66f,d*.43f,1.74f,ChinaRed113,ChinaSlate113,brass);
                ChinaGate113(new Vector3(0,.32f,-d*.77f),w*.60f,d*.18f,1.50f,ChinaSlate113);
                foreach(int side in new[]{-1,1})
                {
                    detail.Box(new Vector3(side*w*.77f,.59f,-d*.35f),new Vector3(.33f,.67f,.32f),stone);
                    detail.Lathe(new Vector3(side*w*.77f,.96f,-d*.35f),new[]{new Vector2(.11f,0),new Vector2(.14f,.10f),new Vector2(.20f,.22f),new Vector2(.085f,.30f)},brass,10);
                    ChinaLantern113(new Vector3(side*w*.48f,1.76f,-d*.39f));
                }
                ChinaSteps113(w*.43f,-d*.43f,.49f);
                Flag(new Vector3(w*.77f,1.96f,-d*.67f));
            }

            private void ChinaTemple113()
            {
                float radius=Mathf.Min(w,d)*.96f;
                ground.Lathe(Vector3.zero,new[]{new Vector2(radius*.91f,0),new Vector2(radius,.065f),new Vector2(radius,.15f),
                    new Vector2(radius*.94f,.22f),new Vector2(radius*.85f,.22f),new Vector2(radius*.83f,.27f),
                    new Vector2(radius*.83f,.34f),new Vector2(radius*.77f,.41f),new Vector2(radius*.68f,.41f),
                    new Vector2(radius*.66f,.47f),new Vector2(radius*.66f,.55f),new Vector2(radius*.61f,.62f),new Vector2(0,.62f)},ChinaPaving113,24);
                ground.Lathe(Vector3.up*.22f,new[]{new Vector2(radius*.847f,0),new Vector2(radius*.838f,.035f)},ChinaMortar113,24);
                ground.Lathe(Vector3.up*.41f,new[]{new Vector2(radius*.676f,0),new Vector2(radius*.666f,.035f)},ChinaMortar113,24);
                wall.Cylinder(new Vector3(0,1.38f,0),radius*.45f,1.49f,ChinaOxide113,24);
                const int bays=12;
                for(int i=0;i<bays;i++)
                {
                    float angle=i*2*Mathf.PI/bays;
                    var outward=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));
                    var turn=Quaternion.LookRotation(outward);
                    var panel=outward*radius*.455f;
                    wall.Box(panel+Vector3.up*1.55f,new Vector3(radius*.22f,.69f,.065f),i==0?dark:ChinaRed113,turn);
                    wall.Box(panel+Vector3.up*.85f,new Vector3(radius*.22f,.42f,.09f),ChinaRed113,turn);
                    detail.Box(panel+Vector3.up*1.73f,new Vector3(radius*.18f,.052f,.095f),brass,turn);
                    detail.Box(panel+Vector3.up*1.38f,new Vector3(radius*.18f,.052f,.095f),brass,turn);
                    var post=Quaternion.Euler(0,180f/bays,0)*outward*radius*.515f;
                    detail.Cylinder(post+Vector3.up*1.32f,.070f,1.34f,ChinaRed113,10);
                    detail.Cylinder(post+Vector3.up*.68f,.105f,.12f,ChinaPaving113,10);
                    detail.Box(post+Vector3.up*1.97f,new Vector3(.22f,.16f,.20f),ChinaOxide113);
                }
                for(int floor=0;floor<3;floor++)
                {
                    float extent=radius*(.75f-floor*.186f),y=2.00f+floor*.60f;
                    bool top=floor==2;
                    float height=top?.58f:.45f;
                    wall.Cylinder(new Vector3(0,y+(top?.07f:.27f),0),extent*.45f,top?.24f:.62f,ChinaOxide113,24);
                    ChinaRoundRoof113(Vector3.up*y,extent,height,top);
                }
                roof.Lathe(new Vector3(0,3.75f,0),new[]{new Vector2(.19f,0),new Vector2(.18f,.07f),new Vector2(.092f,.09f),
                    new Vector2(.13f,.16f),new Vector2(.117f,.24f),new Vector2(.053f,.31f),new Vector2(0,.37f)},brass,16);
                ChinaSteps113(radius*.34f,-radius*.51f,.62f);
                Flag(new Vector3(w*.78f,1.36f,-d*.62f));
            }

            private void ChinaHall113(Vector3 origin,float halfWidth,float halfDepth,float height,Material fill,Material tiles,Material ridge,float roofRise=0)
            {
                bool plaster=fill==ChinaWhite113;
                var frame=plaster?wood:ChinaRed113;
                float recess=Mathf.Min(halfDepth*.35f,.20f);
                wall.Box(origin+new Vector3(0,height*.5f,recess*.72f),new Vector3(halfWidth*1.94f,height,halfDepth*2-recess*1.44f),fill);
                var front=origin-Vector3.forward*halfDepth;
                float width=halfWidth*2;
                int bays=halfWidth>.56f?3:1;
                for(int bay=0;bay<bays;bay++)
                {
                    float bayWidth=width/bays,x=-halfWidth+(bay+.5f)*bayWidth;
                    bool door=bay==bays/2;
                    ChinaFacadeBay113(front+Vector3.right*x,bayWidth,height,recess,fill,frame,door);
                }
                for(int post=0;post<=bays;post++)
                {
                    var foot=front+Vector3.right*(-halfWidth+post*width/bays);
                    detail.Box(foot+Vector3.up*height*.5f,new Vector3(.115f,height,.13f),frame);
                    detail.Box(foot+Vector3.up*.055f,new Vector3(.16f,.11f,.18f),ChinaPaving113);
                    detail.Box(foot+Vector3.up*height*.93f,new Vector3(.21f,.115f,.22f),plaster?wood:ChinaOxide113);
                }
                detail.Box(front+Vector3.up*height*.89f,new Vector3(width*1.05f,.13f,.16f),frame);
                ChinaEaves113(origin+Vector3.up*(height+.026f),halfWidth*1.19f,halfDepth*1.25f,roofRise>0?roofRise:height*.49f,tiles,ridge);
            }

            private void ChinaFacadeBay113(Vector3 origin,float width,float height,float recess,Material fill,Material frame,bool door)
            {
                float opening=width*(door?.62f:.58f),sill=height*(door?.08f:.34f),head=height*(door?.71f:.74f);
                void Span(float x,float y,float w,float h,Material material)=>
                    wall.Box(origin+new Vector3(x,y,recess*.30f),new Vector3(w,h,recess*.67f),material);
                float jamb=(width-opening)*.5f;
                Span(0,sill*.5f,width,sill,fill);
                Span(0,(head+height)*.5f,width,height-head,fill);
                Span(-(opening+jamb)*.5f,(head+sill)*.5f,jamb,head-sill,fill);
                Span((opening+jamb)*.5f,(head+sill)*.5f,jamb,head-sill,fill);
                detail.Box(origin+new Vector3(0,(head+sill)*.5f,recess*1.21f),new Vector3(opening,head-sill,.055f),dark);
                detail.Box(origin+new Vector3(0,sill,recess*.22f),new Vector3(opening*1.18f,.069f,recess*.8f),door?ChinaPaving113:frame);
                detail.Box(origin+new Vector3(0,head,recess*.22f),new Vector3(opening*1.14f,.075f,recess*.8f),frame);
                if(!door)
                {
                    foreach(float x in new[]{-.26f,0,.26f})
                        detail.Box(origin+new Vector3(opening*x,(head+sill)*.5f,recess*.77f),new Vector3(.036f,head-sill,.045f),frame);
                }
                else
                {
                    detail.Box(origin+new Vector3(0,(head+sill)*.5f,recess*.83f),new Vector3(.047f,head-sill,.045f),frame);
                    detail.Box(origin+new Vector3(-opening*.13f,sill+(head-sill)*.49f,recess*.79f),new Vector3(.043f,.067f,.062f),brass);
                    detail.Box(origin+new Vector3(opening*.13f,sill+(head-sill)*.49f,recess*.79f),new Vector3(.043f,.067f,.062f),brass);
                }
            }

            private void ChinaGate113(Vector3 origin,float halfWidth,float halfDepth,float height,Material tiles)
            {
                foreach(int side in new[]{-1,1})
                {
                    var post=origin+new Vector3(side*halfWidth*.78f,height*.5f,0);
                    detail.Box(post,new Vector3(.17f,height,.17f),ChinaRed113);
                    detail.Box(post+Vector3.down*(height*.43f),new Vector3(.23f,.15f,.23f),ChinaPaving113);
                    detail.Box(post+Vector3.up*(height*.36f),new Vector3(.29f,.09f,.24f),ChinaOxide113);
                    detail.Beam(post+new Vector3(0,height*.25f,0),post+new Vector3(-side*halfWidth*.31f,height*.42f,0),.077f,.10f,ChinaRed113);
                }
                detail.Box(origin+Vector3.up*(height*.89f),new Vector3(halfWidth*1.86f,.11f,.19f),ChinaRed113);
                detail.Box(origin+Vector3.up*(height*.78f)-Vector3.forward*.10f,new Vector3(halfWidth*.62f,.14f,.035f),ChinaOxide113);
                detail.Box(origin+Vector3.up*(height*.78f)-Vector3.forward*.122f,new Vector3(halfWidth*.44f,.058f,.018f),brass);
                ChinaEaves113(origin+Vector3.up*height,halfWidth*1.10f,halfDepth,.37f,tiles,wood);
            }

            private void ChinaSteps113(float halfWidth,float front,float upper)
            {
                const int steps=3;
                const float baseHeight=.23f;
                float tread=Mathf.Min(.18f,d*.12f),x=halfWidth*.80f;
                float run=front-steps*tread,previous=baseHeight;
                for(int step=1;step<=steps;step++)
                {
                    float height=Mathf.Lerp(baseHeight,upper,step/(float)steps),end=run+tread;
                    Vector3 Left(float y,float z)=>new Vector3(-x,y,z);
                    Vector3 Right(float y,float z)=>new Vector3(x,y,z);
                    ground.Quad(Left(previous,run),Left(height,run),Right(height,run),Right(previous,run),ChinaMortar113);
                    ground.Quad(Left(height,run),Left(height,end),Right(height,end),Right(height,run),ChinaPaving113);
                    ground.Quad(Left(baseHeight,end),Left(height,end),Left(height,run),Left(baseHeight,run),ChinaPaving113);
                    ground.Quad(Right(baseHeight,run),Right(height,run),Right(height,end),Right(baseHeight,end),ChinaPaving113);
                    previous=height;run=end;
                }
            }

            private void ChinaLantern113(Vector3 point)
            {
                detail.Beam(point,point+Vector3.up*.25f,.028f,.028f,wood);
                detail.Lathe(point,new[]{new Vector2(.11f,-.16f),new Vector2(.15f,-.11f),new Vector2(.15f,.03f),new Vector2(.10f,.07f)},ChinaRed113,10);
                detail.Cylinder(point+Vector3.up*.075f,.105f,.033f,brass,10);
                detail.Beam(point+Vector3.down*.15f,point+Vector3.down*.26f,.035f,.035f,brass);
            }

            private void ChinaEaves113(Vector3 center,float width,float depth,float rise,Material tiles,Material ridge)
            {
                int courses=Mathf.Clamp(Mathf.CeilToInt(rise*9),4,8);
                Vector3 Point(int side,float u,float v)
                {
                    float t=2*u-1;
                    float shoulder=Mathf.Pow(Mathf.Abs(t),4.8f);
                    float sweep=.17f*v+.83f*v*v;
                    float tip=.40f*shoulder*(1-v)*(1-v)*(1-v);
                    float x=Mathf.Lerp(width,width*.57f,v),z=depth*(1-v);
                    Vector3 point=side switch
                    {
                        0=>new Vector3(t*x,rise*(sweep+tip),-z),
                        1=>new Vector3(x,rise*(sweep+tip),t*z),
                        2=>new Vector3(-t*x,rise*(sweep+tip),z),
                        _=>new Vector3(-x,rise*(sweep+tip),-t*z)
                    };
                    return center+point;
                }
                for(int edge=0;edge<4;edge++)
                {
                    int side=edge;
                    float span=2*(edge%2==0?width:depth);
                    int across=Mathf.Clamp(Mathf.CeilToInt(span*4),5,12);
                    ChinaSurface113((u,v)=>Point(side,u,v),across,courses,new Vector2(span,depth*1.22f),tiles);
                    float lip=Mathf.Clamp(rise*.15f,.06f,.15f);
                    ChinaRoofLip113(t=>Point(side,t,0),t=>Point(side,t,.30f),across,lip,tiles,ridge);
                    ChinaRidge113(t=>Point(side,0,t)+Vector3.up*.024f,Mathf.Clamp(rise*.10f,.03f,.09f),courses,5,ridge);
                }
                int crest=Mathf.Clamp(Mathf.CeilToInt(width*8),6,14);
                ChinaRidge113(t=>center+new Vector3((2*t-1)*(width*.57f+.095f),
                    rise+.052f+.115f*Mathf.Pow(Mathf.Abs(2*t-1),6),0),Mathf.Clamp(rise*.11f,.049f,.115f),crest,6,ridge);
            }

            private void ChinaRoundRoof113(Vector3 center,float radius,float rise,bool top)
            {
                int sectors=radius>1.25f?36:24;
                Vector3 Point(float u,float v)
                {
                    float angle=u*2*Mathf.PI;
                    float shell=Mathf.Lerp(radius,radius*(top?.09f:.34f),v);
                    float sweep=.17f*v+.83f*v*v;
                    float edge=.038f*Mathf.Cos(angle*12)*(1-v)*(1-v);
                    return center+new Vector3(Mathf.Cos(angle)*shell,rise*sweep+edge,Mathf.Sin(angle)*shell);
                }
                ChinaSurface113(Point,sectors,top?6:8,new Vector2(radius*2*Mathf.PI,radius),ChinaBlue113);
                ChinaRoofLip113(u=>Point(u,0),u=>Point(u,.33f),sectors,.090f,ChinaBlue113,ChinaOxide113);
                for(int rib=0;rib<12;rib++)
                {
                    float u=rib/12f;
                    ChinaRidge113(t=>Point(u,t)+Vector3.up*.013f,.023f,5,4,ChinaBlueRidge113);
                }
            }

            private void ChinaRoofLip113(System.Func<float,Vector3> edge,System.Func<float,Vector3> back,int count,float depth,Material tile,Material band)
            {
                for(int i=0;i<count;i++)
                {
                    float u=i/(float)count,v=(i+1f)/count;
                    var a=edge(u);var b=edge(v);
                    var inA=back(u);var inB=back(v);
                    var undersideA=a+Vector3.Lerp(Vector3.zero,inA-a,.09f)-Vector3.up*depth;
                    var undersideB=b+Vector3.Lerp(Vector3.zero,inB-b,.09f)-Vector3.up*depth;
                    var lipA=Vector3.Lerp(a,undersideA,.52f);var lipB=Vector3.Lerp(b,undersideB,.52f);
                    roof.Quad(a,b,lipB,lipA,tile,1.6f);
                    roof.Quad(lipA,lipB,undersideB,undersideA,band,1.6f);
                    roof.Quad(undersideA,undersideB,inB-Vector3.up*depth,inA-Vector3.up*depth,wood);
                }
            }

            private void ChinaRidge113(System.Func<float,Vector3> axis,float radius,int length,int ring,Material material)
            {
                Vector3 Point(float u,float v)
                {
                    var tangent=(axis(Mathf.Min(1,u+.003f))-axis(Mathf.Max(0,u-.003f))).normalized;
                    var up=Vector3.ProjectOnPlane(Vector3.up,tangent).normalized;
                    var across=Vector3.Cross(tangent,up);
                    float taper=radius*(.24f+.76f*Mathf.Sin(Mathf.PI*u));
                    float angle=v*Mathf.PI*2;
                    return axis(u)+taper*(up*Mathf.Cos(angle)+across*Mathf.Sin(angle)*.74f);
                }
                ChinaSurface113(Point,length,ring,new Vector2(Vector3.Distance(axis(0),axis(1)),radius*5),material);
            }

            private void ChinaSurface113(System.Func<float,float,Vector3> point,int columns,int rows,Vector2 texelSpan,Material material)
            {
                int stride=columns+1;
                var positions=new Vector3[stride*(rows+1)];
                var normals=new Vector3[positions.Length];
                var uv=new Vector2[positions.Length];
                var faces=new int[columns*rows*6];
                const float sample=.002f;
                int face=0;
                for(int y=0;y<=rows;y++)
                for(int x=0;x<=columns;x++)
                {
                    float u=x/(float)columns,v=y/(float)rows;
                    int i=x+y*stride;
                    positions[i]=point(u,v);
                    float normalV=Mathf.Min(v,.997f);
                    var along=point(Mathf.Min(u+sample,1),normalV)-point(Mathf.Max(u-sample,0),normalV);
                    var rise=point(u,Mathf.Min(normalV+sample,1))-point(u,Mathf.Max(normalV-sample,0));
                    var normal=Vector3.Cross(rise,along);
                    normals[i]=normal.sqrMagnitude>1e-17f?normal/Mathf.Sqrt(normal.sqrMagnitude):Vector3.up;
                    uv[i]=new Vector2(u*texelSpan.x,v*texelSpan.y);
                    if(x==columns||y==rows)continue;
                    faces[face++]=i;faces[face++]=i+stride;faces[face++]=i+stride+1;
                    faces[face++]=i;faces[face++]=i+stride+1;faces[face++]=i+1;
                }
                roof.AddSurface(positions,normals,uv,faces,material);
            }
        }
    }
}
