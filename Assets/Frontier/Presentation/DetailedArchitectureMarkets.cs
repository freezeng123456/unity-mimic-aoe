using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            // The 3x3 exchange has one clear trading side. Its canopy and stock
            // follow the local economy rather than the player's team colour.
            Material Dye(float r,float g,float b)=>BuildingMaterial(S.Cloth,new Color(r,g,b));
            Material Indigo=>Dye(.155f,.295f,.473f);
            Material Madder=>Dye(.674f,.206f,.12f);
            Material Saffron=>Dye(.91f,.622f,.195f);
            Material Teal=>Dye(.095f,.421f,.395f);
            enum Ware { Baskets, Pottery, Cloth, Provisions, Barrels }

            bool TradingStreet()
            {
                if(age<2)return false;
                Ware stock;
                switch(civ)
                {
                    case "ottoman":
                        TradingArcade(facade,trim,1.827f);
                        Dome(new Vector3(0,2.095f,.29f),.83f,.717f,"Bazaar cupola",BuildingMaterial(S.Slate,new Color(.296f,.36f,.397f)));
                        Finial(new Vector3(0,2.806f,.29f));
                        ShopShade(0,1.065f,-.88f,1.811f,Teal,canvas,7);
                        stock=Ware.Pottery;break;
                    case "indian":
                        TradingArcade(IndiaSandstone,IndiaIvory,1.739f);
                        IndiaKiosk117(new Vector3(0,1.844f,.263f),.585f,.441f,IndiaTile);
                        ShopShade(0,1.107f,-.905f,1.702f,Madder,Saffron,9);
                        stock=Ware.Cloth;break;
                    case "italian":
                        TradingArcade(facade,trim,1.822f);
                        TiledHip(new Vector3(0,1.919f,.12f),1.341f,1.123f,.559f,.131f,.588f);
                        Balcony(2.236f,-.902f,1.763f,trim);
                        stock=Ware.Cloth;break;
                    case "malta":
                        TradingArcade(BuildingMaterial(S.Stone,new Color(.864f,.758f,.568f)),trim,1.749f);
                        Roof(new Vector3(0,1.847f,.115f),1.282f,1.107f,.09f,2);
                        ShopShade(0,1.028f,-.904f,1.715f,Madder,canvas,5);
                        stock=Ware.Barrels;break;
                    case "ethiopia":
                        TradingArcade(GondarMasonry122,CarvedStone122,1.681f);
                        roof.Lathe(new Vector3(0,1.79f,.145f),new[]{new Vector2(1.354f,0),new Vector2(1.354f,.114f),
                            new Vector2(.828f,.39f),new Vector2(.115f,.886f)},TukulThatch122,16);
                        Finial(new Vector3(0,2.632f,.145f));
                        stock=Ware.Baskets;break;
                    case "wayfarer":
                    case "hausa":
                        EarthenExchange(Hausa);
                        stock=Hausa?Ware.Cloth:Ware.Pottery;break;
                    case "lakota":
                        HideExchange();
                        stock=Ware.Baskets;break;
                    case "haudenosaunee":
                        BarkExchange();
                        stock=Ware.Provisions;break;
                    case "inca":
                        PlateauExchange(false);
                        stock=Ware.Cloth;break;
                    case "aztec":
                        PlateauExchange(true);
                        stock=Ware.Pottery;break;
                    case "highland":
                        WeighHouse(stone,roofMat,.84f,true);
                        Wheel(new Vector3(.72f,.79f,.551f),.362f);
                        stock=Ware.Barrels;break;
                    case "german":
                        WeighHouse(Limewash,RedClay,1.174f,false);
                        TimberFront(new Vector3(0,1.837f,-1.039f),1.135f,1.174f);
                        stock=Ware.Provisions;break;
                    case "swedish":
                        WeighHouse(facade,roofMat,.753f,false);
                        foreach(int side in new[]{-1,1})
                            roof.Beam(new Vector3(side*1.268f,1.861f,-1.042f),new Vector3(0,2.633f,-1.042f),.094f,.097f,Limewash);
                        stock=Ware.Barrels;break;
                    case "denmark":
                        WeighHouse(DressBrick,roofMat,1.007f,false);
                        SteppedGable(new Vector3(0,1.833f,-1.044f),1.268f,1.258f,5,DressBrick);
                        stock=Ware.Provisions;break;
                    case "poland":
                        WeighHouse(Limewash,RedClay,.639f,true);
                        CopperCrown(new Vector3(0,2.402f,.21f),.409f,.737f,Verdigris);
                        stock=Ware.Cloth;break;
                    case "usa":
                        WeighHouse(DressBrick,roofMat,.634f,false);
                        Pediment(new Vector3(0,1.877f,-1.07f),1.195f,.584f,.071f);
                        Dial(new Vector3(0,2.076f,-1.131f),.142f,trim);
                        stock=Ware.Provisions;break;
                    case "mexico":
                        StuccoExchange(1.84f,facade,Teal,Saffron);
                        BellBay(new Vector3(-.618f,1.985f,.62f),.306f,.472f,facade);
                        TiledHip(new Vector3(-.618f,2.517f,.62f),.397f,.38f,.12f,.11f,.241f);
                        stock=Ware.Pottery;break;
                    case "spanish":
                        StuccoExchange(1.725f,facade,Madder,canvas);
                        foreach(int side in new[]{-1,1})Chimney(new Vector3(side*.924f,1.926f,.525f),.247f,.633f);
                        stock=Ware.Barrels;break;
                    case "portuguese":
                        StuccoExchange(2.071f,Limewash,Indigo,canvas);
                        Balcony(2.147f,-.052f,1.561f,Indigo);
                        stock=Ware.Provisions;break;
                    default:return false;
                }
                MarketGoods(stock);
                return true;
            }

            void TradingArcade(Material stonework,Material columns,float top)
            {
                wall.Box(new Vector3(0,(top+.23f)*.5f,.767f),new Vector3(2.265f,top-.23f,.643f),stonework);
                wall.Box(new Vector3(0,top,.098f),new Vector3(2.479f,.198f,2.016f),stonework);
                roof.Box(new Vector3(0,top+.106f,.098f),new Vector3(2.551f,.102f,2.092f),columns);
                Door(new Vector3(0,.236f,.429f),.615f,.996f,0,true);
                for(int i=-1;i<=1;i++)
                    wall.Arch(new Vector3(i*.773f,.23f,-.796f),.65f,top-.727f,.38f,.093f,.185f,columns,10);
                for(int side=-1;side<=1;side+=2)
                    wall.Arch(new Vector3(side*1.081f,.23f,-.093f),1.194f,top-.841f,.517f,.112f,.18f,columns,10,Quaternion.Euler(0,90,0));
            }

            void EarthenExchange(bool desert)
            {
                var render=desert?HausaClay121:facade;
                float height=desert?1.646f:1.908f;
                wall.Box(new Vector3(0,(height+.23f)*.5f,.691f),new Vector3(2.228f,height-.23f,1.015f),render);
                roof.Box(new Vector3(0,height,.69f),new Vector3(2.396f,.127f,1.171f),wood);
                roof.Box(new Vector3(0,height+.112f,.69f),new Vector3(2.396f,.156f,1.171f),render);
                Door(new Vector3(0,.23f,.141f),.688f,1.098f,0,true);
                for(int i=-3;i<=3;i++)
                {
                    detail.Cylinder(new Vector3(i*.329f,height-.089f,.072f),.05f,.384f,wood,8,Quaternion.Euler(90,0,0));
                    if(desert&&i%2!=0)HausaPinnacle121(new Vector3(i*.34f,height+.192f,.286f),.143f,.424f);
                }
                if(!desert)
                {
                    var tower=new Vector3(.716f,0,.766f);
                    wall.Box(tower+Vector3.up*2.104f,new Vector3(.596f,1.328f,.62f),render);
                    for(int i=-1;i<=1;i++)detail.Box(tower+new Vector3(.148f*i,2.417f,-.326f),new Vector3(.083f,.416f,.063f),dark);
                    roof.Box(tower+Vector3.up*2.72f,new Vector3(.744f,.122f,.777f),trim);
                }
                ShopShade(0,1.161f,.156f,height-.064f,desert?HausaIndigo121:Madder,desert?canvas:Saffron,7);
            }

            void WeighHouse(Material end,Material cover,float rise,bool hipped)
            {
                wall.Box(new Vector3(0,1.039f,.854f),new Vector3(2.262f,1.614f,.569f),end);
                var cap=new Vector3(0,1.848f,.123f);
                Door(new Vector3(0,.237f,.54f),.588f,1.159f,0,false);
                var post=swedish||civ=="usa"?Limewash:wood;
                foreach(int side in new[]{-1,1})
                {
                    var foot=new Vector3(side*1.04f,.224f,-.824f);
                    wall.Box(foot+Vector3.up*.797f,new Vector3(.144f,1.61f,.151f),post);
                    wall.Beam(foot+Vector3.up*1.172f,foot+new Vector3(-side*.362f,1.586f,0),.092f,.074f,post);
                    wall.Beam(foot+Vector3.up*1.128f,foot+new Vector3(0,1.579f,.546f),.085f,.077f,post);
                }
                roof.Box(cap+Vector3.down*.046f,new Vector3(2.452f,.169f,2.142f),post);
                if(hipped)RoofFrustum(cap,1.29f,1.133f,.588f,.1f,rise,cover);
                else GableRoof(cap,1.277f,1.128f,rise,cover);
                var sign=new Vector3(0,1.433f,-.861f);
                foreach(float x in new[]{-.256f,.256f})detail.Beam(sign+new Vector3(x,0,0),sign+new Vector3(x,.384f,0),.033f,.03f,iron);
                detail.Box(sign,new Vector3(.771f,.297f,.104f),wood);
                detail.Box(sign+Vector3.back*.061f,new Vector3(.668f,.246f,.025f),team);
                detail.Cylinder(sign+Vector3.back*.081f,.084f,.041f,brass,10,Quaternion.Euler(90,0,0));
            }

            void StuccoExchange(float h,Material plaster,Material textile,Material edge)
            {
                wall.Box(new Vector3(0,(h+.23f)*.5f,.61f),new Vector3(2.34f,h-.23f,1.12f),plaster);
                wall.Box(new Vector3(0,h,.61f),new Vector3(2.434f,.144f,1.257f),trim);
                TiledHip(new Vector3(0,h+.033f,.61f),1.315f,.715f,.82f,.073f,.441f);
                Door(new Vector3(0,.24f,.013f),.559f,1.083f,0,true);
                foreach(int side in new[]{-1,1})
                    Window(new Vector3(side*.73f,h-.545f,.03f),.321f,.459f,0,true);
                ShopShade(0,1.242f,-.092f,Mathf.Min(1.82f,h-.085f),textile,edge,7);
            }

            void HideExchange()
            {
                LakotaTipi126(new Vector3(.652f,.22f,.563f),.581f,1.939f,18);
                // A separate low shelter at one side keeps the smoke opening clear.
                for(int i=-1;i<=1;i+=2)
                {
                    var foot=new Vector3(-.733f+i*.421f,.229f,.59f);
                    wall.Beam(foot,foot+new Vector3(.04f,1.595f,-.139f),.078f,.085f,CampPole126);
                }
                roof.Beam(new Vector3(-1.18f,1.696f,.472f),new Vector3(-.089f,1.696f,.472f),.075f,.081f,CampPole126);
                ShopShade(-.385f,.842f,.414f,1.653f,CampPaleHide126,CampHide126,5);
            }

            void BarkExchange()
            {
                var bark=BuildingMaterial(S.Wood,new Color(.486f,.302f,.164f));
                var pale=BuildingMaterial(S.Wood,new Color(.603f,.439f,.285f));
                Vector3 Rib(float a,float z)=>new Vector3(Mathf.Sin(a)*1.187f,1.403f+.798f*Mathf.Cos(a),z);
                for(int i=-6;i<6;i++)
                {
                    float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                    roof.Quad(Rib(a,-.883f),Rib(a,1.067f),Rib(b,1.067f),Rib(b,-.883f),i%3==0?pale:bark);
                    foreach(float z in new[]{-.882f,.088f,1.063f})roof.Beam(Rib(a,z),Rib(b,z),.061f,.053f,wood);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var foot=new Vector3(side*1.138f,.223f,-.795f);
                    wall.Beam(foot,foot+Vector3.up*1.24f,.087f,.087f,wood);
                    wall.Box(new Vector3(side*1.117f,.829f,.471f),new Vector3(.129f,1.226f,1.104f),bark);
                }
                detail.Box(new Vector3(0,1.483f,-.89f),new Vector3(2.301f,.085f,.097f),wood);
                for(int i=-2;i<=2;i++)
                {
                    var c=new Vector3(i*.323f,1.31f,-.893f);
                    detail.Box(c,new Vector3(.281f,.306f,.042f),i%2==0?canvas:team);
                    detail.Box(c+Vector3.back*.022f,new Vector3(.106f,.106f,.025f),Madder,Quaternion.Euler(0,0,45));
                }
            }

            void PlateauExchange(bool stepped)
            {
                var tile=BuildingMaterial(S.Stone,new Color(.674f,.591f,.431f));
                wall.Box(new Vector3(0,.878f,.753f),new Vector3(2.173f,1.311f,.707f),tile);
                for(int side=-1;side<=1;side+=2)
                {
                    var p=new Vector3(side*1.069f,.23f,-.73f);
                    wall.Box(p+Vector3.up*.659f,new Vector3(.195f,1.342f,.177f),stepped?tile:wood);
                    wall.Box(p+Vector3.up*1.281f,new Vector3(.306f,.157f,.27f),stepped?Teal:wood);
                }
                roof.Box(new Vector3(0,1.604f,.15f),new Vector3(2.514f,.159f,2.071f),wood);
                if(stepped)
                {
                    for(int tier=0;tier<3;tier++)
                        roof.Box(new Vector3(0,1.741f+tier*.157f,.148f),new Vector3(2.558f-tier*.434f,.176f,2.128f-tier*.39f),tier==1?Teal:tile);
                    ShopShade(0,1.138f,-.854f,1.572f,Teal,Madder,7);
                }
                else
                {
                    var straw=BuildingMaterial(S.Wood,new Color(.789f,.558f,.294f));
                    RoofFrustum(new Vector3(0,1.677f,.15f),1.329f,1.125f,.178f,.769f,1.07f,straw);
                    for(int side=-1;side<=1;side+=2)
                    for(int k=-1;k<=1;k++)
                        roof.Beam(new Vector3(.171f*side,2.759f,.15f+k*.679f),new Vector3(1.326f*side,1.68f,.15f+k*.925f),.06f,.065f,wood);
                }
            }

            void TimberFront(Vector3 origin,float span,float rise)
            {
                roof.Box(origin,new Vector3(span*2,.117f,.101f),wood);
                roof.Box(origin+Vector3.up*rise*.469f,new Vector3(.086f,rise*.987f,.107f),wood);
                for(int side=-1;side<=1;side+=2)
                {
                    roof.Beam(origin+Vector3.right*(side*span),origin+Vector3.up*rise,.106f,.109f,wood);
                    roof.Beam(origin,origin+new Vector3(side*span*.492f,rise*.497f,0),.073f,.093f,wood);
                }
            }

            void ShopShade(float center,float half,float rear,float top,Material textile,Material edging,int panels)
            {
                const float front=-1.215f;
                float fall=Mathf.Min(.305f,(rear-front)*.453f);
                Vector3 Cloth(float u,float v)
                {
                    float droop=.086f*Mathf.Sin(u*Mathf.PI);
                    float tension=.053f*Mathf.Sin(Mathf.PI*v)+.012f*Mathf.Sin(u*Mathf.PI*panels*2);
                    return new Vector3(center+half*(2*u-1),top-v*fall-droop-tension,Mathf.Lerp(rear,front,v));
                }
                for(int side=0;side<=1;side++)
                {
                    var topCorner=Cloth(side,1);
                    wall.Beam(new Vector3(topCorner.x,.23f,front),topCorner+Vector3.up*.057f,.053f,.059f,wood);
                }
                wall.Beam(Cloth(0,1),Cloth(1,1),.045f,.055f,wood);
                for(int i=0;i<panels;i++)
                {
                    var dye=i==0||i==panels-1||i==panels/2?edging:textile;
                    float begin=i/(float)panels,end=(i+1)/(float)panels;
                    for(int j=0;j<3;j++)
                    {
                        var a=Cloth(begin,j/3f);var b=Cloth(begin,(j+1)/3f);
                        var c=Cloth(end,(j+1)/3f);var e=Cloth(end,j/3f);
                        roof.Quad(a,e,c,b,dye);
                        roof.Quad(b,c,e,a,dye);
                    }
                    for(int k=0;k<4;k++)
                    {
                        Vector3 Lip(int j)=>Cloth((i+j*.25f)/panels,1);
                        Vector3 Hem(int j)=>Lip(j)-Vector3.up*(.068f+.084f*Mathf.Sin(j*Mathf.PI*.25f));
                        roof.Quad(Lip(k),Lip(k+1),Hem(k+1),Hem(k),dye);
                    }
                }
            }

            void MarketGoods(Ware kind)
            {
                // A single bench, with clear space for both end posts.
                const float z=-.695f;
                for(int side=-1;side<=1;side+=2)
                {
                    wall.Box(new Vector3(.819f*side,.468f,z),new Vector3(.099f,.477f,.432f),wood);
                    wall.Beam(new Vector3(.815f*side,.272f,z),new Vector3(.481f*side,.677f,z),.069f,.063f,wood);
                }
                detail.Box(new Vector3(0,.715f,z),new Vector3(1.972f,.094f,.471f),wood);
                for(int i=-2;i<=2;i++)
                {
                    var p=new Vector3(i*.366f,.763f,z);
                    if(kind==Ware.Cloth)
                    {
                        var dye=i==0?team:i==-1?Saffron:i==1?Teal:i<0?Madder:canvas;
                        detail.Box(p+Vector3.up*.065f,new Vector3(.337f,.13f,.482f),dye);
                        float drop=.277f+.057f*(i%3);
                        detail.Box(p+new Vector3(0,.128f-drop*.5f,-.248f),new Vector3(.336f,drop,.027f),dye);
                        detail.Box(p+new Vector3(0,.167f-drop,-.269f),new Vector3(.336f,.029f,.019f),canvas);
                        detail.Cylinder(p+Vector3.up*.212f,.091f,.332f,dye,9,Quaternion.Euler(0,0,90));
                    }
                    else if(kind==Ware.Pottery)
                    {
                        float h=i%2==0?.36f:.252f;
                        var glaze=BuildingMaterial(S.GlazedTile,i==0?new Color(.21f,.473f,.536f):new Color(.676f,.309f,.152f));
                        detail.Lathe(p,new[]{new Vector2(.075f,0),new Vector2(.133f,h*.37f),new Vector2(.127f,h*.59f),
                            new Vector2(.057f,h*.83f),new Vector2(.081f,h),new Vector2(.052f,h)},glaze,10);
                        detail.Cylinder(p+Vector3.up*(h*.963f),.051f,.014f,dark,9);
                    }
                    else if(kind==Ware.Barrels) Barrel(p,.146f,i%2==0?.391f:.285f);
                    else
                    {
                        var dye=i==0?Madder:i%2==0?Saffron:leaf;
                        detail.Lathe(p,new[]{new Vector2(.12f,0),new Vector2(.174f,.144f),new Vector2(.159f,.174f),
                            new Vector2(.132f,.157f)},kind==Ware.Baskets?canvas:wood,9);
                        detail.Lathe(p,new[]{new Vector2(.146f,.116f),new Vector2(.107f,.19f),new Vector2(0,.233f)},dye,9);
                    }
                }
            }
        }
    }
}
