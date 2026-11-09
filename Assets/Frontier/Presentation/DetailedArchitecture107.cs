using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            Material IndigoTile107=>ArchitecturalMaterials.Get(S.Tile,new Color(.27f,.37f,.39f));
            Material RedLacquer107=>ArchitecturalMaterials.Get(S.Wood,new Color(.65f,.22f,.13f));
            Material GoldLeaf107=>ArchitecturalMaterials.Get(S.Metal,new Color(.86f,.61f,.21f));
            Material WhitePlaster107=>ArchitecturalMaterials.Get(S.Plaster,new Color(.91f,.85f,.73f));

            void JapaneseTown107()
            {
                var hall=new Vector3(0,.26f,d*.15f);
                JapaneseHall107(hall,w*.72f,d*.57f,2.14f,WhitePlaster107,RedLacquer107);
                JapaneseRoof107(hall+Vector3.up*2.19f,w*.84f,d*.69f,1.23f,IndigoTile107,wood);
                var porch=new Vector3(0,.23f,-d*.60f);
                JapanesePorch107(porch,w*.44f,d*.21f,1.39f,RedLacquer107);
                JapaneseRoof107(porch+Vector3.up*1.42f,w*.50f,d*.29f,.59f,IndigoTile107,wood);
                if(age>=2)
                {
                    var upper=hall+new Vector3(0,2.91f,d*.08f);
                    JapaneseHall107(upper,w*.34f,d*.26f,.88f,WhitePlaster107,wood);
                    JapaneseRoof107(upper+Vector3.up*.91f,w*.47f,d*.39f,.79f,IndigoTile107,wood);
                }
                Flag(new Vector3(w*.83f,2.09f,-d*.50f));
            }

            void JapaneseBarracks107()
            {
                var hall=new Vector3(0,.23f,d*.19f);
                JapaneseHall107(hall,w*.73f,d*.54f,1.81f,WhitePlaster107,wood);
                JapaneseRoof107(hall+Vector3.up*1.85f,w*.91f,d*.68f,.97f,IndigoTile107,wood);
                JapanesePorch107(new Vector3(0,.23f,-d*.51f),w*.53f,d*.18f,1.30f,RedLacquer107);
                JapaneseRoof107(new Vector3(0,1.57f,-d*.51f),w*.64f,d*.24f,.53f,IndigoTile107,wood);
                Flag(new Vector3(w*.77f,1.83f,-d*.62f));
            }

            void JapaneseShrine107(bool toshogu)
            {
                var hall=new Vector3(0,.31f,d*.19f);
                Material lacquer=RedLacquer107,tiles=IndigoTile107,ornament=toshogu?GoldLeaf107:wood;
                float height=toshogu?2.12f:1.35f;
                JapaneseHall107(hall,w*.55f,d*.48f,height,toshogu?WhitePlaster107:lacquer,lacquer);
                JapaneseRoof107(hall+Vector3.up*(height+.05f),w*.73f,d*.60f,toshogu?1.03f:.72f,tiles,ornament);
                var porch=new Vector3(0,.26f,-d*.32f);
                JapanesePorch107(porch,w*.53f,d*.22f,height*.78f,lacquer);
                JapaneseRoof107(porch+Vector3.up*(height*.78f+.03f),w*.63f,d*.27f,.52f,tiles,ornament);
                JapaneseGate107(new Vector3(0,.22f,-d*.78f),w*.44f,toshogu?1.62f:1.04f);
                foreach(int side in new[]{-1,1})
                {
                    var lantern=new Vector3(side*w*.72f,.22f,-d*.60f);
                    detail.Cylinder(lantern+Vector3.up*.31f,.09f,.62f,stone,8);
                    detail.Box(lantern+Vector3.up*.68f,new Vector3(.28f,.23f,.28f),glass);
                    detail.Cylinder(lantern+Vector3.up*.82f,.22f,.09f,trim,8);
                }
                if(toshogu)
                {
                    var tower=new Vector3(w*.68f,.24f,d*.45f);
                    for(int floor=0;floor<3;floor++)
                    {
                        float extent=.52f-floor*.095f;
                        var p=tower+Vector3.up*(floor*.82f);
                        wall.Box(p+Vector3.up*.37f,new Vector3(extent*1.7f,.74f,extent*1.7f),lacquer);
                        JapaneseRoof107(p+Vector3.up*.73f,extent,extent,.31f,tiles,ornament);
                    }
                    roof.Cylinder(tower+Vector3.up*2.93f,.065f,.52f,ornament,8);
                }
                Flag(new Vector3(-w*.74f,toshogu?2.45f:1.46f,-d*.14f));
            }

            void JapanesePavilion107()
            {
                var bronze=GoldLeaf107;
                var deck=new Vector3(0,.26f,d*.04f);
                ground.Box(deck+Vector3.up*.13f,new Vector3(w*1.58f,.26f,d*1.45f),wood);
                for(int floor=0;floor<3;floor++)
                {
                    float scale=1f-floor*.19f;
                    var hall=deck+Vector3.up*(.27f+floor*1.15f);
                    JapaneseHall107(hall,w*.63f*scale,d*.57f*scale,1.04f,floor==0?WhitePlaster107:bronze,floor==0?wood:bronze);
                    JapaneseRoof107(hall+Vector3.up*1.07f,w*.80f*scale,d*.76f*scale,.60f,IndigoTile107,bronze);
                }
                var spire=deck+Vector3.up*4.24f;
                roof.Cylinder(spire+Vector3.up*.21f,.08f,.43f,bronze,8);
                roof.Beam(spire+new Vector3(-.32f,.29f,0),spire+new Vector3(.32f,.48f,0),.13f,.12f,bronze);
                Flag(new Vector3(-w*.81f,2.47f,-d*.52f));
            }

            void JapaneseTorii107()
            {
                ground.Box(new Vector3(0,.237f,0),new Vector3(w*.65f,.025f,d*1.85f),earth);
                for(int i=0;i<4;i++)
                {
                    float halfWidth=w*(.76f-i*.105f),height=3.03f-i*.32f;
                    JapaneseGate107(new Vector3(0,.24f,d*(-.68f+i*.44f)),halfWidth,height);
                }
                foreach(int side in new[]{-1,1})
                {
                    var pavilion=new Vector3(side*w*.70f,.25f,d*.53f);
                    JapaneseHall107(pavilion,w*.17f,d*.26f,1.10f,WhitePlaster107,RedLacquer107);
                    JapaneseRoof107(pavilion+Vector3.up*1.12f,w*.25f,d*.36f,.54f,IndigoTile107,wood);
                }
                Flag(new Vector3(w*.84f,2.08f,-d*.45f));
            }

            void JapaneseCastle107()
            {
                var deck=new Vector3(0,.25f,d*.05f);
                ground.Box(deck+Vector3.up*.26f,new Vector3(w*1.73f,.52f,d*1.68f),stone);
                ground.Box(deck+Vector3.up*.62f,new Vector3(w*1.51f,.25f,d*1.46f),trim);
                for(int floor=0;floor<4;floor++)
                {
                    float scale=1-floor*.18f;
                    var hall=deck+Vector3.up*(.73f+floor*1.38f);
                    JapaneseHall107(hall,w*.64f*scale,d*.57f*scale,1.28f,WhitePlaster107,wood);
                    JapaneseRoof107(hall+Vector3.up*1.31f,w*.84f*scale,d*.74f*scale,.80f,IndigoTile107,wood);
                }
                foreach(int side in new[]{-1,1})
                {
                    var wing=new Vector3(side*w*.67f,.27f,-d*.43f);
                    JapaneseHall107(wing,w*.23f,d*.28f,1.38f,WhitePlaster107,wood);
                    JapaneseRoof107(wing+Vector3.up*1.42f,w*.31f,d*.37f,.58f,IndigoTile107,wood);
                    Flag(wing+Vector3.up*1.94f);
                }
            }

            void JapaneseBuddha108()
            {
                var bronze=ArchitecturalMaterials.Get(S.Metal,new Color(.28f,.51f,.46f));
                var darkBronze=ArchitecturalMaterials.Get(S.Metal,new Color(.19f,.36f,.33f));
                var platform=new Vector3(0,.24f,d*.09f);
                for(int step=0;step<3;step++)
                {
                    float inset=1f-.12f*step;
                    ground.Box(platform+Vector3.up*(.12f+.24f*step),new Vector3(w*1.66f*inset,.24f,d*1.56f*inset),step==1?trim:stone);
                }
                var basePoint=platform+Vector3.up*.72f;
                detail.Cylinder(basePoint+Vector3.up*.13f,1.61f,.27f,darkBronze,28);
                detail.Lathe(basePoint,new[]{
                    new Vector2(1.60f,.25f),new Vector2(1.66f,.46f),new Vector2(1.51f,.63f),
                    new Vector2(1.12f,.86f),new Vector2(.75f,.96f),new Vector2(0,.98f)
                },bronze,24);
                detail.Lathe(basePoint+new Vector3(0,.63f,.10f),new[]{
                    new Vector2(1.05f,0),new Vector2(1.02f,.31f),new Vector2(.85f,.74f),
                    new Vector2(.96f,1.18f),new Vector2(.99f,1.50f),new Vector2(.78f,1.72f),
                    new Vector2(.43f,1.86f),new Vector2(.31f,1.93f)
                },bronze,20);
                foreach(int side in new[]{-1,1})
                {
                    detail.Lathe(basePoint+new Vector3(.74f*side,.66f,-.18f),new[]{
                        new Vector2(0,-.17f),new Vector2(.46f,-.11f),new Vector2(.66f,.02f),
                        new Vector2(.52f,.24f),new Vector2(.21f,.38f),new Vector2(0,.41f)
                    },bronze,16);
                    var shoulder=basePoint+new Vector3(side*.72f,2.04f,-.02f);
                    var elbow=basePoint+new Vector3(side*.96f,1.10f,-.28f);
                    var wrist=basePoint+new Vector3(side*.34f,.96f,-.84f);
                    var forearm=wrist-elbow;
                    detail.Lathe((shoulder+elbow)*.5f,new[]{
                        new Vector2(.27f,-.53f),new Vector2(.31f,-.20f),new Vector2(.33f,.17f),new Vector2(.19f,.53f)
                    },bronze,16,Quaternion.FromToRotation(Vector3.up,shoulder-elbow));
                    detail.Cylinder((elbow+wrist)*.5f,.19f,forearm.magnitude,bronze,16,
                        Quaternion.FromToRotation(Vector3.up,forearm));
                    detail.Box(wrist,new Vector3(.47f,.13f,.34f),bronze,Quaternion.Euler(0,side*-20,0));
                    detail.Lathe(basePoint+new Vector3(side*.44f,2.86f,.08f),new[]{
                        new Vector2(0,-.37f),new Vector2(.12f,-.25f),new Vector2(.125f,.19f),new Vector2(0,.29f)
                    },bronze,14);
                    var brow=basePoint+new Vector3(side*.20f,3.02f,-.405f);
                    detail.Beam(brow+new Vector3(-.12f,.018f,.006f),brow+new Vector3(.12f,-.018f,0),.035f,.047f,darkBronze);
                    var lantern=new Vector3(w*.65f*side,.23f,-d*.54f);
                    detail.Cylinder(lantern+Vector3.up*.31f,.105f,.62f,stone,12);
                    detail.Box(lantern+Vector3.up*.71f,new Vector3(.34f,.24f,.34f),stone);
                    detail.Cylinder(lantern+Vector3.up*.88f,.24f,.10f,trim,8);
                }
                var head=basePoint+new Vector3(0,2.57f,.07f);
                detail.Lathe(head,new[]{
                    new Vector2(.31f,-.14f),new Vector2(.35f,0),new Vector2(.43f,.13f),new Vector2(.47f,.37f),
                    new Vector2(.45f,.62f),new Vector2(.36f,.79f),new Vector2(.17f,.88f),new Vector2(0,.89f)
                },bronze,24);
                detail.Lathe(head+Vector3.up*.56f,new[]{
                    new Vector2(.46f,0),new Vector2(.48f,.10f),new Vector2(.40f,.25f),
                    new Vector2(.26f,.38f),new Vector2(.21f,.51f),new Vector2(0,.59f)
                },darkBronze,24);
                detail.Beam(head+new Vector3(0,.35f,-.40f),head+new Vector3(0,.22f,-.53f),.095f,.075f,bronze);
                detail.Box(head+new Vector3(0,.13f,-.40f),new Vector3(.19f,.034f,.075f),darkBronze);
                detail.Beam(basePoint+new Vector3(-.73f,2.04f,-.53f),basePoint+new Vector3(.49f,1.18f,-.68f),.10f,.08f,darkBronze);
                Flag(new Vector3(-w*.79f,1.86f,d*.50f));
            }

            void JapaneseHall107(Vector3 p,float halfWidth,float halfDepth,float height,Material infill,Material joinery)
            {
                wall.Box(p+Vector3.up*(height*.5f),new Vector3(halfWidth*2,height,halfDepth*2),infill);
                float front=-halfDepth-.022f;
                detail.Box(p+new Vector3(0,height*.44f,front),new Vector3(halfWidth*.65f,height*.77f,.04f),dark);
                for(int bay=-2;bay<=2;bay++)
                {
                    float x=bay*halfWidth*.49f;
                    wall.Box(p+new Vector3(x,height*.5f,front),new Vector3(.09f,height,.09f),joinery);
                    if(Mathf.Abs(bay)!=1)continue;
                    var screen=p+new Vector3(x,height*.55f,front-.03f);
                    detail.Box(screen,new Vector3(halfWidth*.26f,height*.37f,.035f),canvas);
                    detail.Box(screen+new Vector3(0,0,-.024f),new Vector3(halfWidth*.27f,.035f,.016f),joinery);
                    detail.Box(screen+new Vector3(0,0,-.024f),new Vector3(.035f,height*.37f,.016f),joinery);
                }
                foreach(float level in new[]{.13f,.91f})
                    wall.Box(p+Vector3.up*(height*level),new Vector3(halfWidth*2.07f,.10f,halfDepth*2.07f),joinery);
            }

            void JapanesePorch107(Vector3 p,float halfWidth,float halfDepth,float height,Material lacquer)
            {
                ground.Box(p+Vector3.up*.07f,new Vector3(halfWidth*2,.14f,halfDepth*2),wood);
                foreach(int side in new[]{-1,1})
                    foreach(int row in new[]{-1,1})
                        wall.Box(p+new Vector3(side*halfWidth*.88f,height*.5f,row*halfDepth*.76f),new Vector3(.12f,height,.12f),lacquer);
                wall.Box(p+Vector3.up*(height-.11f),new Vector3(halfWidth*2,.11f,halfDepth*2),lacquer);
            }

            void JapaneseGate107(Vector3 p,float halfWidth,float height)
            {
                var lacquer=RedLacquer107;
                foreach(int side in new[]{-1,1})
                {
                    var basePoint=p+Vector3.right*(side*halfWidth*.69f);
                    var pillarTop=p+new Vector3(side*halfWidth*.63f,height*.91f,0);
                    wall.Beam(basePoint,pillarTop,.18f,.18f,lacquer);
                    ground.Cylinder(basePoint+Vector3.up*.10f,.16f,.20f,stone,12);
                }
                wall.Box(p+Vector3.up*(height*.69f),new Vector3(halfWidth*1.72f,.125f,.16f),lacquer);
                roof.Box(p+Vector3.up*(height*.89f),new Vector3(halfWidth*1.76f,.18f,.25f),lacquer);
                foreach(int side in new[]{-1,1})
                    roof.Beam(p+new Vector3(side*halfWidth*.60f,height*.97f,0),
                        p+new Vector3(side*halfWidth,height*1.04f,0),.34f,.13f,IndigoTile107);
                roof.Box(p+Vector3.up*(height*.97f),new Vector3(halfWidth*1.26f,.13f,.34f),IndigoTile107);
                detail.Box(p+new Vector3(0,height*.79f,-.105f),new Vector3(.22f,height*.16f,.052f),GoldLeaf107);
            }

            void JapaneseRoof107(Vector3 p,float halfWidth,float halfDepth,float rise,Material tile,Material crest)
            {
                // Four curved courses form the wide, swept eaves and a long raised ridge.
                Vector2[] scales={Vector2.one,new Vector2(.94f,.84f),new Vector2(.77f,.47f),new Vector2(.58f,.045f)};
                float[] elevations={.10f,0,.38f,1};
                Vector3 Corner(int ring,int side)
                {
                    int x=side==0||side==3?-1:1;
                    int z=side<2?-1:1;
                    return p+new Vector3(x*halfWidth*scales[ring].x,rise*elevations[ring],z*halfDepth*scales[ring].y);
                }
                for(int side=0;side<4;side++)
                {
                    int next=(side+1)%4;
                    for(int ring=0;ring<3;ring++)
                        roof.Quad(Corner(ring,side),Corner(ring+1,side),Corner(ring+1,next),Corner(ring,next),tile,1.65f);
                    var first=Corner(0,side);var last=Corner(0,next);
                    roof.Beam(first,last,.18f,.105f,tile);
                    roof.Beam(first-Vector3.up*.10f,last-Vector3.up*.10f,.14f,.077f,crest);
                }
                roof.Box(p+Vector3.up*(rise+.048f),new Vector3(halfWidth*1.23f,.12f,.18f),tile);
                foreach(int side in new[]{-1,1})
                    roof.Beam(p+new Vector3(side*halfWidth*.48f,rise+.057f,0),
                        p+new Vector3(side*halfWidth*.63f,rise+.16f,0),.16f,.11f,crest);
            }
        }
    }
}
