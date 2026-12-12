using UnityEngine;
using Surface = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class WaterPresentation
    {
        internal enum DockStyle { Shared, French, Ottoman, British, Dutch, Inca, Chinese, Japanese }
        static Material dockLead;

        internal static DockStyle DockStyleFor(string civilization) => civilization switch
        {
            "france" => DockStyle.French,
            "ottoman" => DockStyle.Ottoman,
            "coast" => DockStyle.British,
            "river" => DockStyle.Dutch,
            World.Inca => DockStyle.Inca,
            "chinese" => DockStyle.Chinese,
            "japanese" => DockStyle.Japanese,
            _ => DockStyle.Shared
        };

        static void BuildDockWorksite(ArchitecturalGeometry floor, ArchitecturalGeometry walls,
            ArchitecturalGeometry roof, ArchitecturalGeometry fittings, Material banner, DockStyle style)
        {
            switch (style)
            {
                case DockStyle.Chinese:
                case DockStyle.Japanese: BuildTileQuay(floor, walls, roof, fittings, banner, style == DockStyle.Chinese); break;
                case DockStyle.French: BuildFrenchQuay(floor, walls, roof, fittings, banner); break;
                case DockStyle.Ottoman: BuildOttomanQuay(floor, walls, roof, fittings, banner); break;
                case DockStyle.British: BuildBritishQuay(floor, walls, roof, fittings, banner); break;
                case DockStyle.Dutch: BuildDutchQuay(floor, walls, roof, fittings, banner); break;
                case DockStyle.Inca: BuildIncaQuay(floor, walls, roof, fittings, banner); break;
                default: BuildSharedDockWarehouse(floor, walls, roof, fittings, banner); break;
            }
        }

        static void BuildTileQuay(ArchitecturalGeometry floor, ArchitecturalGeometry walls,
            ArchitecturalGeometry roof, ArchitecturalGeometry fittings, Material banner, bool chinese)
        {
            var wall = ArchitecturalMaterials.Get(Surface.Plaster, new Color(.84f,.79f,.65f));
            var lacquer = chinese ? ArchitecturalMaterials.Get(Surface.Wood, new Color(.62f,.19f,.10f)) : DarkWood;
            var tiles = ArchitecturalMaterials.Get(Surface.Tile,
                chinese ? new Color(.17f,.42f,.35f) : new Color(.25f,.32f,.36f));
            BuildQuayStoreRoom(floor,walls,wall,1.83f,1.34f,1.12f);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<3;i++)
                    walls.Box(new Vector3(-1.75f+i*.816f,1.07f,side*1.38f),new Vector3(.14f,1.69f,.15f),lacquer);
                for(int i=0;i<2;i++)
                    QuayWindow(walls,new Vector3(-1.33f+i*.796f,1.11f,side*1.45f),lacquer);
                walls.Box(new Vector3(-.95f,1.55f,side*1.4f),new Vector3(1.85f,.12f,.14f),lacquer);
                var foot=new Vector3(.43f,.24f,side*1.38f);
                walls.Cylinder(foot+Vector3.up*.79f,.065f,1.61f,lacquer,8);

                Vector3 Eave(float u,float v)
                {
                    float tip = chinese ? .36f : .11f;
                    float y = 1.87f + tip*u*u*u*u*(1-v)*(1-v) + (.35f*v+.65f*v*v)*(chinese?.98f:.81f);
                    return new Vector3(-.69f+1.26f*u*(1-.37f*v),y,side*(1.76f*(1-v)));
                }
                for(int bay=0;bay<10;bay++)
                {
                    float left=bay*.2f-1,right=left+.2f;
                    roof.Beam(Eave(left,0),Eave(right,0),.085f,.118f,lacquer);
                    for(int row=0;row<5;row++)
                    {
                        float v=row*.2f,top=v+.2f;
                        var a=Eave(left,v);var b=Eave(right,v);var c=Eave(right,top);var d=Eave(left,top);
                        if(side>0)roof.Quad(a,b,c,d,tiles);else roof.Quad(d,c,b,a,tiles);
                        if(bay%2==0)roof.Beam(a,d,.042f,.045f,tiles);
                    }
                }
                var lamp=foot+Vector3.up*1.19f+Vector3.forward*(-side*.22f);
                fittings.Beam(lamp,lamp+Vector3.up*.50f,.025f,.026f,Rope);
                fittings.Lathe(lamp,new[]{new Vector2(.074f,-.22f),new Vector2(.161f,-.13f),
                    new Vector2(.161f,.13f),new Vector2(.074f,.22f)},chinese?lacquer:Rope,9);
                for(int end=-1;end<=1;end+=2)
                {
                    var a=Eave(end,0);var b=Eave(end,1);var c=new Vector3(a.x,a.y,0);
                    if(side*end>0)roof.Triangle(a,c,b,tiles);else roof.Triangle(a,b,c,tiles);
                    roof.Beam(a,b,.067f,.076f,lacquer);
                }
            }
            float ridge=chinese?2.87f:2.70f;
            roof.Beam(new Vector3(-1.72f,ridge,0),new Vector3(.34f,ridge,0),.12f,.14f,lacquer);
            for (int i=0;i<4;i++)
            {
                float z=-.83f+i*.43f;
                var a=new Vector3(.32f,1.86f,z);
                var b=a+Vector3.forward*.41f;
                var fall=new Vector3(.05f,-.49f,0);
                fittings.Quad(a,a+fall,b+fall,b,banner);
                fittings.Quad(b,b+fall,a+fall,a,banner);
            }
        }

        static void BuildFrenchQuay(ArchitecturalGeometry floor, ArchitecturalGeometry walls,
            ArchitecturalGeometry roof, ArchitecturalGeometry fittings, Material banner)
        {
            var masonry = ArchitecturalMaterials.Get(Surface.Stone, new Color(.65f, .615f, .52f));
            var dressed = ArchitecturalMaterials.Get(Surface.Stone, new Color(.77f, .715f, .585f));
            var slate = ArchitecturalMaterials.Get(Surface.Slate, new Color(.33f, .43f, .53f));
            const float eave = 1.86f, top = 2.77f, span = 1.56f;
            BuildQuayStoreRoom(floor, walls, masonry, eave, 1.35f, 1.18f);
            foreach (float x in new[] { -1.76f, -.14f })
            foreach (float side in new[] { -1f, 1f })
            for (int course = 0; course < 5; course++)
                walls.Box(new Vector3(x, .40f + .27f * course, side * 1.34f),
                    new Vector3(course % 2 == 0 ? .25f : .18f, .241f, .17f), dressed);
            walls.Arch(new Vector3(-.04f, .25f, 0), 1.03f, .82f, .37f, .11f, .16f,
                dressed, 12, Quaternion.Euler(0, 90, 0));
            foreach (float side in new[] { -1f, 1f })
                QuayWindow(walls, new Vector3(-.91f, 1.15f, side * 1.436f), dressed);

            var rear = new Vector3(-1.40f, top, 0);
            var front = new Vector3(-.56f, top, 0);
            var a = new Vector3(-1.96f, eave, -span);
            var b = new Vector3(.06f, eave, -span);
            var c = new Vector3(.06f, eave, span);
            var d = new Vector3(-1.96f, eave, span);
            roof.Quad(a, rear, front, b, slate);
            roof.Quad(front, rear, d, c, slate);
            roof.Triangle(a, d, rear, slate);
            roof.Triangle(b, front, c, slate);
            roof.Beam(rear, front, .083f, .069f, dressed);
            roof.Beam(a, b, .10f, .09f, dressed);
            roof.Beam(d, c, .10f, .09f, dressed);
            // A small roof dormer makes the long slate plane legible from above.
            roof.Box(new Vector3(-.94f, 2.20f, -.85f), new Vector3(.55f, .46f, .54f), dressed);
            QuayWindow(roof, new Vector3(-.94f, 2.24f, -1.13f), dressed);
            QuayGable(roof, new Vector3(-.94f, 2.43f, -.86f), .30f, .36f, .29f,
                slate, dressed, Quaternion.Euler(0, 90, 0));
            fittings.Box(new Vector3(.04f, 1.65f, 0), new Vector3(.062f, .12f, .79f), banner);
        }

        static void BuildOttomanQuay(ArchitecturalGeometry floor, ArchitecturalGeometry walls,
            ArchitecturalGeometry roof, ArchitecturalGeometry fittings, Material banner)
        {
            var stone = ArchitecturalMaterials.Get(Surface.Stone, new Color(.67f, .60f, .46f));
            var brick = ArchitecturalMaterials.Get(Surface.Brick, new Color(.66f, .36f, .254f));
            if (dockLead == null)
            {
                dockLead = new Material(ArchitecturalMaterials.Get(Surface.Metal, new Color(.39f, .45f, .439f)))
                    { name = "Frontier / weathered quay lead" };
                dockLead.SetFloat("_Smoothness", .21f);
                dockLead.SetFloat("_Metallic", .32f);
            }
            var tile = ArchitecturalMaterials.Get(Surface.Tile, new Color(.22f, .45f, .419f));
            const float eave = 1.80f;
            BuildQuayStoreRoom(floor, walls, stone, eave, 1.38f, 2.76f);
            foreach (float bay in new[] { -.91f, 0f, .91f })
            {
                var basePoint = new Vector3(.03f, .25f, bay);
                walls.Arch(basePoint, .64f, .77f, .35f, .123f, .24f, stone, 10, Quaternion.Euler(0, 90, 0));
                walls.Arch(basePoint + Vector3.right * .128f, .78f, .77f, .44f, .058f, .047f,
                    brick, 10, Quaternion.Euler(0, 90, 0));
            }
            walls.Box(new Vector3(-.03f, 1.64f, 0), new Vector3(.27f, .29f, 2.87f), stone);
            walls.Box(new Vector3(.12f, 1.73f, 0), new Vector3(.070f, .105f, 2.96f), tile);
            foreach (float side in new[] { -1f, 1f })
            foreach (float y in new[] { .61f, .96f, 1.61f })
                walls.Box(new Vector3(-.95f, y, side * 1.46f), new Vector3(1.65f, .066f, .039f), brick);

            roof.Box(new Vector3(-.91f, 1.86f, 0), new Vector3(2.07f, .14f, 3.06f), stone);
            foreach (float z in new[] { -.70f, .70f })
            {
                var dome = new Vector3(-.91f, 1.92f, z);
                QuayDome(roof, dome, .66f, .73f, dockLead);
                roof.Lathe(dome + Vector3.up * .71f, new[] { new Vector2(.09f, 0),
                    new Vector2(.085f, .10f), new Vector2(.012f, .20f) }, stone, 12);
            }
            fittings.Box(new Vector3(.16f, 1.61f, 0), new Vector3(.043f, .10f, .49f), banner);
        }

        static void BuildBritishQuay(ArchitecturalGeometry floor, ArchitecturalGeometry walls,
            ArchitecturalGeometry roof, ArchitecturalGeometry fittings, Material banner)
        {
            var boards = ArchitecturalMaterials.Get(Surface.Wood, new Color(.49f, .32f, .182f));
            var clay = ArchitecturalMaterials.Get(Surface.Tile, new Color(.61f, .345f, .21f));
            const float eave = 1.66f;
            BuildQuayStoreRoom(floor, walls, boards, eave, 1.41f, 1.55f);
            foreach (float side in new[] { -1f, 1f })
            {
                for (int course = 0; course < 6; course++)
                    walls.Box(new Vector3(-.94f, .36f + course * .209f, side * 1.493f),
                        new Vector3(1.64f, .128f, .092f), course % 3 == 0 ? PaleWood : boards);
                // Each jamb ties into the workshop wall. The shed floor stays open.
                const float span = .73f;
                var basePoint = new Vector3(1.47f, .248f, span * side);
                var upper = basePoint + Vector3.up * 1.29f;
                walls.Beam(basePoint, upper, .116f, .122f, DarkWood);
                walls.Beam(upper - Vector3.up * .40f,
                    new Vector3(1.47f, 1.53f, side * .40f), .080f, .084f, PaleWood);
                walls.Beam(new Vector3(-.12f, 1.53f, side * span), upper, .108f, .103f, DarkWood);
            }
            QuayGable(roof, new Vector3(-.94f, eave, 0), 1.58f, 1.025f, .66f,
                clay, boards, Quaternion.Euler(0, 90, 0));
            QuayGable(roof, new Vector3(.70f, 1.53f, 0), .91f, .84f, .48f,
                clay, boards, Quaternion.identity);
            roof.Beam(new Vector3(1.67f, 1.55f, -.79f), new Vector3(1.67f, 1.55f, .79f), .10f, .095f, DarkWood);
            fittings.Box(new Vector3(1.72f, 1.66f, 0), new Vector3(.062f, .15f, .62f), banner);
        }

        static void BuildDutchQuay(ArchitecturalGeometry floor, ArchitecturalGeometry walls,
            ArchitecturalGeometry roof, ArchitecturalGeometry fittings, Material banner)
        {
            var brick = ArchitecturalMaterials.Get(Surface.Brick, new Color(.68f, .346f, .245f));
            var dressed = ArchitecturalMaterials.Get(Surface.Stone, new Color(.81f, .745f, .59f));
            var slate = ArchitecturalMaterials.Get(Surface.Slate, new Color(.30f, .35f, .409f));
            const float eave = 1.99f;
            BuildQuayStoreRoom(floor, walls, brick, eave, 1.30f, 1.16f);
            foreach (float face in new[] { -1.81f, -.015f })
            {
                walls.Box(new Vector3(face, 1.76f, 0), new Vector3(.092f, .104f, 2.79f), dressed);
                walls.Arch(new Vector3(face, .25f, 0), 1.04f, .83f, .32f, .116f, .10f, dressed, 10, Quaternion.Euler(0, 90, 0));
                for (int step = 0; step < 5; step++)
                {
                    float span = 2.83f - step * .505f, height = eave + step * .248f;
                    roof.Box(new Vector3(face, height + .13f, 0), new Vector3(.16f, .26f, span), brick);
                    foreach (float side in new[] { -1f, 1f })
                        roof.Box(new Vector3(face, height + .251f, side * (span * .5f - .087f)),
                            new Vector3(.22f, .056f, .198f), dressed);
                }
            }
            QuayGable(roof, new Vector3(-.91f, eave - .035f, 0), .82f, 1.35f, 1.12f,
                slate, brick, Quaternion.identity);
            // Stacked loading shutters sit directly under the lifting beam.
            foreach (float y in new[] { 2.10f, 2.63f })
            {
                roof.Box(new Vector3(.10f, y, 0), new Vector3(.074f, .44f, .72f), dressed);
                foreach (float side in new[] { -.151f, .151f })
                    roof.Box(new Vector3(.15f, y, side), new Vector3(.045f, .36f, .289f), DarkWood);
            }
            fittings.Box(new Vector3(.08f, 1.49f, 0), new Vector3(.052f, .139f, .70f), banner);
        }

        static void BuildQuayStoreRoom(ArchitecturalGeometry floor, ArchitecturalGeometry walls,
            Material wall, float height, float span, float waterDoor)
        {
            const float baseHeight = .25f, rear = -1.76f, front = -.13f;
            foreach (float side in new[] { -1f, 1f })
                walls.Box(new Vector3((rear + front) * .5f, (height + baseHeight) * .5f, side * span),
                    new Vector3(front - rear, height - baseHeight, .17f), wall);
            End(rear, .97f);
            End(front, waterDoor);
            floor.Box(new Vector3(-1.912f, .142f, 0), new Vector3(.17f, .16f, 1.12f), PaleWood);

            void End(float x, float opening)
            {
                float jamb = span - opening * .5f;
                if (jamb > .01f)
                    foreach (float side in new[] { -1f, 1f })
                        walls.Box(new Vector3(x, (baseHeight + height) * .5f, side * (span - jamb * .5f)),
                            new Vector3(.17f, height - baseHeight, jamb), wall);
                const float doorHead = 1.48f;
                walls.Box(new Vector3(x, (height + doorHead) * .5f, 0),
                    new Vector3(.17f, height - doorHead, opening), wall);
            }
        }

        static void QuayWindow(ArchitecturalGeometry geometry, Vector3 p, Material casing)
        {
            geometry.Box(p, new Vector3(.53f, .45f, .062f), casing);
            geometry.Box(p + (p.z < 0 ? -.038f : .038f) * Vector3.forward,
                new Vector3(.405f, .321f, .030f), DockGlass085);
        }

        static void QuayDome(ArchitecturalGeometry geometry, Vector3 center, float radius, float rise, Material lead)
        {
            const int segments = 24, courses = 8, stride = segments + 1;
            var vertices = new Vector3[stride * (courses + 1)];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new System.Collections.Generic.List<int>(segments * courses * 6);
            for (int course = 0; course <= courses; course++)
            {
                float angle = course * Mathf.PI * .5f / courses;
                float y = Mathf.Sin(angle), horizontal = Mathf.Max(0, Mathf.Cos(angle));
                for (int segment = 0; segment <= segments; segment++)
                {
                    float heading = segment * Mathf.PI * 2 / segments;
                    var direction = new Vector3(Mathf.Cos(heading), 0, Mathf.Sin(heading));
                    int at = course * stride + segment;
                    vertices[at] = center + direction * (radius * horizontal) + Vector3.up * (rise * y);
                    normals[at] = (direction * (horizontal / radius) + Vector3.up * (y / rise)).normalized;
                    uv[at] = new Vector2(heading * radius, angle * rise);
                    if (segment == segments || course == courses) continue;
                    triangles.Add(at); triangles.Add(at + stride); triangles.Add(at + 1);
                    if (course < courses - 1)
                    {
                        triangles.Add(at + 1); triangles.Add(at + stride); triangles.Add(at + stride + 1);
                    }
                }
            }
            geometry.AddSurface(vertices, normals, uv, triangles.ToArray(), lead);
        }

        static void QuayGable(ArchitecturalGeometry geometry, Vector3 center, float halfLength,
            float halfWidth, float rise, Material tiles, Material infill, Quaternion yaw)
        {
            Vector3 P(float x, float y, float z) => center + yaw * new Vector3(x, y, z);
            var rear = P(-halfLength, rise, 0);
            var front = P(halfLength, rise, 0);
            var a = P(-halfLength, 0, -halfWidth);
            var b = P(halfLength, 0, -halfWidth);
            var c = P(halfLength, 0, halfWidth);
            var d = P(-halfLength, 0, halfWidth);
            geometry.Quad(a, rear, front, b, tiles);
            geometry.Quad(front, rear, d, c, tiles);
            geometry.Triangle(a, d, rear, infill);
            geometry.Triangle(b, front, c, infill);
            geometry.Beam(rear, front, .083f, .087f, DarkWood);
        }
    }
}
