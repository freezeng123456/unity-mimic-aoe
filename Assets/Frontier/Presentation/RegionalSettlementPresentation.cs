using System.Collections.Generic;
using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    internal static class RegionalSettlementPresentation
    {
        internal static bool HasModel(string settlement)
            => settlement == "somali_caravans" || settlement == "berber_caravans";

        internal static Transform Build(string settlement, Transform parent)
        {
            var geometry = new ArchitecturalGeometry();
            var pole = ArchitecturalMaterials.Get(Surface.Wood, new Color(.41f,.28f,.16f));
            if (settlement == "somali_caravans")
            {
                SomaliCamp(geometry,pole);
                return geometry.Create(parent,"Somali caravans / woven aqal and stone yard");
            }
            AmazighCamp(geometry,pole);
            return geometry.Create(parent,"Berber caravans / dark woven tent and earthen windbreak");
        }

        private static void SomaliCamp(ArchitecturalGeometry geometry,Material pole)
        {
            var straw = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.74f,.57f,.34f));
            var woven = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.79f,.66f,.43f));
            var band = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.23f,.46f,.43f));
            var stone = ArchitecturalMaterials.Get(Surface.Stone,new Color(.56f,.53f,.44f));
            var pale = ArchitecturalMaterials.Get(Surface.Stone,new Color(.73f,.69f,.56f));

            // Curved poles and overlapping woven mats give the aqal a round
            // silhouette. Two low mat panels are lifted at the entrance.
            const int panels=20;
            var center=new Vector3(-.58f,.018f,.42f);
            float[] width={1f,1.005f,.95f,.78f,.53f,.26f};
            float[] height={0,.18f,.36f,.70f,.96f,1.09f};
            Vector3 Panel(int index,int ring)
            {
                float angle=index*Mathf.PI*2/panels;
                float variation=1+.035f*Mathf.Cos(angle*3);
                return center+new Vector3(Mathf.Cos(angle)*.97f*width[ring]*variation,height[ring],
                    Mathf.Sin(angle)*.84f*width[ring]*variation);
            }
            for(int i=0;i<panels;i++)
            {
                for(int ring=0;ring<height.Length-1;ring++)
                {
                    if(ring<3&&i>=13&&i<=16)continue;
                    var mat=ring==1?band:(i/2)%3==0?woven:straw;
                    geometry.Quad(Panel(i,ring),Panel(i,ring+1),Panel(i+1,ring+1),Panel(i+1,ring),mat,2.3f);
                    if(i%4==0)geometry.Beam(Panel(i,ring),Panel(i,ring+1),.028f,.026f,pole);
                }
                geometry.Triangle(Panel(i,height.Length-1),center+Vector3.up*1.14f,Panel(i+1,height.Length-1),straw);
            }
            geometry.Beam(Panel(13,0),Panel(13,3),.055f,.055f,pole);
            geometry.Beam(Panel(17,0),Panel(17,3),.055f,.055f,pole);

            Masonry(geometry,new Vector3(0,0,1.63f),Vector3.right,3.32f,3,stone,pale);
            Masonry(geometry,new Vector3(-1.64f,0,.14f),Vector3.forward,2.80f,2,stone,pale);
            Masonry(geometry,new Vector3(1.63f,0,.13f),Vector3.forward,2.78f,2,stone,pale);

            // Recess the doorway between the two stone jambs.
            var shed = new Vector3(.91f,0,.60f);
            geometry.Box(shed+new Vector3(0,.37f,.26f),new Vector3(.93f,.83f,.17f),stone);
            for(int side=-1;side<=1;side+=2)
                geometry.Box(shed+new Vector3(side*.38f,.36f,-.025f),new Vector3(.17f,.84f,.64f),pale);
            geometry.Box(shed+new Vector3(0,.66f,-.30f),new Vector3(.60f,.19f,.16f),pale);
            geometry.Box(shed+new Vector3(0,.78f,-.015f),new Vector3(1.05f,.12f,.89f),pole);
            geometry.Box(shed+new Vector3(0,.87f,-.015f),new Vector3(1.10f,.11f,.91f),stone);

            geometry.Box(new Vector3(-.34f,.014f,-.96f),new Vector3(.90f,.019f,.48f),band,Quaternion.Euler(0,-13,0));
            Jar(geometry,new Vector3(.80f,0,-.60f),.17f,.36f,straw);
            Jar(geometry,new Vector3(1.14f,0,-.66f),.12f,.28f,stone);
        }

        private static void AmazighCamp(ArchitecturalGeometry geometry,Material pole)
        {
            var wool = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.26f,.21f,.18f));
            var woolLight = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.36f,.30f,.26f));
            var edge = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.55f,.32f,.20f));
            var earth = ArchitecturalMaterials.Get(Surface.Plaster,new Color(.63f,.43f,.26f));
            var lightEarth = ArchitecturalMaterials.Get(Surface.Plaster,new Color(.74f,.56f,.34f));
            var rug = ArchitecturalMaterials.Get(Surface.Cloth,new Color(.55f,.23f,.17f));

            // Narrow stitched roof panels drape over a ridge with open eaves.
            // The low rear screen shelters a trading space under the canopy.
            const int panels=12;
            Vector3 Roof(int index,int edgeIndex)
            {
                float fraction=index/(float)panels;
                float x=Mathf.Lerp(-1.68f,1.68f,fraction);
                float rise=Mathf.Sin(fraction*Mathf.PI);
                return edgeIndex==0?new Vector3(x,1.02f-.08f*rise,-.69f):
                    edgeIndex==1?new Vector3(x*.88f,1.55f+.12f*rise,.40f):
                    new Vector3(x,1.04f-.10f*rise,1.49f);
            }
            for(int i=0;i<panels;i++)
            {
                var mat=i==0||i==panels-1?edge:i%3==0?woolLight:wool;
                geometry.Quad(Roof(i,0),Roof(i,1),Roof(i+1,1),Roof(i+1,0),mat,2.4f);
                geometry.Quad(Roof(i,1),Roof(i,2),Roof(i+1,2),Roof(i+1,1),mat,2.4f);
                geometry.Quad(Roof(i+1,0),Roof(i+1,1),Roof(i,1),Roof(i,0),mat,2.4f);
                geometry.Quad(Roof(i+1,1),Roof(i+1,2),Roof(i,2),Roof(i,1),mat,2.4f);
                if(i%3==0)
                {
                    var eave=Roof(i,0);
                    geometry.Beam(eave,eave+new Vector3(i<6?-.06f:.06f,-.20f,-.02f),.025f,.025f,edge);
                }
            }
            foreach(int index in new[]{1,6,11})
            {
                var ridge=Roof(index,1);
                geometry.Beam(new Vector3(ridge.x,-.10f,ridge.z),ridge,.085f,.083f,pole);
                var eave=Roof(index,0);
                geometry.Beam(new Vector3(eave.x,-.10f,eave.z+.035f),eave,.065f,.062f,pole);
            }
            foreach(int index in new[]{0,panels})
            {
                var eave=Roof(index,0);
                geometry.Beam(eave,new Vector3(eave.x,-.03f,-1.43f),.025f,.025f,edge);
            }
            Masonry(geometry,new Vector3(0,0,1.56f),Vector3.right,3.33f,3,earth,lightEarth);
            Masonry(geometry,new Vector3(1.58f,0,.81f),Vector3.forward,1.48f,2,earth,lightEarth);
            geometry.Box(new Vector3(.03f,.019f,-1.03f),new Vector3(1.24f,.023f,.65f),rug);
            for(int i=0;i<4;i++)
                geometry.Box(new Vector3(-.42f+i*.29f,.032f,-1.03f),new Vector3(.039f,.009f,.64f),edge);
            Jar(geometry,new Vector3(-.86f,0,-1.00f),.19f,.40f,lightEarth);
            Jar(geometry,new Vector3(-1.13f,0,-.90f),.14f,.31f,earth);
        }

        private static void Masonry(ArchitecturalGeometry geometry,Vector3 center,Vector3 axis,float length,int courses,Material body,Material cap)
        {
            var rotation=Quaternion.LookRotation(Vector3.Cross(axis,Vector3.up),Vector3.up);
            for(int row=0;row<courses;row++)
            {
                int count=Mathf.CeilToInt(length/.53f)+row%2;
                float stride=length/count;
                for(int i=0;i<count;i++)
                {
                    float across=(i+.5f)*stride-length*.5f;
                    float step=((i+row)%3-1)*.017f;
                    geometry.Box(center+axis*across+Vector3.up*(.017f+row*.127f+step),
                        new Vector3(stride-.013f,.18f,.26f-row*.017f),row==courses-1?cap:body,rotation);
                }
            }
        }

        private static void Jar(ArchitecturalGeometry geometry,Vector3 origin,float radius,float height,Material material)
        {
            geometry.Lathe(origin,new[]{new Vector2(0,-.08f),new Vector2(radius*.62f,-.08f),
                new Vector2(radius,height*.32f),new Vector2(radius*.87f,height*.68f),
                new Vector2(radius*.47f,height*.87f),new Vector2(radius*.61f,height),
                new Vector2(radius*.43f,height),new Vector2(radius*.40f,height*.79f)},material,10);
        }
    }

    public sealed partial class WorldView
    {
        private readonly Dictionary<int,Transform> regionalSettlements = new Dictionary<int,Transform>();
        private static readonly Vector2[] SettlementOffsets =
        {
            new Vector2(0,5.3f),new Vector2(5.3f,0),new Vector2(-5.3f,0),new Vector2(0,-5.3f)
        };

        private void ClearRegionalSettlements()
        {
            foreach (var scene in regionalSettlements.Values)
            {
                if (scene == null) continue;
                scene.gameObject.SetActive(false);
                Destroy(scene.gameObject);
            }
            regionalSettlements.Clear();
        }

        private void UpdateRegionalSettlements(World world)
        {
            foreach (var alliance in world.NeutralAllies)
            {
                if (!RegionalSettlementPresentation.HasModel(alliance.id)) continue;
                var socket = world.Get(alliance.site);
                bool visible = socket != null && socket.Alive && world.IsVisible(game.ObserverPlayer,socket);
                if (!regionalSettlements.TryGetValue(alliance.site,out var scene))
                {
                    if (!visible) continue;
                    scene = PlaceRegionalSettlement(world,alliance.id,socket.position);
                    regionalSettlements.Add(alliance.site,scene);
                }
                if (scene == null) continue;
                var point = new Vector2(scene.position.x,scene.position.z);
                SetActive(scene.gameObject,visible && world.Fog.At(game.ObserverPlayer,point)==VisibilityState.Visible);
            }
        }

        private Transform PlaceRegionalSettlement(World world,string settlement,Vector2 socket)
        {
            // The post keeps its original marker, build and picking footprint.
            // The scenery sits alongside it and remains after construction.
            foreach (var offset in SettlementOffsets)
            {
                var point = socket + offset;
                var layout = world.Layout;
                if (point.x<3 || point.x>125 || point.y<3 || point.y>125
                    || layout.BridgeFootprintOverlaps(point,4,4) || layout.SignedBankDistance(point)<3
                    || layout.IsTerrainBlocked(point) || layout.FoundationHeightRange(point,3.7f,3.7f)>.24f) continue;
                var scene = RegionalSettlementPresentation.Build(settlement,terrain);
                scene.position = new Vector3(point.x,world.SurfaceHeight(point),point.y);
                return scene;
            }
            return null;
        }
    }
}
