using System;
using System.Collections.Generic;
using System.Reflection;

namespace YShared.MethodFinder 
{
    public static class MethodCacheTemplate
    {
        public static string Template(string attributeEntries, string derivedTypeEntries)
        {
            return $@"
using System;
using System.Collections.Generic;
using System.Reflection;

namespace YShared.MethodFinder
{{
    public class MethodCache: IYAttributeCache
    {{
        private static readonly Dictionary<Type, MemberInfo[]> ATTRIBUTES = new()
        {{
            {attributeEntries}
        }};
        private static readonly Dictionary<Type, Type[]> DERIVED_TYPES = new()
        {{
            {derivedTypeEntries}
        }};

        public Dictionary<Type, MemberInfo[]> GetAttributes()
        {{
            return ATTRIBUTES;
        }}

        public Dictionary<Type, Type[]> GetDerivedTypes()
        {{
            return DERIVED_TYPES;
        }}
    }}
}}
";
        }
    }

    public interface IYAttributeCache
    {
        Dictionary<Type, MemberInfo[]> GetAttributes();
        Dictionary<Type, Type[]> GetDerivedTypes();
    }
}
