using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    // Streets are a rendering layer derived from buildings the current viewer can see.
    internal sealed class SettlementStreets
    {
        const float MaxLink = 13.5f;
        const float MaxDockLink = 29f;
        const float DockDoorClearance = 1.12f;
        const float GridStep = .5f;
        const float ShoulderMargin = .12f;
        static readonly Vector2[] ClearanceProbes = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };

        readonly List<Site> sites = new List<Site>();
        readonly List<(int Id, Rect Area, Vector2 Axis)> obstacles = new List<(int, Rect, Vector2)>();
        readonly List<Site> previousSites = new List<Site>();
        readonly List<(int Id, Rect Area, Vector2 Axis)> previousObstacles = new List<(int, Rect, Vector2)>();
        readonly string civilization, layerName;
        readonly int owner;
        int pavingAge;
        MeshRenderer surface;
        int previousObserver = -1;
        MeshFilter filter;
        ProceduralMeshLifetime lifetime;

        readonly struct Site
        {
            public readonly int Id, Owner;
            public readonly Vector2 Entrance, Landward;
            public readonly string Kind;
            public Site(EntityState entity, Vector2 landward)
            {
                Id = entity.id;
                Owner = entity.owner;
                Kind = entity.def.id;
                Landward = landward;
                Entrance = Kind == "dock" ? entity.position + Landward * (entity.def.width * .5f + DockDoorClearance)
                    : SettlementBuildingGround.Entrance(entity);
            }
            public bool Dock => Kind == "dock";
            public bool Hub => Kind is "town" or "market" or "mosque" or "bank" or "village" or "shrine" or "church" or "trade_post";
            public bool Same(Site other) => Id == other.Id && Owner == other.Owner &&
                Entrance.Equals(other.Entrance) && Landward.Equals(other.Landward) && Kind == other.Kind;
        }

        readonly struct Stamp
        {
            public readonly Vector2 Start, Delta;
            public readonly float LengthSquared, Width, Opacity;
            public Stamp(Vector2 start, Vector2 end, float width, float opacity)
            {
                Start = start;
                Delta = end - start;
                LengthSquared = Delta.sqrMagnitude;
                Width = width;
                Opacity = opacity;
            }
            public float Coverage(Vector2 point, float irregularity)
            {
                float t = Mathf.Clamp01(Vector2.Dot(point - Start, Delta) / LengthSquared);
                float distance = Vector2.Distance(point, Start + Delta * t);
                return Opacity * (1 - Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(Width * .41f, Width, distance + irregularity)));
            }
        }

        public SettlementStreets(int owner, string civilization)
        {
            this.owner = owner;
            this.civilization = civilization;
            var title = civilization switch
            {
                "france" => "French", "ottoman" => "Ottoman", "coast" => "British", "river" => "Dutch",
                _ => civilization
            };
            layerName = title + " settlement streets";
        }

        public void Dispose()
        {
            Reset();
            if (filter != null) Object.Destroy(filter.gameObject);
        }

        void Reset()
        {
            previousObserver = -1;
            previousSites.Clear();
            previousObstacles.Clear();
            ReplaceMesh(null);
        }

        public void Refresh(World world, int observer, Transform terrain)
        {
            sites.Clear();
            bool dockStreets = !world.Layout.HasScenario && (world.MapId == MapTopology.Winding ||
                RiverLandingPresentation.HasRegionalBanks(world.Layout));
            foreach (var entity in world.Entities)
            {
                if (entity.def.kind != EntityKind.Building || !entity.Complete ||
                    entity.owner != owner || !world.IsVisible(observer, entity)) continue;
                if (SettlementBuildingGround.Supports(civilization, entity.def.id))
                    sites.Add(new Site(entity, Vector2.down));
                else if (dockStreets && entity.def.id == "dock")
                {
                    var direction = world.DockWaterDirection(entity.position);
                    if (direction != Vector2.zero) sites.Add(new Site(entity, -direction));
                }
            }

            if (sites.Count < 2)
            {
                if (previousSites.Count != 0) Reset();
                return;
            }

            obstacles.Clear();
            foreach (var entity in world.Entities)
            {
                if (entity.def.kind == EntityKind.Unit || !world.IsVisible(observer, entity)) continue;
                Vector2 axis = Vector2.right;
                Vector2 half;
                if (entity.def.kind == EntityKind.Building)
                {
                    half = new Vector2(entity.def.width, entity.def.depth) * .50f;
                    if (dockStreets && entity.def.id == "dock")
                    {
                        var water = world.DockWaterDirection(entity.position);
                        if (water != Vector2.zero) axis = water;
                    }
                }
                else if (entity.def.resource is ResourceKind.Wood or ResourceKind.Coin &&
                    !entity.def.id.StartsWith("crate_", System.StringComparison.Ordinal))
                    half = Vector2.one * Mathf.Max(.38f, entity.def.radius);
                else
                    continue;
                var area = new Rect(entity.position - half, half * 2);
                if (NearAnySite(area)) obstacles.Add((entity.id, area, axis));
            }
            for (int i = 0; i < world.TerrainObstacles.Count; i++)
            {
                var obstacle = world.TerrainObstacles[i];
                var half = Vector2.one * obstacle.z;
                var area = new Rect(new Vector2(obstacle.x, obstacle.y) - half, half * 2);
                if (NearAnySite(area)) obstacles.Add((-i - 1, area, Vector2.right));
            }

            // Mirrored civilizations can reach different ages. Keep the mesh and
            // update only the visible player's finish when the town advances.
            int age = world.Players[owner].age;
            if (surface != null && pavingAge != age)
                SettlementBuildingGround.Dress(surface, civilization, pavingAge = age);
            if (SameLayout(observer)) return;
            previousObserver = observer;
            previousSites.Clear();
            previousSites.AddRange(sites);
            previousObstacles.Clear();
            previousObstacles.AddRange(obstacles);

            var mesh = Build(world.Layout);
            if (mesh != null && filter == null)
            {
                var layer = new GameObject(layerName);
                layer.transform.SetParent(terrain, false);
                filter = layer.AddComponent<MeshFilter>();
                lifetime = layer.AddComponent<ProceduralMeshLifetime>();
                surface = layer.AddComponent<MeshRenderer>();
                surface.shadowCastingMode = ShadowCastingMode.Off;
                SettlementBuildingGround.Dress(surface, civilization, pavingAge = age);
            }
            ReplaceMesh(mesh);
        }

        bool SameLayout(int observer)
        {
            if (observer != previousObserver || sites.Count != previousSites.Count ||
                obstacles.Count != previousObstacles.Count) return false;
            for (int i = 0; i < sites.Count; i++)
                if (!sites[i].Same(previousSites[i])) return false;
            for (int i = 0; i < obstacles.Count; i++)
                if (!obstacles[i].Equals(previousObstacles[i])) return false;
            return true;
        }

        bool NearAnySite(Rect area)
        {
            foreach (var site in sites)
            {
                float reach = (site.Dock ? MaxDockLink : MaxLink) + 4.7f;
                if (site.Entrance.x >= area.xMin - reach && site.Entrance.x <= area.xMax + reach &&
                    site.Entrance.y >= area.yMin - reach && site.Entrance.y <= area.yMax + reach) return true;
            }
            return false;
        }

        void ReplaceMesh(Mesh mesh)
        {
            if (filter == null) return;
            lifetime.ReleaseOwnedMesh();
            filter.sharedMesh = mesh;
            lifetime.OwnedMesh = mesh;
            filter.gameObject.SetActive(mesh != null);
        }

        Mesh Build(MapLayout layout)
        {
            // Connect nearby groups with the shortest viable links. A connected
            // group does not need an extra diagonal for each pair of doors.
            var pairs = new List<(int A, int B, float Score)>();
            for (int a = 0; a < sites.Count; a++)
            for (int b = a + 1; b < sites.Count; b++)
            {
                if (sites[a].Owner != sites[b].Owner || sites[a].Dock || sites[b].Dock) continue;
                float distance = Vector2.Distance(sites[a].Entrance, sites[b].Entrance);
                if (distance >= .7f && distance <= MaxLink)
                    pairs.Add((a, b, distance - (sites[a].Hub || sites[b].Hub ? .65f : 0)));
            }
            pairs.Sort((a, b) =>
            {
                int score = a.Score.CompareTo(b.Score);
                return score != 0 ? score : a.A != b.A ? a.A.CompareTo(b.A) : a.B.CompareTo(b.B);
            });

            var parent = new int[sites.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            var cells = new Dictionary<Vector2Int, List<Stamp>>();
            foreach (var pair in pairs)
            {
                int a = Root(pair.A), b = Root(pair.B);
                if (a == b) continue;
                Site start = sites[pair.A], end = sites[pair.B];
                bool primary = start.Hub || end.Hub;
                float width = primary ? .86f : .63f;
                var route = FindRoute(layout, start, end, width, MaxLink);
                if (route == null && primary)
                {
                    width = .63f;
                    route = FindRoute(layout, start, end, width, MaxLink);
                }
                if (route == null) continue;
                parent[b] = a;
                AddRoute(route, width, primary ? .93f : .79f);
            }
            // A dock joins the nearest reachable door as a spur. It can never
            // serve as a shortcut connecting separate settlement groups.
            foreach (var dock in sites)
            {
                if (!dock.Dock) continue;
                var candidates = new List<(Site Site, float Distance)>();
                foreach (var building in sites)
                {
                    if (building.Dock || building.Owner != dock.Owner) continue;
                    float distance = Vector2.Distance(dock.Entrance, building.Entrance);
                    if (distance >= .7f && distance <= MaxDockLink) candidates.Add((building, distance));
                }
                candidates.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance)
                    : a.Site.Id.CompareTo(b.Site.Id));
                foreach (var candidate in candidates)
                {
                    float width = .94f;
                    var route = FindRoute(layout, dock, candidate.Site, width, MaxDockLink);
                    if (route == null)
                    {
                        width = .66f;
                        route = FindRoute(layout, dock, candidate.Site, width, MaxDockLink);
                    }
                    if (route == null) continue;
                    // Continue on the last dry metre towards the landward
                    // door. The warehouse's timber step covers the joint.
                    route.Insert(0, route[0] - dock.Landward * (DockDoorClearance - .12f));
                    AddRoute(route, width, .82f);
                    break;
                }
            }
            if (cells.Count == 0) return null;
            return TerrainOverlayMesh.Build(layout, cells.Keys, (cell, point) =>
            {
                float coverage = 0;
                float irregularity = (Mathf.PerlinNoise(point.x * 1.48f, point.y * 1.48f) - .5f) * .16f;
                foreach (var stamp in cells[cell]) coverage = Mathf.Max(coverage, stamp.Coverage(point, irregularity));
                return coverage;
            }, layerName + " / terrain surface", .028f);

            void AddRoute(List<Vector2> route, float width, float opacity)
            {
                for (int i = 1; i < route.Count; i++)
                {
                    Vector2 p = route[i - 1], q = route[i];
                    if ((q - p).sqrMagnitude < .00001f) continue;
                    var stamp = new Stamp(p, q, width, opacity);
                    var padding = Vector2.one * (width + .11f);
                    foreach (var cell in TerrainOverlayMesh.Cells(layout, Vector2.Min(p, q) - padding, Vector2.Max(p, q) + padding))
                    {
                        if (!cells.TryGetValue(cell, out var stamps))
                        {
                            stamps = new List<Stamp>();
                            cells.Add(cell, stamps);
                        }
                        stamps.Add(stamp);
                    }
                }
            }
            int Root(int index)
            {
                while (parent[index] != index)
                {
                    parent[index] = parent[parent[index]];
                    index = parent[index];
                }
                return index;
            }
        }

        List<Vector2> FindRoute(MapLayout layout, Site startSite, Site endSite, float width, float maxLink)
        {
            Vector2 start = startSite.Entrance, end = endSite.Entrance;
            Vector2 margin = Vector2.one * 3.6f;
            Vector2 low = Vector2.Min(start, end) - margin, high = Vector2.Max(start, end) + margin;
            var region = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
            float clearance = width + ShoulderMargin;
            var nearby = new List<(Rect Area, Vector2 Axis)>();
            foreach (var obstacle in obstacles)
            {
                var area = obstacle.Area;
                float radius = area.size.magnitude * .5f + clearance;
                if (region.Overlaps(new Rect(area.center - Vector2.one * radius, Vector2.one * radius * 2)))
                    nearby.Add((area, obstacle.Axis));
            }

            bool Clear(Vector2 point)
            {
                if (!TerrainClear(layout, point)) return false;
                foreach (var direction in ClearanceProbes)
                    if (!TerrainClear(layout, point + direction * clearance)) return false;
                foreach (var (area, axis) in nearby)
                {
                    Vector2 delta = point - area.center;
                    float x = Mathf.Max(0, Mathf.Abs(Vector2.Dot(delta, axis)) - area.width * .5f);
                    float z = Mathf.Max(0, Mathf.Abs(Vector2.Dot(delta, new Vector2(-axis.y, axis.x))) - area.height * .5f);
                    if (x * x + z * z < clearance * clearance) return false;
                }
                return true;
            }

            bool ClearSegment(Vector2 a, Vector2 b)
            {
                int pieces = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / .22f));
                for (int i = 0; i <= pieces; i++)
                    if (!Clear(Vector2.Lerp(a, b, i / (float)pieces))) return false;
                return true;
            }

            // Adjacent buildings can crowd the center of a doorway. Join the
            // edge of its existing apron if a narrow approach is still clear.
            bool TryAlign(ref Vector2 door, Vector2 toward, Site site)
            {
                if (Clear(door)) return true;
                if (site.Dock) return false;
                float direction = toward.x >= door.x ? 1f : -1f;
                foreach (float offset in new[] { .42f, .72f })
                {
                    var shift = Vector2.right * (direction * offset);
                    if (Clear(door + shift)) { door += shift; return true; }
                    if (Clear(door - shift)) { door -= shift; return true; }
                }
                return false;
            }

            if (!TryAlign(ref start, end, startSite) || !TryAlign(ref end, start, endSite)) return null;
            if (ClearSegment(start, end))
            {
                var delta = end - start;
                var normal = new Vector2(-delta.y, delta.x).normalized;
                var bend = (start + end) * .5f + normal * Mathf.Min(.28f, delta.magnitude * .045f);
                if (ClearSegment(start, bend) && ClearSegment(bend, end))
                    return new List<Vector2> { start, bend, end };
                return new List<Vector2> { start, end };
            }

            var grid = new GridNavigation(Mathf.CeilToInt(region.width / GridStep) + 2,
                Mathf.CeilToInt(region.height / GridStep) + 2);
            Vector2 ToWorld(Vector2 point) => low + point * GridStep;
            var route = grid.FindPath((start - low) / GridStep, (end - low) / GridStep, 0,
                p => Clear(ToWorld(p)), (a, b) => ClearSegment(ToWorld(a), ToWorld(b)));
            if (route.Count < 2) return null;
            float length = 0;
            for (int i = 0; i < route.Count; i++)
            {
                route[i] = ToWorld(route[i]);
                if (i > 0) length += Vector2.Distance(route[i - 1], route[i]);
            }
            if (length > Mathf.Min(maxLink + 2f, Vector2.Distance(start, end) * 1.55f + 1.6f)) return null;

            var rounded = new List<Vector2> { start };
            for (int i = 1; i < route.Count - 1; i++)
            {
                Vector2 corner = route[i], incoming = route[i - 1] - corner, outgoing = route[i + 1] - corner;
                float trim = Mathf.Min(.58f, Mathf.Min(incoming.magnitude, outgoing.magnitude) * .27f);
                Vector2 entry = corner + incoming.normalized * trim, exit = corner + outgoing.normalized * trim;
                Vector2 middle = (entry + exit) * .25f + corner * .5f;
                if (trim > .05f && ClearSegment(rounded[rounded.Count - 1], entry) &&
                    ClearSegment(entry, middle) && ClearSegment(middle, exit))
                {
                    rounded.Add(entry);
                    rounded.Add(middle);
                    rounded.Add(exit);
                }
                else
                    rounded.Add(corner);
            }
            rounded.Add(end);
            return rounded;
        }

        static bool TerrainClear(MapLayout layout, Vector2 p)
        {
            return p.x >= 1 && p.x <= 127 && p.y >= 1 && p.y <= 127 &&
                !layout.IsTerrainBlocked(p) && (!layout.HasWater ||
                !layout.IsWater(p) && TerrainOverlayMesh.BankCoverage(layout, p) >= .999f);
        }
    }
}
