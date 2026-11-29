using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor.Build;


#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
#endif

namespace YShared.MethodFinder
{
    public static class MethodFinder
    {
        public static MemberInfo[] FindWithAttribute<Att>() where Att : Attribute
        {
            return FindWithAttribute<Att, MemberInfo>();
        }

        public static TInfo[] FindWithAttribute<Att, TInfo>()
            where Att : Attribute
            where TInfo : MemberInfo
        {
            var cfg = YShared.YSharedConfigScriptableObject.Global;

#if UNITY_EDITOR
            if (!cfg.ForceCacheInEditor)
            {
                return FindAndRegisterInEditor<Att>().OfType<TInfo>().ToArray();
            }
#endif

            return GetAttributeInfos<TInfo>(typeof(Att));
        }

        public static Type[] FindDerivedFrom<TBase>()
        {
            return FindDerivedFrom(typeof(TBase));
        }

        public static Type[] FindDerivedFrom(Type baseType)
        {
            if (baseType == null)
            {
                throw new ArgumentNullException(nameof(baseType));
            }

            var cfg = YShared.YSharedConfigScriptableObject.Global;

#if UNITY_EDITOR
            if (!cfg.ForceCacheInEditor)
            {
                return FindAndRegisterDerivedFromInEditor(baseType);
            }
#endif

            return MethodCache.GetDerivedTypes().TryGetValue(baseType, out Type[] types)
                ? types
                : Array.Empty<Type>();
        }

#if UNITY_EDITOR
        
        [UnityEditor.MenuItem("Tools/Yshared/Build Method Finder Cache")]
        public static void Build()
        {
            var cfg = YShared.YSharedConfigScriptableObject.Global;
            List<string> attributeEntries = new();

            foreach (string attributeName in cfg.CacheMethodsWithAttributes ?? new List<string>())
            {
                Type attributeType = GetConfiguredType(attributeName);

                MethodInfo[] methods = TypeCache.GetMethodsWithAttribute(attributeType).ToArray();
                FieldInfo[] fields = TypeCache.GetFieldsWithAttribute(attributeType).ToArray();
                PropertyInfo[] properties = GetPropertiesWithAttribute(attributeType);
                Type[] types = TypeCache.GetTypesWithAttribute(attributeType).ToArray();

                string[] memberExpressions = MethodToCodeConvertor.ConvertToCode(methods)
                    .Concat(MethodToCodeConvertor.ConvertToCode(fields))
                    .Concat(MethodToCodeConvertor.ConvertToCode(properties))
                    .Concat(MethodToCodeConvertor.ConvertToCode(types))
                    .ToArray();

                if (memberExpressions.Length > 0)
                {
                    string attributeExpression =
                        MethodToCodeConvertor.ConvertToCode(new[] { attributeType })[0];
                    attributeEntries.Add(
                        $"{{ {attributeExpression}, new MemberInfo[] {{ {string.Join(", ", memberExpressions)} }} }}");
                }
            }

            List<string> derivedTypeEntries = new();
            foreach (string baseTypeName in cfg.CacheTypesDerivedFrom ?? new List<string>())
            {
                Type baseType = GetConfiguredType(baseTypeName);
                Type[] derivedTypes = TypeCache.GetTypesDerivedFrom(baseType).ToArray();

                if (derivedTypes.Length > 0)
                {
                    string baseTypeExpression =
                        MethodToCodeConvertor.ConvertToCode(new[] { baseType })[0];
                    string[] typeExpressions = MethodToCodeConvertor.ConvertToCode(derivedTypes);
                    derivedTypeEntries.Add(
                        $"{{ {baseTypeExpression}, new Type[] {{ {string.Join(", ", typeExpressions)} }} }}");
                }
            }

            string finalString = MethodCacheTemplate.Template(
                string.Join(",\n", attributeEntries),
                string.Join(",\n", derivedTypeEntries));

            string path = Path.Combine(
                Application.dataPath,
                cfg.GetGeneratedCacheScriptFileLocation());

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, finalString);
        }

        private static MemberInfo[] FindAndRegisterInEditor<Att>() where Att : Attribute
        {
            MemberInfo[] results = TypeCache.GetMethodsWithAttribute<Att>()
                .Cast<MemberInfo>()
                .Concat(TypeCache.GetFieldsWithAttribute<Att>())
                .Concat(GetPropertiesWithAttribute(typeof(Att)))
                .Concat(TypeCache.GetTypesWithAttribute<Att>())
                .ToArray();

            var cfg = YShared.YSharedConfigScriptableObject.Global;
            cfg.CacheMethodsWithAttributes ??= new List<string>();

            if (UpdateRegisteredTypes(
                cfg.CacheMethodsWithAttributes,
                typeof(Att),
                results.Length > 0))
            {
                EditorUtility.SetDirty(cfg);
            }

            return results;
        }

        private static Type[] FindAndRegisterDerivedFromInEditor(Type baseType)
        {
            Type[] results = TypeCache.GetTypesDerivedFrom(baseType).ToArray();

            var cfg = YShared.YSharedConfigScriptableObject.Global;
            cfg.CacheTypesDerivedFrom ??= new List<string>();

            if (UpdateRegisteredTypes(cfg.CacheTypesDerivedFrom, baseType, results.Length > 0))
            {
                EditorUtility.SetDirty(cfg);
            }

            return results;
        }

        private static bool UpdateRegisteredTypes(
            List<string> registeredTypes,
            Type type,
            bool shouldRegister)
        {
            string typeName = type.AssemblyQualifiedName;
            bool containsType = registeredTypes.Contains(typeName);

            if (shouldRegister && !containsType)
            {
                registeredTypes.Add(typeName);
                return true;
            }

            if (!shouldRegister && containsType)
            {
                registeredTypes.Remove(typeName);
                return true;
            }

            return false;
        }

        private static PropertyInfo[] GetPropertiesWithAttribute(Type attributeType)
        {
            const BindingFlags flags = BindingFlags.Public
                | BindingFlags.NonPublic
                | BindingFlags.Static
                | BindingFlags.Instance
                | BindingFlags.DeclaredOnly;

            return AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .SelectMany(type => type.GetProperties(flags))
                .Where(property => property.IsDefined(attributeType, true))
                .ToArray();
        }
#endif

        private static Type GetConfiguredType(string typeName)
        {
            Type type = Type.GetType(typeName);
            if (type == null)
            {
                throw new TypeLoadException($"Could not load configured Method Finder type '{typeName}'.");
            }

            return type;
        }

        private static IYAttributeCache methodCache;

        public static IYAttributeCache MethodCache
        {
            get
            {
                if (methodCache == null)
                {
                    Type type = Type.GetType(
                        $"YShared.MethodFinder.MethodCache, {YShared.YSharedConfigScriptableObject.Global.GeneratedCacheScriptAssembly}"
                    );

                    if (type == null)
                    {
                        throw new TypeLoadException("Generated MethodCache type could not be found.");
                    }

                    methodCache = (IYAttributeCache)Activator.CreateInstance(type);
                }

                return methodCache;
            }
        }

        private static TInfo[] GetAttributeInfos<TInfo>(Type attributeType)
            where TInfo : MemberInfo
        {
            return MethodCache.GetAttributes().TryGetValue(attributeType, out MemberInfo[] members)
                ? members.OfType<TInfo>().ToArray()
                : Array.Empty<TInfo>();
        }
    }

    #if UNITY_EDITOR
    public class MethodFinderPreprocessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            MethodFinder.Build();
        }
    }
    #endif
}
