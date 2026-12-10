using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        private static void BuildJapaneseVessel110(Transform root,Color team,int owner,string role)
        {
            var motion=root.gameObject.AddComponent<BoatPresentationMotion>();
            var rig=root.gameObject.AddComponent<UnitRig>();
            var hull=new ArchitecturalGeometry();
            var deck=new ArchitecturalGeometry();
            bool fune=role=="fune", armored=role=="tekkousen";
            float width=fune?.76f:armored?1.22f:1.05f;
            float length=fune?1.90f:armored?2.75f:2.30f;
            Hull(hull,width,length,team);
            var lacquer=ArchitecturalMaterials.Get(S.Wood,new Color(.52f,.23f,.15f));
            var brass=ArchitecturalMaterials.Get(S.Metal,new Color(.67f,.49f,.25f));
            var cloth=ArchitecturalMaterials.Get(S.Cloth,team);
            if(fune)
            {
                var mast=new Vector3(0,.35f,-.38f);
                deck.Beam(mast,mast+Vector3.up*1.47f,.062f,.063f,DarkWood);
                var sailBottom=mast+new Vector3(0,.49f,.12f);
                var sailTop=mast+new Vector3(0,1.33f,.05f);
                for(int i=0;i<4;i++)
                {
                    float a=(i-2)*.25f,b=a+.25f;
                    var lowerLeft=sailBottom+new Vector3(a,0,0);
                    var lowerRight=sailBottom+new Vector3(b,0,0);
                    var upperLeft=sailTop+new Vector3(a*.92f,0,0);
                    var upperRight=sailTop+new Vector3(b*.92f,0,0);
                    if(i==2)
                    {
                        AddBreakablePanel(deck,lowerLeft,upperLeft,upperRight,lowerRight,Canvas);
                        BreakBoatBeam(deck,lowerLeft,upperLeft,.027f,.027f,Rope,Vector3.forward*.075f);
                    }
                    else
                    {
                        ClothPanel(deck,lowerLeft,upperLeft,upperRight,lowerRight,i==1?cloth:Canvas);
                        deck.Beam(lowerLeft,upperLeft,.027f,.027f,Rope);
                    }
                }
                deck.Beam(sailTop+Vector3.left*.56f,sailTop+Vector3.right*.56f,.045f,.045f,Wood);
                deck.Box(new Vector3(0,.39f,.73f),new Vector3(.71f,.12f,.96f),PaleWood);
                deck.Beam(new Vector3(-.36f,.47f,.28f),new Vector3(-.36f,.47f,1.12f),.075f,.07f,Wood);
                deck.Beam(new Vector3(.36f,.47f,.28f),new Vector3(.36f,.47f,1.12f),.075f,.07f,Wood);
                motion.AddCrew(deck,new Vector3(-.22f,.44f,-.81f),owner,true,"deck_japanese");
                Barrel(deck,new Vector3(.38f,.35f,-.74f),.15f,.33f);
                var net=new ArchitecturalGeometry();
                var pivot=new GameObject("Fune net hoist").transform;pivot.SetParent(root,false);pivot.localPosition=new Vector3(.38f,.59f,.82f);
                net.Lathe(Vector3.zero,new[]{new Vector2(.07f,-.18f),new Vector2(.22f,-.05f),new Vector2(.21f,.02f)},Rope,10);
                net.Beam(new Vector3(.0f,.33f,0),new Vector3(-.19f,0,0),.022f,.022f,Rope);
                net.Beam(new Vector3(.0f,.33f,0),new Vector3(.19f,0,0),.022f,.022f,Rope);
                net.Create(pivot,"Fune open net basket");motion.FishingGear=pivot;
                var gunAngle=Quaternion.Euler(83,0,0);
                var gunCenter=new Vector3(-.12f,.59f,1.12f);
                deck.Cylinder(gunCenter,.085f,.52f,Iron,12,gunAngle);
                motion.SetMuzzle(gunCenter+gunAngle*(Vector3.up*.26f));
            }
            else
            {
                float wallHeight=armored?.86f:.63f;
                float cabinY=.39f+wallHeight*.5f;
                float cabinWidth=armored?1.64f:1.43f;
                var panelMaterial=armored?Iron:lacquer;
                deck.Box(new Vector3(0,cabinY,-.37f),new Vector3(cabinWidth,wallHeight,1.66f),panelMaterial);
                deck.Box(new Vector3(0,.44f+wallHeight,-.37f),new Vector3(cabinWidth+.19f,.14f,1.85f),DarkWood);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<5;i++)
                    {
                        float z=-1.08f+i*.34f;
                        deck.Box(new Vector3(side*cabinWidth*.50f,cabinY,z),new Vector3(.05f,wallHeight,.075f),armored?brass:PaleWood);
                    }
                    for(int i=0;i<3;i++)
                    {
                        float z=-.84f+i*.45f;
                        deck.Box(new Vector3(side*(cabinWidth*.5f+.018f),cabinY+.05f,z),new Vector3(.057f,.19f,.22f),DarkWood);
                        if(armored)deck.Cylinder(new Vector3(side*(cabinWidth*.53f+.12f),cabinY+.04f,z),.085f,.49f,Iron,12,Quaternion.Euler(0,0,90));
                    }
                    BreakBoatBeam(deck,new Vector3(side*width*.63f,.52f,.31f),new Vector3(side*width*.44f,.52f,length*.73f),
                        .095f,.09f,lacquer,Vector3.down*.12f);
                }
                if(armored)
                {
                    deck.Box(new Vector3(0,.68f,.90f),new Vector3(1.16f,.44f,.96f),Iron);
                    var gun=new GameObject("Tekkousen forward gun recoil").transform;
                    gun.SetParent(root,false);gun.localPosition=new Vector3(0,1.20f,1.09f);gun.localRotation=Quaternion.Euler(80,0,0);
                    var bore=new ArchitecturalGeometry();
                    bore.Lathe(Vector3.zero,new[]{new Vector2(.23f,-.48f),new Vector2(.25f,-.34f),
                        new Vector2(.20f,.55f),new Vector2(.25f,.65f),new Vector2(.15f,.65f),new Vector2(.14f,.38f)},Iron,16);
                    bore.Create(gun,"Tekkousen open heavy bore");rig.Barrel=gun;rig.ArtilleryRecoil=.16f;rig.ArtilleryTravelTilt=0;
                    motion.SetMuzzle(gun,.65f);
                    var hatch=new Vector3(0,1.31f,-.64f);
                    deck.AddDamageAlternative(()=>deck.Box(hatch,new Vector3(.74f,.16f,.68f),PaleWood),()=>
                    {
                        deck.Box(hatch+new Vector3(-.23f,.08f,-.05f),new Vector3(.32f,.16f,.62f),PaleWood,Quaternion.Euler(8,7,-29));
                        deck.Box(hatch+new Vector3(.28f,.035f,.10f),new Vector3(.27f,.14f,.58f),DarkWood,Quaternion.Euler(-8,22,12));
                    });
                }
                else
                {
                    deck.Box(new Vector3(0,.46f,1.18f),new Vector3(.84f,.11f,1.11f),PaleWood);
                    for(int plank=0;plank<6;plank++)
                        deck.Box(new Vector3(0,.54f,.70f+plank*.20f),new Vector3(.78f,.045f,.041f),Wood);
                    motion.AddCrew(deck,new Vector3(-.40f,.51f,.81f),owner,false,"deck_japanese");
                    motion.AddCrew(deck,new Vector3(.33f,.49f,.70f),owner,true,"deck_japanese");
                    var gunCenter=new Vector3(0,1.03f,.47f);
                    var gunAngle=Quaternion.Euler(83,0,0);
                    deck.Cylinder(gunCenter,.13f,.72f,Iron,14,gunAngle);
                    motion.SetMuzzle(gunCenter+gunAngle*(Vector3.up*.36f));
                }
                JapaneseSashimono110(deck,new Vector3(-.47f,.40f+wallHeight,-.93f),cloth,brass);
                if(armored)JapaneseSashimono110(deck,new Vector3(.49f,.40f+wallHeight,-.79f),cloth,brass);
            }
            hull.Create(root,role+" plank-built hull");
            deck.CreateBoatFittings(root,role+" fittings and crew",motion,
                fune?BoatPresentationMotion.DamagedThreshold:BoatPresentationMotion.FloodingThreshold);
            BuildWake(root,motion,length);motion.HullLength=length;motion.Capture();rig.CaptureInitialPose();
        }

        private static void JapaneseSashimono110(ArchitecturalGeometry deck,Vector3 foot,Material cloth,Material brass)
        {
            var top=foot+Vector3.up*.90f;
            deck.Beam(foot,top,.047f,.047f,DarkWood);
            deck.Beam(top,top+Vector3.right*.43f,.043f,.043f,brass);
            var left=top+Vector3.down*.59f;
            var right=left+new Vector3(.40f,.055f,.05f);
            AddBreakablePanel(deck,left,top,top+Vector3.right*.40f,right,cloth);
        }
    }
}
