using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class InstanceMethods
{
    private static readonly Dictionary<string, Func<InstanceType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["className"] = (instance, args) => new StringType(instance.ClassName),
        
        ["hasField"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is string fieldName)
                return instance.HasField(fieldName);
            return false;
        },

        ["getField"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is string fieldName)
                return instance.GetField(fieldName);
            throw new ArgumentException("Method 'getField' expects a field name argument.");
        },

        ["setField"] = (instance, args) =>
        {
            if (args.Length > 1 && args[0] is string fieldName)
            {
                instance.SetField(fieldName, args[1]);
                return VoidType.Instance;
            }
            throw new ArgumentException("Method 'setField' expects (fieldName, value) arguments.");
        }
    };

    public static bool TryExecuteMethod(InstanceType instance, string methodName, object?[] args, out object? result)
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