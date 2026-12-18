using System.Collections;
using Valyrian.Ast;

namespace Valyrian.Runtime;

/// <summary>Arguments of a call: positional values plus optional named values.</summary>
public readonly struct CallArgs
{
    public object?[] Positional { get; }
    public IReadOnlyDictionary<string, object?>? Named { get; }

    public CallArgs(object?[] positional, IReadOnlyDictionary<string, object?>? named = null)
    {
        Positional = positional;
        Named = named is { Count: > 0 } ? named : null;
    }

    public static CallArgs None => new(Array.Empty<object?>());
    public static CallArgs Of(params object?[] positional) => new(positional);
    public int Count => Positional.Length;
}

/// <summary>Anything that can be called with <c>name(args)</c>.</summary>
public interface IValyrianCallable
{
    string Name { get; }
    object? Call(Interpreter interpreter, CallArgs args);
}

/// <summary>Immutable tuple value.</summary>
public sealed class ValyrianTuple : IReadOnlyList<object?>
{
    private readonly object?[] _items;
    public ValyrianTuple(IEnumerable<object?> items) => _items = items.ToArray();

    public object? this[int index] => _items[index];
    public int Count => _items.Length;
    public IEnumerator<object?> GetEnumerator() => ((IEnumerable<object?>)_items).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();
}

public sealed class ValyrianClass : IValyrianCallable
{
    public string Name { get; }
    public ValyrianClass? Base { get; }
    public Scope Closure { get; }
    public Dictionary<string, ValyrianFunction> Methods { get; } = new();
    public List<DeclarationNode> FieldDeclarations { get; } = new();

    public ValyrianClass(string name, ValyrianClass? baseClass, Scope closure)
    {
        Name = name;
        Base = baseClass;
        Closure = closure;
    }

    public ValyrianFunction? FindMethod(string name)
    {
        for (var c = this; c != null; c = c.Base)
            if (c.Methods.TryGetValue(name, out var m)) return m;
        return null;
    }

    public bool IsSubclassOf(string name)
    {
        for (var c = this; c != null; c = c.Base)
            if (c.Name == name) return true;
        return false;
    }

    public object? Call(Interpreter interpreter, CallArgs args) => interpreter.Instantiate(this, args);
}

public sealed class ValyrianInstance
{
    public ValyrianClass Class { get; }
    public Dictionary<string, object?> Fields { get; } = new();
    public ValyrianInstance(ValyrianClass cls) => Class = cls;
}

public sealed class ValyrianFunction : IValyrianCallable
{
    public FunctionDeclNode? Declaration { get; }
    public LambdaNode? Lambda { get; }
    public Scope Closure { get; }
    public ValyrianInstance? BoundTo { get; }
    public string Name => Declaration?.Name ?? "<lambda>";

    public ValyrianFunction(FunctionDeclNode decl, Scope closure, ValyrianInstance? boundTo = null)
    {
        Declaration = decl;
        Closure = closure;
        BoundTo = boundTo;
    }

    public ValyrianFunction(LambdaNode lambda, Scope closure)
    {
        Lambda = lambda;
        Closure = closure;
    }

    public ValyrianFunction Bind(ValyrianInstance instance) =>
        Declaration != null ? new ValyrianFunction(Declaration, Closure, instance) : this;

    public object? Call(Interpreter interpreter, CallArgs args) => interpreter.CallFunction(this, args);
}

/// <summary>A function implemented in C#.</summary>
public sealed class NativeFunction : IValyrianCallable
{
    private readonly Func<Interpreter, CallArgs, object?> _impl;
    public string Name { get; }

    public NativeFunction(string name, Func<Interpreter, CallArgs, object?> impl)
    {
        Name = name;
        _impl = impl;
    }

    public object? Call(Interpreter interpreter, CallArgs args) => _impl(interpreter, args);
}
