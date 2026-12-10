using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class DictionaryMethods
{
    private static readonly Dictionary<string, Func<DictionaryType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["count"] = (instance, args) => new IntegerType(instance.Entries.Count),
        ["isEmpty"] = (instance, args) => new BooleanType(instance.Entries.Count == 0),
        
        ["containsKey"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is IValyrianType key)
                return new BooleanType(instance.Entries.ContainsKey(key));
            return false;
        },

        ["set"] = (instance, args) =>
        {
            if (args.Length > 1 && args[0] is IValyrianType key && args[1] is IValyrianType val)
            {
                instance.Entries[key] = val;
                return VoidType.Instance;
            }
            throw new ArgumentException("Method 'set' expects (key, value) arguments.");
        },

        ["clear"] = (instance, args) =>
        {
            instance.Entries.Clear();
            return VoidType.Instance;
        }
    };

    public static bool TryExecuteMethod(DictionaryType instance, string methodName, object?[] args, out object? result)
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