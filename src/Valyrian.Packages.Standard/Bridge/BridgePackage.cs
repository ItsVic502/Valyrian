using System.Diagnostics;
using Valyrian.Runtime.Interop;
using Valyrian.Runtime.Interop.Python;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

/// <summary>
/// Use C# libraries and Python from Valyrian.
/// <code>
/// loads n:Bridge
/// math = Bridge.python.import("math")
/// print(math.sqrt(16))
/// sb = Bridge.type("System.Text.StringBuilder")()
/// </code>
/// </summary>
[ValyrianModule("Bridge", Unsafe = true, Description = "Call C# libraries and Python from Valyrian")]
public static class BridgePackage
{
    /// <summary>The Python bridge: Bridge.python.import(...), .eval(...), .exec(...), .script(...).</summary>
    public static PythonApi Python => PythonApi.Instance;

    /// <summary>Finds a .NET type by full name (System.Math, System.IO.Path, ...). Call it to construct, or use its static members.</summary>
    public static ClrType Type(string typeName) => new(ClrInterop.ResolveType(typeName));

    /// <summary>Alias of <see cref="Type"/>.</summary>
    public static ClrType Csharp(string typeName) => Type(typeName);

    /// <summary>Loads a .NET assembly; use <c>asm.TypeName</c> to reach its public types.</summary>
    public static AssemblyModule LoadDll(string dllPath) => AssemblyModule.Load(dllPath);

    /// <summary>Loads an assembly and returns one of its types.</summary>
    public static ClrType LoadType(string dllPath, string typeName) =>
        AssemblyModule.Load(dllPath).FindType(typeName)
        ?? throw new TypeLoadException($"The assembly '{dllPath}' has no public type '{typeName}'.");

    // ── kept from earlier versions ──

    /// <summary>Alias of <see cref="LoadDll"/>.</summary>
    public static AssemblyModule LoadCSharpDll(string dllPath) => LoadDll(dllPath);

    /// <summary>Runs a Python script as its own process and returns its output. Raises on a non-zero exit code.</summary>
    public static string RunPython(string scriptPath, string arguments = "") =>
        PythonApi.Instance.Script(scriptPath, arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Runs a program and returns its exit code.</summary>
    public static int Run(string fileName, string arguments = "", int timeoutMilliseconds = 30000)
    {
        var psi = new ProcessStartInfo { FileName = fileName, Arguments = arguments, UseShellExecute = false, CreateNoWindow = true };
        using var process = Process.Start(psi) ?? throw new InvalidOperationException($"Unable to start '{fileName}'.");
        if (!process.WaitForExit(timeoutMilliseconds))
        {
            process.Kill(true);
            throw new TimeoutException($"The process '{fileName}' timed out.");
        }
        return process.ExitCode;
    }
}
