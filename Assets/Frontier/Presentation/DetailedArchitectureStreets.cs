using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void DressRegionalCourt()
            {
                switch(civ)
                {
                    case "aztec": PaintedCourt();break;
                    case "inca": WovenGable(true);break;
                    case "haudenosaunee": WoodlandLodge(true);break;
                    case "lakota": DryingRack();break;
                    case "wayfarer": WindTower();break;
                    case "hausa": IndigoGate();break;
                    case "ethiopia":
                        GondarTower122(new Vector3(-1.477f,.24f,1.507f),.529f,2.468f+age*.169f);
                        Balcony(1.841f,-.619f,1.851f,wood);
                        wall.Box(new Vector3(0,1.816f,-.505f),new Vector3(1.936f,.121f,.591f),CarvedStone122);
                        for(int i=-1;i<=1;i++)
                            EthiopiaOpening122(new Vector3(i*.546f,1.817f,-.445f),.278f,.324f,.088f,false);
                        break;
                    case "indian":
                        float platform=2.009f+age*.10f;
                        for(int side=-1;side<=1;side+=2)
                        {
                            IndiaKiosk117(new Vector3(side*1.407f,platform*.938f,-.654f),.336f,.391f,IndiaIvory);
                            var p=new Vector3(side*1.407f,.244f,-.709f);
                            wall.Cylinder(p+Vector3.up*(platform-.335f)*.5f,.133f,platform-.335f,IndiaSandstone,8);
                            detail.Box(p+new Vector3(0,.853f,-.143f),new Vector3(.204f,1.241f,.043f),Madder);
                        }
                        Balcony(2.411f,-1.044f,platform-.027f,IndiaBuff);
                        break;
                    case "malta":
                        var red=BuildingMaterial(S.Wood,new Color(.52f,.185f,.12f));
                        for(int i=-2;i<=2;i++)
                        {
                            var c=new Vector3(i*.397f,2.22f,-2.003f);
                            detail.Box(c,new Vector3(.413f,.731f,.326f),red);
                            detail.Box(c+Vector3.back*.168f,new Vector3(.326f,.416f,.033f),glass);
                            detail.Box(c+Vector3.back*.186f,new Vector3(.037f,.434f,.034f),trim);
                            detail.Box(c+Vector3.back*.184f,new Vector3(.338f,.035f,.034f),trim);
                        }
                        roof.Box(new Vector3(0,2.624f,-2.015f),new Vector3(2.155f,.125f,.473f),red);
                        BellBay(new Vector3(1.22f,2.728f,.612f),.482f,.84f,facade);
                        TiledHip(new Vector3(1.22f,3.634f,.612f),.584f,.604f,.108f,.116f,.614f);
                        break;
                    case "coast":
                        float eave=2.83f+(age-1)*.081f;
                        for(int side=-1;side<=1;side+=2)
                            Chimney(new Vector3(1.556f*side,eave+.251f,.67f),.339f,.857f);
                        Pediment(new Vector3(0,eave+.079f,-1.545f),1.135f,.575f,.229f);
                        Dial(new Vector3(0,eave+.278f,-1.684f),.137f,Limewash);
                        break;
                    case "river":
                        float lintel=2.64f+(age-1)*.08f;
                        SteppedGable(new Vector3(0,lintel+.034f,-1.609f),.937f,1.008f,5,DressBrick);
                        Balcony(3.444f,-1.771f,1.683f,wood);
                        wall.Box(new Vector3(0,1.632f,-1.584f),new Vector3(3.562f,.126f,.525f),trim);
                        for(int side=-1;side<=1;side+=2)
                            Column(new Vector3(side*1.516f,.219f,-1.695f),1.397f,.073f,trim);
                        break;
                    case "highland":
                        Dial(new Vector3(-w*.60f,2.842f,-1.183f),.215f,trim);
                        for(int i=-1;i<=1;i++)
                        {
                            var upright=new Vector3(.541f+i*.694f,.272f,-1.758f);
                            wall.Box(upright+Vector3.up*.605f,new Vector3(.091f,1.215f,.096f),wood);
                            wall.Beam(upright+Vector3.up*.944f,upright+new Vector3(0,1.582f,.739f),.093f,.094f,wood);
                        }
                        SlopingCanopy(.541f,1.243f,-1.909f,-.859f,1.461f,1.929f,roofMat);
                        break;
                    case "german":
                        TimberFront(new Vector3(-w*.16f,2.746f+age*.075f,-d*.63f-.119f),w*.688f,1.249f);
                        break;
                    case "swedish":
                        float y=2.49f+age*.10f;
                        TimberFront(new Vector3(0,y,-d*.51f-.195f),w*.737f,1.222f);
                        roof.Box(new Vector3(0,y+.315f,-d*.51f-.251f),new Vector3(1.348f,.074f,.079f),Limewash);
                        Dial(new Vector3(0,y+.591f,-d*.51f-.27f),.246f,Limewash);
                        break;
                    case "portuguese":
                        Balcony(3.157f,-1.916f,1.668f,Indigo);
                        TileBand(new Vector3(0,1.589f,-1.976f),3.213f,.157f,Indigo,Limewash,17);
                        for(int i=-1;i<=1;i++)
                        {
                            var step=new Vector3(i*.691f,.242f,-2.05f);
                            ground.Box(step,new Vector3(.666f,.04f,.42f),Limewash);
                            ground.Box(step+Vector3.up*.024f,new Vector3(.192f,.035f,.192f),Indigo,Quaternion.Euler(0,45,0));
                        }
                        break;
                    case "spanish":
                        Balcony(3.305f,-1.717f,1.594f,wood);
                        var belfry=new Vector3(-w*.72f,3.625f+age*.09f,d*.18f);
                        BellBay(belfry,.43f,.756f,trim);
                        TiledHip(belfry+Vector3.up*.815f,.54f,.552f,.102f,.129f,.59f);
                        Finial(belfry+Vector3.up*1.386f);
                        break;
                    case "russia":
                        var lantern=new Vector3(-.391f,3.338f,.457f);
                        roof.Cylinder(lantern,.449f,.695f,RussianEnd120,8);
                        roof.Cylinder(lantern+Vector3.up*.386f,.514f,.13f,RussianPaint120,8);
                        CopperCrown(lantern+Vector3.up*.455f,.598f,1.153f,Verdigris);
                        Porch(new Vector3(-w*.13f,.24f,-1.646f),.799f,.835f,1.392f);
                        break;
                }
            }

            void TileBand(Vector3 center,float width,float height,Material dye,Material light,int count)
            {
                detail.Box(center,new Vector3(width,height,.052f),dye);
                for(int i=0;i<count;i++)
                {
                    float x=width*((i+.5f)/count-.5f);
                    detail.Box(center+new Vector3(x,0,-.033f),
                        new Vector3(height*.546f,height*.546f,.033f),light,Quaternion.Euler(0,0,45));
                }
            }

            void SlopingCanopy(float x,float half,float front,float rear,float low,float high,Material mat)
            {
                var a=new Vector3(x-half,low,front);var b=new Vector3(x-half,high,rear);
                var span=Vector3.right*half*2;
                roof.Quad(a,b,b+span,a+span,mat);
                roof.Quad(a+span,b+span,b,a,mat);
                roof.Beam(a,a+span,.071f,.106f,wood);
                roof.Beam(b,b+span,.072f,.093f,wood);
            }

            void PaintedCourt()
            {
                // Tiered, painted masonry above the flat roof. The front flight
                // and side cheeks leave the main entrance visible from the field.
                var lime=Limewash;
                var basePoint=new Vector3(0,2.609f,.608f);
                for(int tier=0;tier<3;tier++)
                {
                    float size=3.042f-.348f*tier;
                    var c=basePoint+Vector3.up*(.103f+.193f*tier);
                    wall.Box(c,new Vector3(size,.211f,size*.627f),tier==1?Madder:trim);
                }
                var cap=basePoint+Vector3.up*.593f;
                wall.Box(cap+Vector3.up*.418f,new Vector3(1.999f,.846f,1.217f),lime);
                foreach(int side in new[]{-1,1})
                {
                    var opening=cap+new Vector3(side*.483f,.371f,-.631f);
                    detail.Box(opening,new Vector3(.499f,.763f,.064f),dark);
                    detail.Box(opening+new Vector3(0,.399f,-.047f),new Vector3(.699f,.153f,.177f),Teal);
                    wall.Box(new Vector3(side*1.366f,.478f,-1.639f),new Vector3(.203f,.627f,1.152f),stone);
                    wall.Box(new Vector3(side*1.366f,.861f,-1.068f),new Vector3(.276f,1.337f,.211f),Madder);
                }
                roof.Box(cap+Vector3.up*.895f,new Vector3(2.203f,.217f,1.395f),Madder);
                roof.Box(cap+Vector3.up*1.043f,new Vector3(2.312f,.116f,1.497f),trim);
                TileBand(cap+new Vector3(0,.922f,-.726f),2.114f,.176f,Teal,lime,11);
                TileBand(new Vector3(0,2.044f,-1.235f),3.707f,.183f,Madder,lime,15);
                for(int i=0;i<5;i++)
                    ground.Box(new Vector3(0,.208f+.038f*i,-2.088f+.191f*i),new Vector3(2.568f,.096f+i*.077f,.213f),trim);
            }

            void WovenGable(bool town)
            {
                var ochre=BuildingMaterial(S.Wood,new Color(.752f,.518f,.194f));
                float width=w*(town?.78f:.72f);
                float top=town?2.26f:1.47f;
                float front=-.27f*d;
                float rise=Mathf.Clamp(width*.96f,.58f,1.86f);
                var basePoint=new Vector3(0,top,front-.205f);
                for(int side=-1;side<=1;side+=2)
                {
                    roof.Beam(basePoint+Vector3.right*side*(width+.124f),basePoint+Vector3.up*rise,.132f,.155f,ochre);
                    for(int i=0;i<2;i++)
                    {
                        var recess=new Vector3(side*width*(.46f+i*.298f),top*.556f,front-.036f);
                        float radius=width*.092f,h=town?.324f:.209f;
                        detail.Quad(recess+new Vector3(-radius,-h,0),recess+new Vector3(-radius*.665f,h,0),
                            recess+new Vector3(radius*.665f,h,0),recess+new Vector3(radius,-h,0),dark);
                        detail.Box(recess+Vector3.up*h,new Vector3(2.136f*radius,.085f,.09f),stone);
                    }
                }
                TileBand(basePoint+Vector3.down*.144f,width*2,.203f,Madder,Saffron,town?15:9);
                var sun=basePoint+new Vector3(0,rise*.342f,-.023f);
                var turn=Quaternion.Euler(90,0,0);
                detail.Cylinder(sun,rise*.162f,.083f,brass,20,turn);
                detail.Cylinder(sun+Vector3.back*.058f,rise*.101f,.06f,Saffron,16,turn);
                if(!town)return;
                for(int ray=0;ray<12;ray++)
                {
                    var v=Quaternion.Euler(0,0,ray*30)*Vector3.up;
                    detail.Beam(sun+v*.307f,sun+v*.417f,.065f,.094f,brass);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var p=new Vector3(side*1.468f,.218f,-1.653f);
                    wall.Box(p+Vector3.up*.346f,new Vector3(.52f,.674f,.558f),stone);
                    detail.Box(p+Vector3.up*.743f,new Vector3(.607f,.156f,.607f),ochre);
                }
            }

            void WoodlandLodge(bool town)
            {
                float z=-d*.86f-.128f,span=w*.827f;
                float eave=town?1.48f:1.32f;
                float rise=town?1.26f:1.02f;
                for(int i=-3;i<=3;i++)
                {
                    float x=i*span*.28f;
                    float y=eave+rise*Mathf.Sqrt(1-x*x/(span*span));
                    wall.Beam(new Vector3(x,eave,z),new Vector3(x,y,z),.077f,.065f,wood);
                    if(Mathf.Abs(i)>1)wall.Beam(new Vector3(x,.23f,z),new Vector3(x,eave,z),.079f,.065f,wood);
                }
                TileBand(new Vector3(0,eave+.068f,z-.035f),2*span,.188f,wood,canvas,town?15:9);
                // Bark covers over the smoke vents follow the long axis.
                for(int side=-1;side<=1;side+=2)
                {
                    var p=new Vector3(0,eave+rise-.013f,d*.356f*side);
                    roof.Box(p,new Vector3(.432f,.053f,.549f),dark);
                    foreach(int x in new[]{-1,1})
                    {
                        roof.Box(p+new Vector3(x*.195f,.087f,0),new Vector3(.057f,.179f,.412f),wood);
                        roof.Beam(p+new Vector3(0,.283f,0),p+new Vector3(x*.316f,.129f,0),.087f,.709f,earth);
                    }
                }
                if(!town)return;
                foreach(int side in new[]{-1,1})
                {
                    var peg=new Vector3(.603f*side,.242f,-2.37f);
                    wall.Beam(peg,peg+Vector3.up*1.111f,.079f,.071f,wood);
                    var p=new Vector3(side*1.381f,1.104f,z-.061f);
                    detail.Box(p,new Vector3(.364f,.745f,.047f),Madder);
                    detail.Box(p+Vector3.back*.036f,new Vector3(.22f,.22f,.037f),canvas,Quaternion.Euler(0,0,45));
                }
                SlopingCanopy(0,.785f,-2.429f,z+.151f,1.368f,1.65f,earth);
                Flag(new Vector3(1.535f,1.841f,.693f));
            }

            void DryingRack()
            {
                var p=new Vector3(-1.27f,.041f,-1.288f);
                foreach(int side in new[]{-1,1})
                {
                    var c=p+Vector3.right*(side*.655f);
                    for(int sign=-1;sign<=1;sign+=2)
                        wall.Beam(c+Vector3.forward*(sign*.257f),c+new Vector3(0,1.47f,-sign*.057f),.055f,.052f,CampPole126);
                }
                wall.Beam(p+new Vector3(-.764f,1.184f,0),p+new Vector3(.792f,1.184f,0),.068f,.066f,CampPole126);
                for(int i=-1;i<=1;i++)
                {
                    var c=p+new Vector3(i*.355f,1.203f,0);
                    var dye=i==0?CampPaleHide126:CampWeathered126;
                    float length=i==0?.785f:.614f;
                    detail.Quad(c+new Vector3(-.126f,0,-.05f),c+new Vector3(.126f,0,-.05f),
                        c+new Vector3(.15f,-length,-.094f),c+new Vector3(-.15f,-length,-.094f),dye);
                    detail.Box(c+new Vector3(0,.106f-length,-.099f),new Vector3(.286f,.054f,.019f),i==0?team:Madder);
                }
            }

            void WindTower()
            {
                var p=new Vector3(-1.287f,2.237f,1.417f);
                wall.Box(p+Vector3.up*.65f,new Vector3(.88f,1.563f,.872f),facade);
                for(int side=-1;side<=1;side+=2)
                for(int i=-1;i<=1;i++)
                {
                    detail.Box(p+new Vector3(i*.246f,.917f,side*.442f),new Vector3(.143f,.718f,.086f),dark);
                    detail.Box(p+new Vector3(side*.445f,.917f,i*.246f),new Vector3(.086f,.722f,.143f),dark);
                }
                roof.Box(p+Vector3.up*1.368f,new Vector3(1.06f,.16f,1.057f),trim);
                roof.Box(p+Vector3.up*1.491f,new Vector3(.986f,.105f,.984f),facade);
                TileBand(new Vector3(0,1.542f,-1.816f),3.793f,.178f,Teal,canvas,17);
                Balcony(2.506f,-1.775f,1.637f,wood);
            }

            void IndigoGate()
            {
                float top=2.66f+age*.11f;
                float z=-.79f*d;
                for(int side=-1;side<=1;side+=2)
                {
                    foreach(float dx in new[]{.598f,1.264f})
                        HausaPinnacle121(new Vector3(side*dx,top-.434f,1.719f),.18f,.795f);
                    var wing=new Vector3(side*1.629f,1.749f,-.589f);
                    for(int i=-1;i<=1;i++)
                        wall.Beam(wing+new Vector3(i*.231f,0,0),wing+new Vector3(i*.231f,.122f,-1.162f),.104f,.109f,wood);
                    detail.Box(new Vector3(side*.692f,1.365f,z-.067f),new Vector3(.111f,1.916f,.078f),HausaIndigo121);
                }
                TileBand(new Vector3(0,top-.432f,z-.084f),1.687f,.287f,HausaIndigo121,HausaLight121,7);
                SlopingCanopy(0,.643f,-2.253f,z-.025f,1.695f,1.97f,HausaRaffia121);
            }

            bool RegionalHome()
            {
                if(age<3||entity.def.id!="house"||civ is not ("mexico" or "denmark" or "usa" or "italian" or "poland"))return false;
                int lot=Lot(entity);
                float top=2.194f+(lot==1?.138f:lot==2?-.112f:0);
                float front=-.73f;
                var foot=new Vector3(0,0,.198f);
                var p=foot+Vector3.up*top;
                var body=civ switch
                {
                    "denmark"=>DressBrick, "poland"=>Limewash, "usa"=>BuildingMaterial(S.Wood,new Color(.714f,.795f,.802f)),
                    _=>facade
                };
                wall.Box(foot+Vector3.up*((top+.23f)*.5f),new Vector3(2.127f,top-.23f,1.856f),body);
                wall.Box(foot+Vector3.up*.32f,new Vector3(2.2f,.187f,1.935f),stone);
                roof.Box(p,new Vector3(2.292f,.14f,2.013f),trim);
                Door(new Vector3(0,.233f,front-.061f),.48f,1.068f,0,true);
                bool arches=civ is "italian" or "mexico" or "denmark";
                for(int side=-1;side<=1;side+=2)
                {
                    Window(new Vector3(side*.681f,1.406f,front-.032f),.337f,.58f,0,arches);
                    Window(new Vector3(side*1.096f,1.279f,.254f),.372f,.589f,-side*90,arches);
                }
                if(PhasedConstruction)AddHallConstruction(foot,1.063f,.928f,top-.23f,.602f);
                switch(civ)
                {
                    case "mexico":
                        Roof(p+Vector3.up*.067f,1.163f,1.014f,.192f,2);
                        SlopingCanopy(0,1.232f,-1.263f,-.733f,1.543f,1.927f,RedClay);
                        foreach(int side in new[]{-1,1})
                            Column(new Vector3(side*.914f,.23f,-1.172f),1.323f,.067f,facade);
                        break;
                    case "italian":
                        TiledHip(p+Vector3.up*.076f,1.255f,1.067f,.441f,.136f,.608f);
                        wall.Box(new Vector3(0,1.602f,-.991f),new Vector3(2.194f,.104f,.576f),trim);
                        Balcony(2.081f,-1.23f,1.638f,wood);
                        foreach(int side in new[]{-1,1})
                            Column(new Vector3(side*.876f,.219f,-1.164f),1.38f,.067f,trim);
                        Chimney(p+new Vector3(.671f,.222f,.439f),.267f,.637f);
                        break;
                    case "denmark":
                        GableRoof(p+Vector3.up*.075f,1.163f,1.011f,1.075f,roofMat);
                        SteppedGable(p+new Vector3(0,.091f,-1.068f),1.135f,1.209f,5,body);
                        break;
                    case "poland":
                        TiledHip(p+Vector3.up*.062f,1.223f,1.082f,.894f,.735f,.56f);
                        TiledHip(p+Vector3.up*.626f,1.037f,.817f,.386f,.095f,.625f);
                        Porch(new Vector3(0,.24f,-.975f),.581f,.597f,1.229f);
                        break;
                    default:
                        GableRoof(p+Vector3.up*.076f,1.199f,1.038f,.837f,roofMat);
                        Pediment(p+new Vector3(0,.061f,-1.072f),1.153f,.843f,.092f);
                        Window(p+new Vector3(0,.347f,-1.163f),.272f,.311f,0,true);
                        SlopingCanopy(0,.962f,-1.308f,front,1.55f,1.841f,roofMat);
                        foreach(int side in new[]{-1,1})Column(new Vector3(side*.808f,.227f,-1.253f),1.341f,.048f,Limewash);
                        Chimney(p+new Vector3(.992f,-.354f,.392f),.232f,1.15f);
                        break;
                }
                if(lot==1)Barrel(new Vector3(.821f,.245f,-1.269f),.136f,.376f);
                else FlowerBox(new Vector3(-.713f,.294f,-1.199f));
                return true;
            }
        }
    }
}
