using System.Reflection;
using Valyrian.Ast;
using Valyrian.Diagnostics;
using Valyrian.Lexing;
using Valyrian.Parsing;
using Valyrian.Runtime.Interop;
using Valyrian.Runtime.Interop.Python;
using Valyrian.Runtime.Modules;

namespace Valyrian.Runtime;

public sealed class InterpreterOptions
{
    /// <summary>
    /// When false, <c>loads py:/dll:/cs:</c> and packages marked Unsafe (Bridge, Process) are refused,
    /// and reflection on arbitrary .NET objects is limited to simple value types. Best effort, not a sandbox.
    /// </summary>
    public bool AllowInterop { get; init; } = true;

    /// <summary>Directory used to resolve <c>loads f:</c> when no file is being run (REPL). Defaults to the working directory.</summary>
    public string? BaseDirectory { get; init; }

    public int MaxCallDepth { get; init; } = 400;
}

public sealed partial class Interpreter
{
    private enum Flow { None, Return, Break, Continue, Goto }

    private Flow _flow;
    private object? _flowValue;
    private int _gotoLine;
    private int _line, _column;
    private int _depth;
    private readonly HashSet<string> _loadedFiles = new(StringComparer.OrdinalIgnoreCase);

    public Scope Globals { get; } = new();
    public ModuleRegistry Modules { get; }
    public InterpreterOptions Options { get; }
    public string? CurrentFile { get; private set; }

    public Interpreter(ModuleRegistry? modules = null, InterpreterOptions? options = null)
    {
        Modules = modules ?? new ModuleRegistry();
        Options = options ?? new InterpreterOptions();
        Builtins.Install(Globals);
    }

    // ───────────────────────── Entry points ─────────────────────────

    /// <summary>Parses and runs a program (including the <c>Program.Main</c> entry point).</summary>
    public void RunSource(string source, string? file = null)
    {
        var unit = Parser.ParseSource(source);
        Run(unit, file);
    }

    /// <summary>Runs a parsed program: top-level statements first, then <c>Program.Main()</c> if defined.</summary>
    public void Run(ProgramCompilationUnit unit, string? file = null)
    {
        var previous = CurrentFile;
        CurrentFile = file;
        try
        {
            ExecBlock(unit.Statements, Globals);
            ResetFlow();
            RunEntryPoint();
        }
        catch (ValyrianException e)
        {
            e.File ??= file;
            throw;
        }
        finally
        {
            CurrentFile = previous;
        }
    }

    /// <summary>Executes statements in the global scope and returns the value of the last expression (REPL).</summary>
    public object? Execute(ProgramCompilationUnit unit)
    {
        var last = ExecBlock(unit.Statements, Globals);
        ResetFlow();
        return last;
    }

    private void RunEntryPoint()
    {
        if (!Globals.TryFind("Program", out var v) || v.Value is not ValyrianClass program) return;
        if (program.FindMethod("Main") is null) return;

        var instance = Instantiate(program, CallArgs.None);
        CallFunction(program.FindMethod("Main")!.Bind(instance), CallArgs.None);
    }

    public ValyrianException Fail(string message) => new(message, _line, _column) { File = CurrentFile };

    private void ResetFlow()
    {
        _flow = Flow.None;
        _flowValue = null;
    }

    // ───────────────────────── Statements ─────────────────────────

    private object? ExecBlock(List<AstNode> statements, Scope env)
    {
        object? last = null;
        for (int i = 0; i < statements.Count; i++)
        {
            last = Exec(statements[i], env);
            if (_flow == Flow.None) continue;

            if (_flow == Flow.Goto)
            {
                int target = statements.FindIndex(s => s.Line >= _gotoLine);
                if (target >= 0)
                {
                    ResetFlow();
                    i = target - 1;
                    continue;
                }
            }
            break;
        }
        return last;
    }

    private object? ExecScoped(List<AstNode> statements, Scope parent) =>
        ExecBlock(statements, new Scope(parent));

