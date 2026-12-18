using Valyrian.Diagnostics;

namespace Valyrian.Runtime;

public sealed class Variable
{
    public object? Value;
    /// <summary>Declared type; null means dynamic (<c>dyn</c>).</summary>
    public string? Type;
}

public sealed class Scope
{
    private readonly Dictionary<string, Variable> _vars = new();
    public Scope? Parent { get; }

    /// <summary>The instance bound to <c>@field</c> accesses inside a method.</summary>
    public ValyrianInstance? This { get; set; }

    public Scope(Scope? parent = null)
    {
        Parent = parent;
        This = parent?.This;
    }

    public void Declare(string name, object? value, string? type = null) =>
        _vars[name] = new Variable { Value = value, Type = type };

    public bool TryFind(string name, out Variable variable)
    {
        for (var e = this; e != null; e = e.Parent)
            if (e._vars.TryGetValue(name, out variable!)) return true;
        variable = null!;
        return false;
    }

    public IEnumerable<string> VisibleNames()
    {
        var seen = new HashSet<string>();
        for (var e = this; e != null; e = e.Parent)
            foreach (var k in e._vars.Keys)
                if (seen.Add(k)) yield return k;
    }
}
