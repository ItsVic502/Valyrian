using System.Globalization;
using System.Reflection;
using System.Text;
using Valyrian.Cli;
using Valyrian.Diagnostics;
using Valyrian.Parsing;
using Valyrian.Runtime;
using Valyrian.Runtime.Interop.Python;
using Valyrian.Runtime.Modules;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = new UTF8Encoding(false);
Console.InputEncoding = new UTF8Encoding(false);

int exitCode = 0;
// The interpreter is recursive: give it a large stack so deep Valyrian recursion cannot crash the host.
var thread = new Thread(() => exitCode = CommandLine.Run(args), 256 * 1024 * 1024);
thread.Start();
thread.Join();
PythonHost.Shared.Close();
return exitCode;

namespace Valyrian.Cli
{
    internal static class CommandLine
    {
        public const string Version = "1.2.0";

        public static int Run(string[] args)
        {
            var rest = args.ToList();
            bool noInterop = rest.RemoveAll(a => a == "--no-interop") > 0;

            if (rest.Count == 0) return Repl(noInterop);

            string command = rest[0];
            switch (command)
            {
                case "help" or "--help" or "-h": PrintHelp(); return 0;
                case "version" or "--version" or "-v": Console.WriteLine($"Valyrian {Version}"); return 0;
                case "packages": return Packages(rest.Skip(1).FirstOrDefault());
                case "repl": return Repl(noInterop);
                case "check":
                    return rest.Count < 2 ? Usage("valyrian check <file.vy>") : Check(rest[1]);
                case "run":
                {
                    rest.RemoveAt(0);
                    int f = rest.FindIndex(a => a is "--file" or "-f");
                    string? file = f >= 0 && f + 1 < rest.Count ? rest[f + 1] : rest.FirstOrDefault(a => !a.StartsWith('-'));
                    return file == null ? Usage("valyrian run <file.vy>") : RunFile(file, noInterop);
                }
                default:
                    if (command.StartsWith('-')) return Usage($"Unknown option '{command}'. Try 'valyrian help'.");
                    return RunFile(command, noInterop); // valyrian main.vy
            }
        }

        private static int Usage(string message)
        {
            Console.Error.WriteLine(message);
            return 2;
        }

        private static void PrintHelp() => Console.WriteLine("""
            Valyrian — a small scripting language

            Usage:
              valyrian <file.vy>            Run a program
              valyrian run <file.vy>        Same as above (also: run --file <file.vy>)
              valyrian check <file.vy>      Parse only and show a summary
              valyrian repl                 Interactive prompt (also: valyrian with no arguments)
              valyrian packages [name]      List packages, or the functions of one package
              valyrian version

            Options:
              --no-interop                  Refuse py:/dll:/cs: imports and the Bridge and Process packages

            Environment:
              VALYRIAN_PYTHON               Python interpreter used by the Python bridge
            """);

        // ───────────────────────── Setup ─────────────────────────

        private static Interpreter CreateInterpreter(bool noInterop)
        {
            var registry = new ModuleRegistry();
            registry.RegisterAssembly(typeof(Valyrian.Packages.ConsoleIO).Assembly);

            // Optional: SQL, Discord and UI live in a separate assembly that needs NuGet packages.
            try { registry.RegisterAssembly(Assembly.Load("Valyrian.Packages.Integrations")); }
            catch (Exception) { /* built without integrations */ }

            return new Interpreter(registry, new InterpreterOptions { AllowInterop = !noInterop });
        }

        // ───────────────────────── Commands ─────────────────────────

        private static int RunFile(string path, bool noInterop)
        {
            if (!File.Exists(path))
            {
                Console.Error.WriteLine($"error: file not found: {path}");
                return 1;
            }

            string source = File.ReadAllText(path);
            try
            {
                CreateInterpreter(noInterop).RunSource(source, path);
                return 0;
            }
            catch (ValyrianException e)
            {
                Console.Error.WriteLine(e.Format(SourceFor(e, path, source)));
                if (e.Data["python_traceback"] is string tb && Environment.GetEnvironmentVariable("VALYRIAN_DEBUG") == "1")
                    Console.Error.WriteLine(tb);
                return 1;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"internal error: {e.GetType().Name}: {e.Message}");
                if (Environment.GetEnvironmentVariable("VALYRIAN_DEBUG") == "1") Console.Error.WriteLine(e);
                return 70;
            }
        }

        private static string? SourceFor(ValyrianException e, string mainPath, string mainSource)
        {
            if (e.File == null || Path.GetFullPath(e.File) == Path.GetFullPath(mainPath)) return mainSource;
            return File.Exists(e.File) ? File.ReadAllText(e.File) : null;
        }

