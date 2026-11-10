using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Copy into Assets/Editor in the disposable review project, then execute
// ImportTrees142.Run. It only configures the already-installed Environment142.
public static class ImportTrees142
{
    const string Root = "Assets/Frontier/Resources/Environment142/";

    public static void Run()
    {
        AssetDatabase.Refresh();
        ConfigureTexture("LeafAlbedo.png", false, false, true);
        ConfigureTexture("LeafNormal.png", true, false, false);
        ConfigureTexture("BranchAlbedo.png", false, false, false);
        ConfigureTexture("BranchNormal.png", true, false, false);
        ConfigureTexture("BranchRoughness.png", false, true, false);
        ConfigureTexture("TrunkAlbedo.jpg", false, false, false);
        ConfigureTexture("TrunkNormal.exr", true, false, false);
        ConfigureTexture("TrunkRoughness.exr", false, true, false);

        var shader = Shader.Find("Frontier/Foliage142");
        if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new Exception("Foliage142 shader failed to import");
        ConfigureMaterial("Leaves", shader, "LeafAlbedo.png", "LeafNormal.png", null, true);
        ConfigureMaterial("Branches", shader, "BranchAlbedo.png", "BranchNormal.png", "BranchRoughness.png", false);
        ConfigureMaterial("Trunk", shader, "TrunkAlbedo.jpg", "TrunkNormal.exr", "TrunkRoughness.exr", false);

        string path = Root + "TreeSmall02_142.fbx";
        var model = AssetImporter.GetAtPath(path) as ModelImporter;
        if (model == null) throw new Exception("Missing B_Complementary FBX");
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.isReadable = true;
        model.importAnimation = false;
        model.addCollider = false;
        model.importCameras = false;
        model.importLights = false;
        model.bakeAxisConversion = true;
        model.globalScale = 1;
        model.useFileScale = true; // Respect FBX centimetre metadata; exported geometry is metre-sized.
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.Import;
        model.meshCompression = ModelImporterMeshCompression.Off;
        model.SaveAndReimport();
        var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
        if (meshes.Length != 3) throw new Exception("Expected exactly three tree surfaces");
        int triangles = meshes.Sum(m => m.triangles.Length / 3);
        if (triangles != 11933) throw new Exception("Unexpected B_Complementary geometry budget: " + triangles);
        foreach (var mesh in meshes)
        {
            if (!mesh.isReadable || mesh.uv.Length != mesh.vertexCount || mesh.normals.Length != mesh.vertexCount || mesh.tangents.Length != mesh.vertexCount)
                throw new Exception("Lost tree UV/normal/tangent data: " + mesh.name);
            if (mesh.uv.Max(v => v.x) - mesh.uv.Min(v => v.x) <= .1f ||
                mesh.uv.Max(v => v.y) - mesh.uv.Min(v => v.y) <= .1f)
                throw new Exception("Tree texture coordinates are degenerate: " + mesh.name);
            Debug.Log("TREE142_IMPORTED " + mesh.name + " tris=" + mesh.triangles.Length / 3 + " bounds=" + mesh.bounds);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
        foreach (string role in new[] { "BakedLeaves", "Branches", "Trunk" })
        {
            // FBX mesh data names can differ from the exported object names.
            // Runtime binds by these three checked renderer-node names.
            var matching = filters.Where(f => f.name.Contains(role)).ToArray();
            if (matching.Length != 1 || matching[0].sharedMesh == null || matching[0].sharedMesh.subMeshCount != 1)
                throw new Exception("Tree runtime node/material mapping failed: " + role);
            Debug.Log("TREE142_NODE " + matching[0].name + " mesh=" + matching[0].sharedMesh.name);
        }
        var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length != 3 || prefab.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new Exception("Unexpected tree hierarchy or collider");
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.y < 4.5f || bounds.size.y > 4.7f)
            throw new Exception("Tree units or Y-up import changed: " + bounds);
        AssetDatabase.SaveAssets();
        Debug.Log("TREES142_IMPORT_PASS triangles=" + triangles + " bounds=" + bounds);
    }

    static void ConfigureTexture(string name, bool normal, bool linear, bool readable)
    {
        string path = Root + name;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new Exception("Missing tree texture: " + path);
        bool leaf = name.StartsWith("Leaf", StringComparison.Ordinal);
        importer.textureShape = TextureImporterShape.Texture2D;
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !normal && !linear;
        importer.convertToNormalmap = false;
        importer.flipGreenChannel = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = name == "LeafAlbedo.png";
        importer.mipmapEnabled = true;
        importer.mipMapsPreserveCoverage = name == "LeafAlbedo.png";
        importer.alphaTestReferenceValue = .35f;
        importer.maxTextureSize = leaf ? 2048 : 1024;
        // Only the one shared coverage atlas stays readable for alpha regression.
        importer.isReadable = readable;
        importer.wrapMode = leaf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 4;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null || texture.width != (leaf ? 2048 : 1024) || texture.height != 1024)
            throw new Exception("Expected a usable tree Texture2D: " + path);
        if (readable)
        {
            var pixels = texture.GetPixels32();
            int clear = pixels.Count(p => p.a < 80), covered = pixels.Count(p => p.a > 180);
            if (clear < pixels.Length / 10 || covered < pixels.Length / 100)
                throw new Exception("Leaf coverage was lost during import");
        }
    }

    static void ConfigureMaterial(string name, Shader shader, string albedo, string normal, string roughness, bool leaf)
    {
        string path = Root + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        material.shader = shader;
        material.name = name;
        material.enableInstancing = true;
        material.doubleSidedGI = leaf;
        material.renderQueue = leaf ? 2450 : 2000;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + albedo));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + normal));
        material.SetTexture("_RoughnessMap", roughness == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Root + roughness));
        material.SetFloat("_UseRoughnessMap", leaf ? 0 : 1);
        material.SetFloat("_Roughness", .85f);
        material.SetFloat("_BumpScale", 1);
        material.SetFloat("_Cutoff", leaf ? .35f : 0);
        material.SetFloat("_Cull", leaf ? 0 : 2);
        material.SetFloat("_Hue", leaf ? .45f : .5f);
        material.SetFloat("_Saturation", leaf ? .9f : 1);
        material.SetFloat("_Value", leaf ? .8f : 1);
        material.SetFloat("_SpecularLevel", leaf ? .183127582f : .5f);
        material.SetFloat("_IOR", leaf ? 1.45f : 1.5f);
        material.SetFloat("_Translucency", leaf ? .8f : 0);
        EditorUtility.SetDirty(material);
        if (material.GetTexture("_BaseMap") == null || material.GetTexture("_BumpMap") == null ||
            (!leaf && material.GetTexture("_RoughnessMap") == null))
            throw new Exception("Tree material texture binding failed: " + name);
    }
}
