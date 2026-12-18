using System.Globalization;
using System.Text;
using Valyrian.Diagnostics;
using Valyrian.Parsing;
using Valyrian.Runtime;
using Valyrian.Runtime.Interop.Python;
using Valyrian.Runtime.Modules;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

int passed = 0, failed = 0, skipped = 0;
bool havePython = PythonHost.Shared.TryFindPython(out _);

string casesDir = FindCases();
var failures = new List<string>();

void Report(string name, bool ok, string? detail = null)
{
    if (ok) { passed++; Console.WriteLine($"  PASS  {name}"); }
    else { failed++; failures.Add(name); Console.WriteLine($"  FAIL  {name}\n{detail}"); }
}

(string Output, ValyrianException? Error) Execute(string source, string? file = null, bool interop = true, string? baseDir = null)
{
    var registry = new ModuleRegistry().RegisterAssembly(typeof(Valyrian.Packages.ConsoleIO).Assembly);
    var interpreter = new Interpreter(registry, new InterpreterOptions { AllowInterop = interop, BaseDirectory = baseDir ?? AppContext.BaseDirectory });
    var original = Console.Out;
    var writer = new StringWriter { NewLine = "\n" };
    Console.SetOut(writer);
    try
    {
        interpreter.RunSource(source, file);
        return (writer.ToString(), null);
    }
    catch (ValyrianException e)
    {
        return (writer.ToString(), e);
    }
    finally
    {
        Console.SetOut(original);
    }
}

// ───────────── Golden files: tests/cases/*.vy + .out (or "# error: text" on the first line) ─────────────
Console.WriteLine("Golden cases");
foreach (var file in Directory.GetFiles(casesDir, "*.vy").OrderBy(f => f))
{
    string name = Path.GetFileName(file);
    if (name.StartsWith("py_") && !havePython) { skipped++; Console.WriteLine($"  SKIP  {name} (no Python)"); continue; }

    string source = File.ReadAllText(file).Replace("\r\n", "\n");
    var (output, error) = Execute(source, file);
    var first = source.Split('\n')[0];

    if (first.StartsWith("# error:"))
    {
        string expected = first["# error:".Length..].Trim();
        bool ok = error != null && error.Message.Contains(expected, StringComparison.Ordinal);
        Report(name, ok, $"    expected error containing: {expected}\n    actual: {error?.Message ?? "(no error)"}");
        continue;
    }

    string outPath = Path.ChangeExtension(file, ".out");
    if (error != null) { Report(name, false, "    unexpected error: " + error.Format(source)); continue; }
    string expectedOut = File.ReadAllText(outPath).Replace("\r\n", "\n");
    Report(name, output == expectedOut, $"    --- expected ---\n{expectedOut}\n    --- actual ---\n{output}");
}

// ───────────── Parser & lexer ─────────────
Console.WriteLine("Parser");
{
    var e = Assert.Throws(() => Parser.ParseSource("print(\"abc\n"));
    Report("unterminated string reports line", e?.Line == 1 && e.Message.Contains("Unterminated"));

    e = Assert.Throws(() => Parser.ParseSource("int x = 1\nprint(x\n"));
    Report("missing paren is an error with position", e != null && e.Line >= 2);

    e = Assert.Throws(() => Parser.ParseSource("loads q:thing"));
    Report("bad loads kind rejected", e != null && e.Message.Contains("Invalid loads target"));

    var unit = Parser.ParseSource("loads py:numpy as np\nloads dll:libs/My Lib.dll as my\n");
    Report("loads with alias and spaces", unit.Imports.Count == 2 && unit.Imports[0].Alias == "np"
        && unit.Imports[1].TargetPath == "libs/My Lib.dll" && unit.Imports[1].Alias == "my");
}

// ───────────── Runtime errors carry positions ─────────────
Console.WriteLine("Runtime errors");
{
    var (_, err) = Execute("int a = 1\nprint(a +\n  \"x\" * \"y\")\n");
    Report("error position points at the operator line", err is { Line: >= 2 });

    (_, err) = Execute("print(nope)");
    Report("undefined variable", err != null && err.Message.Contains("Undefined variable 'nope'"));

    (_, err) = Execute("def int f(int n) { return f(n + 1) }\nf(0)");
    Report("infinite recursion is an error, not a crash", err != null && err.Message.Contains("Maximum call depth"));

    (_, err) = Execute("loads n:Nope");
    Report("unknown package is reported", err != null && err.Message.Contains("Unknown package 'Nope'"));
}

