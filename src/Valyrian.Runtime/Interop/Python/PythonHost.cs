using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Valyrian.Diagnostics;

namespace Valyrian.Runtime.Interop.Python;

/// <summary>
/// Owns the long-lived Python worker process and speaks the JSON line protocol with it.
/// One host is shared by the whole process (<see cref="Shared"/>); calls are serialized.
/// </summary>
public sealed class PythonHost : IDisposable
{
    public static PythonHost Shared { get; } = new();

    private readonly object _gate = new();
    private Process? _process;
    private readonly StringBuilder _stderrTail = new();
    private (string File, string[] PrefixArgs)? _python;
    private long _nextId;

    /// <summary>Incremented every time a worker is (re)started; references from older workers are invalid.</summary>
    public int Generation { get; private set; }

    /// <summary>Explicit interpreter path. Defaults to $VALYRIAN_PYTHON, then python3 / python / py -3.</summary>
    public string? Executable { get; set; }

    /// <summary>Maximum time for one call. <see cref="Timeout.InfiniteTimeSpan"/> disables the limit.</summary>
    public TimeSpan CallTimeout { get; set; } = TimeSpan.FromSeconds(60);

    public static event Action<string>? ProcessStarted;

    // ───────────────────────── Discovery ─────────────────────────

    /// <summary>The command used to launch Python (file plus leading arguments), or null when none is installed.</summary>
    public (string File, string[] PrefixArgs)? ResolvePython() => FindPython();

    public bool TryFindPython(out string description)
    {
        var found = FindPython();
        description = found == null ? "no Python 3.8+ interpreter found" : string.Join(' ', new[] { found.Value.File }.Concat(found.Value.PrefixArgs));
        return found != null;
    }

    private (string File, string[] PrefixArgs)? FindPython()
    {
        if (_python != null && Executable == null) return _python;

        var candidates = new List<(string, string[])>();
        if (!string.IsNullOrWhiteSpace(Executable)) candidates.Add((Executable!, Array.Empty<string>()));
        var env = System.Environment.GetEnvironmentVariable("VALYRIAN_PYTHON");
        if (!string.IsNullOrWhiteSpace(env)) candidates.Add((env!, Array.Empty<string>()));
        candidates.Add(("python3", Array.Empty<string>()));
        candidates.Add(("python", Array.Empty<string>()));
        candidates.Add(("py", new[] { "-3" }));

        foreach (var (file, prefix) in candidates)
        {
            if (Probe(file, prefix))
            {
                _python = (file, prefix);
                return _python;
            }
        }
        return null;
    }

