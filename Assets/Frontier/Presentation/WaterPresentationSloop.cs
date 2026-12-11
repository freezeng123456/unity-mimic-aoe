using UnityEngine;
using Surface=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        static void BuildFederalSloop(Transform root,Color team,int owner)
        {
            const float length=2.13f;
            var motion=root.gameObject.AddComponent<BoatPresentationMotion>();
            var rig=root.gameObject.AddComponent<UnitRig>();
            var hull=new ArchitecturalGeometry();
            var deck=new ArchitecturalGeometry();
            BuildRiverHull(hull,.75f,length,team,World.FederalSloop);
            var canvas=ArchitecturalMaterials.Get(Surface.Cloth,new Color(.85f,.79f,.62f));
            var pennant=ArchitecturalMaterials.Get(Surface.Cloth,team);
            var tack=new Vector3(0,.87f,-.12f);
            var throat=new Vector3(0,2.24f,-.12f);
            var peak=new Vector3(0,2.61f,-.96f);
            var clew=new Vector3(0,.94f,-1.55f);
            var bow=new Vector3(0,.66f,1.83f);
            deck.Beam(new Vector3(0,.35f,-.12f),new Vector3(0,2.76f,-.12f),.078f,.078f,DarkWood);
            deck.Beam(tack,clew,.048f,.048f,PaleWood);
            deck.Beam(throat,peak,.047f,.047f,PaleWood);
            SailCloth(deck,tack,throat,peak,clew,canvas);
            SailCloth(deck,new Vector3(0,.79f,.11f),throat,bow,new Vector3(0,.69f,1.35f),canvas);
            deck.Beam(throat,bow,.019f,.019f,DarkWood);
            deck.Beam(new Vector3(0,.44f,1.47f),new Vector3(0,.64f,2.09f),.065f,.065f,DarkWood);
            deck.Triangle(new Vector3(0,2.74f,-.12f),new Vector3(0,2.49f,-.12f),new Vector3(0,2.61f,-.52f),pennant);
            deck.Triangle(new Vector3(0,2.74f,-.12f),new Vector3(0,2.61f,-.52f),new Vector3(0,2.49f,-.12f),pennant);
            foreach(float side in new[]{-1f,1f})
                for(int i=0;i<3;i++)
                {
                    float z=-.92f+i*.65f;
                    deck.Cylinder(new Vector3(side*.64f,.57f,z),.075f,.31f,Iron,10,Quaternion.Euler(0,0,90));
                    deck.Box(new Vector3(side*.51f,.47f,z),new Vector3(.27f,.13f,.23f),DarkWood);
                }
            motion.SetMuzzle(new Vector3(.8f,.57f,-.27f),true);
            motion.AddCrew(deck,new Vector3(-.23f,.42f,1.0f),owner,true);
            motion.AddCrew(deck,new Vector3(.24f,.42f,-1.44f),owner,true);
            hull.Create(root,"Sloop timber hull");
            deck.CreateBoatFittings(root,"Single-masted rig and six gun ports",motion,BoatPresentationMotion.DamagedThreshold);
            BuildWake(root,motion,length);
            motion.HullLength=length;
            motion.Capture();
            rig.CaptureInitialPose();
        }

        private static void SailCloth(ArchitecturalGeometry mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Material material)
        {
            Vector3 panel=(a+b+c+d)*.25f+Vector3.right*.19f;
            mesh.Triangle(a,b,panel,material);mesh.Triangle(b,c,panel,material);
            mesh.Triangle(c,d,panel,material);mesh.Triangle(d,a,panel,material);
            mesh.Triangle(b,a,panel,material);mesh.Triangle(c,b,panel,material);
            mesh.Triangle(d,c,panel,material);mesh.Triangle(a,d,panel,material);
        }

        static void BuildHumpbackWhale(Transform root)
        {
            var back=ArchitecturalMaterials.Get(Surface.Wood,new Color(.21f,.29f,.34f));
            var flukes=ArchitecturalMaterials.Get(Surface.Cloth,new Color(.27f,.35f,.39f));
            var foam=ArchitecturalMaterials.Get(Surface.Cloth,new Color(.62f,.77f,.77f));
            var shape=new ArchitecturalGeometry();
            shape.Lathe(new Vector3(0,-.13f,0),new[]{
                new Vector2(.04f,-2.05f),new Vector2(.22f,-1.50f),new Vector2(.48f,-.86f),
                new Vector2(.65f,-.13f),new Vector2(.64f,.59f),new Vector2(.52f,1.24f),
                new Vector2(.35f,1.72f),new Vector2(0,1.92f)},back,22,Quaternion.Euler(90,0,0));
            var finBase=new Vector3(0,.29f,-.73f);
            var finTip=new Vector3(0,.64f,-1.15f);
            var finEnd=new Vector3(0,.16f,-1.41f);
            shape.Triangle(finBase,finTip,finEnd,flukes);
            shape.Triangle(finEnd,finTip,finBase,flukes);
            var center=new Vector3(0,.08f,-1.96f);
            foreach(float side in new[]{-1f,1f})
            {
                var tip=new Vector3(side*1.12f,.16f,-2.35f);
                var joint=new Vector3(side*.27f,.015f,-1.75f);
                var rear=new Vector3(side*.37f,.06f,-2.43f);
                shape.Quad(center,joint,tip,rear,flukes);
                shape.Quad(rear,tip,joint,center,flukes);
                for(int i=0;i<11;i++)
                {
                    float z=-2.06f+i*.37f;
                    float x=side*(.70f+.24f*Mathf.Sin(i*.64f));
                    var a=new Vector3(x,.026f,z);
                    shape.Quad(a,a+new Vector3(side*.11f,.001f,.19f),a+new Vector3(side*.14f,.001f,.20f),
                        a+new Vector3(side*.04f,.001f,.015f),foam);
                }
            }
            shape.Create(root,"Humpback whale dorsal ridge and flukes");
        }
    }
}
