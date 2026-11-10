using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class AuthoredTrees142Tests
    {
        const string Catalog = "Environment142/";

        [Test]
        public void ImportedTreeHasRealCoverageSurfaceDataAndBoundSourceTextures()
        {
            var meshes = Resources.LoadAll<Mesh>(Catalog + "TreeSmall02_142");
            Assert.AreEqual(3, meshes.Length);
            Assert.That(meshes.Sum(m => (long)m.GetIndexCount(0) / 3), Is.InRange(11000, 12000));
            Assert.LessOrEqual(meshes.Sum(m => m.vertexCount), 30000);
            foreach (var mesh in meshes)
            {
                Assert.IsTrue(mesh.isReadable);
                Assert.AreEqual(mesh.vertexCount, mesh.normals.Length);
                Assert.AreEqual(mesh.vertexCount, mesh.tangents.Length);
                Assert.AreEqual(mesh.vertexCount, mesh.uv.Length);
                Assert.Greater(mesh.uv.Max(v => v.x) - mesh.uv.Min(v => v.x), .1f, mesh.name + " needs nondegenerate UVs");
                Assert.Greater(mesh.uv.Max(v => v.y) - mesh.uv.Min(v => v.y), .1f, mesh.name + " needs nondegenerate UVs");
            }
            foreach (string surface in new[] { "Leaves", "Branches", "Trunk" })
            {
                string prefix = surface == "Leaves" ? "Leaf" : surface == "Branches" ? "Branch" : "Trunk";
                var material = Resources.Load<Material>(Catalog + surface);
                Assert.IsNotNull(material, surface);
                Assert.AreEqual("Frontier/Foliage142", material.shader.name);
                foreach (string role in new[] { "Albedo", "Normal" })
                {
                    var texture = Resources.Load<Texture2D>(Catalog + prefix + role);
                    Assert.IsNotNull(texture, prefix + role + " must import as Texture2D");
                    Assert.AreEqual(prefix == "Leaf" ? 2048 : 1024, texture.width);
                    Assert.AreEqual(1024, texture.height);
                    Assert.AreSame(texture, material.GetTexture(role == "Albedo" ? "_BaseMap" : "_BumpMap"));
                }
                if (prefix != "Leaf")
                {
                    var roughness = Resources.Load<Texture2D>(Catalog + prefix + "Roughness");
                    Assert.IsNotNull(roughness);
                    Assert.AreSame(roughness, material.GetTexture("_RoughnessMap"));
                }
            }
            var leaves = Resources.Load<Material>(Catalog + "Leaves");
            var coverage = Resources.Load<Texture2D>(Catalog + "LeafAlbedo");
            Assert.IsTrue(coverage.isReadable, "One shared atlas retains CPU coverage for regression checks");
            var pixels = coverage.GetPixels32();
            Assert.Greater(pixels.Count(p => p.a < 80), pixels.Length / 10, "Transparent card background must survive import");
            Assert.Greater(pixels.Count(p => p.a > 180), pixels.Length / 100, "Actual foliage must survive import");
            Assert.That(leaves.GetFloat("_Cutoff"), Is.InRange(.3f, .4f));
            Assert.AreEqual(0, leaves.GetFloat("_Cull"), "Leaf backs must render");
            Assert.Greater(leaves.GetFloat("_Translucency"), 0);
            // EditMode has no active URP camera. Inspect imported shader data,
            // instead of Material.FindPass on the inactive runtime subshader.
            Assert.IsFalse(ShaderUtil.ShaderHasError(leaves.shader));
            var subshader = ShaderUtil.GetShaderData(leaves.shader).GetSubshader(0);
            var passes = Enumerable.Range(0, subshader.PassCount).Select(i => subshader.GetPass(i).Name).ToArray();
            foreach (string pass in new[] { "ForwardLit", "ShadowCaster", "DepthOnly", "DepthNormals" })
                CollectionAssert.Contains(passes, pass, pass + " must handle the same coverage texture");
        }

        [Test]
        public void InstancesShareImportedAssetsAndReleasingThemLeavesTheCatalogAlive()
        {
            var first = new GameObject("Tree first");
            var second = new GameObject("Tree second");
            var sources = Resources.LoadAll<Mesh>(Catalog + "TreeSmall02_142");
            var materials = new[] { "Leaves", "Branches", "Trunk" }.Select(n => Resources.Load<Material>(Catalog + n)).ToArray();
            try
            {
                Assert.IsTrue(DetailedEnvironment.TryBuild(first.transform, Tree(42)));
                Assert.IsTrue(DetailedEnvironment.TryBuild(second.transform, Tree(45)));
                foreach (var root in new[] { first, second })
                {
                    var filters = root.GetComponentsInChildren<MeshFilter>(true);
                    Assert.AreEqual(3, filters.Length);
                    Assert.IsEmpty(root.GetComponentsInChildren<ProceduralMeshLifetime>(true), "Imported meshes are never runtime-owned");
                    Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
                    foreach (var filter in filters)
                    {
                        CollectionAssert.Contains(sources, filter.sharedMesh);
                        CollectionAssert.Contains(materials, filter.GetComponent<MeshRenderer>().sharedMaterial);
                    }
                }
                var a = first.transform.Find("Authored broadleaf 142");
                var b = second.transform.Find("Authored broadleaf 142");
                Assert.IsNotNull(a); Assert.IsNotNull(b);
                Assert.AreNotEqual(a.localRotation, b.localRotation, "Repeated shared geometry still has deterministic instance variation");
                Assert.AreEqual(a.localScale.x, a.localScale.y, "Keep the source's natural proportions");
                Assert.AreEqual(a.localScale.y, a.localScale.z);
                first.SetActive(false);
                Object.DestroyImmediate(first);
                foreach (var mesh in sources) Assert.IsTrue(mesh != null && mesh.vertexCount > 0);
                foreach (var material in materials) Assert.IsTrue(material != null && material.GetTexture("_BaseMap") != null);
                Assert.AreEqual(3, second.GetComponentsInChildren<MeshFilter>().Length);
            }
            finally { if (first != null) Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }

        [TestCase(0, "frontier", true)] [TestCase(1, "frontier", true)]
        [TestCase(2, "frontier", false)] [TestCase(5, "frontier", false)]
        [TestCase(0, MapTopology.Sahel, false)] [TestCase(1, MapTopology.Sahel, false)] [TestCase(2, MapTopology.Sahel, false)]
        public void OrdinaryPineAndSahelBranchesPreserveResourceStateAndSelectionMarkers(int id, string map, bool authored)
        {
            var entity = Tree(id);
            string before = JsonUtility.ToJson(entity);
            string definition = JsonUtility.ToJson(entity.def);
            var random = Random.state;
            var root = new GameObject("Tree branch compatibility");
            try
            {
                Assert.IsTrue(DetailedEnvironment.TryBuild(root.transform, entity, map));
                Assert.AreEqual(authored, root.transform.Find("Authored broadleaf 142") != null);
                Assert.IsNotNull(root.transform.Find("Trunk"));
                Assert.IsNotNull(root.transform.Find("Crown"));
                Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
                if (map == MapTopology.Sahel) Assert.IsNotNull(root.transform.Find("Acacia sweeping trunk and boughs"));
                else if (!authored) Assert.IsNotNull(root.transform.Find("Layered evergreen silhouette"));
                else
                {
                    var renderers = root.GetComponentsInChildren<MeshRenderer>();
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                    Assert.IsTrue(bounds.Contains(new Vector3(0, 4.1f, 0)), "Crown picking reference stays inside the visible canopy bounds");
                    Assert.That(bounds.min.y, Is.EqualTo(0).Within(.01f));
                    Assert.That(bounds.max.y, Is.InRange(4.84f, 5.36f));
                }
                Assert.AreEqual(before, JsonUtility.ToJson(entity));
                Assert.AreEqual(definition, JsonUtility.ToJson(entity.def));
                Assert.AreEqual(random, Random.state);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static EntityState Tree(int id) => new EntityState
        {
            id = id, owner = -1, def = CatalogTree(), position = new Vector2(11, 23), remaining = 813, hp = 7
        };
        static EntityDef CatalogTree() => Frontier.Catalog.Load().Entity("tree");
    }
}
