using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Frontier;

// Export only the referenced local art dependencies. The generated pack must
// stay outside public Git because its other combat clips use a separate EULA.
public static class ExportBritishLocal138
{
    [Serializable] sealed class Item { public string source,path,sha256;public long bytes; }
    [Serializable] sealed class Manifest { public string scope="Private local British visual pack; not for standalone asset redistribution";public List<Item> files=new List<Item>(); }
    public static void Run()
    {
        const string catalog="Assets/Review137/Resources/UnitVisuals/SkinnedUnits.asset";
        var configured=AssetDatabase.LoadAssetAtPath<SkinnedUnitCatalog>(catalog);
        if(configured==null||configured.entries.Length!=1||configured.entries[0].civilization!="coast"||configured.entries[0].unitId!="musketeer"||!configured.entries[0].asset.IsUsable(out _))throw new Exception("Expected the verified British-only catalog");
        string output=Environment.GetEnvironmentVariable("FRONTIER_LOCAL_ART_OUTPUT");
        if(string.IsNullOrWhiteSpace(output)||Directory.Exists(output))throw new Exception("Choose a fresh external export directory");
        Directory.CreateDirectory(output);var result=new Manifest();
        foreach(string source in AssetDatabase.GetDependencies(catalog,true).Where(p=>p.StartsWith("Assets/Review",StringComparison.Ordinal)).OrderBy(p=>p))
        foreach(string file in new[]{source,source+".meta"})
        {
            if(!File.Exists(file))throw new Exception("Missing dependency "+file);
            string relative="British/"+file.Substring("Assets/".Length);string target=Path.Combine(output,relative);Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(file,target,false);
            byte[] bytes=File.ReadAllBytes(target);using(var hash=SHA256.Create())result.files.Add(new Item{source=file,path=relative,bytes=bytes.LongLength,sha256=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()});
        }
        File.WriteAllText(Path.Combine(output,"manifest.json"),JsonUtility.ToJson(result,true));
        Debug.Log("EXPORT_BRITISH_LOCAL138_PASS files="+result.files.Count+" bytes="+result.files.Sum(f=>f.bytes));
    }
    public static void ValidateInstalled()
    {
        string expected=Environment.GetEnvironmentVariable("FRONTIER_EXPECTED_PROJECT");
        if(string.IsNullOrWhiteSpace(expected)||Path.GetFullPath(Application.dataPath)!=Path.Combine(Path.GetFullPath(expected),"Assets"))throw new Exception("Wrong project for installed art validation");
        var catalog=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedUnits");
        if(catalog==null)throw new Exception("Local British catalog was not imported");
        var asset=catalog.Resolve("musketeer","coast");
        if(asset==null||!asset.IsUsable(out string reason))throw new Exception("Unusable local British model");
        if(catalog.Resolve("musketeer","france")!=null||catalog.Resolve("janissary","ottoman")!=null)throw new Exception("Local catalog replaced an unintended unit");
        foreach(var configured in asset.motions)
        {
            var parent=new GameObject("Installed asset validation");var actor=asset.Create(parent.transform);actor.ResetPlayback(0,0);
            actor.Apply(new AnimationPose{state=configured.state,melee=configured.variant==SkinnedUnitAsset.Variant.Melee,actionPhase=.5f,death=.5f},.1f);
            if(actor.UsingFallbackIdle||actor.CurrentState!=configured.state||actor.CurrentVariant!=configured.variant)throw new Exception("Missing installed motion "+configured.state+" / "+configured.variant);
            foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                if(skin.enabled&&skin.sharedMaterials.Any(m=>m==null||m.shader==null))throw new Exception("Missing installed material");
            actor.SendMessage("OnDestroy",SendMessageOptions.DontRequireReceiver);UnityEngine.Object.DestroyImmediate(parent);
        }
        string output=Environment.GetEnvironmentVariable("FRONTIER_LOCAL_ART_VALIDATION");
        File.WriteAllText(output,"project="+expected+"\nasset="+AssetDatabase.GetAssetPath(asset)+"\nmotions="+asset.motions.Length+"\nBritish-only catalog and all configured variants passed\n");
        Debug.Log("INSTALLED_BRITISH138_PASS motions="+asset.motions.Length);
    }
}
