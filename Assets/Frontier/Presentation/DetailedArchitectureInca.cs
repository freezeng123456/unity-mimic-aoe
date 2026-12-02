using UnityEngine;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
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
                if(!house)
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