    private object? Exec(AstNode node, Scope env)
    {
        try
        {
            return ExecCore(node, env);
        }
        catch (ValyrianException)
        {
            throw;
        }
        catch (Exception e) when (e is not (OutOfMemoryException or ThreadAbortException))
        {
            var inner = e is TargetInvocationException { InnerException: not null } t ? t.InnerException! : e;
            throw new ValyrianException(inner.Message, node.Line, node.Column, inner) { File = CurrentFile };
        }
    }

    private object? ExecCore(AstNode node, Scope env)
    {
        if (node.Line > 0) { _line = node.Line; _column = node.Column; }

        switch (node)
        {
            case PrintNode p:
                Console.Out.WriteLine(string.Join(" ", p.Arguments.Select(a => ValueFormatter.Display(Eval(a, env)))));
                return null;

            case DeclarationNode d:
                ExecDeclaration(d, env);
                return null;

            case AssignNode a:
                AssignTo(a.Target, Eval(a.Value, env), env);
                return null;

            case IfNode i:
                if (ValueFormatter.IsTruthy(Eval(i.Condition, env))) ExecScoped(i.ThenBranch, env);
                else if (i.ElseBranch != null) ExecScoped(i.ElseBranch, env);
                return null;

            case AlongaNode w:
                while (ValueFormatter.IsTruthy(Eval(w.Condition, env)))
                {
                    ExecScoped(w.Body, env);
                    if (LoopShouldStop()) break;
                }
                return null;

            case ForEachNode f:
                foreach (var item in Iterate(Eval(f.Iterable, env)))
                {
                    var scope = new Scope(env);
                    scope.Declare(f.ItemName, item);
                    ExecBlock(f.Body, scope);
                    if (LoopShouldStop()) break;
                }
                return null;

            case FunctionDeclNode fn:
                ExecFunctionDecl(fn, env);
                return null;

            case ClassDeclNode c:
                ExecClassDecl(c, env);
                return null;

            case TryNode t:
                ExecTry(t, env);
                return null;

            case GotoNode g:
                _flow = Flow.Goto;
                _gotoLine = g.TargetLine;
                return null;

            case ReturnNode r:
                _flowValue = r.Value == null ? null : Eval(r.Value, env);
                _flow = Flow.Return;
                return null;

            case BreakNode:
                _flow = Flow.Break;
                return null;

            case ContinueNode:
                _flow = Flow.Continue;
                return null;

            case LoadsNode l:
                ExecLoads(l, env);
                return null;

            default:
                return Eval(node, env); // expression statement
        }
    }

    /// <summary>Handles break/continue after a loop body. Returns true when the loop must end.</summary>
    private bool LoopShouldStop()
    {
        switch (_flow)
        {
            case Flow.None: return false;
            case Flow.Continue: ResetFlow(); return false;
            case Flow.Break: ResetFlow(); return true;
            default: return true; // return / goto propagate outwards
        }
    }

    private void ExecDeclaration(DeclarationNode d, Scope env)
    {
        var value = d.Initializer != null ? Eval(d.Initializer, env) : Builtins.DefaultFor(d.TypeName);

        string? type = d.TypeName switch
        {
            "dyn" => null,
            "var" => InferType(value),
            _ => d.TypeName
        };

        value = Coerce(type, value, $"variable '{d.Name}'");
        env.Declare(d.Name, value, type);
    }

    private static string? InferType(object? value) => value switch
    {
        long => "int",
        double => "flt",
        string => "str",
        bool => "bool",
        List<object?> => "list",
        ValyrianTuple => "tupl",
        Dictionary<string, object?> => "dict",
        ValyrianInstance i => i.Class.Name,
        _ => null
    };

