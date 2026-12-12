using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            // The original small council house remains for the founding ages.
            // Later seats of government share only their construction batches.
            bool RegionalSeat => entity.def.id=="town" && age>=3 && civ is "italian" or "usa" or "mexico" or "denmark" or "poland";
            Material Verdigris => BuildingMaterial(S.Metal,new Color(.23f,.46f,.40f));
            Material Limewash => BuildingMaterial(S.Plaster,new Color(.92f,.88f,.77f));
            Material RedClay => BuildingMaterial(S.Tile,new Color(.67f,.295f,.16f));
            Material DressBrick => BuildingMaterial(S.Brick,new Color(.59f,.255f,.155f));

            // Form the pane and its recess from one outline so a curved
            // lintel does not leave the corners of a square backing exposed.
            void Fanlight(Vector3 center,float width,float height)
            {
                const int segments=8;
                float radius=width*.5f;
                float rise=Mathf.Min(radius*.86f,height*.26f);
                float bottom=-height*.5f;
                float spring=height*.5f-rise;
                float frame=Mathf.Min(.062f,width*.16f);
                Vector3 Inner(int i,float offset)
                {
                    if(i<0)return center+new Vector3(-radius-offset,bottom,0);
                    if(i>segments)return center+new Vector3(radius+offset,bottom,0);
                    float a=Mathf.PI*(1-i/(float)segments);
                    return center+new Vector3(Mathf.Cos(a)*(radius+offset),spring+Mathf.Sin(a)*(rise+offset),0);
                }
                var pane=Vector3.back*.041f;
                var face=Vector3.back*.099f;
                var bevel=Vector3.back*.112f;
                var left=Inner(-1,0);
                var right=Inner(segments+1,0);
                detail.Quad(left+pane,Inner(0,0)+pane,Inner(segments,0)+pane,right+pane,glass);
                for(int i=-1;i<=segments;i++)
                {
                    var a=Inner(i,0);var b=Inner(i+1,0);
                    var outerA=Inner(i,frame);var outerB=Inner(i+1,frame);
                    detail.Quad(a+face,outerA+bevel,outerB+bevel,b+face,trim);
                    detail.Quad(outerA+bevel,outerA,outerB,outerB+bevel,trim);
                    detail.Quad(a+face,b+face,b+pane,a+pane,wood);
                    if(i>=0&&i<segments)
                        detail.Triangle(center+Vector3.up*spring+pane,a+pane,b+pane,glass);
                }
                detail.Box(center+new Vector3(0,bottom-.035f,-.076f),new Vector3(width+.17f,.074f,.146f),trim);
                detail.Box(center+Vector3.back*.062f,new Vector3(.024f,height,.027f),wood);
                detail.Box(center+new Vector3(0,spring,-.064f),new Vector3(width,.032f,.031f),wood);
                if(height>.46f)
                    detail.Box(center+new Vector3(0,(spring+bottom)*.5f,-.058f),new Vector3(width,.021f,.019f),wood);
            }

            void TiledHip(Vector3 p,float hw,float hd,float tw,float td,float h)
            {
                var clay=RedClay;
                RoofFrustum(p,hw,hd,tw,td,h,clay);
                // Roll the corner caps into the valley below the upper ridge.
                // They stay in the roof batch and reuse the tile surface.
                float radius=Mathf.Min(hw*.075f,.058f);
                void Roll(Vector3 a,Vector3 b)
                {
                    var axis=b-a;
                    roof.Cylinder((a+b)*.5f,radius,axis.magnitude+.015f,clay,6,Quaternion.FromToRotation(Vector3.up,axis));
                }
                for(int side=-1;side<=1;side+=2)
                {
                    float z=side*hd;
                    roof.Beam(p+new Vector3(-hw,-.026f,z),p+new Vector3(hw,-.026f,z),.064f,.057f,wood);
                    roof.Beam(p+new Vector3(hw*side,-.026f,-hd),p+new Vector3(hw*side,-.026f,hd),.067f,.062f,wood);
                    for(int end=-1;end<=1;end+=2)
                        Roll(p+new Vector3(hw*end,.012f,z),p+new Vector3(tw*end,h+.021f,td*side));
                }
                if(td<=.16f&&tw>.2f)
                    Roll(p+new Vector3(-tw,h+.036f,0),p+new Vector3(tw,h+.036f,0));
            }

            void RegionalTown()
            {
                switch(civ)
                {
                    case "italian": Palazzo();break;
                    case "usa": AssemblyHouse();break;
                    case "mexico": MunicipalCourt();break;
                    case "denmark": SoundHall();break;
                    case "poland": GuildCourt();break;
                }
            }

            // A recessed street level, cornice and smaller council windows.
            // Centres and extents are in metres inside the existing 5x5 lot.
            void CouncilHall(float half,float front,float back,float height,int bays,Material plaster,Material moulding)
            {
                float z=(front+back)*.5f;
                float depth=back-front;
                float rise=civ switch{"denmark"=>1.12f,"poland"=>1.4f,"usa"=>.76f,_=>.62f};
                AddHallConstruction(new Vector3(0,0,z),half,depth*.5f,height-.23f,rise,
                    crosswiseRidge:civ!="denmark");
                wall.Box(new Vector3(0,(height+.23f)*.5f,z),new Vector3(half*2,height-.23f,depth),plaster);
                void Course(float y,float thickness,float projection,Material mat)
                    =>wall.Box(new Vector3(0,y,z),new Vector3(half*2+projection,thickness,depth+projection),mat);
                Course(.35f,.24f,.07f,stone);
                Course(1.69f,.105f,.08f,moulding);
                Course(height-.105f,.10f,.08f,wood);
                Course(height,.15f,.17f,moulding);
                for(int i=0;i<bays;i++)
                {
                    float x=(i-(bays-1)*.5f)*(half*1.90f/bays);
                    if(i==bays/2)Door(new Vector3(0,.235f,front-.05f),.58f,1.13f,0,true);
                    else Window(new Vector3(x,.99f,front-.026f),.328f,.56f,0,true);
                    Window(new Vector3(x,(1.61f+height)*.5f,front-.025f),.365f,.58f,0,true);
                    Window(new Vector3(x,(1.61f+height)*.5f,back+.02f),.34f,.56f,180,true);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    for(int row=0;row<3;row++)
                    {
                        float along=z+(row-1)*depth*.31f;
                        Window(new Vector3(side*(half+.02f),(1.61f+height)*.5f,along),.36f,.60f,-90*side,true);
                        if(row==1||age>=4)Window(new Vector3(side*(half+.02f),1,along),.34f,.60f,-90*side,true);
                    }
                    foreach(float edge in new[]{front,back})
                        wall.Box(new Vector3(side*(half-.045f),height*.5f+.10f,edge),new Vector3(.155f,height-.25f,.145f),moulding);
                }
            }

            void Dial(Vector3 center,float radius,Material face)
            {
                var normal=Quaternion.Euler(90,0,0);
                detail.Cylinder(center,radius*1.16f,.068f,brass,24,normal);
                detail.Cylinder(center+Vector3.back*.032f,radius,.027f,face,24,normal);
                var hub=center+Vector3.back*.057f;
                detail.Beam(hub,hub+new Vector3(.06f,radius*.74f,0),.024f,.018f,iron);
                detail.Beam(hub,hub+new Vector3(-radius*.60f,-.049f,0),.027f,.018f,iron);
            }

            void BellBay(Vector3 basePoint,float half,float height,Material frame)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    wall.Arch(basePoint+new Vector3(0,0,side*half*.86f),half*1.35f,height*.56f,height*.34f,
                        half*.25f,.135f,frame,9);
                    wall.Arch(basePoint+new Vector3(side*half*.86f,0,0),half*1.35f,height*.56f,height*.34f,
                        half*.25f,.135f,frame,9,Quaternion.Euler(0,90,0));
                }
                roof.Box(basePoint+Vector3.up*height,new Vector3(half*2.29f,.116f,half*2.29f),frame);
                detail.Cylinder(basePoint+Vector3.up*(height*.80f),.024f,height*.40f,iron,6);
                detail.Lathe(basePoint,new[]{new Vector2(half*.53f,height*.24f),new Vector2(half*.54f,height*.29f),
                    new Vector2(half*.35f,height*.43f),new Vector2(half*.31f,height*.63f),
                    new Vector2(0,height*.67f)},brass,12);
            }

            void Balcony(float width,float front,float y,Material frame)
            {
                detail.Box(new Vector3(0,y,front),new Vector3(width,.09f,.096f),frame);
                detail.Box(new Vector3(0,y+.345f,front),new Vector3(width+.055f,.062f,.073f),frame);
                int count=Mathf.Max(4,Mathf.RoundToInt(width/.155f));
                for(int i=0;i<=count;i++)
                    detail.Box(new Vector3(width*(i/(float)count-.5f),y+.18f,front),new Vector3(.047f,.35f,.055f),i%4==0?frame:iron);
            }

            void Palazzo()
            {
                CouncilHall(1.85f,-.96f,1.66f,2.985f,5,facade,trim);
                Arcade(new Vector3(0,.23f,-1.39f),3.67f,.89f,1.309f,5);
                Balcony(3.73f,-1.779f,1.685f,trim);
                TiledHip(new Vector3(0,3.053f,.35f),2.026f,1.45f,1.065f,.116f,.64f);
                var tower=new Vector3(1.473f,0,.715f);
                wall.Box(tower+Vector3.up*2.22f,new Vector3(1.024f,4.02f,1.022f),DressBrick);
                foreach(float level in new[]{3.52f,4.21f})
                    wall.Box(tower+Vector3.up*level,new Vector3(1.16f,.115f,1.16f),trim);
                Dial(tower+new Vector3(0,3.88f,-.53f),.213f,Limewash);
                BellBay(tower+Vector3.up*4.25f,.477f,.809f,trim);
                TiledHip(tower+Vector3.up*5.11f,.603f,.603f,.078f,.078f,.653f);
                Finial(tower+Vector3.up*5.76f);
                Flag(new Vector3(-1.40f,3.305f,.66f));
                Steps(new Vector3(0,.22f,-1.89f),2.32f,.42f);
            }

            void AssemblyHouse()
            {
                var ivory=Limewash;
                CouncilHall(1.957f,-1.02f,1.67f,2.912f,5,DressBrick,ivory);
                var baseRoof=new Vector3(0,2.98f,.325f);
                RoofFrustum(baseRoof,2.085f,1.477f,1.056f,.12f,.761f,roofMat);
                ground.Box(new Vector3(0,.246f,-1.53f),new Vector3(2.33f,.14f,1.10f),stone);
                Steps(new Vector3(0,.297f,-2.09f),2.426f,.413f);
                for(int column=0;column<4;column++)
                    Column(new Vector3((column-1.5f)*.649f,.315f,-1.867f),2.408f,.105f,ivory);
                roof.Box(new Vector3(0,2.812f,-1.44f),new Vector3(2.427f,.191f,1.30f),ivory);
                GableRoof(new Vector3(0,2.88f,-1.46f),1.257f,.671f,.63f,roofMat);
                Pediment(new Vector3(0,2.912f,-2.14f),1.197f,.58f,.102f);
                Dial(new Vector3(0,3.107f,-2.201f),.124f,ivory);
                var cupola=new Vector3(0,3.54f,.32f);
                roof.Cylinder(cupola,.562f,.444f,ivory,8);
                roof.Cylinder(cupola+Vector3.up*.232f,.58f,.10f,wood,8);
                roof.Cylinder(cupola+Vector3.up*.56f,.42f,.606f,glass,8);
                for(int index=0;index<8;index++)
                {
                    float a=index*Mathf.PI*.25f;
                    roof.Cylinder(cupola+new Vector3(Mathf.Cos(a)*.44f,.552f,Mathf.Sin(a)*.44f),.053f,.623f,ivory,8);
                }
                Dome(cupola+Vector3.up*.945f,.538f,.504f,"Assembly lantern",roofMat);
                Flag(cupola+Vector3.up*1.43f);
                foreach(int side in new[]{-1,1})Chimney(new Vector3(side*1.62f,3.123f,.51f),.294f,.868f);
            }

            void MunicipalCourt()
            {
                var ochre=BuildingMaterial(S.Plaster,new Color(.873f,.602f,.317f));
                CouncilHall(1.911f,-.815f,1.50f,2.687f,5,facade,ochre);
                TiledHip(new Vector3(0,2.759f,.345f),2.036f,1.308f,1.258f,.065f,.565f);
                Arcade(new Vector3(0,.23f,-1.259f),2.658f,.995f,1.22f,3);
                Balcony(2.57f,-1.682f,1.616f,Verdigris);
                // The raised centre and lower side scrolls frame the civic dial.
                for(int i=-3;i<=3;i++)
                {
                    float h=.267f+.585f*Mathf.Exp(-i*i*.457f);
                    roof.Box(new Vector3(i*.243f,2.689f+h*.5f,-.966f),new Vector3(.249f,h,.267f),ochre);
                    roof.Box(new Vector3(i*.243f,2.695f+h,-.966f),new Vector3(.257f,.069f,.33f),trim);
                }
                Dial(new Vector3(0,3.036f,-1.132f),.214f,Limewash);
                foreach(int side in new[]{-1,1})
                {
                    var tower=new Vector3(side*1.666f,0,-1.105f);
                    wall.Box(tower+Vector3.up*1.635f,new Vector3(.895f,2.82f,1.069f),ochre);
                    foreach(float level in new[]{.444f,1.599f,3.051f})
                        wall.Box(tower+Vector3.up*level,new Vector3(.982f,.105f,1.142f),trim);
                    Window(tower+new Vector3(0,2.245f,-.548f),.355f,.609f,0,true);
                    BellBay(tower+Vector3.up*3.099f,.408f,.728f,facade);
                    Dome(tower+Vector3.up*3.973f,.472f,.526f,"Sunlit belfry",RedClay);
                    Finial(tower+Vector3.up*4.49f);
                }
                Steps(new Vector3(0,.225f,-1.757f),1.634f,.505f);
                Flag(new Vector3(0,3.476f,-.918f));
            }

            void SteppedGable(Vector3 foot,float half,float height,int steps,Material brick)
            {
                for(int tier=0;tier<steps;tier++)
                {
                    float segment=height/steps;
                    float span=half*2*(1-tier/(float)steps);
                    var c=foot+Vector3.up*tier*segment;
                    roof.Box(c+Vector3.up*(segment*.5f),new Vector3(span,segment+.018f,.173f),brick);
                    roof.Box(c+Vector3.up*segment,new Vector3(span+.047f,.048f,.213f),trim);
                }
                detail.Box(foot+new Vector3(0,height*.37f,-.093f),new Vector3(.182f,height*.35f,.071f),dark);
                detail.Box(foot+new Vector3(0,height*.37f,-.139f),new Vector3(.036f,height*.34f,.035f),wood);
            }

            void SoundHall()
            {
                var brick=DressBrick;
                CouncilHall(1.942f,-1.267f,1.566f,2.712f,5,brick,trim);
                var copper=Verdigris;
                for(int i=-1;i<=1;i++)
                {
                    var p=new Vector3(i*1.31f,2.766f,.145f);
                    GableRoof(p,.666f,1.449f,1.116f,roofMat);
                    SteppedGable(p+Vector3.back*1.557f,.644f,1.271f,5,brick);
                    SteppedGable(p+Vector3.forward*1.551f,.643f,1.263f,5,brick);
                }
                var basePoint=new Vector3(0,0,-1.432f);
                wall.Box(basePoint+Vector3.up*2.188f,new Vector3(1.088f,3.925f,.89f),brick);
                Door(basePoint+Vector3.back*.46f+Vector3.up*.235f,.583f,1.311f,0,true);
                Steps(basePoint+new Vector3(0,.24f,-.521f),1.048f,.453f);
                Window(basePoint+new Vector3(0,2.249f,-.469f),.39f,.67f,0,true);
                Dial(basePoint+new Vector3(0,3.576f,-.469f),.265f,trim);
                foreach(float y in new[]{1.912f,3.029f,4.14f})
                    wall.Box(basePoint+Vector3.up*y,new Vector3(1.149f,.122f,.949f),trim);
                RoofFrustum(basePoint+Vector3.up*4.19f,.61f,.531f,.316f,.278f,.379f,copper);
                roof.Cylinder(basePoint+Vector3.up*4.8f,.276f,.552f,dark,8);
                for(int k=0;k<8;k++)
                    roof.Cylinder(basePoint+new Vector3(.29f*Mathf.Cos(k*Mathf.PI*.25f),4.793f,
                        .29f*Mathf.Sin(k*Mathf.PI*.25f)),.034f,.503f,copper,6);
                roof.Lathe(basePoint,new[]{new Vector2(.365f,5.031f),new Vector2(.287f,5.19f),
                    new Vector2(.122f,5.37f),new Vector2(.038f,6.037f)},copper,8);
                Finial(basePoint+Vector3.up*5.957f);
                Flag(new Vector3(-1.316f,3.859f,.664f));
            }

            void CopperCrown(Vector3 spring,float radius,float rise,Material metal)
            {
                roof.Lathe(spring,new[]{new Vector2(radius,0),new Vector2(radius*.87f,rise*.08f),
                    new Vector2(radius*.54f,rise*.24f),new Vector2(radius*.65f,rise*.39f),
                    new Vector2(radius*.71f,rise*.49f),new Vector2(radius*.59f,rise*.62f),
                    new Vector2(radius*.255f,rise*.77f),new Vector2(.03f,rise)},metal,12);
                roof.Cylinder(spring+Vector3.up*rise*.22f,radius*.62f,.066f,brass,12);
                Finial(spring+Vector3.up*rise);
            }

            void GuildCourt()
            {
                var lime=Limewash;
                CouncilHall(1.84f,-.901f,1.488f,2.807f,5,lime,DressBrick);
                Arcade(new Vector3(0,.23f,-1.282f),3.59f,.856f,1.269f,5);
                var basePoint=new Vector3(0,2.87f,.293f);
                TiledHip(basePoint,2.019f,1.401f,1.576f,1.076f,.661f);
                roof.Box(basePoint+Vector3.up*.681f,new Vector3(3.304f,.117f,2.297f),lime);
                TiledHip(basePoint+Vector3.up*.729f,1.699f,1.175f,1.002f,.101f,.678f);
                for(int i=-2;i<=2;i++)
                {
                    var dormer=basePoint+new Vector3(i*.637f,.009f,-1.285f);
                    roof.Box(dormer+Vector3.up*.187f,new Vector3(.398f,.417f,.386f),lime);
                    detail.Box(dormer+new Vector3(0,.199f,-.201f),new Vector3(.222f,.258f,.03f),glass);
                    Pediment(dormer+new Vector3(0,.385f,-.233f),.225f,.187f,.069f);
                }
                var corner=new Vector3(-1.587f,0,-1.262f);
                wall.Cylinder(corner+Vector3.up*2.21f,.615f,3.955f,lime,8);
                foreach(float y in new[]{.385f,1.669f,2.773f,4.169f})
                    wall.Cylinder(corner+Vector3.up*y,.673f,.147f,DressBrick,8);
                Dial(corner+new Vector3(0,3.536f,-.597f),.246f,trim);
                CopperCrown(corner+Vector3.up*4.212f,.712f,1.261f,Verdigris);
                Flag(new Vector3(1.172f,3.924f,.429f));
                Steps(new Vector3(0,.24f,-1.791f),1.388f,.52f);
            }
        }
    }
}
