using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        static void BuildIncaRaft(Transform root,Color team,int owner)
        {
            var motion=root.gameObject.AddComponent<BoatPresentationMotion>();
            var hull=new ArchitecturalGeometry();
            var deck=new ArchitecturalGeometry();
            var reeds=ArchitecturalMaterials.Get(S.Wood,new Color(.60f,.43f,.24f));
            var innerReeds=ArchitecturalMaterials.Get(S.Wood,new Color(.42f,.29f,.15f));
            var stripe=ArchitecturalMaterials.Get(S.Cloth,team);
            var red=ArchitecturalMaterials.Get(S.Cloth,new Color(.58f,.22f,.14f));
            var weave=ArchitecturalMaterials.Get(S.Cloth,new Color(.78f,.66f,.44f));
            var axis=Quaternion.Euler(90,0,0);
            var bundle=new[]{new Vector2(.04f,-1.91f),new Vector2(.19f,-1.73f),new Vector2(.33f,-1.22f),
                new Vector2(.355f,-.25f),new Vector2(.341f,.55f),new Vector2(.27f,1.32f),
                new Vector2(.13f,1.95f),new Vector2(.029f,2.16f)};
            foreach(int side in new[]{-1,1})
            {
                float x=side*.475f;
                hull.Lathe(new Vector3(x,.08f,0),bundle,reeds,18,axis);
                hull.Beam(new Vector3(x,.26f,1.21f),new Vector3(x,.53f,2.16f),.145f,.12f,reeds);
                for(int i=0;i<6;i++)
                {
                    float offset=(i-2.5f)*.091f;
                    hull.Beam(new Vector3(x+offset,.24f,-1.61f),new Vector3(x+offset,.317f,1.38f),.033f,.032f,
                        i%2==0?innerReeds:reeds);
                }
                deck.Beam(new Vector3(side*.75f,.54f,-1.29f),new Vector3(side*.75f,.54f,.92f),.062f,.066f,DarkWood);
                for(int i=0;i<4;i++)
                    deck.Beam(new Vector3(side*.75f,.32f,-1.22f+i*.66f),new Vector3(side*.75f,.57f,-1.22f+i*.66f),.071f,.072f,DarkWood);
            }
            for(int i=0;i<15;i++)
            {
                float z=-1.43f+i*.188f;
                deck.Box(new Vector3(0,.36f,z),new Vector3(i>11?1.34f:1.55f,.095f,.175f),i%4==0?PaleWood:Wood);
            }
            for(int i=0;i<7;i++)
            {
                float z=-1.51f+i*.49f;
                var a=new Vector3(-.84f,.405f,z);
                var b=new Vector3(.84f,.405f,z);
                if(i==2||i==3)BreakBoatBeam(deck,a,b,.078f,.046f,Rope,Vector3.up*.10f);
                else deck.Beam(a,b,.078f,.046f,Rope);
            }
            foreach(int side in new[]{-1,1})
            {
                var baseOfPost=new Vector3(side*.59f,.4f,-.91f);
                deck.Beam(baseOfPost,baseOfPost+Vector3.up*.94f,.049f,.049f,DarkWood);
                deck.Beam(baseOfPost+Vector3.forward*.68f,baseOfPost+Vector3.forward*.68f+Vector3.up*.87f,.049f,.049f,DarkWood);
            }
            for(int i=0;i<5;i++)
            {
                float lo=-.66f+i*.264f,hi=lo+.264f;
                var a=new Vector3(lo,1.29f,-.20f);var b=new Vector3(hi,1.29f,-.20f);
                var c=new Vector3(hi,1.41f,-1.06f);var d=new Vector3(lo,1.41f,-1.06f);
                var cloth=i==2?stripe:i%2==1?red:weave;
                if(i==1||i==2)AddBreakablePanel(deck,a,b,c,d,cloth);
                else ClothPanel(deck,a,b,c,d,cloth);
                deck.Beam(a,d,.027f,.031f,Rope);
            }
            motion.AddCrew(deck,new Vector3(-.33f,.43f,.79f),owner,false,"inca_hillside_bow");
            motion.AddCrew(deck,new Vector3(.335f,.43f,.33f),owner,false,"inca_hillside_bow");
            motion.AddCrew(deck,new Vector3(0,.41f,-1.26f),owner,true);
            var net=new GameObject("Reed raft net pivot").transform;
            net.SetParent(root,false);net.localPosition=new Vector3(.66f,.63f,.23f);
            var basket=new ArchitecturalGeometry();
            basket.Lathe(Vector3.zero,new[]{new Vector2(.07f,-.22f),new Vector2(.23f,-.066f),new Vector2(.22f,.011f)},Rope,12);
            basket.Beam(new Vector3(-.21f,0,0),new Vector3(0,.26f,0),.023f,.029f,Rope);
            basket.Beam(new Vector3(.21f,0,0),new Vector3(0,.26f,0),.023f,.029f,Rope);
            basket.Create(net,"Reed raft hoisted net");motion.FishingGear=net;
            var oar=new GameObject("Andean stern oar").transform;
            oar.SetParent(root,false);oar.localPosition=new Vector3(0,.64f,-1.45f);
            var oarMesh=new ArchitecturalGeometry();
            oarMesh.Beam(Vector3.up*.19f,new Vector3(.16f,-.43f,-.75f),.042f,.046f,Wood);
            oarMesh.Box(new Vector3(.16f,-.43f,-.75f),new Vector3(.16f,.36f,.048f),PaleWood,Quaternion.Euler(56,0,0));
            oarMesh.Create(oar,"Stern oar and paddle");motion.SternOar=oar;
            hull.Create(root,"Twin lashed reed pontoons");
            deck.CreateBoatFittings(root,"Andean reed raft fittings canopy and firing deck",motion,BoatPresentationMotion.DamagedThreshold);
            motion.SetMuzzle(new Vector3(0,1.08f,1.18f));
            BuildWake(root,motion,2.03f);motion.HullLength=2.03f;motion.Capture();
        }

        static void BuildIncaQuay(ArchitecturalGeometry floor,ArchitecturalGeometry walls,
            ArchitecturalGeometry roof,ArchitecturalGeometry detail,Material banner)
        {
            var ashlar=ArchitecturalMaterials.Get(S.Stone,new Color(.56f,.50f,.42f));
            var cap=ArchitecturalMaterials.Get(S.Stone,new Color(.73f,.64f,.50f));
            var straw=ArchitecturalMaterials.Get(S.Cloth,new Color(.73f,.52f,.30f));
            floor.Box(new Vector3(-.54f,.29f,.07f),new Vector3(2.72f,.23f,3.26f),ashlar);
            BuildQuayStoreRoom(floor,walls,ashlar,1.43f,1.19f,1.02f);
            walls.Arch(new Vector3(-.04f,.33f,0),.78f,.71f,.25f,.10f,.15f,cap,10,Quaternion.Euler(0,90,0));
            var ridgeA=new Vector3(-1.87f,2.07f,0);var ridgeB=new Vector3(.13f,2.07f,0);
            foreach(int side in new[]{-1,1})
            {
                var a=new Vector3(-1.90f,1.46f,side*1.42f);var b=new Vector3(.17f,1.46f,side*1.42f);
                roof.Quad(a,ridgeA,ridgeB,b,straw);
                roof.Quad(b,ridgeB,ridgeA,a,straw);
                roof.Beam(a,b,.12f,.11f,Wood);
                for(int row=1;row<5;row++)
                {
                    float t=row*.19f;
                    roof.Beam(Vector3.Lerp(a,ridgeA,t)+Vector3.up*.024f,Vector3.Lerp(b,ridgeB,t)+Vector3.up*.024f,.072f,.042f,straw);
                }
            }
            roof.Beam(ridgeA,ridgeB,.108f,.102f,DarkWood);
            detail.Box(new Vector3(.23f,1.24f,0),new Vector3(.068f,.21f,.86f),banner);
            detail.Lathe(new Vector3(1.29f,.26f,-1.19f),new[]{new Vector2(.19f,0),new Vector2(.29f,.11f),
                new Vector2(.24f,.44f),new Vector2(.17f,.48f)},straw,14);
        }
    }
}
