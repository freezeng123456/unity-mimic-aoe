using System;
using Frontier.Editor;
using UnityEditor;
using UnityEngine;

// Opt in the license holder's local Jacket material; no source textures are edited.
public static class ConfigureBritishTeam139
{
    public static void Run()
    {
        string path=Environment.GetEnvironmentVariable("FRONTIER_TEAM_JACKET");
        if(string.IsNullOrEmpty(path))throw new Exception("FRONTIER_TEAM_JACKET is required");
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Resources.Load<Shader>("SkinnedTeamLit");
        if(material==null||shader==null||!shader.isSupported)throw new Exception("Missing jacket material or supported team shader");
        var albedo=material.GetTexture("_BaseMap");var normal=material.GetTexture("_BumpMap");
        material.shader=shader;material.SetFloat("_TeamMaskEnabled",1);material.SetFloat("_TeamTintEnabled",0);
        material.SetColor("_TeamTint",Color.white);
        if(albedo!=material.GetTexture("_BaseMap")||normal!=material.GetTexture("_BumpMap"))throw new Exception("Material conversion changed texture bindings");
        EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
        Debug.Log("TEAM139_MATERIAL_READY "+path);
    }
    public static void BuildInstalled()
    {
        Run();ExportBritishLocal138.ValidateInstalled();BuildTools.BuildMac();
    }
}