// ───────────── C# bridge ─────────────
Console.WriteLine("C# bridge");
{
    string dll = "SampleLib.dll";
    var (o, err) = Execute($"loads dll:{dll} as lib\nprint(lib.Calculator.add(2, 3))\nprint(lib.Calculator.add(\"a\", 3))");
    Report("no matching overload lists candidates", err != null && err.Message.Contains("Candidates") && err.Message.Contains("Add("), err?.Message);
    Report("output before the error is kept", o == "5\n");

    (_, err) = Execute($"loads dll:{dll} as lib\nlib.Missing.thing()");
    Report("missing type lists available ones", err != null && err.Message.Contains("no public type 'Missing'"), err?.Message);

    (_, err) = Execute($"loads dll:{dll} as lib\nlib.Calculator.addd(1, 2)");
    Report("misspelled method gets a suggestion", err != null && err.Message.Contains("Did you mean") && err.Message.Contains("Add"), err?.Message);

    (_, err) = Execute("loads dll:does/not/exist.dll");
    Report("missing dll", err != null && err.Message.Contains("not found"));

    (_, err) = Execute("loads cs:Not.A.Real.Type");
    Report("unknown .NET type", err != null && err.Message.Contains("was not found"));

    (_, err) = Execute("loads cs:System.Int32 as I\nI.parse(\"abc\")");
    Report(".NET exceptions become catchable errors", err != null && err.Message.Contains("not in a correct format"), err?.Message);

    (o, err) = Execute("loads cs:System.Int32 as I\ntry { I.parse(\"abc\") } except (e) { print(\"caught\") }");
    Report("try/except catches .NET exceptions", err == null && o == "caught\n", err?.Message);

    (o, err) = Execute("loads cs:System.Math as M\nprint(M.max(3, 9), M.pi > 3, M.round(2.567, 1))");
    Report("static members, constants, optional args", err == null && o == "9 true 2.6\n", o + err?.Message);

    (o, err) = Execute("loads n:Bridge\nL = Bridge.type(\"System.Collections.Generic.List`1[System.String]\")\nl = L()\nl.add(\"a\")\nprint(l.count)");
    Report("closed generic types can be created and used", err == null && o == "1\n", o + err?.Message);
}

