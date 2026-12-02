using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [CreateAssetMenu(menuName="Frontier/Skinned unit catalog")]
    public sealed class SkinnedUnitCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string unitId;
            [Tooltip("Empty matches any civilization. An exact civilization entry takes priority.")]
            public string civilization;
            [Min(0),Tooltip("Inclusive first age; zero leaves the lower end unrestricted.")]
            public int minAge;
            [Min(0),Tooltip("Inclusive last age; zero leaves the upper end unrestricted.")]
            public int maxAge;
            public SkinnedUnitAsset asset;
            public SkinnedUnitAsset replaces;
        }

        public Entry[] entries=Array.Empty<Entry>();
        private Dictionary<(string,string,int),SkinnedUnitAsset> resolved;
        private List<Entry> usableEntries;
        static SkinnedUnitCatalog workers;
        static SkinnedUnitCatalog regiments;
        static SkinnedUnitCatalog faces;
        static bool loadedVariants;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInstalledVariants()
        {
            workers=null;
            regiments=null;
            faces=null;
            loadedVariants=false;
        }

        internal static SkinnedUnitAsset ResolveForPresentation(SkinnedUnitCatalog primary,string unitId,string civilization,int age)
        {
            if(!loadedVariants)
            {
                workers=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedWorkers");
                regiments=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedRegiments");
                faces=Resources.Load<SkinnedUnitCatalog>("UnitVisuals/SkinnedFaces179");
                loadedVariants=true;
            }
            var authored=primary?.Resolve(unitId,civilization,age);
            if(authored!=null)
            {
                if(faces!=null)foreach(var entry in faces.entries)
                    if(entry.replaces==authored&&entry.asset!=null)return entry.asset;
                return authored;
            }
            if(unitId is not ("villager" or "indian_villager" or "musketeer"))return null;
            var fallback=unitId=="musketeer"?regiments:workers;
            return fallback?.Resolve(unitId,civilization,age);
        }

        // Callers without player context retain early-game/default-entry behavior.
        public SkinnedUnitAsset Resolve(string unitId,string civilization)=>Resolve(unitId,civilization,1);

        public SkinnedUnitAsset Resolve(string unitId,string civilization,int age)
        {
            if(resolved==null)Rebuild();
            if(string.IsNullOrEmpty(unitId))return null;
            civilization=civilization??"";age=Math.Max(1,age);
            var key=(unitId,civilization,age);
            if(resolved.TryGetValue(key,out var cached))return cached;
            SkinnedUnitAsset best=null;int bestCivilization=-1,bestWidth=int.MaxValue;
            foreach(var entry in usableEntries)
            {
                if(entry.unitId!=unitId&&!(unitId==World.Yoruk&&entry.unitId=="villager"&&entry.civilization=="ottoman"))continue;
                bool common=string.IsNullOrEmpty(entry.civilization);
                if(!common&&entry.civilization!=civilization)continue;
                int first=Math.Max(1,entry.minAge),last=entry.maxAge>0?entry.maxAge:int.MaxValue;
                if(age<first||age>last)continue;
                int civilizationRank=common?0:1,width=last-first;
                if(civilizationRank<bestCivilization||civilizationRank==bestCivilization&&width>bestWidth)continue;
                // Equal specificity deliberately keeps the former last-entry-wins rule.
                best=entry.asset;bestCivilization=civilizationRank;bestWidth=width;
            }
            resolved[key]=best;return best;
        }

        public void Rebuild()
        {
            resolved=new Dictionary<(string,string,int),SkinnedUnitAsset>();
            usableEntries=new List<Entry>();
            var checkedAssets=new Dictionary<SkinnedUnitAsset,bool>();
            foreach(var entry in entries??Array.Empty<Entry>())
            {
                if(entry==null||string.IsNullOrWhiteSpace(entry.unitId)||entry.asset==null)continue;
                if(entry.maxAge>0&&entry.maxAge<Math.Max(1,entry.minAge))continue;
                if(!checkedAssets.TryGetValue(entry.asset,out bool usable))
                {
                    usable=entry.asset.IsUsable(out string reason);checkedAssets.Add(entry.asset,usable);
                    if(!usable)Debug.LogWarning("Skinned unit asset '"+entry.asset.name+"' was skipped: "+reason,this);
                }
                if(usable)usableEntries.Add(entry);
            }
        }

        private void OnEnable()=>resolved=null;
        private void OnValidate()=>resolved=null;
    }
}
