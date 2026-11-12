using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static class OttomanFusilierArt
    {
        const string Variants = "Assets/LocalArt/Janissary/";

        [MenuItem("Frontier/Prepare Installed Ottoman Fusilier Art")]
        public static void Prepare()
        {
            var catalog = Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
            var source = catalog?.Resolve("janissary", "ottoman", 3);
            if (source == null || source.name != "Janissary147") return;
            PrepareVariant(catalog,source,"Nizam","NizamFusilier","NizamCloth","NizamCap",World.NizamFusilier,3,
                new Color(.28f,.43f,.66f),.55f,.42f);
            PrepareVariant(catalog,source,"Levy","Bashibozuk","LevyCloth","LevyCap",World.Bashibozuk,1,
                new Color(.77f,.48f,.31f),.51f,.40f);
        }

        static void PrepareVariant(SkinnedUnitCatalog catalog,SkinnedUnitAsset source,string folder,string assetName,
            string clothName,string capName,string unitId,int minimumAge,Color color,float seamFraction,float crownHeight)
        {
            if (!source.IsUsable(out string reason)) throw new InvalidOperationException(reason);
            string output=Variants+folder;
            if (!Directory.Exists(output))
            {
                Directory.CreateDirectory(output);
                AssetDatabase.Refresh();
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source.prefab);
            try
            {
                RecolorClothing(instance,output+"/"+clothName+".mat",color);
                ShortenHeadwear(instance,output+"/"+capName+".asset",capName,seamFraction,crownHeight);
                string assetPath=output+"/"+assetName+".asset";
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, output+"/"+assetName+".prefab");
                var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
                    AssetDatabase.CreateAsset(asset,assetPath);
                }
                EditorUtility.CopySerialized(source, asset);
                asset.name = assetName;
                asset.prefab = prefab;
                if (!asset.IsUsable(out reason)) throw new InvalidOperationException(reason);
                var entries = new List<SkinnedUnitCatalog.Entry>(catalog.entries);
                entries.RemoveAll(entry => entry.unitId == unitId && entry.civilization == "ottoman");
                entries.Add(new SkinnedUnitCatalog.Entry { unitId = unitId, civilization = "ottoman", minAge = minimumAge, asset = asset });
                catalog.entries = entries.ToArray();
                catalog.Rebuild();
                EditorUtility.SetDirty(asset);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                Debug.Log("FRONTIER_OTTOMAN_ART_READY " + AssetDatabase.GetAssetPath(asset));
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        static void RecolorClothing(GameObject instance,string path,Color color)
        {
            var coat = AssetDatabase.LoadAssetAtPath<Material>(path);
            int changed = 0;
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                int slot = Array.FindIndex(materials, material => material != null && material.name == "Clothing146");
                if (slot < 0) continue;
                if (coat == null)
                {
                    coat = new Material(materials[slot]);
                    AssetDatabase.CreateAsset(coat,path);
                }
                coat.SetColor("_BaseColor",color);
                EditorUtility.SetDirty(coat);
                materials[slot] = coat;
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                changed++;
            }
            if (changed == 0) throw new InvalidOperationException("Installed Ottoman rig has no Clothing146 material");
        }

        static void ShortenHeadwear(GameObject instance,string path,string name,float seamFraction,float crownHeight)
        {
            var hat = Array.Find(instance.GetComponentsInChildren<SkinnedMeshRenderer>(true), renderer => renderer.name == "Janissary Bork");
            if (hat == null || hat.sharedMesh == null || !hat.sharedMesh.isReadable)
                throw new InvalidOperationException("Installed Ottoman headwear mesh is unavailable");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create=mesh==null;
            if(create)mesh=UnityEngine.Object.Instantiate(hat.sharedMesh);
            mesh.name=name;
            var toRoot=instance.transform.worldToLocalMatrix*hat.transform.localToWorldMatrix;
            var fromRoot=toRoot.inverse;
            var points=hat.sharedMesh.vertices;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            for(int i=0;i<points.Length;i++)
            {
                points[i]=toRoot.MultiplyPoint3x4(points[i]);
                low=Mathf.Min(low,points[i].y);
                high=Mathf.Max(high,points[i].y);
            }
            float seam=Mathf.Lerp(low,high,seamFraction);
            for(int i=0;i<points.Length;i++)
            {
                if(points[i].y>seam)points[i].y=seam+(points[i].y-seam)*crownHeight;
                points[i]=fromRoot.MultiplyPoint3x4(points[i]);
            }
            mesh.vertices=points;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            if(create)AssetDatabase.CreateAsset(mesh,path);
            else EditorUtility.SetDirty(mesh);
            hat.sharedMesh = mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hat);
        }
    }
}