    private void AssignTo(AstNode target, object? value, Scope env)
    {
        switch (target)
        {
            case VariableNode v:
                if (env.TryFind(v.Name, out var variable))
                    variable.Value = Coerce(variable.Type, value, $"variable '{v.Name}'");
                else
                    env.Declare(v.Name, value); // undeclared: becomes a dynamic variable
                break;

            case FieldNode f:
            {
                var self = env.This ?? throw Fail($"'@{f.Name}' can only be used inside a method.");
                self.Fields[f.Name] = value;
                break;
            }

            case MemberNode m:
                SetMember(Eval(m.Target, env), m.Name, value);
                break;

            case IndexNode ix:
                SetIndex(Eval(ix.Target, env), Eval(ix.Index, env), value);
                break;

            default:
                throw Fail("Invalid assignment target.");
        }
    }

    private void ExecFunctionDecl(FunctionDeclNode fn, Scope env)
    {
        var function = new ValyrianFunction(fn, env);
        if (fn.ClassContext != null)
        {
            if (!env.TryFind(fn.ClassContext, out var v) || v.Value is not ValyrianClass cls)
                throw Fail($"Unknown class '{fn.ClassContext}' for method '{fn.Name}'.");
            cls.Methods[fn.Name] = function;
        }
        else
        {
            env.Declare(fn.Name, function);
        }
    }

    private void ExecClassDecl(ClassDeclNode c, Scope env)
    {
        ValyrianClass? baseClass = null;
        if (c.BaseClass != null)
        {
            if (!env.TryFind(c.BaseClass, out var b) || b.Value is not ValyrianClass bc)
                throw Fail($"Unknown base class '{c.BaseClass}'.");
            baseClass = bc;
        }

        var cls = new ValyrianClass(c.Name, baseClass, env);
        foreach (var member in c.Members)
        {
            switch (member)
            {
                case FunctionDeclNode f: cls.Methods[f.Name] = new ValyrianFunction(f, env); break;
                case DeclarationNode d: cls.FieldDeclarations.Add(d); break;
                default:
                    throw new ValyrianException("Only methods and field declarations are allowed in a class body.", member.Line, member.Column);
            }
        }
        env.Declare(c.Name, cls);
    }

    private void ExecTry(TryNode t, Scope env)
    {
        try
        {
            try
            {
                ExecScoped(t.TryBlock, env);
            }
            catch (Exception e) when (t.ExceptBlock != null && e is not (OutOfMemoryException or ThreadAbortException))
            {
                ResetFlow();
                var scope = new Scope(env);
                if (t.ExceptionVariable != null)
                    scope.Declare(t.ExceptionVariable, (e is TargetInvocationException { InnerException: not null } ti ? ti.InnerException! : e).Message);
                ExecBlock(t.ExceptBlock, scope);
            }
        }
        finally
        {
            if (t.FinallyBlock != null)
            {
                var (savedFlow, savedValue, savedGoto) = (_flow, _flowValue, _gotoLine);
                ResetFlow();
                ExecScoped(t.FinallyBlock, env);
                if (_flow == Flow.None) (_flow, _flowValue, _gotoLine) = (savedFlow, savedValue, savedGoto);
            }
        }
    }

    // ───────────────────────── loads ─────────────────────────

    private void RequireInterop(string what)
    {
        if (!Options.AllowInterop)
            throw Fail($"{what} is disabled by --no-interop.");
    }