        private static int Check(string path)
        {
            if (!File.Exists(path)) { Console.Error.WriteLine($"error: file not found: {path}"); return 1; }
            string source = File.ReadAllText(path);
            try
            {
                var unit = Parser.ParseSource(source);
                Console.WriteLine($"{path}: OK");
                if (unit.Namespace != null) Console.WriteLine($"  namespace : {unit.Namespace}");
                foreach (var i in unit.Imports)
                    Console.WriteLine($"  loads     : {i.LoadType}:{i.TargetPath}" + (i.Alias != null ? $" as {i.Alias}" : ""));
                Console.WriteLine($"  statements: {unit.Statements.Count}");
                return 0;
            }
            catch (ValyrianException e)
            {
                e.File ??= path;
                Console.Error.WriteLine(e.Format(source));
                return 1;
            }
        }

        private static int Packages(string? name)
        {
            var interpreter = CreateInterpreter(false);

            if (name == null)
            {
                foreach (var m in interpreter.Modules.All)
                {
                    string extra = m.Unsafe ? "  [interop]" : "";
                    Console.WriteLine($"{m.Name,-10} {m.Description}{extra}");
                }
                Console.WriteLine("\nLoad one with:  loads n:<Name>      Details:  valyrian packages <Name>");
                return 0;
            }

            if (!interpreter.Modules.TryGet(name, out var info))
            {
                Console.Error.WriteLine($"error: unknown package '{name}'.");
                return 1;
            }

            Console.WriteLine($"{info.Name} — {info.Description}");
            foreach (var type in info.Types)
            {
                foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral))
                    Console.WriteLine($"  {Camel(f.Name)} = {f.GetRawConstantValue()}");
                foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Static))
                    Console.WriteLine($"  {Camel(p.Name)}  : {Label(p.PropertyType)}");

                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                             .Where(m => !m.IsSpecialName).OrderBy(m => m.Name))
                {
                    string ps = string.Join(", ", m.GetParameters().Select(p =>
                        $"{Label(p.ParameterType)} {p.Name}" + (p.HasDefaultValue ? " = " + (p.DefaultValue is string d ? $"\"{d}\"" : p.DefaultValue ?? "null") : "")));
                    string name2 = m.Name.EndsWith("Async") ? m.Name[..^5] : m.Name;
                    Console.WriteLine($"  {Camel(name2)}({ps}) -> {Label(m.ReturnType)}");
                }
            }
            return 0;
        }

        private static string Camel(string s) => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..];

        private static string Label(Type t)
        {
            if (t == typeof(void)) return "void";
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Task<>)) return Label(t.GetGenericArguments()[0]);
            if (t == typeof(Task)) return "void";
            if (Nullable.GetUnderlyingType(t) is { } u) return Label(u);

            return Type.GetTypeCode(t) switch
            {
                TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.Byte => "int",
                TypeCode.Single or TypeCode.Double or TypeCode.Decimal => "flt",
                TypeCode.String => "str",
                TypeCode.Boolean => "bool",
                _ when t == typeof(object) => "dyn",
                _ when typeof(System.Collections.IList).IsAssignableFrom(t) || t.IsArray => "list",
                _ when typeof(System.Collections.IDictionary).IsAssignableFrom(t) || t.Name.StartsWith("Json") => "dict",
                _ => t.Name
            };
        }

        // ───────────────────────── REPL ─────────────────────────

        private static int Repl(bool noInterop)
        {
            var interpreter = CreateInterpreter(noInterop);
            Console.WriteLine($"Valyrian {Version} — type 'exit' to quit, 'valyrian help' for options.");
            var buffer = new StringBuilder();

            while (true)
            {
                Console.Write(buffer.Length == 0 ? ">>> " : "... ");
                string? line = Console.ReadLine();
                if (line == null) return 0;
                if (buffer.Length == 0 && line.Trim() is "exit" or "quit") return 0;

                buffer.AppendLine(line);
                string source = buffer.ToString();

                try
                {
                    var unit = Parser.ParseSource(source);
                    buffer.Clear();
                    var value = interpreter.Execute(unit);
                    if (value != null) Console.WriteLine(ValueFormatter.Inspect(value));
                }
                catch (ValyrianException e) when (e.Message.Contains("end of file") && line.Trim().Length > 0)
                {
                    // statement not finished (open block or bracket): keep reading
                }
                catch (ValyrianException e)
                {
                    Console.Error.WriteLine(e.Format(source));
                    buffer.Clear();
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine($"error: {e.Message}");
                    buffer.Clear();
                }
            }
        }
    }
}
