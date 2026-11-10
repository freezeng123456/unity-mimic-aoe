using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class FogVeil140Tests
    {
        const int Cells = 128;
        Texture2D texture;
        object veil;
        MethodInfo upload;

        [SetUp] public void CreateTexture()
        {
            var type = typeof(WorldView).Assembly.GetType("Frontier.FogVeil113", true);
            int resolution = (int)type.GetField("Resolution", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
            veil = Activator.CreateInstance(type, true);
            upload = type.GetMethod("Upload", BindingFlags.Instance | BindingFlags.NonPublic);
            texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        }

        [TearDown] public void DestroyTexture()
        {
            if (texture != null) Object.DestroyImmediate(texture);
        }

        [Test] public void UnknownCellInteriorsEdgesAndCornersStayOpaqueUnderBilinearSampling()
        {
            var cells = Field(0);
            // Isolated cells, a diagonal staircase, all map corners, and an
            // explored neighbour exercise both colour states at the frontier.
            var unknown = new[] {
                new Vector2Int(0, 0), new Vector2Int(0, 127),
                new Vector2Int(127, 0), new Vector2Int(127, 127),
                new Vector2Int(64, 64), new Vector2Int(65, 65),
                new Vector2Int(66, 66), new Vector2Int(48, 83)
            };
            cells[63 + 64 * Cells].a = 170;
            foreach (var cell in unknown) cells[cell.x + cell.y * Cells].a = 255;
            var before = (Color32[])cells.Clone();
            Upload(cells);
            foreach (var cell in unknown)
            for (int z = 0; z <= 12; z++)
            for (int x = 0; x <= 12; x++)
            {
                float px = Mathf.Clamp(cell.x + Mathf.Lerp(-.4999f, .4999f, x / 12f), 0, 127.9999f);
                float pz = Mathf.Clamp(cell.y + Mathf.Lerp(-.4999f, .4999f, z / 12f), 0, 127.9999f);
                Assert.That(Alpha(px, pz), Is.EqualTo(1).Within(.00001f),
                    "Unknown terrain must stay opaque at " + px + ", " + pz);
            }
            CollectionAssert.AreEqual(before, cells, "The display field must not modify its logical visibility input");
        }

        [Test] public void KnownSideHasAContinuousWideTransitionAndClearInterior()
        {
            var cells = Field(0);
            for (int z = 0; z < Cells; z++)
            for (int x = 64; x < Cells; x++) cells[x + z * Cells].a = 255;
            Upload(cells);
            Assert.That(Alpha(64, 64), Is.EqualTo(1).Within(.00001f));
            Assert.That(Alpha(63.5f, 64), Is.EqualTo(1).Within(.00001f));
            Assert.That(Alpha(62.75f, 64), Is.InRange(.5f, .98f));
            Assert.That(Alpha(61.5f, 64), Is.InRange(.05f, .5f), "The soft edge must extend beyond one logical cell");
            Assert.That(Alpha(60, 64), Is.EqualTo(0).Within(.00001f), "Distant visible ground stays clear");
            float previous = Alpha(60, 64);
            for (int sample = 1; sample <= 400; sample++)
            {
                float alpha = Alpha(60 + sample * .01f, 64);
                Assert.GreaterOrEqual(alpha + .00001f, previous, "A straight frontier must not introduce bright seams");
                Assert.Less(alpha - previous, .025f, "A fine sample must not jump to an opaque texel classification");
                previous = alpha;
            }
        }

        [Test] public void UniformVisibilityStatesAndSuccessiveUploadsRetainTheirBaseOpacity()
        {
            foreach (byte opacity in new byte[] { 255, 0, 170, 0 })
            {
                Upload(Field(opacity));
                foreach (float z in new[] { 0, .49f, 31.25f, 64, 127.99f })
                foreach (float x in new[] { 0, .49f, 31.25f, 64, 127.99f })
                    Assert.That(Alpha(x, z), Is.EqualTo(opacity / 255f).Within(.00001f));
            }
        }

        void Upload(Color32[] cells) => upload.Invoke(veil, new object[] { texture, cells });
        float Alpha(float x, float z) => texture.GetPixelBilinear(x / Cells, z / Cells).a;
        static Color32[] Field(byte opacity)
        {
            var cells = new Color32[Cells * Cells];
            for (int i = 0; i < cells.Length; i++) cells[i] = new Color32(12, 21, 25, opacity);
            return cells;
        }
    }
}
