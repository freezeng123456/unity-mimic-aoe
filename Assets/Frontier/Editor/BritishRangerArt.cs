using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static class BritishRangerArt
    {
        const string Output = "Assets/LocalArt/British/Rangers";

        [MenuItem("Frontier/Prepare Installed British Ranger Art")]
        public static void Prepare()
        {
            var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            var source = catalog?.Resolve("musketeer", "coast", 4);
            if (source == null || source.name != "BritishComplete") return;
            if (!source.IsUsable(out string reason)) throw new InvalidOperationException(reason);

            if (!Directory.Exists(Output))
            {
                Directory.CreateDirectory(Output);
                AssetDatabase.Refresh();
            }
            string materialPath = Output + "/RifleGreen.mat";
            string prefabPath = Output + "/BritishRanger.prefab";
            string assetPath = Output + "/BritishRanger.asset";
            var shader = Resources.Load<Shader>("SkinnedTeamLit");
            if (shader == null) throw new InvalidOperationException("Ranger coat shader is missing");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source.prefab);
            try
            {
                var coat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                int changed = 0;
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    bool usesJacket = false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var original = materials[i];
                        if (original == null || original.name != "Jacket") continue;
                        if (coat == null)
                        {
                            coat = new Material(original) { shader = shader };
                            coat.SetFloat("_RifleGreen", 1);
                            AssetDatabase.CreateAsset(coat, materialPath);
                        }
                        materials[i] = coat;
                        usesJacket = true;
                    }
                    if (!usesJacket) continue;
                    renderer.sharedMaterials = materials;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    changed++;
                }
                if (changed == 0) throw new InvalidOperationException("Installed British rig has no Jacket material");
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }
                EditorUtility.CopySerialized(source, asset);
                asset.name = "BritishRanger";
                asset.prefab = prefab;
                if (!asset.IsUsable(out reason)) throw new InvalidOperationException(reason);
                var entries = new List<SkinnedUnitCatalog.Entry>(catalog.entries);
                entries.RemoveAll(entry => entry.unitId == World.BritishRanger && entry.civilization == "coast");
                entries.Add(new SkinnedUnitCatalog.Entry { unitId = World.BritishRanger, civilization = "coast", minAge = 4, asset = asset });
                catalog.entries = entries.ToArray();
                catalog.Rebuild();
                EditorUtility.SetDirty(asset);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                Debug.Log("FRONTIER_RANGER_ART_READY renderers=" + changed + " " + assetPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
