using UnityEngine;
using Surface=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static void AddSovnyaSidearm(UnitRig rig,bool mounted)
        {
            var grip=rig.MeleeWeapon;
            int fittings=grip.childCount;
            rig.StandardSidearm=Pivot(grip,"Original sidearm fittings",Vector3.zero);
            for(int i=0;i<fittings;i++)grip.GetChild(0).SetParent(rig.StandardSidearm,false);
            rig.SovnyaSidearm=BuildSovnya(grip,mounted);
            rig.SovnyaSidearm.gameObject.SetActive(false);
        }

        private static Transform BuildSovnya(Transform grip,bool mounted)
        {
            var root=Pivot(grip,"Sovnya polearm",Vector3.zero);
            var art=new ArchitecturalGeometry();
            var wood=ArchitecturalMaterials.Get(Surface.Wood,new Color(.35f,.235f,.13f));
            var metal=ArchitecturalMaterials.Get(Surface.Metal,new Color(.81f,.82f,.78f));
            var socket=ArchitecturalMaterials.Get(Surface.Metal,new Color(.35f,.39f,.40f));
            float shoulder=mounted?.82f:1.13f;
            float butt=mounted?-.53f:-.79f;
            art.Cylinder(Vector3.up*((shoulder+butt)*.5f),.041f,shoulder-butt,wood,10);
            art.Cylinder(Vector3.up*(butt+.065f),.052f,.13f,socket,10);
            art.Cylinder(Vector3.up*(shoulder-.085f),.067f,.26f,socket,10);
            // Curving edge and offset tip are visible from the tactical camera.
            var outline=new[]
            {
                new Vector2(-.07f,0),new Vector2(.09f,0),new Vector2(.189f,.23f),
                new Vector2(.151f,.46f),new Vector2(-.025f,.64f),new Vector2(-.089f,.26f)
            };
            Vector3 Point(int i,float depth)=>new Vector3(outline[i].x,shoulder+outline[i].y,depth);
            for(int i=0;i<outline.Length;i++)
            {
                int next=(i+1)%outline.Length;
                art.Quad(Point(i,.024f),Point(next,.024f),Point(next,-.024f),Point(i,-.024f),socket);
                if(i<1||i>=outline.Length-1)continue;
                art.Triangle(Point(0,-.024f),Point(i+1,-.024f),Point(i,-.024f),metal);
                art.Triangle(Point(0,.024f),Point(i,.024f),Point(i+1,.024f),metal);
            }
            art.Create(root,"Curved single-edge blade and ash haft");
            return root;
        }
    }
}
