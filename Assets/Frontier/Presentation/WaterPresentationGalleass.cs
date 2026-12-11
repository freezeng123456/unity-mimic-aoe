using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        private static void BuildGalleass(Transform root, Color team, int owner, bool xebec)
        {
            float length=xebec?2.72f:2.98f;
            var hull = new ArchitecturalGeometry();
            var fittings = new ArchitecturalGeometry();
            var rigging = new ArchitecturalGeometry();
            var motion = root.gameObject.AddComponent<BoatPresentationMotion>();
            var rig = root.gameObject.AddComponent<UnitRig>();
            var bronze = ArchitecturalMaterials.Get(Surface.Metal, new Color(.56f,.4f,.21f));
            var paint = ArchitecturalMaterials.Get(Surface.Wood, Color.Lerp(team, DarkWood.color,.38f));
            var banner = ArchitecturalMaterials.Get(Surface.Cloth, team);

            BuildRiverHull(hull,xebec?.73f:.83f,length,team,xebec?World.Xebec:World.Galleass);
            if(xebec)
                fittings.Beam(new Vector3(0,.46f,2.36f),new Vector3(0,.72f,3.41f),.08f,.08f,PaleWood);
            else
            {
                fittings.Beam(new Vector3(0,.34f,2.51f),new Vector3(0,.14f,3.56f),.19f,.19f,DarkWood);
                fittings.Beam(new Vector3(0,.17f,3.14f),new Vector3(0,.14f,3.58f),.14f,.14f,bronze);
            }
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
                for (int row = 0; !xebec&&row < 8; row++)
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

            if(xebec)
            {
                Lateen(1.28f,2.78f,1.02f,1);
                Lateen(-.02f,3.31f,1.27f,-1);
                Lateen(-1.45f,2.43f,.83f,1);
            }
            else
            {
                Lateen(.88f,3.09f,1.38f,1);
                Lateen(-1.52f,2.40f,.87f,-1);
            }
            var peak=xebec?new Vector3(0,3.45f,-.02f):new Vector3(0,3.27f,.88f);
            var pennantTip = peak + new Vector3(.49f,-.08f,-.11f);
            rigging.Triangle(peak,peak-Vector3.up*.20f,pennantTip,banner);
            rigging.Triangle(pennantTip,peak-Vector3.up*.20f,peak,banner);

            motion.SetMuzzle(new Vector3(0,.72f,2.73f));
            motion.AddCrew(fittings,new Vector3(.02f,.86f,-2.12f),owner,false);
            motion.AddCrew(fittings,new Vector3(-.30f,.45f,.17f),owner,true);
            hull.Create(root,xebec?"Xebec shallow hull":"Galleass long oared hull");
            fittings.CreateBoatFittings(root,xebec?"Xebec bowsprit and guns":"Galleass bronze ram, bow cannon and oar banks",motion,BoatPresentationMotion.FloodingThreshold);
            rigging.CreateBoatFittings(root,xebec?"Xebec three lateen sails":"Galleass lateen rigs",motion,BoatPresentationMotion.DamagedThreshold);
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
