using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Execute only in root's prepared Unity workspace after copying Environment144.
public static class ImportConifers144
{
    const string Root = "Assets/Frontier/Resources/Environment144/";
    public static void Run()
    {
        AssetDatabase.Refresh();
        foreach (string prefix in new[] { "Needle", "Wood" })
        {
            Texture(prefix + "Albedo.png", false, false, prefix == "Needle");
            Texture(prefix + "Normal.png", true, false, false);
            Texture(prefix + "Roughness.png", false, true, false);
        }
        Texture("NeedleCoverage.png", false, true, true);
        var shader = Resources.Load<Shader>("Environment144/Conifer144");
        if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new Exception("Conifer144 shader failed");
        Material("Needles", "Needle", shader, true);
        Material("Wood", "Wood", shader, false);
        string path = Root + "FirSapling144.fbx";
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new Exception("Missing FirSapling144.fbx");
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.isReadable = true; importer.importAnimation = false; importer.addCollider = false;
        importer.importCameras = false; importer.importLights = false; importer.bakeAxisConversion = true;
        importer.globalScale = 1; importer.useFileScale = true;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.Import;
        importer.meshCompression = ModelImporterMeshCompression.Off; importer.SaveAndReimport();
        var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
        if (meshes.Length != 2) throw new Exception("Conifer must have exactly needle/wood meshes");
        int triangles = meshes.Sum(m => m.triangles.Length / 3);
        if (triangles != 11074) throw new Exception("Conifer geometry budget: " + triangles);
        foreach (var m in meshes)
        {
            if (!m.isReadable || m.uv.Length != m.vertexCount || m.normals.Length != m.vertexCount || m.tangents.Length != m.vertexCount)
                throw new Exception("Conifer lost source UV/normals/tangents: " + m.name);
            if (m.uv.Max(v => v.x) - m.uv.Min(v => v.x) < .1f || m.uv.Max(v => v.y) - m.uv.Min(v => v.y) < .1f)
                throw new Exception("Conifer has degenerate UVs: " + m.name);
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var filters = model.GetComponentsInChildren<MeshFilter>(true);
        foreach (string role in new[] { "Needles", "Wood" })
            if (filters.Count(f => f.name.Contains(role) && f.sharedMesh.subMeshCount == 1) != 1)
                throw new Exception("Conifer node/material role missing: " + role);
        if (model.GetComponentsInChildren<Collider>(true).Length != 0) throw new Exception("Imported conifer collider is forbidden");
        var renderers = model.GetComponentsInChildren<MeshRenderer>(true); var bounds = renderers[0].bounds;
        foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
        if (bounds.size.y < 5.93f || bounds.size.y > 5.95f) throw new Exception("Conifer scale/axis unexpected: " + bounds);
        AssetDatabase.SaveAssets(); Debug.Log("CONIFER144_IMPORT_PASS triangles=" + triangles + " bounds=" + bounds);
    }
    static void Texture(string name, bool normal, bool linear, bool readable)
    {
        var i = AssetImporter.GetAtPath(Root + name) as TextureImporter;
        if (i == null) throw new Exception("Missing original conifer map: " + name);
        i.textureShape = TextureImporterShape.Texture2D; i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        i.sRGBTexture = !normal && !linear; i.convertToNormalmap = false; i.flipGreenChannel = false;
        i.alphaSource = TextureImporterAlphaSource.FromInput; i.alphaIsTransparency = name == "NeedleAlbedo.png";
        i.mipmapEnabled = true; i.maxTextureSize = 1024; i.isReadable = readable;
        i.wrapMode = name.StartsWith("Needle", StringComparison.Ordinal) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        i.filterMode = FilterMode.Trilinear; i.anisoLevel = 4; i.npotScale = TextureImporterNPOTScale.None;
        i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport();
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + name);
        if (t == null || t.width != 1024 || t.height != 1024) throw new Exception("Conifer original 1K texture invalid: " + name);
        if (name == "NeedleCoverage.png")
        {
            var pixels = t.GetPixels32();
            if (pixels.Count(p => p.r < 80) < pixels.Length / 10 || pixels.Count(p => p.r > 180) < pixels.Length / 100)
                throw new Exception("Conifer needle cutout coverage is missing");
        }
    }
    static void Material(string name, string prefix, Shader shader, bool leaf)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(Root + name + ".mat");
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, Root + name + ".mat"); }
        material.shader = shader; material.name = name; material.enableInstancing = true; material.doubleSidedGI = leaf;
        material.renderQueue = leaf ? 2450 : 2000;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + prefix + "Albedo.png"));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + prefix + "Normal.png"));
        material.SetTexture("_RoughnessMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + prefix + "Roughness.png"));
        material.SetTexture("_CoverageMap", leaf ? AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "NeedleCoverage.png") : null);
        material.SetFloat("_UseCoverageMap", leaf ? 1 : 0); material.SetFloat("_UseRoughnessMap", 1);
        material.SetFloat("_Roughness", .8f); material.SetFloat("_BumpScale", 1);
        material.SetFloat("_Cutoff", leaf ? .35f : 0); material.SetFloat("_Cull", leaf ? 0 : 2);
        material.SetFloat("_Hue", .5f); material.SetFloat("_Saturation", 1); material.SetFloat("_Value", 1);
        material.SetFloat("_SpecularLevel", leaf ? .02238806f : .02338308f); material.SetFloat("_IOR", 1.45f);
        material.SetFloat("_Translucency", leaf ? .25f : 0);
        EditorUtility.SetDirty(material);
    }
}
