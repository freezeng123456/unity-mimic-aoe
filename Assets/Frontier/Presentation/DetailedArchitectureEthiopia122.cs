using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            bool Ethiopian=>civ=="ethiopia";
            Material HighlandStone122=>ArchitecturalMaterials.Get(S.Stone,new Color(.64f,.51f,.38f));
            Material CarvedStone122=>ArchitecturalMaterials.Get(S.Plaster,new Color(.76f,.61f,.46f));
            Material TrenchStone122=>ArchitecturalMaterials.Get(S.Stone,new Color(.39f,.31f,.27f));
            Material GondarMasonry122=>ArchitecturalMaterials.Get(S.Stone,new Color(.57f,.56f,.48f));
            Material GondarDome122=>ArchitecturalMaterials.Get(S.Slate,new Color(.31f,.36f,.31f));
            Material TukulThatch122=>ArchitecturalMaterials.Get(S.Wood,new Color(.65f,.49f,.28f));

            void MountainMonastery122()
            {
                // A sunken court and one cruciform stone mass borrow Lalibela's
                // visual language at RTS scale. The inner floor sits below the rim.
                ground.Box(new Vector3(0,.10f,0),new Vector3(w*2,.20f,d*2),HighlandStone122);
                ground.Box(new Vector3(0,.218f,.05f*d),new Vector3(w*1.72f,.034f,d*1.69f),TrenchStone122);
                foreach(int side in new[]{-1,1})
                {
                    var lip=new Vector3(side*w*.89f,.20f,d*.08f);
                    RoofFrustum(lip,w*.11f,d*.87f,w*.075f,d*.84f,.26f,CarvedStone122,ground);
                }
                RoofFrustum(new Vector3(0,.20f,d*.89f),w*.81f,d*.10f,w*.77f,d*.063f,.27f,CarvedStone122,ground);

                float north=d*.17f, height=1.42f+age*.085f;
                float spineWidth=w*.34f, spineDepth=d*.59f, transeptDepth=d*.27f;
                var foot=new Vector3(0,.238f,north);
                RockHewnArm122(foot,spineWidth,spineDepth,height);
                foreach(int side in new[]{-1,1})
                {
                    float armWidth=w*.22f;
                    RockHewnArm122(foot+Vector3.right*(side*(spineWidth+armWidth-.021f)),armWidth,transeptDepth,height);
                    var front=foot+new Vector3(side*w*.51f,.56f,-transeptDepth-.018f);
                    EthiopiaOpening122(front,w*.15f,.29f,.09f,false);
                }
                var door=foot+new Vector3(0,0,-spineDepth-.035f);
                EthiopiaOpening122(door,w*.29f,.68f,.19f,true);
                detail.Box(door+new Vector3(0,1.04f,-.053f),new Vector3(w*.51f,.065f,.075f),CarvedStone122);

                float roofY=foot.y+height+.093f;
                roof.Box(new Vector3(0,roofY,north),new Vector3(w*.105f,.045f,d*.92f),TrenchStone122);
                foreach(int side in new[]{-1,1})
                    roof.Box(new Vector3(side*w*.219f,roofY,north),new Vector3(w*.33f,.045f,d*.105f),TrenchStone122);
                var cross=new Vector3(0,roofY+.10f,north+d*.17f);
                EthiopiaCross122(cross,.44f,.082f,brass);
                Flag(new Vector3(-w*.71f,.50f,d*.66f));
                highest=Mathf.Max(highest,cross.y+.53f);
            }

            void RockHewnArm122(Vector3 foot,float halfWidth,float halfDepth,float height)
            {
                RoofFrustum(foot,halfWidth,halfDepth,halfWidth-.042f,halfDepth-.044f,height,HighlandStone122,wall);
                roof.Box(foot+Vector3.up*(height+.042f),new Vector3(halfWidth*2.00f,.084f,halfDepth*2.00f),CarvedStone122);
                foreach(int side in new[]{-1,1})
                    detail.Box(foot+new Vector3(side*(halfWidth-.071f),height*.43f,-halfDepth-.008f),
                        new Vector3(.055f,height*.76f,.064f),CarvedStone122);
            }

            void EthiopianPalace122()
            {
                // Gondar's crenellated curtain, round corner towers and compact
                // central keep make a single stepped silhouette.
                float baseY=.24f, keep=2.00f+age*.12f;
                var main=new Vector3(0,baseY,d*.34f);
                wall.Box(main+Vector3.up*keep*.5f,new Vector3(w*1.39f,keep,d*.94f),GondarMasonry122);
                float terrace=main.y+keep;
                GondarParapet122(new Vector3(0,terrace,main.z),w*.695f,d*.47f);
                var upper=new Vector3(0,terrace,main.z+d*.12f);
                float upperHeight=1.06f+(age>=4?.24f:0);
                wall.Box(upper+Vector3.up*(upperHeight*.5f),new Vector3(w*.79f,upperHeight,d*.51f),GondarMasonry122);
                GondarParapet122(upper+Vector3.up*upperHeight,w*.395f,d*.255f);
                EthiopiaOpening122(upper+new Vector3(0,.32f,-d*.258f),w*.18f,.30f,.15f,false);
                EthiopiaOpening122(new Vector3(0,baseY+.77f,main.z-d*.473f),w*.24f,.43f,.21f,false);
                foreach(int side in new[]{-1,1})
                {
                    float curtainHeight=1.31f;
                    var wing=new Vector3(side*w*.78f,baseY,-d*.17f);
                    wall.Box(wing+Vector3.up*curtainHeight*.5f,new Vector3(w*.16f,curtainHeight,d*1.16f),GondarMasonry122);
                    GondarParapet122(wing+Vector3.up*curtainHeight,w*.08f,d*.58f);
                    var tower=new Vector3(side*w*.67f,baseY,-d*.61f);
                    GondarTower122(tower,Mathf.Min(w,d)*.245f,2.08f+(side==1?.25f:0)+age*.09f);
                    var gateWing=new Vector3(side*w*.39f,baseY,-d*.70f);
                    wall.Box(gateWing+Vector3.up*.77f,new Vector3(w*.36f,1.54f,d*.23f),GondarMasonry122);
                    GondarParapet122(gateWing+Vector3.up*1.54f,w*.18f,d*.115f);
                }
                var gate=new Vector3(0,baseY,-d*.819f);
                float opening=w*.49f;
                wall.Box(gate+new Vector3(0,.88f,d*.08f),new Vector3(w*.55f,1.76f,d*.17f),GondarMasonry122);
                EthiopiaOpening122(gate,opening,.88f,.38f,true);
                Flag(new Vector3(w*.28f,terrace+upperHeight+.20f,upper.z));
            }

            void EthiopianTown122()
            {
                var hall=new Vector3(0,.24f,d*.31f);
                float height=1.73f+age*.14f;
                wall.Box(hall+Vector3.up*(height*.5f),new Vector3(w*1.46f,height,d*.98f),GondarMasonry122);
                GondarParapet122(hall+Vector3.up*height,w*.73f,d*.49f);
                EthiopiaOpening122(hall+new Vector3(-w*.19f,0,-d*.50f),w*.36f,.93f,.29f,true);
                EthiopiaOpening122(hall+new Vector3(w*.40f,.59f,-d*.50f),w*.18f,.40f,.12f,false);
                GondarTower122(new Vector3(w*.63f,.24f,-d*.34f),Mathf.Min(w,d)*.24f,1.97f+age*.13f);
                var court=new Vector3(-w*.64f,.29f,-d*.61f);
                Crate(court,.38f,.28f,.37f);
                Crate(court+new Vector3(w*.19f,0,-d*.15f),.26f,.28f,.29f);
                Flag(new Vector3(-w*.59f,.29f+height,d*.16f));
            }

            void EthiopianHouse122()
            {
                var centre=new Vector3(0,.23f,.05f);
                float radius=Mathf.Min(w,d)*.76f;
                float height=1.10f+age*.09f;
                wall.Lathe(centre,new[]{new Vector2(radius*1.04f,0),new Vector2(radius,.12f),
                    new Vector2(radius*.96f,height),new Vector2(0,height)},HighlandStone122,18);
                var eaves=centre+Vector3.up*height;
                roof.Lathe(eaves,new[]{new Vector2(radius*1.12f,-.035f),new Vector2(radius*1.15f,.015f),
                    new Vector2(radius*.89f,.20f),new Vector2(radius*.52f,.51f),
                    new Vector2(radius*.17f,.79f),new Vector2(0,.88f)},TukulThatch122,18);
                var door=centre+Vector3.back*(radius*.975f);
                EthiopiaOpening122(door,radius*.52f,.62f,.11f,true);
                highest=Mathf.Max(highest,eaves.y+.88f);
            }

            void EthiopiaOpening122(Vector3 p,float width,float spring,float rise,bool door)
            {
                detail.Box(p+new Vector3(0,(spring+rise*.49f)*.5f,-.011f),
                    new Vector3(width,spring+rise*.49f,.043f),dark);
                detail.Arch(p+Vector3.back*.04f,width,spring,rise,.060f,.064f,CarvedStone122,9);
                if(door)
                {
                    for(int j=-1;j<=1;j++)
                        detail.Box(p+new Vector3(j*width*.28f,spring*.48f,-.037f),
                            new Vector3(width*.26f,spring*.95f,.023f),j==0?TrenchStone122:wood);
                    detail.Box(p+new Vector3(0,spring*.47f,-.059f),new Vector3(width*.84f,.052f,.025f),iron);
                }
                else
                    detail.Box(p+new Vector3(0,-.014f,-.050f),new Vector3(width+.135f,.051f,.116f),CarvedStone122);
            }

            void EthiopiaCross122(Vector3 p,float height,float width,Material color)
            {
                roof.Box(p+Vector3.up*(height*.5f),new Vector3(width,height,width*.67f),color);
                roof.Box(p+Vector3.up*(height*.66f),new Vector3(height*.77f,width,width*.69f),color);
                foreach(int side in new[]{-1,1})
                    roof.Box(p+new Vector3(side*height*.35f,height*.66f,0),new Vector3(width*.58f,width*1.46f,width*.78f),color);
            }

            void GondarParapet122(Vector3 p,float hw,float hd)
            {
                roof.Box(p+Vector3.up*.03f,new Vector3(hw*2.03f,.08f,hd*2.03f),CarvedStone122);
                foreach(int side in new[]{-1,1})
                {
                    roof.Box(p+new Vector3(0,.121f,side*(hd-.035f)),new Vector3(hw*2,.12f,.09f),GondarMasonry122);
                    roof.Box(p+new Vector3(side*(hw-.035f),.121f,0),new Vector3(.09f,.12f,hd*2),GondarMasonry122);
                    for(int i=-2;i<=2;i++)
                    {
                        roof.Box(p+new Vector3(i*hw*.43f,.24f,side*(hd-.041f)),new Vector3(hw*.20f,.16f,.13f),GondarMasonry122);
                        if(Mathf.Abs(i)<2&&hw>.28f)
                            roof.Box(p+new Vector3(side*(hw-.041f),.24f,i*hd*.51f),new Vector3(.13f,.16f,hd*.26f),GondarMasonry122);
                    }
                }
                highest=Mathf.Max(highest,p.y+.32f);
            }

            void GondarTower122(Vector3 p,float radius,float height)
            {
                wall.Lathe(p,new[]{new Vector2(radius*1.05f,0),new Vector2(radius*1.02f,.17f),
                    new Vector2(radius*.92f,height-.09f),new Vector2(radius,height),new Vector2(0,height)},GondarMasonry122,16);
                EthiopiaOpening122(p+new Vector3(0,height*.53f,-radius*.98f),radius*.48f,.37f,.15f,false);
                roof.Lathe(p+Vector3.up*height,new[]{new Vector2(radius,0),new Vector2(radius*1.02f,.062f),
                    new Vector2(radius*.93f,.15f),new Vector2(radius*.75f,.32f),new Vector2(radius*.43f,.48f),
                    new Vector2(radius*.18f,.57f),new Vector2(0,.64f)},GondarDome122,16);
                highest=Mathf.Max(highest,p.y+height+.64f);
            }
        }
    }
}
