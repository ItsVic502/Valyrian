using System.Linq.Expressions;
using Valyrian.Diagnostics;

namespace Valyrian.Runtime.Interop;

/// <summary>Turns Valyrian functions and lambdas into .NET delegates (Func&lt;&gt;, Action&lt;&gt;, Comparison&lt;&gt;, ...).</summary>
public static class DelegateBridge
{
    public static Delegate Create(Type delegateType, IValyrianCallable fn, Interpreter interpreter)
    {
        var invoke = delegateType.GetMethod("Invoke")
                     ?? throw new ValyrianException($"{delegateType.Name} is not a delegate type.");

        var parameters = invoke.GetParameters()
            .Select(p => Expression.Parameter(p.ParameterType, p.Name))
            .ToArray();

        var boxed = Expression.NewArrayInit(typeof(object),
            parameters.Select(p => (Expression)Expression.Convert(p, typeof(object))));

        Expression call = Expression.Call(
            typeof(DelegateBridge).GetMethod(nameof(InvokeCallable))!,
            Expression.Constant(fn, typeof(IValyrianCallable)),
            Expression.Constant(interpreter),
            boxed);

        Expression body = invoke.ReturnType == typeof(void)
            ? call
            : Expression.Call(
                typeof(DelegateBridge).GetMethod(nameof(CastResult))!.MakeGenericMethod(invoke.ReturnType),
                call,
                Expression.Constant(interpreter));

        return Expression.Lambda(delegateType, body, parameters).Compile();
    }

    public static object? InvokeCallable(IValyrianCallable fn, Interpreter interpreter, object?[] args) =>
        fn.Call(interpreter, new CallArgs(args.Select(ClrInterop.Normalize).ToArray()));

    public static T CastResult<T>(object? value, Interpreter interpreter)
    {
        if (ClrInterop.TryConvert(value, typeof(T), interpreter, out var converted, out _))
            return (T)converted!;
        throw new ValyrianException(
            $"The callback returned {ValueFormatter.TypeName(value)} but {typeof(T).Name} was expected.");
    }
}