    private void ExecLoads(LoadsNode n, Scope env)
    {
        switch (n.LoadType)
        {
            case "n":
            {
                if (!Modules.TryGet(n.TargetPath, out var info))
                {
                    var hint = Modules.Suggest(n.TargetPath).Take(3).ToList();
                    throw Fail($"Unknown package '{n.TargetPath}'." + (hint.Count > 0 ? $" Did you mean: {string.Join(", ", hint)}?" : " Run 'valyrian packages' to list them."));
                }
                if (info.Unsafe) RequireInterop($"The package '{info.Name}'");

                var module = new ModuleValue(info);
                env.Declare(info.Name, module);
                foreach (var alias in info.Aliases) env.Declare(alias, module);
                if (n.Alias != null) env.Declare(n.Alias, module);
                break;
            }

            case "f":
                LoadFile(n.TargetPath);
                break;

            case "py":
            {
                RequireInterop("Python interop");
                var module = PythonHost.Shared.Import(n.TargetPath);
                env.Declare(n.Alias ?? n.TargetPath.Split('.').Last(), module);
                break;
            }

            case "dll":
            {
                RequireInterop(".NET assembly loading");
                var assembly = AssemblyModule.Load(ResolvePath(n.TargetPath, mustExist: true));
                env.Declare(n.Alias ?? assembly.Name.Split('.').Last(), assembly);
                break;
            }

            case "cs":
            {
                RequireInterop(".NET type loading");
                var type = new ClrType(ClrInterop.ResolveType(n.TargetPath));
                string simple = type.Type.Name;
                int tick = simple.IndexOf('`');
                env.Declare(n.Alias ?? (tick > 0 ? simple[..tick] : simple), type);
                break;
            }
        }
    }

    private string ResolvePath(string path, bool mustExist)
    {
        path = path.Replace('\\', '/'); // loads f:lib\util.vy and loads f:lib/util.vy both work
        if (Path.IsPathRooted(path)) return path;

        var roots = new List<string>();
        if (CurrentFile != null) roots.Add(Path.GetDirectoryName(Path.GetFullPath(CurrentFile))!);
        roots.Add(Options.BaseDirectory ?? Directory.GetCurrentDirectory());

        foreach (var root in roots.Distinct())
        {
            string candidate = Path.GetFullPath(Path.Combine(root, path));
            if (File.Exists(candidate)) return candidate;
        }
        return mustExist ? throw Fail($"File not found: {path}") : Path.GetFullPath(Path.Combine(roots[0], path));
    }

    private void LoadFile(string path)
    {
        string full;
        try
        {
            full = ResolvePath(path, mustExist: true);
        }
        catch (ValyrianException) when (!Path.HasExtension(path))
        {
            full = ResolvePath(path + ".vy", mustExist: true);
        }

        if (!_loadedFiles.Add(full)) return; // already loaded: loads is idempotent

        string source = File.ReadAllText(full);
        var previous = CurrentFile;
        int line = _line, column = _column;
        try
        {
            CurrentFile = full;
            var unit = Parser.ParseSource(source);
            ExecBlock(unit.Statements, Globals);
            ResetFlow();
        }
        catch (ValyrianException e)
        {
            e.File ??= full;
            throw;
        }
        finally
        {
            CurrentFile = previous;
            _line = line;
            _column = column;
        }
    }

    // ───────────────────────── Functions & classes ─────────────────────────

    public object? CallFunction(ValyrianFunction fn, CallArgs args)
    {
        if (_depth >= Options.MaxCallDepth)
            throw Fail($"Maximum call depth ({Options.MaxCallDepth}) exceeded.");
        _depth++;

        var savedLine = (_line, _column);
        try
        {
            var env = new Scope(fn.Closure);
            if (fn.BoundTo != null) env.This = fn.BoundTo;

            if (fn.Lambda is { } lambda)
            {
                BindParameters(fn.Name, lambda.Parameters.Select(p => ("dyn", p)).ToList(), args, env);
                return Eval(lambda.Body, env);
            }

            var decl = fn.Declaration!;
            BindParameters(decl.Name, decl.Parameters.Select(p => (p.Type, p.Name)).ToList(), args, env);

            var last = ExecBlock(decl.Body, env);
            object? result = _flow == Flow.Return ? _flowValue : last;
            ResetFlow();

            if (decl.ReturnType == "void") return null;
            return Coerce(decl.ReturnType, result, $"return value of '{decl.Name}'");
        }
        finally
        {
            _depth = Math.Max(0, _depth - 1);
            (_line, _column) = savedLine;
        }
    }

