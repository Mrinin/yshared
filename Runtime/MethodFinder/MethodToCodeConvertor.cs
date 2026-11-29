using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace YShared.MethodFinder
{
    public static class MethodToCodeConvertor
    {
        public static string[] ConvertToCode(MethodInfo[] results)
        {
            return results
                .GroupBy(method => new
                {
                    method.DeclaringType,
                    method.Name
                })
                .Select(group => group
                    .OrderByDescending(method => method.GetParameters().Length)
                    .First())
                .Select(method =>
                {
                    string declaringType = GetTypeName(method.DeclaringType);

                    string parameters = string.Join(", ",
                        method.GetParameters()
                            .Select(parameter =>
                                $"typeof({GetTypeName(parameter.ParameterType)})"));

                    string flags = method.IsStatic
                        ? "BindingFlags.Static"
                        : "BindingFlags.Instance";

                    return
                        $"typeof({declaringType}).GetMethod(\"{method.Name}\", " +
                        $"{flags} | BindingFlags.Public | BindingFlags.NonPublic, " +
                        $"null, new Type[] {{ {parameters} }}, null)";
                })
                .ToArray();
        }

        private static string GetTypeName(Type type)
        {
            if (type.IsByRef)
                return GetTypeName(type.GetElementType());

            if (type.IsPointer)
                return GetTypeName(type.GetElementType()) + "*";

            if (type.IsArray)
                return GetTypeName(type.GetElementType()) +
                    "[" + new string(',', type.GetArrayRank() - 1) + "]";

            if (type.IsGenericParameter)
                return type.Name;

            if (type.IsGenericType)
            {
                Type definition = type.GetGenericTypeDefinition();

                string name = definition.FullName
                    .Replace('+', '.');

                name = name.Substring(0, name.IndexOf('`'));

                Type[] arguments = type.GetGenericArguments();

                return name + "<" + string.Join(", ",
                    arguments.Select(GetTypeName)) + ">";
            }

            return type.FullName.Replace('+', '.');
        }
    }
}