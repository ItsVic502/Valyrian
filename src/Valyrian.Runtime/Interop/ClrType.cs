using System.Reflection;
using System.Runtime.Loader;
using Valyrian.Diagnostics;

namespace Valyrian.Runtime.Interop;

/// <summary>A .NET type exposed to Valyrian. Calling it constructs an instance; members are its statics.</summary>
public sealed class ClrType : IValyrianCallable
{
    public Type Type { get; }
    public string Name => Type.Name;

    public ClrType(Type type) => Type = type;

    public object? Call(Interpreter interpreter, CallArgs args) => ClrInterop.Construct(Type, args, interpreter);
}

/// <summary>A loaded .NET assembly; <c>asm.TypeName</c> returns the type.</summary>
public sealed class AssemblyModule
{
    private static readonly HashSet<string> ProbeDirectories = new(StringComparer.OrdinalIgnoreCase);
    private static bool _resolverInstalled;

    public Assembly Assembly { get; }
    public string Name => Assembly.GetName().Name ?? "assembly";

    public AssemblyModule(Assembly assembly) => Assembly = assembly;

    public static AssemblyModule Load(string path)
    {
        string full = Path.GetFullPath(path);
        if (!File.Exists(full))
            throw new ValyrianException($"DLL not found: {full}");

        lock (ProbeDirectories)
        {
            ProbeDirectories.Add(Path.GetDirectoryName(full)!);
            if (!_resolverInstalled)
            {
                _resolverInstalled = true;
                AssemblyLoadContext.Default.Resolving += ResolveFromProbeDirectories;
            }
        }

        try
        {
            var asmName = AssemblyName.GetAssemblyName(full);
            var already = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().FullName == asmName.FullName);
            return new AssemblyModule(already ?? AssemblyLoadContext.Default.LoadFromAssemblyPath(full));
        }
        catch (BadImageFormatException)
        {
            throw new ValyrianException($"'{Path.GetFileName(full)}' is not a .NET assembly.");
        }
    }

    private static Assembly? ResolveFromProbeDirectories(AssemblyLoadContext ctx, AssemblyName name)
    {
        string[] dirs;
        lock (ProbeDirectories) dirs = ProbeDirectories.ToArray();
        foreach (var dir in dirs)
        {
            string candidate = Path.Combine(dir, name.Name + ".dll");
            if (File.Exists(candidate)) return ctx.LoadFromAssemblyPath(candidate);
        }
        return null;
    }

    public ClrType? FindType(string name)
    {
        var types = Assembly.GetExportedTypes();
        var match = types.FirstOrDefault(t => string.Equals(t.FullName, name, StringComparison.OrdinalIgnoreCase))
                    ?? types.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        return match == null ? null : new ClrType(match);
    }

    public IEnumerable<string> TypeNames => Assembly.GetExportedTypes().Select(t => t.FullName ?? t.Name).OrderBy(n => n);
}