    private void BindParameters(string function, List<(string Type, string Name)> parameters, CallArgs args, Scope env)
    {
        if (args.Positional.Length > parameters.Count)
            throw Fail($"'{function}' takes {parameters.Count} argument(s) but {args.Positional.Length} were given.");

        var values = new object?[parameters.Count];
        var given = new bool[parameters.Count];

        for (int i = 0; i < args.Positional.Length; i++) { values[i] = args.Positional[i]; given[i] = true; }

        if (args.Named != null)
        {
            foreach (var (name, value) in args.Named)
            {
                int idx = parameters.FindIndex(p => p.Name == name);
                if (idx < 0) throw Fail($"'{function}' has no parameter named '{name}'.");
                if (given[idx]) throw Fail($"Parameter '{name}' of '{function}' was given twice.");
                values[idx] = value;
                given[idx] = true;
            }
        }

        for (int i = 0; i < parameters.Count; i++)
        {
            if (!given[i]) throw Fail($"Missing argument '{parameters[i].Name}' in call to '{function}'.");
            string? type = parameters[i].Type is "dyn" or "var" ? null : parameters[i].Type;
            env.Declare(parameters[i].Name, Coerce(type, values[i], $"argument '{parameters[i].Name}' of '{function}'"), type);
        }
    }

    public ValyrianInstance Instantiate(ValyrianClass cls, CallArgs args)
    {
        var instance = new ValyrianInstance(cls);

        var chain = new List<ValyrianClass>();
        for (var c = cls; c != null; c = c.Base) chain.Add(c);
        chain.Reverse(); // base classes initialize first

        foreach (var c in chain)
        {
            foreach (var d in c.FieldDeclarations)
            {
                var scope = new Scope(c.Closure) { This = instance };
                var value = d.Initializer != null ? Eval(d.Initializer, scope) : Builtins.DefaultFor(d.TypeName);
                string? type = d.TypeName is "dyn" or "var" ? null : d.TypeName;
                instance.Fields[d.Name] = Coerce(type, value, $"field '{d.Name}'");
            }
        }

        var init = cls.FindMethod("init");
        if (init != null)
            CallFunction(init.Bind(instance), args);
        else if (args.Count > 0 || args.Named != null)
            throw Fail($"Class '{cls.Name}' takes no constructor arguments. Define 'def void init(...)' to accept some.");

        return instance;
    }

    // ───────────────────────── Types ─────────────────────────

    private object? Coerce(string? type, object? value, string what)
    {
        if (type is null or "dyn" or "var" or "void") return value;
        if (type == "flt" && value is long l) return (double)l;
        if (!TypeMatches(type, value))
            throw Fail($"Type mismatch for {what}: expected {type}, got {ValueFormatter.TypeName(value)}.");
        return value;
    }

    private bool TypeMatches(string type, object? value)
    {
        if (type.Contains("||"))
            return type.Split("||", StringSplitOptions.RemoveEmptyEntries).Any(t => TypeMatches(t.Trim(), value));

        switch (type)
        {
            case "int": return value is long;
            case "flt": return value is double or long;
            case "bool": return value is bool;
            case "str": return value is null or string;
            case "list": return value is null or List<object?>;
            case "tupl": return value is null or ValyrianTuple;
            case "dict": return value is null or Dictionary<string, object?>;
            case "inst": return value is null or ValyrianInstance or PyRef
                                   || (value is not (long or double or bool or string or List<object?> or ValyrianTuple or Dictionary<string, object?>));
        }

        if (Globals.TryFind(type, out var v))
        {
            switch (v.Value)
            {
                case ValyrianClass cls: return value is null || (value is ValyrianInstance i && i.Class.IsSubclassOf(cls.Name));
                case ClrType ct: return value is null || ct.Type.IsInstanceOfType(value);
            }
        }
        throw Fail($"Unknown type '{type}'.");
    }
}
