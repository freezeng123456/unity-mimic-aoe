using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Tests
{
    public sealed class AuthoredConifers144Tests
    {
        const string Root = "Environment144/";
        readonly List<GameObject> instances = new List<GameObject>();
        [TearDown] public void CleanUp()
        {
            foreach (var instance in instances) if (instance != null) Object.DestroyImmediate(instance);
            instances.Clear();
        }

        [Test] public void AuthorLodRetainsRealUvNormalsAndItsSeparateNeedleCoverage()
        {
            var source = Resources.Load<GameObject>(Root + "FirSapling144"); Assert.IsNotNull(source);
            var filters = source.GetComponentsInChildren<MeshFilter>(true); Assert.AreEqual(2, filters.Length);
            Assert.AreEqual(11074, filters.Sum(f => f.sharedMesh.triangles.Length / 3), "Keep the author's C_LOD1 geometry");
            Assert.LessOrEqual(filters.Sum(f => f.sharedMesh.vertexCount), 23000);
            foreach (string surface in new[] { "Needles", "Wood" })
            {
                var mesh = filters.Single(f => f.name.Contains(surface)).sharedMesh;
                Assert.IsTrue(mesh.isReadable); Assert.AreEqual(1, mesh.subMeshCount);
                Assert.AreEqual(surface == "Needles" ? 5484 : 5590, mesh.triangles.Length / 3);
                Assert.AreEqual(mesh.vertexCount, mesh.uv.Length);
                Assert.AreEqual(mesh.vertexCount, mesh.normals.Length); Assert.AreEqual(mesh.vertexCount, mesh.tangents.Length);
                Assert.IsTrue(mesh.uv.All(uv => Finite(uv.x) && Finite(uv.y)));
                Assert.Greater(mesh.uv.Max(uv => uv.x) - mesh.uv.Min(uv => uv.x), .1f);
                Assert.Greater(mesh.uv.Max(uv => uv.y) - mesh.uv.Min(uv => uv.y), .1f, "The author's corner UV attribute must survive as UV0");
                foreach (var normal in mesh.normals) Assert.That(normal.sqrMagnitude, Is.InRange(.9f, 1.1f), mesh.name + " needs finite unit normals");
                foreach (var tangent in mesh.tangents)
                {
                    Assert.That(new Vector3(tangent.x, tangent.y, tangent.z).sqrMagnitude, Is.InRange(.9f, 1.1f));
                    Assert.That(Mathf.Abs(tangent.w), Is.EqualTo(1).Within(.001f));
                }
                var material = Resources.Load<Material>(Root + surface); Assert.IsNotNull(material);
                Assert.AreEqual("Frontier/Conifer144", material.shader.name);
                string prefix = surface == "Needles" ? "Needle" : "Wood";
                foreach (var map in new[] { ("Albedo", "_BaseMap"), ("Normal", "_BumpMap"), ("Roughness", "_RoughnessMap") })
                {
                    var texture = Texture(prefix + map.Item1);
                    Assert.AreSame(texture, material.GetTexture(map.Item2));
                }
            }
            var needles = Resources.Load<Material>(Root + "Needles"); var wood = Resources.Load<Material>(Root + "Wood");
            var coverage = Texture("NeedleCoverage"); Assert.IsTrue(coverage.isReadable);
            Assert.AreSame(coverage, needles.GetTexture("_CoverageMap")); Assert.AreEqual(1, needles.GetFloat("_UseCoverageMap"));
            var pixels = coverage.GetPixels32();
            Assert.Greater(pixels.Count(p => p.r < 80), pixels.Length / 10, "The separate source coverage needs transparent background");
            Assert.Greater(pixels.Count(p => p.r > 180), pixels.Length / 100, "The separate source coverage needs visible needles");
            Assert.That(needles.GetFloat("_Cutoff"), Is.InRange(.3f, .4f)); Assert.AreEqual(0, needles.GetFloat("_Cull"));
            Assert.Greater(needles.GetFloat("_Translucency"), 0);
            Assert.AreEqual(0, wood.GetFloat("_UseCoverageMap")); Assert.AreEqual(0, wood.GetFloat("_Cutoff")); Assert.AreEqual(2, wood.GetFloat("_Cull"));
            Assert.IsFalse(ShaderUtil.ShaderHasError(needles.shader));
            var subshader = ShaderUtil.GetShaderData(needles.shader).GetSubshader(0);
            var passes = Enumerable.Range(0, subshader.PassCount).Select(i => subshader.GetPass(i).Name).ToArray();
            foreach (string pass in new[] { "ForwardLit", "ShadowCaster", "DepthOnly", "DepthNormals" }) CollectionAssert.Contains(passes, pass);
        }

        [Test] public void InstanceDestructionKeepsSharedSourceAssetsAndDeterministicNaturalProportions()
        {
            var meshes = Resources.LoadAll<Mesh>(Root + "FirSapling144");
            var materials = new[] { "Needles", "Wood" }.Select(n => Resources.Load<Material>(Root + n)).ToArray();
            var first = Build(Tree(17)); var second = Build(Tree(20)); var firstVertices = Vertices(first.transform);
            foreach (var instance in new[] { first, second })
            {
                Assert.IsEmpty(instance.GetComponentsInChildren<ProceduralMeshLifetime>(true));
                Assert.IsEmpty(instance.GetComponentsInChildren<Collider>(true));
                var filters = instance.GetComponentsInChildren<MeshFilter>(true); Assert.AreEqual(2, filters.Length);
                foreach (var filter in filters)
                {
                    CollectionAssert.Contains(meshes, filter.sharedMesh);
                    CollectionAssert.Contains(materials, filter.GetComponent<MeshRenderer>().sharedMaterial);
                }
                var conifer = instance.transform.Find("Authored conifer 144"); Assert.IsNotNull(conifer);
                Assert.AreEqual(conifer.localScale.x, conifer.localScale.y); Assert.AreEqual(conifer.localScale.y, conifer.localScale.z);
                var vertices = Vertices(instance.transform);
                Assert.That(vertices.Min(v => v.y), Is.EqualTo(0).Within(.01f));
                Assert.That(vertices.Max(v => v.y), Is.InRange(4.84f, 5.36f));
                Assert.LessOrEqual(vertices.Max(v => new Vector2(v.x, v.z).magnitude), 2.23f);
            }
            Assert.IsFalse(firstVertices.SequenceEqual(Vertices(second.transform)), "Repeated source geometry keeps deterministic instance variation");
            first.SetActive(false); Object.DestroyImmediate(first);
            foreach (var mesh in meshes) Assert.IsTrue(mesh != null && mesh.vertexCount > 0);
            foreach (var material in materials) Assert.IsTrue(material != null && material.GetTexture("_BaseMap") != null);
            Assert.AreEqual(2, second.GetComponentsInChildren<MeshFilter>().Length);
            CollectionAssert.AreEqual(firstVertices, Vertices(Build(Tree(17)).transform), "Destroying an instance must not invalidate the shared source cache");
        }

        [Test] public void RenderingPreservesTheEntityGatherPointSelectionMarkersAndBothRandomStates()
        {
            var world = new World(Catalog.Load(), 42, "coast", "ottoman");
            var tree = world.Entities.First(e => e.def.id == "tree" && (uint)e.id % 3 == 2);
            var worker = world.Entities.First(e => e.owner == 0 && e.Worker);
            var point = world.WorkPoint(tree, worker); string entity = JsonUtility.ToJson(tree), definition = JsonUtility.ToJson(tree.def);
            string simulation = JsonUtility.ToJson(world.CaptureState()); var random = Random.state;
            var model = Build(tree);
            Assert.IsNotNull(model.transform.Find("Authored conifer 144"));
            Assert.AreEqual(new Vector3(0, 1.6f, 0), model.transform.Find("Trunk").localPosition);
            Assert.AreEqual(new Vector3(0, 4.1f, 0), model.transform.Find("Crown").localPosition);
            Assert.IsNotNull(model.transform.Find("Layered evergreen silhouette"));
            Assert.AreEqual(point, world.WorkPoint(tree, worker));
            Assert.AreEqual(entity, JsonUtility.ToJson(tree)); Assert.AreEqual(definition, JsonUtility.ToJson(tree.def));
            Assert.AreEqual(simulation, JsonUtility.ToJson(world.CaptureState())); Assert.AreEqual(random, Random.state);
        }

        [Test] public void TheConiferBranchLeavesBroadleafAndSahelFormsWithTheirExistingBuilders()
        {
            foreach (int id in new[] { 0, 1 })
            {
                var model = Build(Tree(id)); Assert.IsNull(model.transform.Find("Authored conifer 144"));
                Assert.IsNotNull(model.transform.Find("Authored broadleaf 142"));
            }
            var sahel = Build(Tree(17), MapTopology.Sahel);
            Assert.IsNull(sahel.transform.Find("Authored conifer 144")); Assert.IsNotNull(sahel.transform.Find("Acacia sweeping trunk and boughs"));
        }

        GameObject Build(EntityState entity, string map = MapTopology.Frontier)
        {
            var root = new GameObject("Conifer resource test"); instances.Add(root);
            Assert.IsTrue(DetailedEnvironment.TryBuild(root.transform, entity, map)); return root;
        }
        static EntityState Tree(int id) => new EntityState { id = id, owner = -1, def = Catalog.Load().Entity("tree"), hp = 7, remaining = 813, position = new Vector2(11, 23) };
        static Texture2D Texture(string name)
        {
            var texture = Resources.Load<Texture2D>(Root + name); Assert.IsNotNull(texture, name + " must import as Texture2D");
            Assert.AreEqual(1024, texture.width); Assert.AreEqual(1024, texture.height); return texture;
        }
        static Vector3[] Vertices(Transform root) => root.GetComponentsInChildren<MeshFilter>(true)
            .SelectMany(f => f.sharedMesh.vertices.Select(v => root.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
