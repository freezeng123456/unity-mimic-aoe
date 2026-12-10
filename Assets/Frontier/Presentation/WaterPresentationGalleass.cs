using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        private static void BuildGalleass(Transform root, Color team, int owner)
        {
            const float length = 2.98f;
            var hull = new ArchitecturalGeometry();
            var fittings = new ArchitecturalGeometry();
            var rigging = new ArchitecturalGeometry();
            var motion = root.gameObject.AddComponent<BoatPresentationMotion>();
            var rig = root.gameObject.AddComponent<UnitRig>();
            var bronze = ArchitecturalMaterials.Get(Surface.Metal, new Color(.56f,.4f,.21f));
            var paint = ArchitecturalMaterials.Get(Surface.Wood, Color.Lerp(team, DarkWood.color,.38f));
            var banner = ArchitecturalMaterials.Get(Surface.Cloth, team);

            BuildRiverHull(hull, .83f, length, team, World.Galleass);
            fittings.Beam(new Vector3(0,.34f,2.51f),new Vector3(0,.14f,3.56f),.19f,.19f,DarkWood);
            fittings.Beam(new Vector3(0,.17f,3.14f),new Vector3(0,.14f,3.58f),.14f,.14f,bronze);
            fittings.Box(new Vector3(0,.52f,2.11f),new Vector3(.72f,.25f,.67f),DarkWood);
            fittings.Cylinder(new Vector3(0,.72f,2.23f),.14f,.93f,Iron,12,Quaternion.Euler(90,0,0));
            fittings.Cylinder(new Vector3(0,.72f,2.67f),.173f,.105f,bronze,12,Quaternion.Euler(90,0,0));
            fittings.Box(new Vector3(0,.70f,-2.17f),new Vector3(.79f,.22f,.83f),paint);
            fittings.Box(new Vector3(0,.84f,-2.43f),new Vector3(.83f,.10f,.27f),bronze);

            foreach (float side in new[] {-1f,1f})
            {
                // Keep a clear central gangway between the two banks of oars.
                fittings.Beam(new Vector3(side*.64f,.51f,-1.85f),new Vector3(side*.64f,.47f,1.50f),
                    .105f,.072f,paint);
                for (int row = 0; row < 8; row++)
                {
                    float z = -1.58f + row*.405f;
                    fittings.Box(new Vector3(side*.41f,.46f,z),new Vector3(.36f,.053f,.105f),Wood);
                    var shoulder = new Vector3(side*.37f,.54f,z);
                    var blade = new Vector3(side*1.51f,.064f,z-.24f);
                    fittings.Beam(shoulder,blade,.036f,.036f,PaleWood);
                    fittings.Beam(Vector3.Lerp(shoulder,blade,.78f),blade,.059f,.137f,Wood);
                }
                for (int gun = 0; gun < 3; gun++)
                {
                    float z = -1.72f + gun*1.29f;
                    fittings.Box(new Vector3(side*.64f,.52f,z),new Vector3(.12f,.137f,.18f),DarkWood);
                    fittings.Cylinder(new Vector3(side*.70f,.61f,z),.076f,.34f,Iron,10,Quaternion.Euler(0,0,90));
                }
            }

            Lateen(.88f,3.09f,1.38f,1);
            Lateen(-1.52f,2.40f,.87f,-1);
            var peak = new Vector3(0,3.27f,.88f);
            var pennantTip = peak + new Vector3(.49f,-.08f,-.11f);
            rigging.Triangle(peak,peak-Vector3.up*.20f,pennantTip,banner);
            rigging.Triangle(pennantTip,peak-Vector3.up*.20f,peak,banner);

            motion.SetMuzzle(new Vector3(0,.72f,2.73f));
            motion.AddCrew(fittings,new Vector3(.02f,.86f,-2.12f),owner,false);
            motion.AddCrew(fittings,new Vector3(-.30f,.45f,.17f),owner,true);
            hull.Create(root,"Galleass long oared hull");
            fittings.CreateBoatFittings(root,"Galleass bronze ram, bow cannon and oar banks",motion,BoatPresentationMotion.FloodingThreshold);
            rigging.CreateBoatFittings(root,"Galleass lateen rigs",motion,BoatPresentationMotion.DamagedThreshold);
            BuildWake(root,motion,length);
            motion.HullLength=length;
            motion.Capture();
            rig.CaptureInitialPose();

            void Lateen(float z,float height,float span,float side)
            {
                var head = new Vector3(0,height,z+.65f*span);
                var tack = new Vector3(.035f,.93f,z+.89f*span);
                var clew = new Vector3(side*.40f,1.37f,z-1.18f*span);
                rigging.Beam(new Vector3(0,.44f,z),new Vector3(0,height+.04f,z),.055f,.055f,Wood);
                rigging.Beam(head,clew+Vector3.up*.23f,.038f,.038f,Wood);
                var belly = (head+tack+clew)/3 + Vector3.right*(side*.24f);
                Panel(head,tack,belly);
                Panel(tack,clew,belly);
                Panel(clew,head,belly);
                rigging.Beam(clew,new Vector3(side*.61f,.52f,z-.58f*span),.015f,.015f,Rope);
            }

            void Panel(Vector3 first,Vector3 second,Vector3 third)
            {
                rigging.Triangle(first,second,third,Canvas);
                rigging.Triangle(third,second,first,Canvas);
            }
        }
    }
}
