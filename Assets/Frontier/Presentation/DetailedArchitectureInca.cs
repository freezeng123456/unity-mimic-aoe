using UnityEngine;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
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
