using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class ListMethods
{
    private static readonly Dictionary<string, Func<ListType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["count"] = (instance, args) => new IntegerType(instance.Elements.Count),
        ["isEmpty"] = (instance, args) => new BooleanType(instance.Elements.Count == 0),
        
        ["get"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int index)
            {
                if (index < 0 || index >= instance.Elements.Count)
                    throw new ArgumentOutOfRangeException("Index out of range.");
                return instance.Elements[index];
            }
            throw new ArgumentException("Method 'get' expects an integer index.");
        },

        ["add"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is IValyrianType item)
            {
                instance.Elements.Add(item);
                return VoidType.Instance;
            }
            throw new ArgumentException("Method 'add' expects an item argument.");
        },

        ["clear"] = (instance, args) =>
        {
            instance.Elements.Clear();
            return VoidType.Instance;
        }
    };

    public static bool TryExecuteMethod(ListType instance, string methodName, object?[] args, out object? result)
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