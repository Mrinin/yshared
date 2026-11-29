using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Codice.CM.SEIDInfo;
using UnityEditor;
using UnityEngine;


namespace YShared.MethodFinder
{
    public static class MethodFinder
    {
        public static MethodInfo[] FindMethodsWithAttribute<Att>() where Att : Attribute
        {
            if (YShared.YSharedConfigScriptableObject.Global.ForceCacheInEditor)
            {
                return Find<Att>();
            }

            #if UNITY_EDITOR
            return FindAndRegisterInEditor<Att>();
            #else
            return Find<Att>();
            #endif
        }

        #if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/Yshared/Build Method Finder Cache")]
        public static void Build()
        {
            var cfg = YShared.YSharedConfigScriptableObject.Global;
            List<string> DictionaryStringElements = new();

            for (int i = 0; i < cfg.CacheMethodsWithAttributes.Count; i++)
            {
                string attr_str = cfg.CacheMethodsWithAttributes[i];
                Type t =  Type.GetType(attr_str);

                MethodInfo[] results = TypeCache.GetMethodsWithAttribute(t).ToArray();

                if (results.Length > 0)
                {
                    StringBuilder method_string_array = new();

                    method_string_array.Append($"{{ typeof({t.ToString()}), new MethodInfo [] {{");

                    string[] string_methods = MethodToCodeConvertor.ConvertToCode(results);

                    string combined = string.Join(", ", string_methods);
                    method_string_array.Append(combined);
                    method_string_array.Append($"}} }}");

                    DictionaryStringElements.Add(method_string_array.ToString());
                }
            }

            string final_dictionary_string = string.Join(", \n", DictionaryStringElements);

            string final_string = MethodCacheTemplate.Template(final_dictionary_string);

            string path = Path.Combine(Application.dataPath, YSharedConfigScriptableObject.Global.GetGeneratedCacheScriptFileLocation());

            Directory.CreateDirectory(Path.GetDirectoryName(path));

            File.WriteAllText(path, final_string);
        }
    
        private static MethodInfo[] FindAndRegisterInEditor<Att>() where Att : Attribute
        {
            var result = UnityEditor.TypeCache
                .GetMethodsWithAttribute<Att>()
                .ToArray();

            string assemby_name = typeof(Att).AssemblyQualifiedName;
            var cfg = YShared.YSharedConfigScriptableObject.Global;

            if (result.Length > 0 && !cfg.CacheMethodsWithAttributes.Contains(assemby_name))
            {
                cfg.CacheMethodsWithAttributes.Add(assemby_name);
                EditorUtility.SetDirty(cfg);
            }
            if (result.Length == 0 && cfg.CacheMethodsWithAttributes.Contains(assemby_name))
            {
                cfg.CacheMethodsWithAttributes.Remove(assemby_name);
                EditorUtility.SetDirty(cfg);
            }

            return result.ToArray();
        }
        #endif


        private static IMethodCache methodCache;

        public static IMethodCache MethodCache
        {
            get
            {
                if (methodCache == null)
                {
                    Type type = Type.GetType(
                        $"YShared.MethodFinder.MethodCache, {YShared.YSharedConfigScriptableObject.Global.GeneratedCacheScriptAssembly}"
                    );

                    if (type == null)
                        throw new TypeLoadException("Generated MethodCache type could not be found.");

                    methodCache = (IMethodCache)Activator.CreateInstance(type);
                }

                return methodCache;
            }
        }

        private static MethodInfo[] Find<Att>() where Att : Attribute
        {
            return MethodCache.Get().TryGetValue(typeof(Att), out MethodInfo[] methods)
                ? methods
                : Array.Empty<MethodInfo>();
        }

        private static MethodInfo[] Find(Type Att)
        {
            return MethodCache.Get().TryGetValue(Att, out MethodInfo[] methods)
                ? methods
                : Array.Empty<MethodInfo>();
        }


    }

}