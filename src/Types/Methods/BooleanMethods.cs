using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class BooleanMethods
{
    private static readonly Dictionary<string, Func<BooleanType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["not"] = (instance, args) => new BooleanType(!instance.Value),
        
        ["and"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is bool other)
                return new BooleanType(instance.Value && other);
            throw new ArgumentException("Method 'and' expects a boolean argument.");
        },

        ["or"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is bool other)
                return new BooleanType(instance.Value || other);
            throw new ArgumentException("Method 'or' expects a boolean argument.");
        },

        ["xor"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is bool other)
                return new BooleanType(instance.Value ^ other);
            throw new ArgumentException("Method 'xor' expects a boolean argument.");
        },

        ["equals"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is bool other)
                return new BooleanType(instance.Value == other);
            return false;
        }
    };

    public static bool TryExecuteMethod(BooleanType instance, string methodName, object?[] args, out object? result)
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