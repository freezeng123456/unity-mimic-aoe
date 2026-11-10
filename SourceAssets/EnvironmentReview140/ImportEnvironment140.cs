using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Copy to an Editor directory after installing the CC0 resource files.
public static class ImportEnvironment140
{
    const string Root="Assets/Frontier/Resources/Environment140/";
    public static void Run()
    {
        AssetDatabase.Refresh();
        foreach(string name in new[]{"GrassAlbedo","GrassNormal","SoilAlbedo","SoilNormal","RockAlbedo","RockNormal"})
        {
            string path=Root+name+".jpg";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new Exception("Missing texture: "+path);
            importer.textureType=name=="RockNormal"?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.textureShape=TextureImporterShape.Texture2D;
            importer.sRGBTexture=!name.EndsWith("Normal",StringComparison.Ordinal);
            importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.isReadable=false;
            importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture==null||texture.width!=1024||texture.height!=1024)
                throw new Exception("Expected a usable 1024px Texture2D: "+path);
        }
        string modelPath=Root+"RockMossLODs.fbx";
        var model=(ModelImporter)AssetImporter.GetAtPath(modelPath);
        if(model==null)throw new Exception("Missing rock model");
        model.isReadable=true;model.materialImportMode=ModelImporterMaterialImportMode.None;
        model.importAnimation=false;model.bakeAxisConversion=true;model.globalScale=1;
        model.importNormals=ModelImporterNormals.Import;model.importTangents=ModelImporterTangents.CalculateMikk;
        model.SaveAndReimport();
        var meshes=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Mesh>().OrderBy(m=>m.name).ToArray();
        if(meshes.Length!=2)throw new Exception("Expected exactly two scanned rock variants");
        foreach(var mesh in meshes)
        {
            int triangles=mesh.triangles.Length/3;
            if(!mesh.isReadable||triangles<1000||triangles>3000||mesh.uv.Length!=mesh.vertexCount||mesh.normals.Length!=mesh.vertexCount||mesh.tangents.Length!=mesh.vertexCount)
                throw new Exception("Rock surface data was not preserved: "+mesh.name);
            Debug.Log("ROCK140_IMPORTED "+mesh.name+" tris="+triangles+" bounds="+mesh.bounds);
        }
        string materialPath=Root+"RockMoss.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);}
        material.name="RockMoss";material.color=Color.white;material.enableInstancing=true;
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"RockAlbedo.jpg"));
        material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"RockNormal.jpg"));
        material.SetFloat("_BumpScale",.7f);material.SetFloat("_Smoothness",.15f);material.SetFloat("_Metallic",0);
        material.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
        if(material.GetTexture("_BaseMap")==null||material.GetTexture("_BumpMap")==null)
            throw new Exception("Scanned rock material is missing its textures");
        if(Resources.LoadAll<Mesh>("Environment140/RockMossLODs").Length!=2||Resources.Load<Material>("Environment140/RockMoss")==null)
            throw new Exception("Runtime environment catalog did not resolve");
        Debug.Log("ENVIRONMENT140_IMPORT_PASS");
    }
}
