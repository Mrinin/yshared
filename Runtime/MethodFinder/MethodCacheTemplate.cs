using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace YShared.MethodFinder 
{
    public static class MethodCacheTemplate
    {
        public static string Template(string replace)
        {
            
            return $@"
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace YShared.MethodFinder
{{
    public class MethodCache: IMethodCache
    {{
        private static readonly Dictionary<Type, MethodInfo[]> METHODS = new()
        {{
            {replace}
        }};
        public Dictionary<Type, MethodInfo[]> Get()
        {{
            return METHODS;
        }}
    }}
}}
";
        }
    }

    public interface IMethodCache
    {
        public Dictionary<Type, MethodInfo[]> Get();
    }
}
