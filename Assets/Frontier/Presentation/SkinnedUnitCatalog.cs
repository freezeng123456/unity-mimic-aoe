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
            public SkinnedUnitAsset asset;
        }

        public Entry[] entries=Array.Empty<Entry>();
        private Dictionary<string,SkinnedUnitAsset> resolved;

        public SkinnedUnitAsset Resolve(string unitId,string civilization)
        {
            if(resolved==null)Rebuild();
            if(string.IsNullOrEmpty(unitId))return null;
            if(!string.IsNullOrEmpty(civilization)&&resolved.TryGetValue(Key(unitId,civilization),out var exact))return exact;
            return resolved.TryGetValue(Key(unitId,""),out var common)?common:null;
        }

        public void Rebuild()
        {
            resolved=new Dictionary<string,SkinnedUnitAsset>(StringComparer.Ordinal);
            var checkedAssets=new Dictionary<SkinnedUnitAsset,bool>();
            foreach(var entry in entries??Array.Empty<Entry>())
            {
                if(entry==null||string.IsNullOrWhiteSpace(entry.unitId)||entry.asset==null)continue;
                if(!checkedAssets.TryGetValue(entry.asset,out bool usable))
                {
                    usable=entry.asset.IsUsable(out string reason);checkedAssets.Add(entry.asset,usable);
                    if(!usable)Debug.LogWarning("Skinned unit asset '"+entry.asset.name+"' was skipped: "+reason,this);
                }
                if(usable)resolved[Key(entry.unitId,entry.civilization??"")]=entry.asset;
            }
        }

        private static string Key(string unitId,string civilization)=>unitId+"\n"+civilization;
        private void OnEnable()=>resolved=null;
        private void OnValidate()=>resolved=null;
    }
}
