using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class StringMethods
{
    private static readonly Dictionary<string, Func<StringType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["length"] = (instance, args) => instance.Value.Length,
        ["isEmpty"] = (instance, args) => instance.Value.Length == 0,
        ["toUpper"] = (instance, args) => new StringType(instance.Value.ToUpperInvariant()),
        ["toLower"] = (instance, args) => new StringType(instance.Value.ToLowerInvariant()),
        ["trim"] = (instance, args) => new StringType(instance.Value.Trim()),
        ["contains"] = (instance, args) => 
        {
            if (args.Length > 0 && args[0] is string search)
                return instance.Value.Contains(search);
            return false;
        },
        ["replace"] = (instance, args) =>
        {
            if (args.Length > 1 && args[0] is string oldVal && args[1] is string newVal)
                return new StringType(instance.Value.Replace(oldVal, newVal));
            return instance;
        }
    };

    public static bool TryExecuteMethod(StringType instance, string methodName, object?[] args, out object? result)
    {
        if (Methods.TryGetValue(methodName, out var method))
        {
            result = method(instance, args);
            return true;
        }

        result = null;
        return false;
    }
}