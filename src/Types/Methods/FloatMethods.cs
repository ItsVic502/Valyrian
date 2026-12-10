using System;
using System.Collections.Generic;

namespace Valyrian.Types.Methods;

public static class FloatMethods
{
    private static readonly Dictionary<string, Func<FloatType, object?[], object?>> Methods = new(StringComparer.Ordinal)
    {
        ["abs"] = (instance, args) => new FloatType(Math.Abs(instance.Value)),
        ["sign"] = (instance, args) => new FloatType(Math.Sign(instance.Value)),

        ["min"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is double other)
                return new FloatType(Math.Min(instance.Value, other));
            throw new ArgumentException("Method 'min' expects a float argument.");
        },

        ["max"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is double other)
                return new FloatType(Math.Max(instance.Value, other));
            throw new ArgumentException("Method 'max' expects a float argument.");
        },

        ["clamp"] = (instance, args) =>
        {
            if (args.Length > 1 && args[0] is double min && args[1] is double max)
                return new FloatType(Math.Clamp(instance.Value, min, max));
            throw new ArgumentException("Method 'clamp' expects (min, max) float arguments.");
        },

        ["floor"] = (instance, args) => new FloatType(Math.Floor(instance.Value)),
        ["ceil"] = (instance, args) => new FloatType(Math.Ceiling(instance.Value)),

        ["round"] = (instance, args) =>
        {
            int digits = (args.Length > 0 && args[0] is int d) ? d : 0;
            return new FloatType(Math.Round(instance.Value, digits));
        },

        ["truncate"] = (instance, args) => new FloatType(Math.Truncate(instance.Value)),
        ["sqrt"] = (instance, args) => new FloatType(Math.Sqrt(instance.Value)),

        ["pow"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is double exp)
                return new FloatType(Math.Pow(instance.Value, exp));
            throw new ArgumentException("Method 'pow' expects a float exponent.");
        },

        ["mod"] = (instance, args) =>
        {
            if (args.Length > 0 && args[0] is double div)
                return new FloatType(instance.Value % div);
            throw new ArgumentException("Method 'mod' expects a divisor argument.");
        },

        ["sin"] = (instance, args) => new FloatType(Math.Sin(instance.Value)),
        ["cos"] = (instance, args) => new FloatType(Math.Cos(instance.Value)),
        ["tan"] = (instance, args) => new FloatType(Math.Tan(instance.Value)),

        ["asin"] = (instance, args) => new FloatType(Math.Asin(instance.Value)),
        ["acos"] = (instance, args) => new FloatType(Math.Acos(instance.Value)),
        ["atan"] = (instance, args) => new FloatType(Math.Atan(instance.Value)),

        ["exp"] = (instance, args) => new FloatType(Math.Exp(instance.Value)),
        ["log"] = (instance, args) => new FloatType(Math.Log(instance.Value)),
        ["log10"] = (instance, args) => new FloatType(Math.Log10(instance.Value)),

        ["isNaN"] = (instance, args) => double.IsNaN(instance.Value),
        ["isFinite"] = (instance, args) => double.IsFinite(instance.Value),
        ["isInfinite"] = (instance, args) => double.IsInfinity(instance.Value)
    };

    public static bool TryExecuteMethod(FloatType instance, string methodName, object?[] args, out object? result)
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