using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("Env", Description = "Environment variables and the working directory")]
public static class EnvPackage
{
    public static string? Get(string name, string? fallback = null) => Environment.GetEnvironmentVariable(name) ?? fallback;
    public static bool Has(string name) => Environment.GetEnvironmentVariable(name) != null;
    public static void Set(string name, string? value) => Environment.SetEnvironmentVariable(name, value);

    public static Dictionary<string, object?> All()
    {
        var result = new Dictionary<string, object?>();
        foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
            result[e.Key.ToString()!] = e.Value?.ToString();
        return result;
    }

    public static string Cwd() => Directory.GetCurrentDirectory();
}

[ValyrianModule("System", Aliases = new[] { "Sys" }, Description = "Information about the machine and the runtime")]
public static class SystemPackage
{
    public static string Os() =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "windows"
        : RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "macos"
        : RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "linux"
        : "unknown";

    public static string Arch() => RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
    public static string MachineName() => Environment.MachineName;
    public static int Cpus() => Environment.ProcessorCount;
    public static string DotnetVersion() => Environment.Version.ToString();
    public static void Exit(int code = 0) => Environment.Exit(code);
}

[ValyrianModule("Path", Description = "File and folder path helpers")]
public static class PathPackage
{
    public static string Combine(params string[] parts) => Path.Combine(parts);
    public static string Absolute(string path) => Path.GetFullPath(path);
    public static string FileName(string path) => Path.GetFileName(path);
    public static string BaseName(string path) => Path.GetFileNameWithoutExtension(path);
    public static string Extension(string path) => Path.GetExtension(path);
    public static string Directory(string path) => Path.GetDirectoryName(path) ?? "";
    public static bool Exists(string path) => File.Exists(path) || System.IO.Directory.Exists(path);
    public static bool IsDirectory(string path) => System.IO.Directory.Exists(path);
    public static string[] List(string directory) => System.IO.Directory.GetFileSystemEntries(directory);
}

[ValyrianModule("Process", Unsafe = true, Description = "Run external programs")]
public static class ProcessPackage
{
    /// <summary>
    /// Runs a program with an argument list (no shell involved) and returns
    /// <c>{ exitCode, stdout, stderr }</c>. Times out after <paramref name="timeoutMilliseconds"/>.
    /// </summary>
    public static Dictionary<string, object?> Run(string fileName, List<object?>? args = null, int timeoutMilliseconds = 30000)
    {
        var psi = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args ?? new List<object?>()) psi.ArgumentList.Add(a?.ToString() ?? "");

        using var process = Process.Start(psi) ?? throw new InvalidOperationException($"Unable to start '{fileName}'.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(timeoutMilliseconds))
        {
            process.Kill(true);
            throw new TimeoutException($"The process '{fileName}' timed out after {timeoutMilliseconds} ms.");
        }

        return new Dictionary<string, object?>
        {
            ["exitCode"] = (long)process.ExitCode,
            ["stdout"] = stdout.GetAwaiter().GetResult(),
            ["stderr"] = stderr.GetAwaiter().GetResult(),
        };
    }
}
