using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static class OttomanFusilierArt
    {
        const string Output = "Assets/LocalArt/Janissary/Nizam";

        [MenuItem("Frontier/Prepare Installed Ottoman Fusilier Art")]
        public static void Prepare()
        {
            var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            var source = catalog?.Resolve("janissary", "ottoman", 3);
            if (source == null || source.name != "Janissary147") return;
            if (!source.IsUsable(out string reason)) throw new InvalidOperationException(reason);
            if (!Directory.Exists(Output))
            {
                Directory.CreateDirectory(Output);
                AssetDatabase.Refresh();
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source.prefab);
            try
            {
                RecolorClothing(instance);
                ShortenHeadwear(instance);
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Output + "/NizamFusilier.prefab");
                var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(Output + "/NizamFusilier.asset");
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
                    AssetDatabase.CreateAsset(asset, Output + "/NizamFusilier.asset");
                }
                EditorUtility.CopySerialized(source, asset);
                asset.name = "NizamFusilier";
                asset.prefab = prefab;
                if (!asset.IsUsable(out reason)) throw new InvalidOperationException(reason);
                var entries = new List<SkinnedUnitCatalog.Entry>(catalog.entries);
                entries.RemoveAll(entry => entry.unitId == World.NizamFusilier && entry.civilization == "ottoman");
                entries.Add(new SkinnedUnitCatalog.Entry { unitId = World.NizamFusilier, civilization = "ottoman", minAge = 3, asset = asset });
                catalog.entries = entries.ToArray();
                catalog.Rebuild();
                EditorUtility.SetDirty(asset);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                Debug.Log("FRONTIER_NIZAM_ART_READY " + AssetDatabase.GetAssetPath(asset));
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        static void RecolorClothing(GameObject instance)
        {
            var coat = AssetDatabase.LoadAssetAtPath<Material>(Output + "/NizamCloth.mat");
            int changed = 0;
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                int slot = Array.FindIndex(materials, material => material != null && material.name == "Clothing146");
                if (slot < 0) continue;
                if (coat == null)
                {
                    coat = new Material(materials[slot]);
                    coat.SetColor("_BaseColor", new Color(.28f,.43f,.66f));
                    AssetDatabase.CreateAsset(coat, Output + "/NizamCloth.mat");
                }
                materials[slot] = coat;
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                changed++;
            }
            if (changed == 0) throw new InvalidOperationException("Installed Ottoman rig has no Clothing146 material");
        }

        static void ShortenHeadwear(GameObject instance)
        {
            var hat = Array.Find(instance.GetComponentsInChildren<SkinnedMeshRenderer>(true), renderer => renderer.name == "Janissary Bork");
            if (hat == null || hat.sharedMesh == null || !hat.sharedMesh.isReadable)
                throw new InvalidOperationException("Installed Ottoman headwear mesh is unavailable");
            string path = Output + "/NizamCap.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = UnityEngine.Object.Instantiate(hat.sharedMesh);
                mesh.name = "NizamCap";
                var toRoot = instance.transform.worldToLocalMatrix * hat.transform.localToWorldMatrix;
                var fromRoot = toRoot.inverse;
                var points = mesh.vertices;
                float low = float.PositiveInfinity, high = float.NegativeInfinity;
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = toRoot.MultiplyPoint3x4(points[i]);
                    low = Mathf.Min(low, points[i].y);
                    high = Mathf.Max(high, points[i].y);
                }
                float seam = Mathf.Lerp(low, high, .55f);
                for (int i = 0; i < points.Length; i++)
                {
                    if (points[i].y > seam) points[i].y = seam + (points[i].y - seam) * .42f;
                    points[i] = fromRoot.MultiplyPoint3x4(points[i]);
                }
                mesh.vertices = points;
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                AssetDatabase.CreateAsset(mesh, path);
            }
            hat.sharedMesh = mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hat);
        }
    }
}