// ───────────── Python bridge ─────────────
Console.WriteLine("Python bridge");
if (!havePython)
{
    skipped++;
    Console.WriteLine("  SKIP  (no Python 3.8+ found)");
}
else
{
    var (o, err) = Execute("loads n:Bridge\nBridge.python.exec(\"print('one')\")\nprint(\"two\")\nBridge.python.exec(\"print('three')\")");
    Report("python print() keeps its order with Valyrian print", err == null && o == "one\ntwo\nthree\n", o + err?.Message);

    (o, err) = Execute("loads py:math\nprint(math.floor(2.7), type(math.floor(2.7)))");
    Report("python ints stay ints", err == null && o == "2 int\n", o + err?.Message);

    (o, err) = Execute("loads n:Bridge\nprint(Bridge.python.eval(\"(1, 'a', None, 2.5, [1, {'k': True}])\"))");
    Report("tuples, None, nested data", err == null && o == "(1, \"a\", null, 2.5, [1, {\"k\": true}])\n", o + err?.Message);

    (o, err) = Execute("loads n:Bridge\nprint(Bridge.python.eval(\"float('inf')\"), Bridge.python.eval(\"2**70\") > 1000)");
    Report("inf and huge ints survive", err == null && o.StartsWith("inf true"), o + err?.Message);

    (o, err) = Execute("loads n:Bridge\nprint(Bridge.python.eval(\"'héllo wörld ✓'\"))");
    Report("unicode round trip", err == null && o == "héllo wörld ✓\n", o + err?.Message);

    (_, err) = Execute("loads py:no_such_module_xyz");
    Report("missing python module", err != null && err.Message.Contains("ModuleNotFoundError"), err?.Message);

    (_, err) = Execute("loads n:Bridge\nBridge.python.exec(\"def f(:\")");
    Report("python syntax error", err != null && err.Message.Contains("SyntaxError"), err?.Message);

    (_, err) = Execute("loads n:Bridge\nprint(Bridge.python.eval(\"print\"))\nBridge.python.set(\"x\", Bridge)");
    Report("passing an unsupported value explains itself", err != null && err.Message.Contains("cannot be sent to Python"), err?.Message);

    (o, err) = Execute("loads n:Bridge\nBridge.python.timeout(300)\ntry { Bridge.python.exec(\"import time\\ntime.sleep(5)\") } except (e) { print(\"timeout\") }\nBridge.python.timeout(60000)\nprint(Bridge.python.eval(\"1 + 1\"))");
    Report("timeout kills the worker and the next call recovers", err == null && o == "timeout\n2\n", o + err?.Message);

    (_, err) = Execute("loads n:Bridge\nm = Bridge.python.import(\"math\")\nBridge.python.close()\nm.sqrt(4)");
    Report("reference from a closed worker is rejected", err != null && err.Message.Contains("restarted"), err?.Message);

    (o, err) = Execute("loads n:Bridge\nBridge.python.exec(\"import sys; sys.exit(3)\")\nprint('after')");
    Report("sys.exit() in python does not kill Valyrian", err != null && o == "" , o + err?.Message);

    (o, err) = Execute("loads n:Bridge\nprint(Bridge.python.eval(\"1\"))\nprint(Bridge.python.eval(\"2\"))");
    Report("worker survives an exception and keeps serving", err == null && o == "1\n2\n", o + err?.Message);

    // scripts, local modules, namespace variables, keyword arguments
    string tmp = Path.Combine(Path.GetTempPath(), "vy_tests_" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tmp);
    try
    {
        File.WriteAllText(Path.Combine(tmp, "hello.py"), "import sys\nprint('args:', ' '.join(sys.argv[1:]))\n");
        File.WriteAllText(Path.Combine(tmp, "fail.py"), "import sys\nsys.stderr.write('boom')\nsys.exit(4)\n");
        File.WriteAllText(Path.Combine(tmp, "mylocal.py"), "def triple(x):\n    return x * 3\nCONSTANT = 7\n");
        string t = tmp.Replace("\\", "/");

        (o, err) = Execute($"loads n:Bridge\nprint(Bridge.python.script(\"{t}/hello.py\", \"a\", \"b c\"))");
        Report("script() returns stdout and passes arguments", err == null && o.Trim() == "args: a b c", o + err?.Message);

        (_, err) = Execute($"loads n:Bridge\nBridge.python.script(\"{t}/fail.py\")");
        Report("script() raises with exit code and stderr", err != null && err.Message.Contains("code 4") && err.Message.Contains("boom"), err?.Message);

        (o, err) = Execute($"loads n:Bridge\nBridge.python.addPath(\"{t}\")\nloads py:mylocal\nprint(mylocal.triple(14), mylocal.CONSTANT)");
        Report("addPath() makes local modules importable", err == null && o == "42 7\n", o + err?.Message);

        (o, err) = Execute("loads n:Bridge\nBridge.python.exec(\"total = 10\")\nprint(Bridge.python.get(\"total\"))\nBridge.python.set(\"total\", [1, 2])\nprint(Bridge.python.eval(\"len(total)\"))");
        Report("get()/set() share the python namespace", err == null && o == "10\n2\n", o + err?.Message);

        (o, err) = Execute("loads py:json\nprint(json.dumps([1, 2], separators = [\",\", \":\"]))");
        Report("named arguments become python keyword arguments", err == null && o == "[1,2]\n", o + err?.Message);

        (o, err) = Execute("loads py:collections\nc = collections.Counter(\"abracadabra\")\nprint(c.most_common(2), len(c))");
        Report("python objects stay references; methods and len() work", err == null && o == "[(\"a\", 5), (\"b\", 2)] 5\n", o + err?.Message);

        (o, err) = Execute("loads py:collections\nc = collections.Counter(\"aab\")\nc[\"z\"] = 9\nfor each k in c { print(k) }");
        Report("setitem and iteration on references", err == null && o == "a\nb\nz\n", o + err?.Message);
    }
    finally
    {
        Directory.Delete(tmp, true);
    }
}

// ───────────── Interop switch ─────────────
Console.WriteLine("--no-interop");
{
    var (_, err) = Execute("loads n:Bridge", interop: false);
    Report("Bridge package refused", err != null && err.Message.Contains("--no-interop"), err?.Message);

    (_, err) = Execute("loads py:math", interop: false);
    Report("py: refused", err != null && err.Message.Contains("disabled"), err?.Message);

    (_, err) = Execute("loads cs:System.Diagnostics.Process as P", interop: false);
    Report("cs: refused", err != null && err.Message.Contains("disabled"), err?.Message);

    (_, err) = Execute("loads n:Time\nt = Time.fromUnixMilliseconds(0)\nprint(t.getType().Assembly)", interop: false);
    Report("reflection escape hatch is closed", err != null && err.Message.Contains("disabled"), err?.Message);

    var (o, err2) = Execute("print(\"abc\".upper(), [3,1,2].sort())", interop: false);
    Report("normal programs still run", err2 == null && o == "ABC [1, 2, 3]\n", o + err2?.Message);
}

Console.WriteLine($"\n{passed} passed, {failed} failed, {skipped} skipped");
PythonHost.Shared.Close();
return failed == 0 ? 0 : 1;

static string FindCases()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        string candidate = Path.Combine(dir.FullName, "tests", "cases");
        if (Directory.Exists(candidate)) return candidate;
        dir = dir.Parent;
    }
    throw new DirectoryNotFoundException("tests/cases not found");
}

static class Assert
{
    public static ValyrianException? Throws(Action action)
    {
        try { action(); return null; }
        catch (ValyrianException e) { return e; }
    }
}
