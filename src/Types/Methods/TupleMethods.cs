using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class TupleMethods
{
    private static readonly Dictionary<string, Func<TupleType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["count"] = (instance, args) => new IntegerType(instance.Elements.Count),
        
        ["get"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int index)
            {
                if (index < 0 || index >= instance.Elements.Count)
                    throw new ArgumentOutOfRangeException("Tuple index out of range.");
                return instance.Elements[index];
            }
            throw new ArgumentException("Method 'get' expects an integer index.");
        },

        ["toList"] = (instance, args) => new ListType("object", instance.Elements)
    };

    public static bool TryExecuteMethod(TupleType instance, string methodName, object?[] args, out object? result)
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