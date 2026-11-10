using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static partial class DetailedEnvironment
    {
        private enum WoodlandFinish { None, Bark, Foliage }

        private static readonly Dictionary<(WoodlandFinish, Color), Material> WoodlandMaterials =
            new Dictionary<(WoodlandFinish, Color), Material>();
        private static readonly Texture2D[] WoodlandMaps = new Texture2D[2];
        private static readonly Vector2[] BroadleafProfile =
        {
            new Vector2(.56f, -.76f), new Vector2(.86f, -.42f), new Vector2(1, -.04f),
            new Vector2(.92f, .39f), new Vector2(.64f, .74f)
        };
        private static readonly Vector2[] PineProfile =
        {
            new Vector2(.53f, -.48f), new Vector2(1, -.27f), new Vector2(.75f, .04f),
            new Vector2(.49f, .48f), new Vector2(.23f, .76f)
        };

        private static void Tree(Model model, int id)
        {
            int form = (int)((uint)id % 3);
            bool pine = form == 2;
            model.Mark("Trunk", new Vector3(0, 1.6f, 0));
            model.Mark("Crown", new Vector3(0, 4.1f, 0));
            var bark = model.Layer("Forest trunk and branching limbs", new Color(.35f, .263f, .173f), WoodlandFinish.Bark);
            var roots = model.Layer("Raised bark and exposed root ridges", new Color(.42f, .32f, .205f), WoodlandFinish.Bark);
            var shade = model.Layer("Crown shaded foliage", pine ? new Color(.17f, .30f, .183f) : new Color(.20f, .325f, .133f), WoodlandFinish.Foliage);
            var leaves = model.Layer("Crown layered foliage", pine ? new Color(.25f, .395f, .247f) : new Color(.285f, .432f, .177f), WoodlandFinish.Foliage);
            var tips = model.Layer("Crown sunlit leaf edges", pine ? new Color(.33f, .45f, .264f) : new Color(.36f, .491f, .21f), WoodlandFinish.Foliage);
            float phase = model.Range(0, Mathf.PI * 2);
            var lean = new Vector3(model.Range(-.12f, .12f), 0, model.Range(-.10f, .10f));
            var bend = new Vector3(-.035f, 1.26f, .045f) + lean * .4f;
            var fork = new Vector3(.045f, 2.43f, -.04f) + lean;
            var leader = new Vector3(lean.x * 1.6f, pine ? 4.72f : 4.37f, lean.z);

            WoodySweep(bark, 10, phase,
                (Vector3.down * .015f, .33f), (Vector3.up * .32f, .242f), (bend, .178f),
                (fork, pine ? .122f : .146f), (leader, .025f));
            for (int i = 0; i < 5; i++)
            {
                float a = phase + i * Mathf.PI * .4f;
                var foot = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * model.Range(.55f, .80f);
                WoodySweep(roots, 6, a, (foot + Vector3.up * .014f, .022f),
                    (foot * .43f + Vector3.up * .12f, .10f), (Vector3.up * .42f, .108f));
            }

            if (pine)
            {
                model.Mark("Layered evergreen silhouette", Vector3.up * 3.5f);
                for (int tier = 0; tier < 5; tier++)
                {
                    float height = 2.1f + tier * .55f;
                    float reach = 1.18f - tier * .185f;
                    float turn = phase + tier * 1.06f;
                    var center = new Vector3(lean.x * height / 2.6f, height, lean.z);
                    for (int branch = 0; branch < 3; branch++)
                    {
                        float angle = turn + branch * Mathf.PI * 2 / 3;
                        var end = center + new Vector3(Mathf.Cos(angle) * reach * .82f, -.16f, Mathf.Sin(angle) * reach * .65f);
                        WoodySweep(bark, 5, angle, (center + Vector3.up * .15f, .045f),
                            (Vector3.Lerp(center, end, .64f), .030f), (end, .009f));
                    }
                    CrownLobe(tier < 2 ? shade : leaves, center + Vector3.up * .20f,
                        new Vector3(reach, .66f, reach * .71f), turn, true);
                }
                CrownLobe(tips, leader + Vector3.up * .05f, new Vector3(.32f, .55f, .30f), phase, true);
                return;
            }

            bool spreading = form == 0;
            model.Mark(spreading ? "Spreading broadleaf silhouette" : "Upright broadleaf silhouette", Vector3.up * 3.5f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * .4f + phase;
                float reach = spreading ? model.Range(.67f, .86f) : model.Range(.47f, .69f);
                var outward = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * .59f);
                var end = lean + outward * reach + Vector3.up * (3.36f + i * .185f + model.Range(-.14f, .12f));
                var elbow = Vector3.Lerp(fork, end, .58f) + Vector3.down * .17f;
                WoodySweep(bark, 7, a, (fork + Vector3.up * (i * .055f - .13f), .105f - i * .009f),
                    (elbow, .051f), (end + Vector3.up * .25f, .015f));
                CrownLobe(i < 2 ? shade : leaves, end + Vector3.up * .21f,
                    new Vector3(spreading ? .69f : .60f, model.Range(.58f, .75f), .42f), a, false);
                if (i % 2 == 0)
                    CrownLobe(i == 0 ? leaves : tips, end + outward * .16f + Vector3.up * .46f,
                        new Vector3(.40f, .41f, .31f), a + 2, false);
            }
            CrownLobe(tips, leader + Vector3.up * (spreading ? .10f : .19f),
                new Vector3(spreading ? .69f : .62f, spreading ? .69f : .78f, .58f), phase + 1, false);
        }

        private static void CrownLobe(Batch batch, Vector3 center, Vector3 size, float phase, bool pine)
        {
            var profile = pine ? PineProfile : BroadleafProfile;
            int sides = pine ? 15 : 12;
            int start = batch.vertices.Count;
            for (int row = 0; row < profile.Length; row++)
            {
                var ring = profile[row];
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    float lobe = Mathf.Sin(a * (pine ? 5 : 3) + phase + row * .26f);
                    float scallop = Mathf.Cos(a * 7 - phase * 1.3f + row * .4f);
                    float radius = ring.x * (1 + lobe * (pine ? .20f : .14f) + scallop * .075f);
                    float y = ring.y + (pine ? lobe * -.16f : scallop * .09f) * ring.x;
                    var point = center + Vector3.Scale(size, new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
                    WoodlandVertex(batch, point);
                }
            }

            int bottom = batch.vertices.Count;
            WoodlandVertex(batch, center + Vector3.down * size.y * (pine ? .52f : .84f));
            int top = batch.vertices.Count;
            WoodlandVertex(batch, center + Vector3.up * size.y);
            int last = start + (profile.Length - 1) * sides;
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                for (int row = 0; row < profile.Length - 1; row++)
                {
                    int ring = start + row * sides;
                    WoodlandTriangle(batch, ring + next, ring + i, ring + sides + i);
                    WoodlandTriangle(batch, ring + next, ring + sides + i, ring + sides + next);
                }
                WoodlandTriangle(batch, bottom, start + i, start + next);
                WoodlandTriangle(batch, top, last + next, last + i);
            }
        }

        private static void WoodySweep(Batch batch, int sides, float phase, params (Vector3 center, float radius)[] rings)
        {
            var axis = (rings[rings.Length - 1].center - rings[0].center).normalized;
            var guide = Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up;
            int start = batch.vertices.Count;
            for (int row = 0; row < rings.Length; row++)
            {
                int previous = Mathf.Max(row - 1, 0), next = Mathf.Min(row + 1, rings.Length - 1);
                var tangent = (rings[next].center - rings[previous].center).normalized;
                var right = Vector3.Cross(guide, tangent).normalized;
                var forward = Vector3.Cross(tangent, right);
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    float radius = rings[row].radius * (1 + Mathf.Sin(a * 3 + phase) * .105f);
                    WoodlandVertex(batch, rings[row].center + (right * Mathf.Cos(a) + forward * Mathf.Sin(a)) * radius);
                }
            }

            int bottom = batch.vertices.Count;
            WoodlandVertex(batch, rings[0].center);
            int top = batch.vertices.Count;
            WoodlandVertex(batch, rings[rings.Length - 1].center);
            int last = start + (rings.Length - 1) * sides;
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                for (int row = 0; row < rings.Length - 1; row++)
                {
                    int ring = start + row * sides;
                    WoodlandTriangle(batch, ring + i, ring + next, ring + sides + next);
                    WoodlandTriangle(batch, ring + i, ring + sides + next, ring + sides + i);
                }
                WoodlandTriangle(batch, bottom, start + next, start + i);
                WoodlandTriangle(batch, top, last + i, last + next);
            }
        }

        private static void WoodlandVertex(Batch batch, Vector3 p)
        {
            batch.vertices.Add(p);
            if (batch.uv == null) return;
            batch.uv.Add(batch.finish == WoodlandFinish.Bark
                ? new Vector2(p.x * 1.73f + p.z * 1.21f, p.y * .43f)
                : new Vector2((p.x + p.z * .73f) * .82f, (p.y - p.z * .47f) * .87f));
        }

        private static void WoodlandTriangle(Batch batch, int a, int b, int c)
        {
            batch.triangles.Add(a);
            batch.triangles.Add(b);
            batch.triangles.Add(c);
        }

        private static Material WoodlandMaterial(WoodlandFinish finish, Color tint)
        {
            var key = (finish, tint);
            if (WoodlandMaterials.TryGetValue(key, out var existing) && existing != null) return existing;
            int mapIndex = finish == WoodlandFinish.Bark ? 0 : 1;
            if (WoodlandMaps[mapIndex] == null) WoodlandMaps[mapIndex] = CreateWoodlandMap(finish);
            var material = new Material(ProceduralArt.Mat(tint))
            {
                name = "Frontier / woodland " + finish,
                mainTexture = WoodlandMaps[mapIndex],
                enableInstancing = true
            };
            WoodlandMaterials[key] = material;
            return material;
        }

        private static Texture2D CreateWoodlandMap(WoodlandFinish finish)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            const float tau = Mathf.PI * 2;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float tone;
                if (finish == WoodlandFinish.Bark)
                {
                    float weave = Mathf.Sin(v * tau) * .8f + Mathf.Sin(v * tau * 3 + u * tau * 2) * .5f;
                    float ridge = Mathf.Abs(Mathf.Sin(u * tau * 7 + weave));
                    float split = Mathf.Pow(1 - ridge, 4);
                    tone = .80f + ridge * .16f - split * .16f + Mathf.Sin(u * tau * 15 + v * tau) * .035f;
                }
                else
                {
                    float clumps = Mathf.Sin(u * tau * 4 + Mathf.Cos(v * tau * 3)) *
                                   Mathf.Cos(v * tau * 5 + Mathf.Sin(u * tau * 2));
                    float leaf = Mathf.Sin(u * tau * 14 + v * tau * 9) * Mathf.Cos(v * tau * 18 - u * tau * 5);
                    float shadow = Mathf.Pow(Mathf.Max(0, -clumps), 2);
                    tone = .91f + clumps * .10f + leaf * .060f - shadow * .12f;
                }
                pixels[x + y * size] = new Color(tone, tone, tone * .98f, 1);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Woodland " + finish + " pigment",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
