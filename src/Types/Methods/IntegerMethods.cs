using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class IntegerMethods
{
    private static readonly Dictionary<string, Func<IntegerType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["abs"] = (instance, args) => new IntegerType(Math.Abs(instance.Value)),
        ["sign"] = (instance, args) => new IntegerType(Math.Sign(instance.Value)),
        
        ["min"] = (instance, args) => 
        {
            if (args.Length > 0 && args[0] is int other)
                return new IntegerType(Math.Min(instance.Value, other));
            throw new ArgumentException("Method 'min' expects an integer argument.");
        },
        
        ["max"] = (instance, args) => 
        {
            if (args.Length > 0 && args[0] is int other)
                return new IntegerType(Math.Max(instance.Value, other));
            throw new ArgumentException("Method 'max' expects an integer argument.");
        },

        ["clamp"] = (instance, args) =>
        {
            if (args.Length > 1 && args[0] is int min && args[1] is int max)
            {
                int val = Math.Clamp(instance.Value, min, max);
                return new IntegerType(val);
            }
            throw new ArgumentException("Method 'clamp' expects (min, max) integer arguments.");
        },

        ["pow"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int exp)
            {
                return new IntegerType((int)Math.Pow(instance.Value, exp));
            }
            throw new ArgumentException("Method 'pow' expects an integer exponent.");
        },

        ["mod"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int divisor)
            {
                if (divisor == 0) throw new DivideByZeroException();
                return new IntegerType(instance.Value % divisor);
            }
            throw new ArgumentException("Method 'mod' expects a divisor argument.");
        },

        // Bitwise operations.
        ["bitAnd"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int other)
                return new IntegerType(instance.Value & other);
            throw new ArgumentException("Method 'bitAnd' expects an integer argument.");
        },

        ["bitOr"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int other)
                return new IntegerType(instance.Value | other);
            throw new ArgumentException("Method 'bitOr' expects an integer argument.");
        },

        ["bitXor"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int other)
                return new IntegerType(instance.Value ^ other);
            throw new ArgumentException("Method 'bitXor' expects an integer argument.");
        },

        ["bitNot"] = (instance, args) => new IntegerType(~instance.Value),

        ["shiftLeft"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int count)
                return new IntegerType(instance.Value << count);
            throw new ArgumentException("Method 'shiftLeft' expects a count argument.");
        },

        ["shiftRight"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is int count)
                return new IntegerType(instance.Value >> count);
            throw new ArgumentException("Method 'shiftRight' expects a count argument.");
        }
    };

    public static bool TryExecuteMethod(IntegerType instance, string methodName, object?[] args, out object? result)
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