using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool Hausa=>civ=="hausa";
            Material HausaClay121=>ArchitecturalMaterials.Get(S.Plaster,new Color(.72f,.51f,.31f));
            Material HausaLight121=>ArchitecturalMaterials.Get(S.Plaster,new Color(.89f,.72f,.48f));
            Material HausaOchre121=>ArchitecturalMaterials.Get(S.Plaster,new Color(.59f,.38f,.23f));
            Material HausaIndigo121=>ArchitecturalMaterials.Get(S.Cloth,new Color(.21f,.32f,.45f));
            Material HausaRaffia121=>ArchitecturalMaterials.Get(S.Wood,new Color(.72f,.58f,.34f));

            void HausaFoundation121()
            {
                ground.Box(new Vector3(0,.075f,0),new Vector3(w*2,.15f,d*2),HausaOchre121);
                ground.Box(new Vector3(0,.173f,0),new Vector3(w*1.98f,.09f,d*1.98f),HausaLight121);
            }

            void HausaPalace121()
            {
                var hall=new Vector3(0,.22f,d*.51f);
                HausaHall121(hall,w*.83f,d*.38f,2.26f+age*.12f);
                HausaParapet121(hall+Vector3.up*(2.26f+age*.12f),w*.79f,d*.34f,.28f);
                var gate=new Vector3(0,.22f,-d*.68f);
                HausaGate121(gate,w*.42f,d*.22f,2.55f+age*.12f,w*.36f,1.60f);
                foreach(int side in new[]{-1,1})
                {
                    var wing=new Vector3(side*w*.72f,.22f,d*.02f);
                    HausaHall121(wing,w*.18f,d*.80f,1.43f);
                    HausaParapet121(wing+Vector3.up*1.43f,w*.15f,d*.76f,.17f);
                    var tower=new Vector3(side*w*.67f,.22f,-d*.66f);
                    HausaHall121(tower,w*.23f,d*.24f,2.10f+age*.10f);
                    HausaParapet121(tower+Vector3.up*(2.10f+age*.10f),w*.19f,d*.20f,.23f);
                    HausaRecess121(tower+new Vector3(0,1.28f,-d*.225f),w*.12f,.56f);
                    if(age>=4)HausaPinnacle121(tower+new Vector3(0,2.15f+age*.10f,-d*.17f),.16f,.59f);
                    Flag(tower+new Vector3(-side*w*.13f,2.32f+age*.10f,d*.12f));
                }
                HausaMat121(new Vector3(0,.242f,-d*.24f),w*.62f,d*.57f);
            }

            void HausaUniversity121()
            {
                var hall=new Vector3(0,.22f,d*.39f);
                float height=1.77f+age*.14f;
                HausaHall121(hall,w*.80f,d*.48f,height);
                HausaParapet121(hall+Vector3.up*height,w*.75f,d*.43f,.22f);
                var entrance=hall+new Vector3(0,0,-d*.48f);
                HausaGate121(entrance,w*.36f,d*.15f,height-.17f,w*.32f,1.19f);
                for(int side=-1;side<=1;side+=2)
                {
                    HausaRecess121(entrance+new Vector3(side*w*.54f,.96f,-.018f),w*.135f,.46f);
                    var p=new Vector3(side*w*.74f,.22f,-d*.50f);
                    HausaPinnacle121(p,.20f,1.25f);
                    wall.Beam(p+new Vector3(0,.72f,-d*.30f),p+new Vector3(0,.72f,d*.31f),.23f,.23f,HausaClay121);
                }
                var desk=new Vector3(w*.31f,.40f,-d*.51f);
                HausaMat121(new Vector3(0,.243f,-d*.50f),w*.75f,d*.54f);
                detail.Box(desk,new Vector3(.65f,.29f,.40f),wood);
                detail.Box(desk+new Vector3(-.08f,.16f,0),new Vector3(.31f,.06f,.22f),HausaLight121,Quaternion.Euler(0,-14,0));
                detail.Box(desk+new Vector3(.16f,.17f,.025f),new Vector3(.17f,.055f,.16f),HausaIndigo121,Quaternion.Euler(0,8,0));
                Flag(hall+new Vector3(-w*.59f,height+.04f,-d*.33f));
            }

            void HausaMosque121()
            {
                var hall=new Vector3(0,.22f,.12f*d);
                const float hallHeight=1.78f;
                HausaHall121(hall,w*.84f,d*.70f,hallHeight);
                HausaParapet121(hall+Vector3.up*hallHeight,w*.80f,d*.66f,.20f);
                HausaGate121(new Vector3(0,.22f,-d*.62f),w*.30f,d*.14f,1.55f,w*.35f,1.15f);
                for(int side=-1;side<=1;side+=2)
                    HausaRecess121(new Vector3(side*w*.52f,1.12f,-d*.60f),w*.13f,.48f);

                var minaret=new Vector3(w*.49f,.22f,d*.49f);
                HausaHall121(minaret,.49f,.50f,3.26f);
                HausaParapet121(minaret+Vector3.up*3.26f,.44f,.44f,.20f);
                HausaPinnacle121(minaret+Vector3.up*3.49f,.29f,.52f);
                HausaRecess121(minaret+new Vector3(0,2.79f,-.459f),.25f,.43f);
                for(int level=0;level<3;level++)
                {
                    var crossbeam=minaret+new Vector3(0,1.80f+level*.40f,-.445f);
                    detail.Box(crossbeam+new Vector3(-.25f,0,0),new Vector3(.07f,.072f,.39f),HausaRaffia121);
                    detail.Box(crossbeam+new Vector3(.25f,0,0),new Vector3(.07f,.072f,.39f),HausaRaffia121);
                }
            }

            void HausaLivestockMarket121()
            {
                var rear=new Vector3(0,.22f,d*.59f);
                HausaHall121(rear,w*.80f,d*.25f,1.25f);
                HausaParapet121(rear+Vector3.up*1.25f,w*.76f,d*.22f,.13f);
                HausaRecess121(rear+new Vector3(w*.50f,.48f,-d*.248f),w*.15f,.35f);
                HausaCanopy121(new Vector3(0,1.56f,-d*.06f),w*.86f,d*.38f);
                foreach(int side in new[]{-1,1})
                {
                    var outer=new Vector3(side*w*.87f,.23f,0);
                    for(int i=0;i<4;i++)HausaPenPost121(outer+Vector3.forward*(d*(-.79f+i*.49f)),.75f);
                    foreach(float y in new[]{.30f,.57f})
                        wall.Beam(outer+new Vector3(0,y,-d*.82f),outer+new Vector3(0,y,d*.68f),.08f,.085f,wood);
                    var feed=new Vector3(side*w*.59f,.36f,-d*.65f);
                    detail.Box(feed,new Vector3(w*.36f,.18f,d*.18f),HausaRaffia121);
                    detail.Box(feed+Vector3.up*.095f,new Vector3(w*.29f,.022f,d*.13f),HausaOchre121);
                    Crate(new Vector3(side*w*.60f,.22f,d*.24f),.33f,.23f,.29f);
                }
                Flag(rear+new Vector3(-w*.68f,1.32f,0));
            }

            void HausaTown121()
            {
                var hall=new Vector3(0,.22f,d*.39f);
                float height=1.98f+age*.11f;
                HausaHall121(hall,w*.73f,d*.49f,height);
                HausaParapet121(hall+Vector3.up*height,w*.68f,d*.43f,.22f);
                var gate=new Vector3(0,.22f,-d*.54f);
                HausaGate121(gate,w*.37f,d*.25f,height+.46f,w*.33f,1.33f);
                foreach(int side in new[]{-1,1})
                {
                    var wing=new Vector3(side*w*.64f,.22f,-d*.21f);
                    HausaHall121(wing,w*.23f,d*.48f,1.43f);
                    HausaRecess121(wing+new Vector3(0,.66f,-d*.463f),w*.15f,.44f);
                    HausaPinnacle121(gate+new Vector3(side*w*.34f,height+.41f,-d*.20f),.13f,.47f);
                }
                Flag(hall+new Vector3(-w*.59f,height+.10f,-d*.28f));
            }

            void HausaHouse121()
            {
                var house=new Vector3(0,.22f,d*.12f);
                float height=1.46f+(age>=3?.18f:0);
                HausaHall121(house,w*.74f,d*.66f,height);
                HausaParapet121(house+Vector3.up*height,w*.69f,d*.61f,.15f);
                HausaGate121(house+new Vector3(-w*.17f,0,-d*.58f),w*.31f,d*.19f,height-.15f,w*.29f,.89f);
                HausaRecess121(house+new Vector3(w*.42f,.77f,-d*.64f),w*.17f,.37f);
                detail.Lathe(new Vector3(w*.58f,.23f,-d*.69f),new[]{new Vector2(.11f,0),new Vector2(.17f,.13f),
                    new Vector2(.16f,.24f),new Vector2(.083f,.30f),new Vector2(.094f,.34f)},HausaOchre121,10);
                Flag(house+new Vector3(-w*.60f,height+.10f,-d*.39f));
            }

            void HausaHall121(Vector3 p,float halfWidth,float halfDepth,float height)
            {
                // Slightly battered walls put a shadowed parapet over thick mud masonry.
                RoofFrustum(p,halfWidth,halfDepth,halfWidth-.075f,halfDepth-.07f,height,HausaClay121,wall);
                roof.Box(p+Vector3.up*(height+.035f),new Vector3(halfWidth*1.89f,.09f,halfDepth*1.86f),HausaOchre121);
                highest=Mathf.Max(highest,p.y+height+.10f);
            }

            void HausaParapet121(Vector3 p,float halfWidth,float halfDepth,float height)
            {
                Cornice(p+Vector3.up*(height*.42f),halfWidth,halfDepth,height,HausaLight121);
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})
                    HausaPinnacle121(p+new Vector3(side*halfWidth,height*.76f,end*halfDepth),.10f,height*1.46f);
            }

            void HausaPinnacle121(Vector3 p,float radius,float height)
            {
                RoofFrustum(p,radius,radius,radius*.49f,radius*.49f,height,HausaLight121);
                highest=Mathf.Max(highest,p.y+height);
            }

            void HausaGate121(Vector3 p,float halfWidth,float halfDepth,float height,float opening,float doorHeight)
            {
                HausaHall121(p,halfWidth,halfDepth,height);
                var front=p+new Vector3(0,0,-halfDepth-.025f);
                float arch=opening*.36f;
                detail.Box(front+new Vector3(0,doorHeight*.50f,-.025f),new Vector3(opening,doorHeight,.065f),dark);
                wall.Arch(front+Vector3.back*.047f,opening,doorHeight-.08f,arch,.075f,.085f,HausaLight121,10);
                wall.Arch(front+Vector3.back*.042f,opening+.30f,doorHeight+.035f,arch+.10f,.036f,.048f,HausaLight121,10);
                float inner=opening*.89f;
                for(int i=0;i<5;i++)
                    detail.Box(front+new Vector3((i-2)*inner/5,doorHeight*.474f,-.068f),
                        new Vector3(inner/5-.009f,doorHeight*.91f,.033f),i%2==0?wood:HausaOchre121);
                detail.Beam(front+new Vector3(-inner*.45f,doorHeight*.31f,-.093f),
                    front+new Vector3(inner*.45f,doorHeight*.69f,-.093f),.047f,.038f,HausaRaffia121);
                detail.Beam(front+new Vector3(-inner*.45f,doorHeight*.69f,-.097f),
                    front+new Vector3(inner*.45f,doorHeight*.31f,-.097f),.047f,.038f,HausaRaffia121);
                for(int side=-1;side<=1;side+=2)
                {
                    var spur=p+new Vector3(side*(halfWidth-.07f),0,-halfDepth+.023f);
                    RoofFrustum(spur,.14f,.26f,.073f,.087f,height*.90f,HausaClay121,wall);
                    HausaPinnacle121(spur+Vector3.up*(height*.90f),.079f,.20f);
                }
                float stripe=Mathf.Max(doorHeight+arch+.16f,height-.26f);
                detail.Box(front+new Vector3(0,stripe,-.018f),new Vector3(halfWidth*1.40f,.055f,.052f),HausaLight121);
                for(int j=-2;j<=2;j++)
                    detail.Box(front+new Vector3(j*halfWidth*.25f,stripe+.09f,-.037f),new Vector3(.087f,.087f,.05f),
                        j%2==0?team:HausaLight121,Quaternion.Euler(0,0,45));
                Steps(front,opening*1.23f,.29f);
            }

            void HausaRecess121(Vector3 p,float width,float height)
            {
                detail.Box(p+Vector3.back*.034f,new Vector3(width,height,.061f),dark);
                detail.Arch(p+new Vector3(0,-height*.50f,-.056f),width,height*.79f,height*.25f,.036f,.05f,HausaLight121,8);
                detail.Box(p+new Vector3(0,-height*.48f,-.06f),new Vector3(width+.085f,.043f,.093f),HausaLight121);
            }

            void HausaMat121(Vector3 p,float width,float depth)
            {
                ground.Box(p,new Vector3(width,.023f,depth),HausaRaffia121);
                for(int n=-2;n<=2;n++)
                    ground.Box(p+new Vector3(0,.018f,n*depth*.18f),new Vector3(width*.96f,.013f,depth*.05f),n%2==0?HausaIndigo121:team);
            }

            void HausaCanopy121(Vector3 p,float halfWidth,float halfDepth)
            {
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                {
                    var post=p+new Vector3(x*halfWidth*.91f,-.08f,z*halfDepth*.91f);
                    wall.Beam(new Vector3(post.x,.22f,post.z),post,.075f,.075f,wood);
                }
                for(int n=0;n<7;n++)
                {
                    float a=Mathf.Lerp(-halfWidth,halfWidth,n/7f),b=Mathf.Lerp(-halfWidth,halfWidth,(n+1)/7f);
                    var cloth=n%3==0?team:n%2==0?HausaIndigo121:canvas;
                    var front=p+new Vector3(a,-.084f,-halfDepth);
                    var centre=p+new Vector3(a,-.02f,0);
                    var back=p+new Vector3(a,.13f,halfDepth);
                    var strip=Vector3.right*(b-a);
                    roof.Quad(front,centre,centre+strip,front+strip,cloth);
                    roof.Quad(centre,back,back+strip,centre+strip,cloth);
                    roof.Quad(front+strip,centre+strip,centre,front,cloth);
                    roof.Quad(centre+strip,back+strip,back,centre,cloth);
                    roof.Box(front+strip*.5f+Vector3.down*.06f,new Vector3(b-a,.13f,.031f),cloth);
                }
                highest=Mathf.Max(highest,p.y+.14f);
            }

            void HausaPenPost121(Vector3 p,float height)
            {
                wall.Lathe(p,new[]{new Vector2(.074f,0),new Vector2(.071f,height-.07f),new Vector2(.026f,height)},wood,6);
            }
        }
    }
}
