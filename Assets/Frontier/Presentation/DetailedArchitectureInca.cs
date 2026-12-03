using UnityEngine;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void IncaReserveHall()
            {
                float galleryDepth=d*.54f;
                ground.Box(new Vector3(0,.12f,0),new Vector3(w*1.96f,.23f,d*1.92f),stone);
                Hall(new Vector3(0,.08f,d*.17f),w*.89f,galleryDepth,1.65f,false);
                var yard=new ArchitecturalGeometry();
                for(int row=0;row<3;row++)
                for(int tile=-4;tile<=4;tile++)
                    yard.Box(new Vector3((tile+(row%2)*.25f)*w*.19f,.27f,-d*(.45f+row*.16f)),
                        new Vector3(w*.17f,.06f,d*.14f),(row+tile)%3==0?trim:stone);
                foreach(int side in new[]{-1,1})
                {
                    float x=side*w*.90f;
                    yard.Box(new Vector3(x,.49f,-d*.54f),new Vector3(.38f,.49f,d*.75f),stone);
                    yard.Box(new Vector3(x,.76f,-d*.54f),new Vector3(.47f,.083f,d*.81f),trim);
                    Vector3 post=new Vector3(side*w*.63f,.29f,-d*.72f);
                    yard.Beam(post,post+Vector3.up*1.24f,.09f,.09f,wood);
                    for(int stripe=0;stripe<3;stripe++)
                        yard.Box(post+new Vector3(-side*.20f,1.11f-stripe*.134f,0),
                            new Vector3(.39f,.131f,.045f),stripe==1?canvas:team);
                }
                Crate(new Vector3(-w*.43f,.27f,-d*.43f),.48f,.32f,.44f);
                Feature(yard,"Stone parade apron and woven standards",1);
            }

            void IncaRidgeCitadel()
            {
                ground.Box(new Vector3(0,.12f,0),new Vector3(w*2.06f,.24f,d*1.96f),stone);
                CitadelStonework(new Vector3(0,.23f,d*.10f),w*.96f,d*.84f,.31f,.96f,facade);
                CitadelStonework(new Vector3(0,.54f,d*.21f),w*.86f,d*.66f,.29f,.96f,stone);
                CitadelStonework(new Vector3(0,.83f,d*.32f),w*.79f,d*.52f,.27f,.94f,facade);
                float gate=w*.26f;
                Vector3 entrance=new Vector3(0,.23f,-d*.72f);
                for(int i=0;i<6;i++)
                    ground.Box(new Vector3(0,.23f+i*.075f,-d*.91f+i*d*.13f),
                        new Vector3(gate*2.65f,.12f+i*.145f,d*.15f),i%2==0?stone:trim);
                foreach(int side in new[]{-1,1})
                {
                    float x=side*w*.70f,z=d*.16f;
                    var center=new Vector3(x,0,z);
                    CitadelStonework(center+Vector3.up*.29f,w*.27f,d*.48f,1.26f,.84f,stone);
                    CitadelStonework(center+Vector3.up*1.55f,w*.225f,d*.403f,.91f,.91f,facade);
                    Cornice(center+Vector3.up*2.54f,w*.23f,d*.44f,.19f,trim);
                    for(int i=0;i<4;i++)
                    {
                        float slit=z+(i-1.5f)*d*.20f;
                        detail.Box(new Vector3(x,i%2==0?2.66f:2.76f,slit),
                            new Vector3(w*.53f,.27f,d*.095f),stone);
                        detail.Box(new Vector3(x+side*w*.205f,2.15f,slit),
                            new Vector3(.035f,.31f,.13f),dark);
                    }
                    var post=new Vector3(x,2.61f,z+d*.25f);
                    detail.Beam(post,post+Vector3.up*1.22f,.085f,.085f,wood);
                    detail.Box(post+new Vector3(-side*.24f,.93f,0),new Vector3(.48f,.46f,.055f),team);
                }
                var left=entrance+new Vector3(-gate,0,0);
                var right=entrance+new Vector3(gate,0,0);
                var topLeft=entrance+new Vector3(-gate*.66f,1.36f,0);
                var topRight=entrance+new Vector3(gate*.66f,1.36f,0);
                detail.Quad(left,topLeft,topRight,right,dark);
                detail.Beam(left,topLeft,.18f,.23f,trim);
                detail.Beam(right,topRight,.18f,.23f,trim);
                detail.Beam(topLeft,topRight,.21f,.24f,trim);
                Hall(new Vector3(0,.94f,d*.56f),w*.46f,d*.26f,1.07f,false);
                highest=Mathf.Max(highest,3.9f);
            }

            void CitadelStonework(Vector3 baseCenter,float halfWidth,float halfDepth,float height,float batter,Material material)
            {
                Vector3 Point(int x,int z,bool top)
                {
                    float footprint=top?batter:1;
                    return baseCenter+new Vector3(x*halfWidth*footprint,top?height:0,z*halfDepth*footprint);
                }
                wall.Quad(Point(-1,-1,false),Point(-1,-1,true),Point(1,-1,true),Point(1,-1,false),material);
                wall.Quad(Point(1,1,false),Point(1,1,true),Point(-1,1,true),Point(-1,1,false),material);
                wall.Quad(Point(-1,1,false),Point(-1,1,true),Point(-1,-1,true),Point(-1,-1,false),material);
                wall.Quad(Point(1,-1,false),Point(1,-1,true),Point(1,1,true),Point(1,1,false),material);
                wall.Quad(Point(-1,-1,true),Point(-1,1,true),Point(1,1,true),Point(1,-1,true),material);
            }

            void IncaAssemblyCourt()
            {
                ground.Box(new Vector3(0,.17f,0),new Vector3(w*1.83f,.17f,d*1.83f),earth);
                for(int row=-3;row<=3;row++)
                for(int column=-4;column<=4;column++)
                {
                    float x=column*w*.183f+(row%2)*.084f,z=row*d*.232f;
                    ground.Box(new Vector3(x,.27f,z),new Vector3(w*.164f,.052f,d*.21f),
                        (column+row)%3==0?trim:stone);
                }
                foreach(int side in new[]{-1,1})
                {
                    wall.Box(new Vector3(side*w*.86f,.48f,-d*.08f),new Vector3(.37f,.59f,d*1.55f),stone);
                    wall.Box(new Vector3(side*w*.86f,.79f,-d*.08f),new Vector3(.42f,.12f,d*1.58f),trim);
                    wall.Box(new Vector3(side*w*.57f,.41f,-d*.85f),new Vector3(w*.53f,.43f,.30f),stone);
                }
                ground.Box(new Vector3(0,.32f,d*.56f),new Vector3(w*1.66f,.38f,d*.59f),trim);
                Hall(new Vector3(0,.51f,d*.64f),w*.58f,d*.25f,1.10f,false);
                Trough(new Vector3(w*.48f,.26f,-d*.42f),.86f,.35f);
                foreach(int side in new[]{-1,1})
                {
                    var post=new Vector3(w*.72f*side,.26f,-d*.68f);
                    detail.Beam(post,post+Vector3.up*1.42f,.072f,.074f,wood);
                    detail.Box(post+new Vector3(-side*.12f,1.13f,.048f),new Vector3(.28f,.45f,.036f),team);
                }
            }

            void IncaTerraceCourt()
            {
                bool town=entity.def.id=="town";
                bool house=entity.def.id==World.IncaHouse;
                bool station=entity.def.id==World.IncaTambo;
                bool yard=entity.def.id==World.IncaYard;
                float halfWidth=w*(house?.72f:.78f);
                float halfDepth=d*(station?.46f:.56f);
                float wallHeight=town?2.03f:house?1.24f:station?1.45f:1.78f;
                var hall=new Vector3(0,0,d*.29f);
                const float sill=.23f;
                float top=sill+wallHeight;
                wall.Box(hall+Vector3.up*(sill+wallHeight*.5f),
                    new Vector3(halfWidth*2,wallHeight,halfDepth*2),facade);
                Cornice(hall+Vector3.up*(sill+.12f),halfWidth+.045f,halfDepth+.045f,.24f,stone);

                float rise=Mathf.Clamp(halfWidth*(station?.76f:.96f),.58f,1.86f);
                var eaves=hall+Vector3.up*top;
                float roofWidth=halfWidth+.12f,roofDepth=halfDepth+.15f;
                GableRoof(eaves,roofWidth,roofDepth,rise,roofMat);
                foreach(int side in new[]{-1,1})
                {
                    for(int i=0;i<3;i++)
                    {
                        float fraction=(i+1)*.21f;
                        roof.Box(eaves+new Vector3(side*roofWidth*(1-fraction),rise*fraction+.025f,0),
                            new Vector3(.11f,.07f,roofDepth*2),roofMat);
                    }
                    roof.Box(eaves+new Vector3(side*(roofWidth-.025f),.025f,0),
                        new Vector3(.16f,.18f,roofDepth*2),roofMat);
                }
                highest=Mathf.Max(highest,top+rise+.1f);
                AddHallConstruction(hall,halfWidth,halfDepth,wallHeight,rise);
                float front=hall.z-halfDepth;
                for(int i=0;i<3;i++)
                {
                    float z=-d*.87f+i*.15f;
                    ground.Box(new Vector3(0,.19f+i*.03f,z),new Vector3(w*(1.71f-i*.13f),.07f+i*.06f,.29f),
                        i==0?stone:trim);
                }
                var portal=new ArchitecturalGeometry();
                float gate=house?.27f:.36f;
                float left=-gate,right=gate,lintel=wallHeight*.64f+.23f;
                var lowerLeft=new Vector3(left,.25f,front-.105f);
                var upperLeft=new Vector3(left*.68f,lintel,front-.105f);
                var lowerRight=new Vector3(right,.25f,front-.105f);
                var upperRight=new Vector3(right*.68f,lintel,front-.105f);
                portal.Quad(lowerLeft,upperLeft,upperRight,lowerRight,dark);
                portal.Beam(lowerLeft,upperLeft,.13f,.11f,stone);
                portal.Beam(lowerRight,upperRight,.13f,.11f,stone);
                portal.Beam(upperLeft,upperRight,.15f,.13f,trim);
                Feature(portal,"Trapezoidal stone doorway",1);

                if(station||yard)
                {
                    wall.Box(new Vector3(-w*.72f,.41f,-d*.38f),new Vector3(.17f,.38f,d*.81f),stone);
                    wall.Box(new Vector3(w*.72f,.41f,-d*.38f),new Vector3(.17f,.38f,d*.81f),stone);
                    Crate(new Vector3(-w*.51f,.33f,-d*.55f),.42f,.32f,.36f);
                    Barrel(new Vector3(w*.52f,.31f,-d*.46f),.17f,.53f);
                }
                if(house)
                {
                    var stores=new ArchitecturalGeometry();
                    var clay=ProceduralArt.Mat(new Color(.58f,.29f,.18f));
                    var clayProfile=new[]{new Vector2(.13f,0),new Vector2(.22f,.095f),new Vector2(.23f,.29f),
                        new Vector2(.145f,.42f),new Vector2(.151f,.46f),new Vector2(.122f,.46f),new Vector2(.116f,.40f)};
                    Vector3 leftJar=new Vector3(-w*.56f,.245f,front-.47f);
                    stores.Lathe(leftJar,clayProfile,clay,14);
                    stores.Lathe(leftJar+new Vector3(.44f,0,-.21f),clayProfile,ProceduralArt.Mat(new Color(.69f,.40f,.23f)),14);
                    var rack=new Vector3(w*.54f,.28f,front-.46f);
                    foreach(int side in new[]{-1,1})
                    {
                        var foot=rack+new Vector3(side*.28f,0,0);
                        stores.Beam(foot,foot+Vector3.up*.69f,.075f,.07f,wood);
                    }
                    stores.Box(rack+Vector3.up*.63f,new Vector3(.64f,.072f,.24f),wood);
                    var grain=ProceduralArt.Mat(new Color(.84f,.62f,.25f));
                    for(int i=0;i<5;i++)
                    {
                        var cob=rack+new Vector3((i-2)*.095f,.60f,-.14f);
                        stores.Beam(cob,cob+new Vector3(.025f,-.24f,-.027f),.066f,.058f,grain);
                    }
                    Feature(stores,"Terrace jars and hanging maize",2);
                }
                else
                {
                    float x=w*.61f,z=-d*.63f;
                    var post=new Vector3(x,.25f,z);
                    detail.Beam(post,post+Vector3.up*1.07f,.075f,.075f,wood);
                    detail.Box(new Vector3(x,.97f,z-.045f),new Vector3(.32f,.36f,.034f),team);
                }
            }
        }
    }
}
