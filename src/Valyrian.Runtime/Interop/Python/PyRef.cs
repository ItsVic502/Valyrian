namespace Valyrian.Runtime.Interop.Python;

/// <summary>
/// A reference to an object that lives inside the Python worker process
/// (a module, a function, a numpy array, ...). Plain data is copied instead.
/// </summary>
public sealed class PyRef : IValyrianCallable
{
    public long Handle { get; }
    public int Generation { get; }
    public string TypeName { get; }
    public string Repr { get; }
    public bool IsCallable { get; }

    public string Name => TypeName;

    public PyRef(long handle, int generation, string typeName, string repr, bool isCallable)
    {
        Handle = handle;
        Generation = generation;
        TypeName = typeName;
        Repr = repr;
        IsCallable = isCallable;
    }

    public object? Call(Interpreter interpreter, CallArgs args) => PythonHost.Shared.Call(this, args);

    public override string ToString() => Repr;
}
