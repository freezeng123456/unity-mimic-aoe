using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static class CharacterComplexion179
    {
        const string Art = "Assets/Frontier/Art/People179";
        const string Generated = "Assets/LocalArt/SkinnedTroops/Faces179";
        [Serializable] sealed class Surface
        {
            public Vector3[] vertices, normals;
            public Vector2[] uv;
            public int[] triangles;
        }
        [Serializable] sealed class HeadData
        {
            public Surface skin, eyes;
            public Vector3 sourceMin, sourceMax, eyeCenter;
            public float eyeSpan;
        }
        static readonly Dictionary<string, HeadData> shapes = new Dictionary<string, HeadData>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Dictionary<string, string> civilizations;

        public static void BeginPrepare()
        {
            shapes.Clear();
            meshes.Clear();
            materials.Clear();
            civilizations = Catalog.Load().entities.ToDictionary(entity => entity.id, entity => entity.civilization);
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
        }

        static string Profile(string id, string civilization)
        {
            if (string.IsNullOrEmpty(civilization)) civilizations.TryGetValue(id, out civilization);
            if (id.StartsWith("deck_", StringComparison.Ordinal)) civilization = id.Substring(5);
            if (id.StartsWith("worker-", StringComparison.Ordinal)) civilization = id.Substring(7);
            if (civilization is "hausa" or "ethiopia") return "african";
            if (civilization is "japanese" or "chinese" or "indian" or "lakota") return "asian";
            if (id == "native_scout") return "asian";
            return "caucasian";
        }

        static Vector3[] PosedPoints(SkinnedMeshRenderer renderer, Transform root)
        {
            var posed = new Mesh();
            try
            {
                renderer.BakeMesh(posed);
                return posed.vertices.Select(point => root.InverseTransformPoint(renderer.transform.TransformPoint(point))).ToArray();
            }
            finally { UnityEngine.Object.DestroyImmediate(posed); }
        }

        static Vector3[] IntegratedEyeLandmarks(SkinnedMeshRenderer face, Vector3[] points, Bounds bounds)
        {
            // Some authored heads include the eye globes in their head mesh and atlas.
            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string path = AssetDatabase.GetAssetPath(face.sharedMaterial.GetTexture("_BaseMap"));
                if (!pixels.LoadImage(File.ReadAllBytes(path))) return Array.Empty<Vector3>();
                var uv = face.sharedMesh.uv;
                var eyes = new List<Vector3>();
                for (int index = 0; index < points.Length; index++)
                {
                    var point = points[index];
                    if (point.y < bounds.center.y || point.z < bounds.center.z ||
                        Mathf.Abs(point.x - bounds.center.x) < .008f || Mathf.Abs(point.x - bounds.center.x) > bounds.size.x * .35f) continue;
                    var color = pixels.GetPixelBilinear(uv[index].x, uv[index].y);
                    if (Mathf.Min(color.r, color.g, color.b) > .78f) eyes.Add(point);
                }
                return eyes.ToArray();
            }
            finally { UnityEngine.Object.DestroyImmediate(pixels); }
        }

        static Material SkinMaterial(string profile)
        {
            if (materials.TryGetValue(profile, out var prepared)) return prepared;
            string path = Generated + "/" + profile + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            string texturePath = Art + "/" + profile + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.sRGBTexture = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", profile == "eyes" ? .35f : .23f);
            material.DisableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
            materials.Add(profile, material);
            return material;
        }

        public static void Apply(Transform root, string id, string civilization)
        {
            if (!File.Exists(Art + "/caucasian.json")) return;
            string profile = Profile(id, civilization);
            if (!shapes.TryGetValue(profile, out var data))
            {
                data = JsonUtility.FromJson<HeadData>(File.ReadAllText(Art + "/" + profile + ".json"));
                shapes.Add(profile, data);
            }
            var face = root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(renderer => renderer.name.StartsWith("Head_", StringComparison.Ordinal));
            var original = face.sharedMesh;
            bool fitted = AssetDatabase.GetAssetPath(original).StartsWith(Generated + "/", StringComparison.Ordinal);
            if (fitted && face.sharedMaterial.GetTexture("_BaseMap") == AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/" + profile + ".png")) return;
            var rootPoints = PosedPoints(face, root);
            var bounds = new Bounds(rootPoints[0], Vector3.zero);
            foreach (var point in rootPoints) bounds.Encapsulate(point);
            var bones = face.bones;
            int head = Array.FindIndex(bones, bone => bone.name == "head");
            int neck = Array.FindIndex(bones, bone => bone.name == "neck_01");
            if (head < 0 || neck < 0) throw new InvalidOperationException("The head requires head and neck_01 bones");
            var bindposes = bones.Select(bone => bone.worldToLocalMatrix * face.transform.localToWorldMatrix).ToArray();
            var oldEyes = root.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Where(renderer => renderer.name.StartsWith("Eyeball", StringComparison.Ordinal)).ToArray();
            var eyePoints = oldEyes.SelectMany(renderer => PosedPoints(renderer, root)).ToArray();
            if (eyePoints.Length == 0 && fitted)
                eyePoints = original.GetIndices(1).Distinct().Select(index => rootPoints[index]).ToArray();
            if (eyePoints.Length == 0) eyePoints = IntegratedEyeLandmarks(face, rootPoints, bounds);
            if (eyePoints.Length == 0) throw new InvalidOperationException(id + " has no eye landmarks");
            Vector3 Average(Vector3[] points)
            {
                if (points.Length == 0) throw new InvalidOperationException(id + " has an incomplete eye landmark set");
                return points.Aggregate(Vector3.zero, (sum, point) => sum + point) / points.Length;
            }
            var left = Average(eyePoints.Where(point => point.x < bounds.center.x).ToArray());
            var right = Average(eyePoints.Where(point => point.x > bounds.center.x).ToArray());
            Vector3 eyeCenter = (left + right) * .5f;
            float scale = Vector3.Distance(left, right) / data.eyeSpan;
            if (!(scale > 0) || float.IsInfinity(scale)) throw new InvalidOperationException(id + " has invalid head scale");
            string signature = bounds.ToString("F5") + eyeCenter.ToString("F5") + scale.ToString("F5") + string.Join("", bindposes.Select(matrix => matrix.ToString("F5")));
            string key = profile + "-" + Hash128.Compute(signature);
            if (!meshes.TryGetValue(key, out var mesh))
            {
                string path = Generated + "/" + key + ".asset";
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    mesh = new Mesh { name = "MakeHuman CC0 head 179 " + profile };
                    AssetDatabase.CreateAsset(mesh, path);
                }
                var points = new List<Vector3>();
                var normals = new List<Vector3>();
                var uv = new List<Vector2>();
                var weights = new List<BoneWeight>();
                Vector3 extent = data.sourceMax - data.sourceMin;
                void Add(Surface surface, bool eye)
                {
                    for (int index = 0; index < surface.vertices.Length; index++)
                    {
                        Vector3 source = surface.vertices[index];
                        Vector3 mapped = eyeCenter + (source - data.eyeCenter) * scale;
                        float neckBlend = Mathf.Clamp01((source.y - data.sourceMin.y) / .4f);
                        if (!eye && neckBlend < 1)
                        {
                            float top = eyeCenter.y + (data.sourceMin.y + .4f - data.eyeCenter.y) * scale;
                            mapped.y = Mathf.Lerp(bounds.min.y, top, neckBlend);
                        }
                        points.Add(face.transform.InverseTransformPoint(root.TransformPoint(mapped)));
                        Vector3 normal = surface.normals[index];
                        normals.Add(face.transform.InverseTransformDirection(root.TransformDirection(normal)));
                        uv.Add(surface.uv[index]);
                        float headWeight = eye ? 1 : Mathf.Clamp01((source.y - data.sourceMin.y) / (extent.y * .22f));
                        weights.Add(new BoneWeight { boneIndex0 = head, weight0 = headWeight, boneIndex1 = neck, weight1 = 1 - headWeight });
                    }
                }
                Add(data.skin, false);
                int eyeStart = points.Count;
                Add(data.eyes, true);
                mesh.Clear();
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.boneWeights = weights.ToArray();
                mesh.bindposes = bindposes;
                mesh.subMeshCount = 2;
                mesh.SetTriangles(data.skin.triangles, 0);
                mesh.SetTriangles(data.eyes.triangles.Select(index => index + eyeStart).ToArray(), 1);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                meshes.Add(key, mesh);
                Debug.Log("FRONTIER_FACE179_FIT " + profile + " eyeSpan=" + Vector3.Distance(left,right) + " scale=" + scale + " center=" + eyeCenter);
            }
            face.sharedMesh = mesh;
            face.sharedMaterials = new[] { SkinMaterial(profile), SkinMaterial("eyes") };
            // The fitted geometry stays inside the source's imported culling bounds.
            foreach (var eyeRenderer in oldEyes) UnityEngine.Object.DestroyImmediate(eyeRenderer.gameObject);
            var headBone = bones[head];
            foreach (var hat in headBone.GetComponentsInChildren<MeshFilter>())
            {
                if (hat.sharedMesh == null || !hat.sharedMesh.name.EndsWith("headwear", StringComparison.Ordinal)) continue;
                var front = hat.sharedMesh.vertices.Select(point => root.InverseTransformPoint(hat.transform.TransformPoint(point)))
                    .Where(point => Mathf.Abs(point.x - eyeCenter.x) < data.eyeSpan * scale * .8f && point.z > eyeCenter.z).ToArray();
                if (front.Length == 0) continue;
                float lift = Mathf.Max(0, eyeCenter.y + .015f - front.Min(point => point.y));
                if (lift < .12f) hat.transform.position += root.TransformVector(Vector3.up * lift);
            }

        }

        [Serializable] sealed class FaceInfo
        {
            public string unit, civilization, mesh, texture, normal;
            public Color tint, sampledFaceColor;
            public int vertices, frontSamples;
        }
        [Serializable] sealed class Report { public FaceInfo[] faces; }

        public static void Inspect()
        {
            var catalog = Resources.Load<SkinnedTroopBodies>("UnitVisuals/SkinnedTroopBodies");
            var faces = new List<FaceInfo>();
            var wanted = new[] { "halberdier", "hussar", "cuirassier", "sepoy", "maigadi", "yabusame", "villager" };
            foreach (var entry in catalog.entries.Where(entry => wanted.Contains(entry.unit)))
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab);
                try
                {
                    var face = instance.GetComponentsInChildren<SkinnedMeshRenderer>().Single(renderer => renderer.name.StartsWith("Head_", StringComparison.Ordinal));
                    var material = face.sharedMaterial;
                    var texture = material.GetTexture("_BaseMap");
                    string path = AssetDatabase.GetAssetPath(texture);
                    var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    pixels.LoadImage(File.ReadAllBytes(path));
                    try
                    {
                        var mesh = face.sharedMesh;
                        var positions = mesh.vertices;
                        var uv = mesh.uv;
                        var front = new List<Color>();
                        var head = face.bones.Single(bone => bone.name == "head");
                        float center = instance.transform.InverseTransformPoint(head.position).y;
                        for (int index = 0; index < positions.Length; index++)
                        {
                            var point = instance.transform.InverseTransformPoint(face.transform.TransformPoint(positions[index]));
                            if (point.z > .07f && point.y > center - .18f && point.y < center + .1f)
                                front.Add(pixels.GetPixelBilinear(uv[index].x, uv[index].y));
                        }
                        faces.Add(new FaceInfo { unit = entry.unit, civilization = entry.civilization,
                            mesh = AssetDatabase.GetAssetPath(mesh), texture = path,
                            normal = AssetDatabase.GetAssetPath(material.GetTexture("_BumpMap")),
                            tint = material.GetColor("_BaseColor"), vertices = mesh.vertexCount,
                            frontSamples = front.Count, sampledFaceColor = front.Count == 0 ? Color.clear :
                                new Color(front.Average(color => color.r), front.Average(color => color.g), front.Average(color => color.b)) });
                    }
                    finally { UnityEngine.Object.DestroyImmediate(pixels); }
                }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
            string output = Environment.GetEnvironmentVariable("FRONTIER_FACE179_REPORT");
            File.WriteAllText(output, JsonUtility.ToJson(new Report { faces = faces.ToArray() }, true));
            Debug.Log("FRONTIER_FACE179_INSPECTED " + faces.Count);
        }

        public static void PrepareAuthoredCatalog(SkinnedUnitCatalog sources)
        {
            string folder = Generated + "/Authored";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var entries = new List<SkinnedUnitCatalog.Entry>();
            for (int index = 0; index < sources.entries.Length; index++)
            {
                var source = sources.entries[index];
                if (source?.asset?.prefab == null) continue;
                string key = source.unitId + "-" + source.civilization + "-" + source.minAge + "-" + index;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source.asset.prefab);
                try
                {
                    PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    Apply(instance.transform, source.unitId, source.civilization);
                    Legwear181.Apply(instance.transform,source.unitId,source.civilization);
                    SkinnedTroopBodyImport.FinishImportedCloth(instance.transform,key);
                    string path = folder + "/" + key;
                    var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path + ".prefab");
                    var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(path + ".asset");
                    if (asset == null)
                    {
                        asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
                        AssetDatabase.CreateAsset(asset, path + ".asset");
                    }
                    EditorUtility.CopySerialized(source.asset, asset);
                    asset.name = "face179-" + key;
                    asset.prefab = prefab;
                    if (!asset.IsUsable(out string reason)) throw new InvalidOperationException(key + ": " + reason);
                    EditorUtility.SetDirty(asset);
                    entries.Add(new SkinnedUnitCatalog.Entry { unitId = source.unitId, civilization = source.civilization,
                        minAge = source.minAge, maxAge = source.maxAge, asset = asset, replaces = source.asset });
                }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
            string catalogPath = "Assets/LocalArt/SkinnedTroops/Resources/UnitVisuals/SkinnedFaces179.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SkinnedUnitCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
            catalog.entries = entries.ToArray();
            catalog.Rebuild();
            EditorUtility.SetDirty(catalog);
            Debug.Log("FRONTIER_FACE179_AUTHORED " + entries.Count);
        }
    }
}
