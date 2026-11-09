using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool Indian => civ == "indian";

            Material IndiaSandstone => ArchitecturalMaterials.Get(S.Stone, new Color(.68f,.32f,.21f));
            Material IndiaBuff => ArchitecturalMaterials.Get(S.Stone, new Color(.77f,.60f,.39f));
            Material IndiaIvory => ArchitecturalMaterials.Get(S.Plaster, new Color(.92f,.84f,.66f));
            Material IndiaTile => ArchitecturalMaterials.Get(S.GlazedTile, new Color(.22f,.49f,.53f));

            void IndiaTown117()
            {
                float hall = 1.78f + age * .10f;
                var center = new Vector3(0,.23f,d*.21f);
                wall.Box(center + new Vector3(0,hall*.5f,d*.12f), new Vector3(w*1.43f,hall,d*.87f), IndiaSandstone);
                Cornice(center + new Vector3(0,hall,d*.12f),w*.75f,d*.47f,.13f,IndiaIvory);
                IndiaCanopy117(new Vector3(0,.23f+hall,d*.32f), w*.43f,.90f,IndiaIvory);
                for (int i=-1;i<=1;i++)
                    IndiaArch117(new Vector3(i*w*.43f,.23f,-d*.31f),w*.30f,hall*.52f,hall*.30f,w*.05f,.24f,IndiaIvory);
                roof.Box(new Vector3(0,.23f+hall*.93f,-d*.25f),new Vector3(w*1.55f,.23f,d*.47f),IndiaSandstone);
                foreach(int side in new[]{-1,1})
                {
                    var corner = new Vector3(side*w*.76f,.23f,d*.38f);
                    wall.Cylinder(corner+Vector3.up*(hall*.48f),w*.11f,hall*.96f,IndiaSandstone,8);
                    IndiaKiosk117(corner+Vector3.up*(hall*.97f),w*.14f,.36f,IndiaTile);
                    ground.Box(new Vector3(side*w*.73f,.27f,-d*.58f),new Vector3(w*.32f,.08f,d*.47f),IndiaBuff);
                }
                ground.Box(new Vector3(0,.25f,-d*.59f),new Vector3(w*.81f,.045f,d*.53f),IndiaBuff);
                Flag(new Vector3(w*.77f,1.33f,-d*.57f));
            }

            void IndiaHouse117()
            {
                var origin = new Vector3(0,.23f,d*.11f);
                float height = 1.47f + age*.06f;
                wall.Box(origin+Vector3.up*(height*.5f),new Vector3(w*1.47f,height,d*1.30f),IndiaIvory);
                Cornice(origin+Vector3.up*height,w*.80f,d*.72f,.16f,IndiaSandstone);
                IndiaArch117(new Vector3(0,.23f,-d*.61f),w*.48f,.75f,.30f,.07f,.14f,IndiaSandstone);
                detail.Box(new Vector3(0,.75f,-d*.566f),new Vector3(w*.46f,1.02f,.025f),dark);
                foreach(int side in new[]{-1,1})
                    IndiaScreen117(new Vector3(side*w*.54f,.98f,-d*.55f),w*.23f,.35f,IndiaBuff);
                IndiaCanopy117(origin+new Vector3(w*.32f,height,d*.20f),w*.28f,.40f,IndiaTile);
                Flag(new Vector3(-w*.67f,1.22f,-d*.73f));
            }

            void IndiaBarracks117()
            {
                var rear = new Vector3(0,.23f,d*.29f);
                wall.Box(rear+Vector3.up*.86f,new Vector3(w*1.56f,1.72f,d*.97f),IndiaBuff);
                Cornice(rear+Vector3.up*1.73f,w*.80f,d*.51f,.16f,IndiaSandstone);
                IndiaArch117(new Vector3(0,.23f,-d*.50f),w*.59f,1.03f,.40f,w*.105f,.24f,IndiaIvory);
                roof.Box(new Vector3(0,1.89f,-d*.49f),new Vector3(w*.95f,.17f,d*.32f),IndiaSandstone);
                foreach(int side in new[]{-1,1})
                {
                    var x=side*w*.61f;
                    IndiaScreen117(new Vector3(x,1.25f,-d*.22f),w*.31f,.46f,IndiaSandstone);
                    Barrel(new Vector3(x,.24f,-d*.64f),.14f,.36f);
                }
                Flag(new Vector3(w*.74f,1.77f,d*.48f));
            }

            void IndiaSacredField117()
            {
                var deck = new Vector3(0,.23f,d*.49f);
                foreach(int side in new[]{-1,1})
                {
                    wall.Box(new Vector3(side*w*.86f,.47f,d*.05f),new Vector3(w*.13f,.46f,d*1.55f),IndiaBuff);
                    wall.Box(new Vector3(side*w*.60f,.41f,-d*.72f),new Vector3(w*.51f,.34f,d*.14f),IndiaBuff);
                    for(int end=-1;end<=1;end+=2)
                        wall.Cylinder(deck+new Vector3(side*w*.74f,.69f,end*d*.25f),.054f,1.38f,wood,8);
                }
                var a=deck+new Vector3(-w*.86f,1.50f,-d*.31f);
                var b=deck+new Vector3(-w*.79f,1.28f,d*.30f);
                var c=deck+new Vector3(w*.79f,1.28f,d*.30f);
                var e=deck+new Vector3(w*.86f,1.50f,-d*.31f);
                roof.Quad(a,b,c,e,canvas);
                roof.Beam(a,e,.058f,.058f,wood);
                roof.Beam(b,c,.058f,.058f,wood);
                detail.Box(deck+new Vector3(0,.22f,-d*.13f),new Vector3(w*1.08f,.36f,d*.31f),IndiaBuff);
                detail.Box(deck+new Vector3(0,.41f,-d*.13f),new Vector3(w*.89f,.026f,d*.23f),dark);
                Flag(new Vector3(w*.77f,.45f,-d*.48f));
            }

            void IndiaCaravanserai117()
            {
                float wing=w*.46f;
                foreach(int side in new[]{-1,1})
                {
                    var x=side*w*.63f;
                    wall.Box(new Vector3(x,.92f,d*.23f),new Vector3(wing,1.38f,d*1.26f),IndiaBuff);
                    Cornice(new Vector3(x,1.62f,d*.22f),wing*.54f,d*.67f,.12f,IndiaSandstone);
                    IndiaArch117(new Vector3(x,.23f,-d*.43f),wing*.53f,.69f,.30f,.062f,.12f,IndiaIvory);
                    Barrel(new Vector3(x,.24f,-d*.67f),.15f,.44f);
                }
                IndiaArch117(new Vector3(0,.23f,-d*.59f),w*.58f,1.25f,.46f,w*.09f,.33f,IndiaSandstone);
                Cornice(new Vector3(0,2.13f,-d*.59f),w*.42f,d*.21f,.14f,IndiaIvory);
                IndiaCanopy117(new Vector3(0,2.21f,-d*.54f),w*.22f,.41f,IndiaTile);
                Flag(new Vector3(-w*.70f,1.69f,d*.55f));
            }

            void IndiaAgra117()
            {
                float rampart=1.54f + age*.10f;
                float halfGate=w*.24f;
                foreach(int side in new[]{-1,1})
                {
                    wall.Box(new Vector3(side*(halfGate+w*.46f)*.94f,.23f+rampart*.5f,-d*.68f),
                        new Vector3(w*.52f,rampart,d*.28f),IndiaSandstone);
                    wall.Box(new Vector3(side*w*.71f,.23f+rampart*.48f,d*.13f),
                        new Vector3(w*.27f,rampart*.96f,d*1.20f),IndiaSandstone);
                    for(int z=-1;z<=1;z+=2)
                    {
                        var tower=new Vector3(side*w*.72f,.23f,z*d*.63f);
                        wall.Lathe(tower,new[]{new Vector2(w*.24f,0),new Vector2(w*.21f,.24f),
                            new Vector2(w*.175f,rampart*.80f),new Vector2(w*.22f,rampart*.84f),
                            new Vector2(w*.22f,rampart*1.17f),new Vector2(0,rampart*1.17f)},IndiaSandstone,8);
                        if(z<0)IndiaKiosk117(tower+Vector3.up*(rampart*1.17f),w*.16f,.38f,IndiaIvory);
                    }
                    for(int merlon=0;merlon<3;merlon++)
                    {
                        float x=side*w*(.33f+merlon*.14f);
                        roof.Box(new Vector3(x,.23f+rampart+.092f,-d*.72f),new Vector3(w*.08f,.21f,d*.16f),IndiaSandstone);
                    }
                }
                wall.Box(new Vector3(0,.23f+rampart*.5f,d*.72f),new Vector3(w*1.48f,rampart,d*.20f),IndiaSandstone);
                Cornice(new Vector3(0,.23f+rampart,d*.72f),w*.78f,d*.13f,.15f,IndiaBuff);
                IndiaArch117(new Vector3(0,.23f,-d*.70f),halfGate*2,1.02f,.48f,w*.077f,.31f,IndiaIvory);
                ground.Box(new Vector3(0,.25f,-d*.06f),new Vector3(w*.70f,.045f,d*1.53f),IndiaBuff);
                Flag(new Vector3(w*.52f,rampart+.31f,d*.66f));
            }

            void IndiaKarni117()
            {
                var rear = new Vector3(0,.23f,d*.28f);
                wall.Box(rear+Vector3.up*.66f,new Vector3(w*1.09f,1.32f,d*1.04f),IndiaIvory);
                Cornice(rear+Vector3.up*1.29f,w*.60f,d*.58f,.13f,IndiaBuff);
                IndiaShikhara117(rear+Vector3.up*1.36f,w*.49f,1.76f);
                foreach(int side in new[]{-1,1})
                {
                    var p=new Vector3(side*w*.66f,1.24f,d*.41f);
                    wall.Box(p-Vector3.up*.50f,new Vector3(w*.35f,1.02f,d*.69f),IndiaIvory);
                    IndiaShikhara117(p,w*.19f,.75f);
                    IndiaScreen117(new Vector3(side*w*.60f,.99f,-d*.41f),w*.23f,.36f,IndiaBuff);
                }
                IndiaArch117(new Vector3(0,.23f,-d*.59f),w*.56f,.73f,.35f,w*.093f,.25f,IndiaBuff);
                Cornice(new Vector3(0,1.42f,-d*.57f),w*.44f,d*.25f,.13f,IndiaIvory);
                IndiaCanopy117(new Vector3(0,1.51f,-d*.55f),w*.25f,.38f,IndiaIvory);
                Steps(new Vector3(0,.23f,-d*.76f),w*.73f,d*.24f);
                Flag(new Vector3(-w*.72f,1.0f,-d*.52f));
            }

            void IndiaCharminar117()
            {
                float span=w*1.40f, archWidth=span*.59f;
                foreach(int side in new[]{-1,1})
                {
                    IndiaArch117(new Vector3(0,.23f,side*d*.58f),archWidth,1.24f,.65f,w*.12f,.29f,IndiaIvory);
                    foreach(int rear in new[]{-1,1})
                    {
                        var p=new Vector3(side*w*.69f,.23f,rear*d*.69f);
                        wall.Lathe(p,new[]{new Vector2(w*.17f,0),new Vector2(w*.16f,.21f),
                            new Vector2(w*.12f,1.84f),new Vector2(w*.10f,3.19f),
                            new Vector2(w*.095f,3.47f)},IndiaIvory,12);
                        foreach(float tier in new[]{1.84f,2.61f,3.34f})
                            roof.Lathe(p+Vector3.up*tier,new[]{new Vector2(w*.115f,0),new Vector2(w*.166f,.11f),
                                new Vector2(w*.166f,.21f),new Vector2(w*.108f,.21f)},IndiaBuff,12);
                        IndiaCanopy117(p+Vector3.up*3.53f,w*.13f,.50f,IndiaIvory);
                    }
                }
                roof.Box(new Vector3(0,2.42f,0),new Vector3(span,.20f,d*1.46f),IndiaIvory);
                roof.Box(new Vector3(0,2.61f,0),new Vector3(span*.92f,.21f,d*1.34f),IndiaBuff);
                for(int i=-1;i<=1;i++)
                    IndiaScreen117(new Vector3(i*w*.39f,2.61f,-d*.682f),w*.24f,.19f,IndiaSandstone);
                Flag(new Vector3(w*.50f,2.72f,d*.49f));
            }

            void IndiaTower117()
            {
                var basePoint=new Vector3(0,.23f,d*.09f);
                var height=3.38f+age*.16f;
                IndiaSquareShaft117(basePoint,w*.57f,d*.55f,height,IndiaBuff);
                for(int floor=0;floor<6;floor++)
                {
                    float t=floor/6f, y=.42f+t*(height-.51f);
                    float x=w*Mathf.Lerp(.58f,.38f,t), z=d*Mathf.Lerp(.56f,.37f,t);
                    Cornice(basePoint+Vector3.up*y,x,z,.112f,IndiaIvory);
                    IndiaScreen117(basePoint+new Vector3(0,y+.28f,-z+.008f),x*.74f,.31f,IndiaSandstone);
                }
                IndiaArch117(new Vector3(0,.23f,-d*.54f),w*.37f,.53f,.24f,w*.06f,.16f,IndiaSandstone);
                IndiaKiosk117(basePoint+Vector3.up*height,w*.32f,.40f,IndiaIvory);
                Flag(new Vector3(w*.65f,1.43f,-d*.47f));
            }

            void IndiaSquareShaft117(Vector3 p,float x,float z,float height,Material material)
            {
                var rim=new[]{new Vector3(-x,0,-z),new Vector3(-x,0,z),new Vector3(x,0,z),new Vector3(x,0,-z)};
                for(int i=0;i<rim.Length;i++)
                {
                    var a=rim[i];
                    var b=rim[(i+1)%rim.Length];
                    wall.Quad(p+b,p+b*.62f+Vector3.up*height,p+a*.62f+Vector3.up*height,p+a,material);
                }
                roof.Box(p+Vector3.up*(height+.06f),new Vector3(x*1.38f,.12f,z*1.38f),IndiaIvory);
            }

            void IndiaScreen117(Vector3 p,float width,float height,Material bars)
            {
                detail.Box(p,new Vector3(width,height,.036f),dark);
                for(int i=-2;i<=2;i++)
                    detail.Box(p+new Vector3(width*i*.18f,0,-.024f),new Vector3(width*.06f,height,.028f),bars);
                detail.Box(p+new Vector3(0,0,-.035f),new Vector3(width,height*.12f,.032f),bars);
            }

            void IndiaKiosk117(Vector3 p,float radius,float height,Material dome)
            {
                roof.Cylinder(p+Vector3.up*.054f,radius,.11f,IndiaBuff,12);
                for(int column=0;column<6;column++)
                {
                    float a=column*Mathf.PI/3;
                    var post=p+new Vector3(Mathf.Cos(a)*radius*.73f,.10f+height*.5f,Mathf.Sin(a)*radius*.73f);
                    wall.Cylinder(post,.033f,height,IndiaIvory,8);
                }
                IndiaCanopy117(p+Vector3.up*(height+.11f),radius*1.05f,radius*.88f,dome);
            }

            void IndiaShikhara117(Vector3 p,float radius,float height)
            {
                var profile=new[]{new Vector2(radius,0),new Vector2(radius*.98f,height*.19f),
                    new Vector2(radius*.88f,height*.37f),new Vector2(radius*.74f,height*.54f),
                    new Vector2(radius*.54f,height*.72f),new Vector2(radius*.32f,height*.89f),
                    new Vector2(radius*.18f,height*.96f),new Vector2(0,height)};
                roof.Lathe(p,profile,IndiaIvory,8,Quaternion.Euler(0,22.5f,0));
                for(int ring=1;ring<profile.Length-1;ring++)
                {
                    var section=profile[ring];
                    roof.Lathe(p,new[]{new Vector2(section.x*1.06f,section.y-.04f),
                        new Vector2(section.x*1.12f,section.y),
                        new Vector2(section.x*.99f,section.y+.045f)},IndiaBuff,8,Quaternion.Euler(0,22.5f,0));
                }
                Finial(p+Vector3.up*(height-.02f));
            }

            void IndiaCanopy117(Vector3 p,float radius,float height,Material material)
            {
                // Bulb shoulders flare above their drum and draw into a distinct point.
                var profile=new[]{new Vector2(radius*.73f,0),new Vector2(radius*.91f,height*.08f),
                    new Vector2(radius,height*.23f),new Vector2(radius*.97f,height*.40f),
                    new Vector2(radius*.81f,height*.58f),new Vector2(radius*.57f,height*.74f),
                    new Vector2(radius*.31f,height*.87f),new Vector2(radius*.12f,height*.96f),
                    new Vector2(radius*.04f,height)};
                const int sides=18;
                int stride=sides+1;
                var positions=new Vector3[profile.Length*stride];
                var normals=new Vector3[positions.Length];
                var uv=new Vector2[positions.Length];
                var faces=new int[(profile.Length-1)*sides*6];
                int next=0;
                for(int ring=0;ring<profile.Length;ring++)
                {
                    var section=profile[ring];
                    var tangent=profile[Mathf.Min(ring+1,profile.Length-1)]-profile[Mathf.Max(0,ring-1)];
                    for(int side=0;side<=sides;side++)
                    {
                        float arc=side/(float)sides;
                        float angle=arc*Mathf.PI*2;
                        var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        int i=ring*stride+side;
                        positions[i]=p+radial*section.x+Vector3.up*section.y;
                        normals[i]=(radial*tangent.y-Vector3.up*tangent.x).normalized;
                        uv[i]=new Vector2(arc*radius*Mathf.PI*2,section.y);
                        if(ring==0||side==sides)continue;
                        faces[next++]=i-stride;
                        faces[next++]=i;
                        faces[next++]=i+1;
                        faces[next++]=i-stride;
                        faces[next++]=i+1;
                        faces[next++]=i-stride+1;
                    }
                }
                roof.AddSurface(positions,normals,uv,faces,material);
                roof.Lathe(p,new[]{new Vector2(radius*.78f,-.11f),new Vector2(radius*.87f,-.065f),
                    new Vector2(radius*.91f,.005f),new Vector2(radius*.73f,.02f)},IndiaBuff,18);
                Finial(p+Vector3.up*height);
            }

            void IndiaArch117(Vector3 p,float width,float spring,float rise,float rim,float depth,Material material)
            {
                // Open, scalloped intrados with matching return surfaces and a separate
                // shadowed recess from the main wall, rather than painted-on openings.
                const int segments=24;
                float radius=width*.5f;
                Vector3 Point(float angle,float offset,float z)
                {
                    float lobe=Mathf.Abs(Mathf.Sin(angle*6))*Mathf.Sin(angle)*rise*.10f;
                    return p+new Vector3(Mathf.Cos(angle)*(radius+offset),spring+Mathf.Sin(angle)*(rise+offset)+lobe,z);
                }
                for(int i=0;i<segments;i++)
                {
                    float a=i*Mathf.PI/segments,b=(i+1)*Mathf.PI/segments,front=-depth*.5f,back=depth*.5f;
                    var ia=Point(a,0,front);var ib=Point(b,0,front);var oa=Point(a,rim,front);var ob=Point(b,rim,front);
                    var ja=Point(a,0,back);var jb=Point(b,0,back);var pa=Point(a,rim,back);var pb=Point(b,rim,back);
                    wall.Quad(ia,oa,ob,ib,material);
                    wall.Quad(jb,pb,pa,ja,material);
                    wall.Quad(oa,pa,pb,ob,material);
                    wall.Quad(ib,jb,ja,ia,material);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var foot=p+new Vector3(side*(radius+rim*.5f),0,0);
                    wall.Box(foot+Vector3.up*spring*.5f,new Vector3(rim,spring,depth),material);
                    detail.Box(foot+Vector3.up*.07f,new Vector3(rim*1.28f,.14f,depth*1.18f),IndiaBuff);
                }
            }
        }
    }
}
