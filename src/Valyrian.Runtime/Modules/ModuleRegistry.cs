using System.Reflection;

namespace Valyrian.Runtime.Modules;

public sealed class ModuleInfo
{
    public required string Name { get; init; }
    public List<string> Aliases { get; } = new();
    public List<Type> Types { get; } = new();
    public string? Description { get; set; }
    public bool Unsafe { get; set; }
}

/// <summary>A loaded package: static members of one or more C# classes.</summary>
public sealed class ModuleValue
{
    public ModuleInfo Info { get; }
    public ModuleValue(ModuleInfo info) => Info = info;
    public string Name => Info.Name;
    public IReadOnlyList<Type> Types => Info.Types;
}

/// <summary>Discovers and stores the packages available to <c>loads n:...</c>.</summary>
public sealed class ModuleRegistry
{
    private readonly Dictionary<string, ModuleInfo> _byName = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<ModuleInfo> All => _byName.Values.Distinct().OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Registers every <see cref="ValyrianModuleAttribute"/> class found in the assembly.</summary>
    public ModuleRegistry RegisterAssembly(Assembly assembly)
    {
        foreach (var type in assembly.GetTypes())
        {
            if (type.GetCustomAttribute<ValyrianModuleAttribute>() is { } attr)
                Register(type, attr);
        }
        return this;
    }

    public void Register(Type type) =>
        Register(type, type.GetCustomAttribute<ValyrianModuleAttribute>()
                       ?? throw new ArgumentException($"{type.Name} has no [ValyrianModule] attribute."));

    private void Register(Type type, ValyrianModuleAttribute attr)
    {
        if (!_byName.TryGetValue(attr.Name, out var info))
        {
            info = new ModuleInfo { Name = attr.Name };
            _byName[attr.Name] = info;

            // docs refer to packages as FooModule.method(), so every package also answers to FooModule
            var aliases = attr.Aliases.Append(attr.Name + "Module");
            foreach (var alias in aliases)
            {
                info.Aliases.Add(alias);
                _byName[alias] = info;
            }
        }
        else
        {
            foreach (var alias in attr.Aliases)
            {
                if (!info.Aliases.Contains(alias, StringComparer.OrdinalIgnoreCase))
                {
                    info.Aliases.Add(alias);
                    _byName[alias] = info;
                }
            }
        }

        if (!info.Types.Contains(type)) info.Types.Add(type);
        info.Description ??= attr.Description;
        info.Unsafe |= attr.Unsafe;
    }

    public bool TryGet(string name, out ModuleInfo info) => _byName.TryGetValue(name, out info!);

    /// <summary>Closest package names, for "did you mean" messages.</summary>
    public IEnumerable<string> Suggest(string name) =>
        All.Select(m => m.Name)
           .Where(n => n.Contains(name, StringComparison.OrdinalIgnoreCase)
                       || name.Contains(n, StringComparison.OrdinalIgnoreCase)
                       || Levenshtein(n.ToLowerInvariant(), name.ToLowerInvariant()) <= 2);

    private static int Levenshtein(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                                   d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }
}
