using System;
using UnityEngine;

namespace Frontier
{
    internal static class AuthoredOutcrop140
    {
        private const string ModelPath = "Environment140/RockMossLODs";
        private const string MaterialPath = "Environment140/RockMoss";
        private static Mesh[] sources;
        private static Material material;

        private static bool LoadCatalog()
        {
            if (material == null) material = Resources.Load<Material>(MaterialPath);
            if (material == null) return false;
            if (sources != null && sources.Length > 0) return true;

            var loaded = Resources.LoadAll<Mesh>(ModelPath);
            if (loaded.Length == 0) return false;
            // FBX subasset enumeration order is not an asset-selection contract.
            Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var mesh in loaded)
                if (!mesh.isReadable || mesh.vertexCount == 0 ||
                    Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.z) < .0001f)
                    return false;
            sources = loaded;
            return true;
        }

        internal static Material Material => LoadCatalog() ? material : null;

        internal static bool TryCreateMesh(float halfExtent, int variation, out Mesh mesh)
        {
            mesh = null;
            if (!LoadCatalog()) return false;

            int index = (int)((uint)variation % (uint)sources.Length);
            var source = sources[index];
            var bounds = source.bounds;
            var origin = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            var rotation = Quaternion.Euler(0, (((uint)variation / (uint)sources.Length) & 3u) * 90f, 0);
            float scale = Mathf.Max(.1f, halfExtent) * 1.92f / Mathf.Max(bounds.size.x, bounds.size.z);

            // WorldView already owns and releases each returned mesh. The shared
            // imported source keeps its original UVs and is never modified.
            mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = "Frontier Outcrop " + variation + " / " + source.name;
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = rotation * ((vertices[i] - origin) * scale);
            mesh.vertices = vertices;

            var normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++) normals[i] = rotation * normals[i];
            mesh.normals = normals;
            var tangents = mesh.tangents;
            for (int i = 0; i < tangents.Length; i++)
            {
                var direction = rotation * new Vector3(tangents[i].x, tangents[i].y, tangents[i].z);
                tangents[i] = new Vector4(direction.x, direction.y, direction.z, tangents[i].w);
            }
            mesh.tangents = tangents;
            mesh.RecalculateBounds();
            return true;
        }
    }
}
