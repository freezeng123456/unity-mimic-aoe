using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public sealed partial class WorldView
    {
        // One physical standard for the observer. It is separate from the
        // selectable building, and cannot enter the fog's remembered model.
        Transform traditionStandard;
        Mesh standardMesh;
        Vector3[] stillCloth, flyingCloth;
        int clothBegin, standardOwner = -1, festivalBuilding;
        float festivalEnd, clothTick;
        string standardNation;

        void ResetStandard()
        {
            festivalBuilding = 0;
            festivalEnd = 0;
            if (traditionStandard == null) return;
            traditionStandard.gameObject.SetActive(false);
            Destroy(traditionStandard.gameObject);
            traditionStandard = null;
            standardMesh = null;
            stillCloth = flyingCloth = null;
        }

        void RaiseFestival(World world, SimEvent ev)
        {
            if (ev.player != game.ObserverPlayer) return;
            var action = World.TraditionFor(world.Players[ev.player].civilization);
            if (action == null || action.sustained || world.TraditionSite(ev.player) != null) return;
            festivalBuilding = ev.entity;
            festivalEnd = ev.time + 5;
        }

        void UpdateStandard(World world, int observer)
        {
            var site = world.TraditionSite(observer);
            if (site == null && festivalBuilding != 0 && world.Time < festivalEnd)
                site = world.Get(festivalBuilding);
            if (site == null || !World.TraditionBuilding(world.Players[observer],site) ||
                !world.IsVisible(observer,site) || !visuals.TryGetValue(site.id,out var host) ||
                host.architecture == null || !host.root.gameObject.activeInHierarchy)
            {
                if (traditionStandard != null) SetActive(traditionStandard.gameObject,false);
                return;
            }
            string civ = world.Players[observer].civilization;
            if (traditionStandard == null || standardOwner != observer || standardNation != civ)
                MakeStandard(civ,observer);
            SetActive(traditionStandard.gameObject,true);
            var offset = new Vector3(-site.def.width*.36f,.16f,-site.def.depth*.31f);
            traditionStandard.position = host.root.position + offset;
            float height = Mathf.Clamp(host.architecture.LocalBounds.max.y+.48f,2.8f,5.5f);
            traditionStandard.localScale = new Vector3(1,height/3.6f,1);

            // Only the cloth moves. Sampling simulation time keeps pause and
            // replay in step without a material instance or a per-frame array.
            float t = Mathf.Floor(world.Time * 24) / 24;
            if (clothTick == t) return;
            clothTick = t;
            float wind = Mathf.Sin(t*3.4f)*.10f;
            for (int n=clothBegin;n<stillCloth.Length;n++)
            {
                var p=stillCloth[n];
                float sweep = p.x*Mathf.Sin(6*p.x - t*5.6f + p.y*.73f);
                p.z += p.x*wind+.12f*sweep;
                p.y += .052f*sweep;
                flyingCloth[n]=p;
            }
            standardMesh.SetVertices(flyingCloth,0,flyingCloth.Length,
                UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }

        void MakeStandard(string civ, int owner)
        {
            if (traditionStandard != null) Destroy(traditionStandard.gameObject);
            standardOwner=owner;
            standardNation=civ;
            clothTick=-1;
            var batch = new ArchitecturalGeometry();
            var bronze = ArchitecturalMaterials.Get(Surface.Metal,new Color(.86f,.63f,.24f));
            var ivory = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.94f,.85f,.62f));
            var team = ArchitecturalMaterials.Get(Surface.Cloth,ProceduralArt.OwnerColor(owner));
            var silk = civ switch
            {
                "chinese" => ArchitecturalMaterials.Get(Surface.Cloth,new Color(.78f,.126f,.07f)),
                "ottoman" => ArchitecturalMaterials.Get(Surface.Cloth,new Color(.06f,.49f,.43f)),
                "japanese" => ivory,
                _ => team
            };
            batch.Cylinder(Vector3.up*1.77f,.039f,3.54f,bronze,7);
            batch.Lathe(Vector3.up*3.52f,new[]{new Vector2(.037f,0),new Vector2(.092f,.10f),
                new Vector2(0,.31f)},bronze,7);
            bool tall=civ is "chinese" or "japanese" or "indian" or "hausa";
            float width=tall?.71f:1.19f;
            if(tall)batch.Beam(new Vector3(-.105f,3.46f,0),new Vector3(width+.05f,3.46f,0),.042f,.042f,bronze);
            clothBegin=batch.VertexCount;
            // A short fork, hanging silk or paired chevrons give different
            // silhouettes even when several civilizations share the team dye.
            Vector3 Fabric(float u,float v)
            {
                float fork = 1-Mathf.Abs(v*2-1);
                float cut = civ=="chinese" ? .29f*(1-Mathf.Abs(u*2-1)) : 0;
                float sail = tall ? 1 : 1-.23f*fork;
                if(civ=="ottoman")sail=.72f+.28f*fork;
                float fall=tall?1.31f-cut:.82f;
                return new Vector3(.03f+u*width*sail,3.43f-v*fall-(tall?0:u*.13f),u*.10f);
            }
            for(int col=0;col<8;col++)
            for(int row=0;row<8;row++)
            {
                float u=col/8f,v=row/8f;
                var dye = row==7 || row==0 ? bronze : silk;
                if (civ=="japanese")
                {
                    if(Mathf.Pow(col-3.5f,2)+Mathf.Pow((row-3.5f)*1.5f,2)<5.1f)dye=team;
                }
                else if (col==1 || (tall && col==6) || (!tall && col==5-Mathf.Abs(3-row)/2)) dye=ivory;
                var a=Fabric(u,v);var b=Fabric(u+.125f,v);var c=Fabric(u+.125f,v+.125f);var d=Fabric(u,v+.125f);
                batch.Quad(a,b,c,d,dye);
                batch.Quad(d,c,b,a,dye);
            }
            traditionStandard=batch.Create(effectsRoot,"Active district standard");
            standardMesh=traditionStandard.GetComponent<MeshFilter>().sharedMesh;
            standardMesh.MarkDynamic();
            stillCloth=standardMesh.vertices;
            flyingCloth=(Vector3[])stillCloth.Clone();
            var bounds=standardMesh.bounds;
            bounds.Expand(.65f);
            standardMesh.bounds=bounds;
        }
    }
}
