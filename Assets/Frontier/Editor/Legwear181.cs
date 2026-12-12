using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static class Legwear181
    {
        const string Generated = "Assets/LocalArt/SkinnedTroops/Legwear181";
        enum Cut { Breeches, Trousers, Riding, Loose, Leggings }
        static SkinnedUnitAsset british, french;
        static RuleCatalog rules;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        public static void BeginPrepare(SkinnedUnitCatalog sources)
        {
            british = sources.Resolve("musketeer", "coast", 2);
            french = sources.Resolve("musketeer", "france", 4);
            rules = Catalog.Load();
            meshes.Clear();
            materials.Clear();
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
        }

        static Cut SelectCut(string id, string civilization)
        {
            if (civilization == "lakota" || id is "native_scout" or "guardian") return Cut.Leggings;
            var definition = rules.Entity(id);
            if (definition != null && (definition.tags & Tags.Cavalry) != 0) return Cut.Riding;
            if (civilization is "ottoman" or "indian" or "hausa" or "ethiopia" or "japanese" or "chinese") return Cut.Loose;
            if (id.StartsWith("worker-", StringComparison.Ordinal) || id.StartsWith("deck_", StringComparison.Ordinal) ||
                id is "villager" or "indian_villager" or "yoruk" or "coureur" or "explorer" or "envoy" or
                "priest" or "imam" or "abun" or "missionary" or "field_engineer") return Cut.Trousers;
            return Cut.Breeches;
        }

        static Color ClothColor(Cut cut, string civilization)
        {
            if (cut == Cut.Leggings) return new Color(.27f, .19f, .115f);
            if (cut == Cut.Riding) return new Color(.19f, .23f, .27f);
            if (civilization == "russia") return new Color(.18f, .23f, .28f);
            if (civilization is "chinese" or "japanese" or "ottoman") return new Color(.15f, .20f, .26f);
            if (cut == Cut.Trousers) return new Color(.34f, .31f, .25f);
            return new Color(.68f, .64f, .53f);
        }

        internal static bool CanFit => british?.prefab != null && french?.prefab != null;

        public static bool Apply(Transform root, string id, string civilization, bool separateTunic = false)
        {
            if (!CanFit || root.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Any(renderer => renderer.name == "Legwear181")) return false;
            // Keep the original authored uniforms. This replaces the shared
            // generated clothing atlas used by villagers and troop variants.
            var clothing = root.GetComponentsInChildren<SkinnedMeshRenderer>()
                .SingleOrDefault(renderer => renderer.name.EndsWith("_Clothing", StringComparison.Ordinal));
            if (clothing == null) return false;
            if (string.IsNullOrEmpty(civilization)) civilization = rules.Entity(id)?.civilization;
            if (id.StartsWith("worker-", StringComparison.Ordinal)) civilization = id.Substring(7);
            if (id.StartsWith("deck_", StringComparison.Ordinal)) civilization = id.Substring(5);
            Cut cut = SelectCut(id, civilization);
            // Tailored coats are already a complete upper garment. Only the
            // imported, one-piece worker outfits still contain the old legs.
            if (!separateTunic) clothing.sharedMesh = RemoveOldLegs(root, clothing);

            // Retain the imported renderer's mesh frame, root bone and culling
            // configuration, as used by the existing clothing and head fitting.
            var legObject = UnityEngine.Object.Instantiate(clothing.gameObject, clothing.transform.parent, false);
            legObject.name = "Legwear181";
            var renderer = legObject.GetComponent<SkinnedMeshRenderer>();
            var bindposes = renderer.bones.Select(bone => bone.worldToLocalMatrix * renderer.transform.localToWorldMatrix).ToArray();
            string signature = cut + string.Join("", renderer.bones.Select(bone => bone.name)) +
                string.Join("", bindposes.Select(matrix => matrix.ToString("F5")));
            string meshKey = cut + "-" + Hash128.Compute(signature);
            var trousersSource = cut == Cut.Breeches ? french : british;
            var shoesSource = cut is Cut.Breeches or Cut.Riding ? french : british;
            var trousers = FindPart(trousersSource, "Trousers");
            var shoes = FindPart(shoesSource, "Shoes");
            if (!meshes.TryGetValue(meshKey, out var mesh))
            {
                mesh = FitParts(renderer, trousersSource.prefab.transform, trousers,
                    shoesSource.prefab.transform, shoes, cut, bindposes);
                mesh = SaveMesh(mesh, meshKey);
                meshes.Add(meshKey, mesh);
            }
            renderer.sharedMesh = mesh;
            var cloth = ClothColor(cut, civilization);
            var leather = cut == Cut.Leggings ? new Color(.15f, .085f, .035f) : new Color(.045f, .038f, .029f);
            var binding = new List<Material>();
            foreach (var material in trousers.sharedMaterials) binding.Add(DyedMaterial(material, cloth, false));
            foreach (var material in shoes.sharedMaterials)
                binding.Add(DyedMaterial(material, cut == Cut.Breeches ? new Color(.41f, .38f, .31f) : leather, true));
            renderer.sharedMaterials = binding.ToArray();
            // Culling is evaluated in the imported root bone's frame, whereas
            // these mesh vertices use the clothing object's scaled mesh frame.
            var frame = renderer.rootBone != null ? renderer.rootBone : renderer.transform;
            var vertices = mesh.vertices;
            var bounds = new Bounds(frame.InverseTransformPoint(renderer.transform.TransformPoint(vertices[0])), Vector3.zero);
            foreach (var vertex in vertices)
                bounds.Encapsulate(frame.InverseTransformPoint(renderer.transform.TransformPoint(vertex)));
            bounds.Expand(1.4f);
            renderer.localBounds = bounds;
            return true;
        }

        static SkinnedMeshRenderer FindPart(SkinnedUnitAsset asset, string prefix) =>
            asset.prefab.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Single(renderer => renderer.name.StartsWith(prefix, StringComparison.Ordinal));

        static Mesh SaveMesh(Mesh draft, string key)
            => SkinnedTroopBodyImport.SaveMesh(draft, Generated + "/" + key + ".asset");

        static Material DyedMaterial(Material source, Color color, bool footwear)
        {
            string key = source.name + "-" + ColorUtility.ToHtmlStringRGB(color);
            if (materials.TryGetValue(key, out var cached)) return cached;
            string path = Generated + "/" + key + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Frontier/SkinnedTeamLit");
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_LegwearDye", color);
            material.SetFloat("_LegwearDyeEnabled", 1);
            material.SetFloat("_LegwearReference", source.name.StartsWith("Trousers_", StringComparison.Ordinal) ? .08f : footwear ? .15f : .50f);
            material.SetFloat("_WardrobeDyeEnabled", 0);
            material.SetFloat("_RifleGreen", 0);
            material.SetFloat("_TeamMaskEnabled", 0);
            material.SetFloat("_TeamTintEnabled", 0);
            material.SetFloat("_Smoothness", footwear ? .23f : .12f);
            EditorUtility.SetDirty(material);
            materials.Add(key, material);
            return material;
        }

        static Mesh RemoveOldLegs(Transform root, SkinnedMeshRenderer clothing)
        {
            var input = clothing.sharedMesh;
            string key = "upper-" + Hash128.Compute(AssetDatabase.GetAssetPath(input) +
                (root.worldToLocalMatrix * clothing.transform.localToWorldMatrix).ToString("F5"));
            if (meshes.TryGetValue(key, out var cached)) return cached;
            var vertices = input.vertices;
            var sourceNormals = input.normals;
            var sourceTangents = input.tangents;
            var sourceColors = input.colors32;
            var positions = vertices.Select(point => root.InverseTransformPoint(clothing.transform.TransformPoint(point))).ToArray();
            var parent = Enumerable.Range(0, vertices.Length).ToArray();
            int Root(int index)
            {
                while (parent[index] != index) { parent[index] = parent[parent[index]]; index = parent[index]; }
                return index;
            }
            void Join(int a, int b) { parent[Root(b)] = Root(a); }
            var welded = new Dictionary<Vector3Int, int>();
            for (int index = 0; index < positions.Length; index++)
            {
                var point = positions[index] * 100000;
                var position = new Vector3Int(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y), Mathf.RoundToInt(point.z));
                if (welded.TryGetValue(position, out int other)) Join(index, other);
                else welded.Add(position, index);
            }
            var allTriangles = input.triangles;
            for (int index = 0; index < allTriangles.Length; index += 3)
            { Join(allTriangles[index], allTriangles[index + 1]); Join(allTriangles[index], allTriangles[index + 2]); }
            var maximum = new float[vertices.Length];
            var minimum = Enumerable.Repeat(float.PositiveInfinity, vertices.Length).ToArray();
            var legWeight = new float[vertices.Length];
            var count = new int[vertices.Length];
            var weights = input.boneWeights;
            bool LegBone(int index)
            {
                string name = clothing.bones[index].name;
                return name.StartsWith("thigh_", StringComparison.Ordinal) || name.StartsWith("calf_", StringComparison.Ordinal) ||
                    name.StartsWith("foot_", StringComparison.Ordinal) || name.StartsWith("ball_", StringComparison.Ordinal);
            }
            for (int index = 0; index < vertices.Length; index++)
            {
                int component = Root(index);
                maximum[component] = Mathf.Max(maximum[component], positions[index].y);
                minimum[component] = Mathf.Min(minimum[component], positions[index].y);
                var weight = weights[index];
                legWeight[component] += (LegBone(weight.boneIndex0) ? weight.weight0 : 0) +
                    (LegBone(weight.boneIndex1) ? weight.weight1 : 0) + (LegBone(weight.boneIndex2) ? weight.weight2 : 0) +
                    (LegBone(weight.boneIndex3) ? weight.weight3 : 0);
                count[component]++;
            }
            bool Remove(int vertex)
            {
                int component = Root(vertex);
                bool legPiece = minimum[component] < .25f ||
                    minimum[component] < .75f && maximum[component] - minimum[component] > .10f;
                return legPiece && maximum[component] < 1.30f && legWeight[component] > count[component] * .5f;
            }
            var submeshes = new List<int[]>();
            int removed = 0;
            for (int submesh = 0; submesh < input.subMeshCount; submesh++)
            {
                var indices = input.GetTriangles(submesh);
                var kept = new List<int>();
                for (int index = 0; index < indices.Length; index += 3)
                {
                    if (Remove(indices[index])) { removed++; continue; }
                    kept.Add(indices[index]); kept.Add(indices[index + 1]); kept.Add(indices[index + 2]);
                }
                submeshes.Add(kept.ToArray());
            }
            if (removed == 0) throw new InvalidOperationException("No shared leg components found in " + clothing.name);
            var used = submeshes.SelectMany(indices => indices).Distinct().ToArray();
            var lookup = used.Select((old, index) => (old, index)).ToDictionary(pair => pair.old, pair => pair.index);
            var mesh = new Mesh { name = clothing.name + " retained upper clothing", subMeshCount = submeshes.Count };
            mesh.vertices = used.Select(index => vertices[index]).ToArray();
            mesh.normals = used.Select(index => sourceNormals[index]).ToArray();
            if (sourceTangents.Length == vertices.Length)
                mesh.tangents = used.Select(index => sourceTangents[index]).ToArray();
            mesh.boneWeights = used.Select(index => weights[index]).ToArray();
            mesh.bindposes = input.bindposes;
            for (int channel = 0; channel < 8; channel++)
            {
                var coordinates = new List<Vector4>();
                input.GetUVs(channel, coordinates);
                if (coordinates.Count > 0) mesh.SetUVs(channel, used.Select(index => coordinates[index]).ToList());
            }
            if (sourceColors.Length > 0) mesh.colors32 = used.Select(index => sourceColors[index]).ToArray();
            for (int submesh = 0; submesh < submeshes.Count; submesh++)
                mesh.SetTriangles(submeshes[submesh].Select(index => lookup[index]).ToArray(), submesh);
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, key);
            meshes.Add(key, mesh);
            return mesh;
        }

        static Mesh FitParts(SkinnedMeshRenderer target, Transform trousersRoot,
            SkinnedMeshRenderer trousers, Transform shoesRoot, SkinnedMeshRenderer shoes, Cut cut, Matrix4x4[] bindposes)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var submeshes = new List<int[]>();
            var bones = target.bones.Select((bone, index) => (bone.name, index)).ToDictionary(pair => pair.name, pair => pair.index);
            void Append(Transform donorRoot, SkinnedMeshRenderer donor, bool footwear)
            {
                var input = donor.sharedMesh;
                var sourceVertices = input.vertices;
                var sourceNormals = input.normals;
                var sourceUV = input.uv;
                var sourceWeights = input.boneWeights;
                var sourceBindposes = input.bindposes;
                var donorToRoot = donorRoot.worldToLocalMatrix * donor.transform.localToWorldMatrix;
                var fromRoot = donorToRoot.inverse;
                int offset = points.Count;
                var heights = new float[sourceVertices.Length];
                for (int index = 0; index < sourceVertices.Length; index++)
                {
                    Vector3 point = donorToRoot.MultiplyPoint3x4(sourceVertices[index]);
                    heights[index] = point.y;
                    if (!footwear && cut == Cut.Loose)
                    {
                        float fullness = 1 + .35f * Mathf.Sin(Mathf.Clamp01((point.y - .18f) / 1.05f) * Mathf.PI);
                        float center = Mathf.Sign(point.x) * Mathf.Lerp(.205f, .095f, Mathf.InverseLerp(.15f, 1.13f, point.y));
                        if (Mathf.Abs(point.x) > .035f) point.x = center + (point.x - center) * fullness;
                        point.z = -.025f + (point.z + .025f) * fullness;
                    }
                    // Keep the loose fabric at the knee, with the waistband
                    // tucked under the sash and coat, including in a stride.
                    if (!footwear && cut is Cut.Loose or Cut.Trousers)
                    {
                        float taper = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.69f, .995f, point.y));
                        point.x *= 1 - .10f * taper;
                        point.z = -.035f + (point.z + .035f) * (1 - .32f * taper);
                    }
                    if (footwear && cut == Cut.Riding && point.y > .18f) point.y = .18f + (point.y - .18f) * 1.75f;
                    var local = fromRoot.MultiplyPoint3x4(point);
                    var weight = sourceWeights[index];
                    var mapped = new BoneWeight();
                    Vector3 fitted = Vector3.zero, normal = Vector3.zero;
                    void Influence(int bone, float amount, int slot)
                    {
                        if (amount <= 0) return;
                        int destination = bones[donor.bones[bone].name];
                        var matrix = target.transform.worldToLocalMatrix * target.bones[destination].localToWorldMatrix * sourceBindposes[bone];
                        fitted += matrix.MultiplyPoint3x4(local) * amount;
                        normal += matrix.MultiplyVector(sourceNormals[index]) * amount;
                        if (slot == 0) { mapped.boneIndex0 = destination; mapped.weight0 = amount; }
                        if (slot == 1) { mapped.boneIndex1 = destination; mapped.weight1 = amount; }
                        if (slot == 2) { mapped.boneIndex2 = destination; mapped.weight2 = amount; }
                        if (slot == 3) { mapped.boneIndex3 = destination; mapped.weight3 = amount; }
                    }
                    Influence(weight.boneIndex0, weight.weight0, 0);
                    Influence(weight.boneIndex1, weight.weight1, 1);
                    Influence(weight.boneIndex2, weight.weight2, 2);
                    Influence(weight.boneIndex3, weight.weight3, 3);
                    points.Add(fitted); normals.Add(normal.normalized); uv.Add(sourceUV[index]); weights.Add(mapped);
                }
                for (int submesh = 0; submesh < input.subMeshCount; submesh++)
                {
                    var source = input.GetTriangles(submesh);
                    var indices = new List<int>();
                    for (int index = 0; index < source.Length; index += 3)
                    {
                        if (!footwear && cut == Cut.Riding &&
                            (heights[source[index]] < .55f || heights[source[index + 1]] < .55f || heights[source[index + 2]] < .55f)) continue;
                        indices.Add(source[index] + offset); indices.Add(source[index + 1] + offset); indices.Add(source[index + 2] + offset);
                    }
                    submeshes.Add(indices.ToArray());
                }
            }
            Append(trousersRoot, trousers, false);
            Append(shoesRoot, shoes, true);
            var mesh = new Mesh { name = cut + " fitted authored legwear", subMeshCount = submeshes.Count };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uv);
            mesh.boneWeights = weights.ToArray(); mesh.bindposes = bindposes;
            for (int submesh = 0; submesh < submeshes.Count; submesh++) mesh.SetTriangles(submeshes[submesh], submesh);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
