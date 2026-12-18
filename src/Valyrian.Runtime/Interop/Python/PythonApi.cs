using System.Diagnostics;
using System.Text;
using Valyrian.Diagnostics;

namespace Valyrian.Runtime.Interop.Python;

/// <summary>
/// What Valyrian code sees as <c>Bridge.python</c>. Method names are matched case-insensitively,
/// so <c>Bridge.python.import("math")</c> reaches <see cref="Import"/>.
/// </summary>
public sealed class PythonApi
{
    public static PythonApi Instance { get; } = new();
    private PythonHost Host => PythonHost.Shared;

    /// <summary>Imports a Python module and returns a reference to it.</summary>
    public PyRef Import(string module) => Host.Import(module);

    /// <summary>Evaluates a Python expression and returns its value.</summary>
    public object? Eval(string expression) => Host.Eval(expression);

    /// <summary>Executes Python statements in the shared Python namespace.</summary>
    public void Exec(string code) => Host.Exec(code);

    /// <summary>Defines a variable in the shared Python namespace (used by eval/exec).</summary>
    public void Set(string name, object? value) => Host.SetGlobal(name, value);

    /// <summary>Reads a variable from the shared Python namespace.</summary>
    public object? Get(string name) => Host.GetGlobal(name);

    /// <summary>Adds a folder to Python's module search path.</summary>
    public void AddPath(string directory) => Host.AddPath(directory);

    /// <summary>Frees a Python reference you no longer need.</summary>
    public void Release(PyRef reference) => Host.Release(reference);

    /// <summary>The Python version string, e.g. "3.12.3 (main, ...)".</summary>
    public string Version() => Host.Version();

    /// <summary>True when a usable Python 3.8+ interpreter exists.</summary>
    public bool Available() => Host.TryFindPython(out _);

    /// <summary>Which interpreter will be used.</summary>
    public string Executable()
    {
        Host.TryFindPython(out var description);
        return description;
    }

    /// <summary>Selects the Python interpreter to use (restarts the worker).</summary>
    public void UseExecutable(string path)
    {
        Host.Close();
        Host.Executable = path;
    }

    /// <summary>Sets the per-call time limit in milliseconds (0 = no limit).</summary>
    public void Timeout(long milliseconds) =>
        Host.CallTimeout = milliseconds <= 0 ? System.Threading.Timeout.InfiniteTimeSpan : TimeSpan.FromMilliseconds(milliseconds);

    /// <summary>Stops the Python worker. Existing references become invalid.</summary>
    public void Close() => Host.Close();

    /// <summary>
    /// Runs a Python script file as a separate process and returns its standard output.
    /// Raises an error with the script's stderr when it exits with a non-zero code.
    /// </summary>
    public string Script(string path, params string[] args)
    {
        if (!File.Exists(path)) throw new ValyrianException($"Python script not found: {path}");
        if (!Host.TryFindPython(out _)) throw new ValyrianException("Python 3.8 or newer was not found.");

        var resolved = Host.ResolvePython()!.Value;
        var found = (File: resolved.File, Prefix: resolved.PrefixArgs);
        var psi = new ProcessStartInfo(found.File)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in found.Prefix) psi.ArgumentList.Add(a);
        psi.ArgumentList.Add(path);
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["PYTHONUTF8"] = "1";

        using var p = Process.Start(psi) ?? throw new ValyrianException("Could not start Python.");
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();

        int limit = Host.CallTimeout == System.Threading.Timeout.InfiniteTimeSpan ? -1 : (int)Host.CallTimeout.TotalMilliseconds;
        if (!p.WaitForExit(limit))
        {
            try { p.Kill(entireProcessTree: true); } catch (Exception) { /* gone */ }
            throw new ValyrianException($"The script '{path}' timed out.");
        }

        string output = stdout.GetAwaiter().GetResult();
        string error = stderr.GetAwaiter().GetResult().Trim();
        if (p.ExitCode != 0)
            throw new ValyrianException($"The script '{path}' exited with code {p.ExitCode}" + (error.Length > 0 ? ":\n" + error : "."));
        return output;
    }
}
