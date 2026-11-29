using System;
using System.Collections.Generic;
using UnityEngine;

namespace YShared
{
    
    [CreateAssetMenu(fileName = "YSharedConfigScriptableObject", menuName = "Scriptable Objects/YSharedConfigScriptableObject")]
    public class YSharedConfigScriptableObject : ScriptableObject
    {
        static YSharedConfigScriptableObject global;
        public static YSharedConfigScriptableObject Global
        {
            get
            {
                if (global == null)
                {
                    global = Resources.Load<YSharedConfigScriptableObject>("YSharedConfiguration");
                    if (global == null)
                    {
                        throw new Exception("No YSharedConfiguration in Resources root!");
                    }
                }

                return global;
            }
        }

        [Header("Method Finder")]
        public bool ForceCacheInEditor;
        public string GeneratedCacheScriptAssembly = "Assembly-CSharp";
        public string GeneratedCacheScriptFileLocation = "Scripts/YSharedMethodFinderLookupCache.cs";

        public string GetGeneratedCacheScriptFileLocation()
        {
            if (GeneratedCacheScriptFileLocation.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                return GeneratedCacheScriptFileLocation;
            }

            return GeneratedCacheScriptFileLocation + ".cs";
        }

        [Tooltip("The following attributes are cached on building the game.")]
        public List<string> CacheMethodsWithAttributes;
        public List<string> CacheTypesDerivedFrom = new List<string>();
    }

}