    private static bool Probe(string file, string[] prefix)
    {
        try
        {
            var psi = new ProcessStartInfo(file)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var a in prefix) psi.ArgumentList.Add(a);
            psi.ArgumentList.Add("--version");

            using var p = Process.Start(psi);
            if (p == null) return false;
            string text = (p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd()).Trim();
            if (!p.WaitForExit(5000) || p.ExitCode != 0) return false;

            // "Python 3.12.3"
            if (!text.StartsWith("Python ", StringComparison.Ordinal)) return false;
            return System.Version.TryParse(text["Python ".Length..], out var v) && (v.Major > 3 || (v.Major == 3 && v.Minor >= 8));
        }
        catch (Exception)
        {
            return false;
        }
    }

    // ───────────────────────── Process lifecycle ─────────────────────────

    private void EnsureStarted()
    {
        if (_process is { HasExited: false }) return;
        KillWorker();

        var python = FindPython() ?? throw new ValyrianException(
            "Python 3.8 or newer was not found. Install it, or point VALYRIAN_PYTHON (or Bridge.python.useExecutable) at an interpreter.");

        var psi = new ProcessStartInfo(python.File)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        foreach (var a in python.PrefixArgs) psi.ArgumentList.Add(a);
        psi.ArgumentList.Add("-u");
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add(PythonWorkerScript.Source);
        psi.Environment["PYTHONUTF8"] = "1";
        psi.Environment["PYTHONIOENCODING"] = "utf-8";

        _stderrTail.Clear();
        var process = new Process { StartInfo = psi };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data == null) return;
            lock (_stderrTail)
            {
                _stderrTail.AppendLine(e.Data);
                if (_stderrTail.Length > 4000) _stderrTail.Remove(0, _stderrTail.Length - 4000);
            }
        };

        try { process.Start(); }
        catch (Exception e) { throw new ValyrianException($"Could not start Python ({python.File}): {e.Message}", 0, 0, e); }

        process.BeginErrorReadLine();
        _process = process;
        Generation++;
        ProcessStarted?.Invoke(python.File);
    }

    private void KillWorker()
    {
        var p = _process;
        _process = null;
        if (p == null) return;
        Generation++; // every reference handed out by this worker is now invalid
        try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch (Exception) { /* already gone */ }
        p.Dispose();
    }

    /// <summary>Stops the worker. All Python references become invalid. A later call starts a fresh worker.</summary>
    public void Close()
    {
        lock (_gate)
        {
            var p = _process;
            if (p is { HasExited: false })
            {
                try { p.StandardInput.Close(); p.WaitForExit(500); } catch (Exception) { /* ignore */ }
            }
            KillWorker();
        }
    }

    public void Dispose() => Close();

    public bool IsRunning => _process is { HasExited: false };

    // ───────────────────────── Protocol ─────────────────────────

    private object? Rpc(string op, Action<JsonObject>? fill = null)
    {
        lock (_gate)
        {
            EnsureStarted();
            var request = new JsonObject { ["op"] = op };
            fill?.Invoke(request);

            long id = ++_nextId;
            request["id"] = id;

            var proc = _process!;
            try
            {
                proc.StandardInput.WriteLine(request.ToJsonString());
                proc.StandardInput.Flush();
            }
            catch (IOException)
            {
                KillWorker();
                throw new ValyrianException("The Python process is not responding." + StderrSuffix());
            }

            var deadline = CallTimeout == Timeout.InfiniteTimeSpan ? (DateTime?)null : DateTime.UtcNow + CallTimeout;

            while (true)
            {
                var read = proc.StandardOutput.ReadLineAsync();
                bool ready = deadline == null
                    ? SpinWait(read)
                    : read.Wait(Max(deadline.Value - DateTime.UtcNow, TimeSpan.Zero));

                if (!ready)
                {
                    KillWorker();
                    throw new ValyrianException(
                        $"Python did not answer within {CallTimeout.TotalSeconds:0.#}s; the Python process was stopped. " +
                        "Raise the limit with Bridge.python.timeout(milliseconds).");
                }

                string? line = read.Result;
                if (line == null)
                {
                    string tail = StderrSuffix();
                    KillWorker();
                    throw new ValyrianException("The Python process stopped unexpectedly." + tail);
                }

                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;

                if (root.TryGetProperty("event", out var ev))
                {
                    string data = root.GetProperty("data").GetString() ?? "";
                    if (ev.GetString() == "stderr") Console.Error.Write(data);
                    else Console.Out.Write(data);
                    continue;
                }

                if (!root.TryGetProperty("id", out var rid) || rid.ValueKind != JsonValueKind.Number || rid.GetInt64() != id)
                    continue;

                if (root.GetProperty("ok").GetBoolean())
                    return PythonCodec.Decode(root.GetProperty("value"), Generation);

                string error = root.GetProperty("error").GetString() ?? "unknown error";
                if (error.StartsWith("ValueError: expected a nonnegative input", StringComparison.Ordinal))
                    error = "ValueError: math domain error";
                var ex = new ValyrianException("Python error: " + error);
                if (root.TryGetProperty("traceback", out var tb)) ex.Data["python_traceback"] = tb.GetString();
                throw ex;
            }
        }
    }

    private static bool SpinWait(Task<string?> task)
    {
        task.Wait();
        return true;
    }

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;

    private string StderrSuffix()
    {
        lock (_stderrTail)
        {
            string text = _stderrTail.ToString().Trim();
            return text.Length == 0 ? "" : "\n" + text;
        }
    }

    private void Verify(PyRef r)
    {
        if (r.Generation != Generation)
            throw new ValyrianException("This Python object belongs to a Python process that has since been restarted.");
    }

    private JsonArray EncodeArgs(object?[] args) => new(args.Select(a => PythonCodec.Encode(a, Generation)).ToArray());

    private JsonObject? EncodeKwargs(IReadOnlyDictionary<string, object?>? named)
    {
        if (named == null) return null;
        var o = new JsonObject();
        foreach (var (k, v) in named) o[k] = PythonCodec.Encode(v, Generation);
        return o;
    }

    // ───────────────────────── Operations ─────────────────────────

    public string Version() => (string)Rpc("ping")!;

    public PyRef Import(string module) =>
        (PyRef)Rpc("import", r => r["name"] = module)!;

    public object? Eval(string code) => Rpc("eval", r => r["code"] = code);

    public void Exec(string code) => Rpc("exec", r => r["code"] = code);

    public void SetGlobal(string name, object? value) =>
        Rpc("setglobal", r => { r["name"] = name; r["value"] = PythonCodec.Encode(value, Generation); });

    public object? GetGlobal(string name) => Rpc("getglobal", r => r["name"] = name);

    public void AddPath(string path) => Rpc("addpath", r => r["path"] = Path.GetFullPath(path));

    public object? Call(PyRef target, CallArgs args)
    {
        Verify(target);
        return Rpc("call", r =>
        {
            r["ref"] = target.Handle;
            r["args"] = EncodeArgs(args.Positional);
            r["kwargs"] = EncodeKwargs(args.Named);
        });
    }

    public object? CallMethod(PyRef target, string name, CallArgs args)
    {
        Verify(target);
        return Rpc("callmethod", r =>
        {
            r["ref"] = target.Handle;
            r["name"] = name;
            r["args"] = EncodeArgs(args.Positional);
            r["kwargs"] = EncodeKwargs(args.Named);
        });
    }

    public object? GetAttr(PyRef target, string name)
    {
        Verify(target);
        return Rpc("getattr", r => { r["ref"] = target.Handle; r["name"] = name; });
    }

    public void SetAttr(PyRef target, string name, object? value)
    {
        Verify(target);
        Rpc("setattr", r => { r["ref"] = target.Handle; r["name"] = name; r["value"] = PythonCodec.Encode(value, Generation); });
    }

    public object? GetItem(PyRef target, object? key)
    {
        Verify(target);
        return Rpc("getitem", r => { r["ref"] = target.Handle; r["key"] = PythonCodec.Encode(key, Generation); });
    }

    public void SetItem(PyRef target, object? key, object? value)
    {
        Verify(target);
        Rpc("setitem", r =>
        {
            r["ref"] = target.Handle;
            r["key"] = PythonCodec.Encode(key, Generation);
            r["value"] = PythonCodec.Encode(value, Generation);
        });
    }

    public long Length(PyRef target)
    {
        Verify(target);
        return (long)Rpc("len", r => r["ref"] = target.Handle)!;
    }

    public string Str(PyRef target)
    {
        Verify(target);
        return (string)Rpc("str", r => r["ref"] = target.Handle)!;
    }

    public List<object?> Iterate(PyRef target)
    {
        Verify(target);
        return (List<object?>)Rpc("iter", r => r["ref"] = target.Handle)!;
    }

    public void Release(PyRef target)
    {
        if (target.Generation != Generation || !IsRunning) return;
        Rpc("release", r => r["ref"] = target.Handle);
    }
}
