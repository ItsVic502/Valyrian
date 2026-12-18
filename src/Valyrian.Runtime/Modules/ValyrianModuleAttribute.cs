namespace Valyrian.Runtime.Modules;

/// <summary>
/// Marks a public static class as (part of) a Valyrian package, loadable with <c>loads n:Name</c>.
/// Several classes may share one package name; their public static members are merged.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class ValyrianModuleAttribute : Attribute
{
    public string Name { get; }
    public string[] Aliases { get; init; } = Array.Empty<string>();
    public string? Description { get; init; }

    /// <summary>
    /// Unsafe packages can run arbitrary code (bridges, processes) and are
    /// refused when the interpreter runs with interop disabled.
    /// </summary>
    public bool Unsafe { get; init; }

    public ValyrianModuleAttribute(string name) => Name = name;
}
