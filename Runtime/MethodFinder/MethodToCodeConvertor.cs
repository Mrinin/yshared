using System;
using System.Linq;
using System.Reflection;

namespace YShared.MethodFinder
{
    public static class MethodToCodeConvertor
    {
        public static string[] ConvertToCode(MethodInfo[] results)
        {
            return results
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

        public static string[] ConvertToCode(FieldInfo[] results)
        {
            return results
                .Select(field =>
                {
                    string declaringType = GetTypeName(field.DeclaringType);
                    string flags = field.IsStatic
                        ? "BindingFlags.Static"
                        : "BindingFlags.Instance";

                    return
                        $"typeof({declaringType}).GetField(\"{field.Name}\", " +
                        $"{flags} | BindingFlags.Public | BindingFlags.NonPublic)";
                })
                .ToArray();
        }

        public static string[] ConvertToCode(PropertyInfo[] results)
        {
            return results
                .Select(property =>
                {
                    string declaringType = GetTypeName(property.DeclaringType);
                    bool isStatic = property.GetAccessors(true).Any(accessor => accessor.IsStatic);
                    string flags = isStatic
                        ? "BindingFlags.Static"
                        : "BindingFlags.Instance";
                    string indexParameters = string.Join(", ",
                        property.GetIndexParameters()
                            .Select(parameter =>
                                $"typeof({GetTypeName(parameter.ParameterType)})"));

                    return
                        $"typeof({declaringType}).GetProperty(\"{property.Name}\", " +
                        $"{flags} | BindingFlags.Public | BindingFlags.NonPublic, " +
                        $"null, typeof({GetTypeName(property.PropertyType)}), " +
                        $"new Type[] {{ {indexParameters} }}, null)";
                })
                .ToArray();
        }

        public static string[] ConvertToCode(Type[] results)
        {
            return results
                .Select(type => $"typeof({GetTypeName(type)})")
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

                if (type.IsGenericTypeDefinition)
                {
                    return name + "<" + new string(',', arguments.Length - 1) + ">";
                }

                return name + "<" + string.Join(", ",
                    arguments.Select(GetTypeName)) + ">";
            }

            return type.FullName.Replace('+', '.');
        }
    }
}