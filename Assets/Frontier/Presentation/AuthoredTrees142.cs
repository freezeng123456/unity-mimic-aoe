using UnityEngine;

namespace Frontier
{
    // Imported meshes/materials belong to Resources. Instances own only their
    // GameObjects, so WorldView pooling/destruction never releases source assets.
    internal static class AuthoredTrees142
    {
        const string Catalog = "Environment142/";
        static GameObject source;
        static Material leaves, branches, trunk;
        static float groundOffset;
        static float height;

        static Material Surface(string name)
        {
            if (name.Contains("BakedLeaves")) return leaves;
            if (name.Contains("Branches")) return branches;
            if (name.Contains("Trunk")) return trunk;
            return null;
        }

        static bool Load()
        {
            if (source != null && leaves != null && branches != null && trunk != null) return true;
            leaves = Resources.Load<Material>(Catalog + "Leaves");
            branches = Resources.Load<Material>(Catalog + "Branches");
            trunk = Resources.Load<Material>(Catalog + "Trunk");
            var model = Resources.Load<GameObject>(Catalog + "TreeSmall02_142");
            if (model == null || leaves == null || branches == null || trunk == null) return false;
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != 3) return false;
            float bottom = float.PositiveInfinity;
            float top = float.NegativeInfinity;
            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || Surface(filter.name) == null || filter.GetComponent<MeshRenderer>() == null) return false;
                var bounds = mesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var p = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                        (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    p = filter.transform.localToWorldMatrix.MultiplyPoint3x4(p);
                    bottom = Mathf.Min(bottom, p.y);
                    top = Mathf.Max(top, p.y);
                }
            }
            groundOffset = -bottom;
            height = top - bottom;
            if (height < .01f) return false;
            source = model;
            return true;
        }

        internal static bool TryBuild(Transform parent, int id, string mapId)
        {
            int form = (int)((uint)id % 3);
            if (mapId == MapTopology.Sahel || form == 2 || !Load()) return false;
            var root = new GameObject("Authored broadleaf 142").transform;
            root.SetParent(parent, false);
            // Stable visual variation only; neither Unity.Random nor simulation RNG.
            uint variation = unchecked((uint)id * 2654435761u);
            root.localRotation = Quaternion.Euler(0, (variation & 65535u) * (360f / 65536f), 0);
            // Preserve the author's proportions. Picking already derives its
            // visual bounds from the renderers; simulation resource radii stay fixed.
            float scale = (5.1f / height) * (.95f + ((variation >> 16) & 255u) * (.10f / 255f));
            root.localScale = Vector3.one * scale;
            var instance = UnityEngine.Object.Instantiate(source, root, false);
            instance.name = "Poly Haven tree_small_02 / complementary leaf cards";
            instance.transform.localPosition += Vector3.up * groundOffset;
            foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = Surface(filter.name);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            Mark(parent, "Trunk", new Vector3(0, 1.6f, 0));
            Mark(parent, "Crown", new Vector3(0, 4.1f, 0));
            Mark(parent, form == 0 ? "Spreading broadleaf silhouette" : "Upright broadleaf silhouette", Vector3.up * 3.5f);
            return true;
        }

        static void Mark(Transform parent, string name, Vector3 position)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;
        }
    }
}
