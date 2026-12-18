using Valyrian.Ast;
using Valyrian.Lexing;

namespace Valyrian.Runtime;

public sealed partial class Interpreter
{
    public object? Eval(AstNode node, Scope env)
    {
        if (node.Line > 0) { _line = node.Line; _column = node.Column; }

        switch (node)
        {
            case LiteralNode lit: return lit.Value;

            case VariableNode v: return Lookup(v.Name, env);

            case FieldNode f:
            {
                var self = env.This ?? throw Fail($"'@{f.Name}' can only be used inside a method.");
                if (self.Fields.TryGetValue(f.Name, out var value)) return value;
                throw Fail($"'{self.Class.Name}' has no field '{f.Name}'.");
            }

            case BinaryNode b: return EvalBinary(b, env);

            case UnaryNode u:
            {
                var operand = Eval(u.Operand, env);
                if (u.Operator == TokenType.Not) return !ValueFormatter.IsTruthy(operand);
                if (operand is long l)
                    return l == long.MinValue ? throw Fail("Integer overflow.") : -l;
                if (operand is double d) return -d;
                throw Fail($"Cannot negate a value of type {ValueFormatter.TypeName(operand)}.");
            }

            case ListNode l: return new List<object?>(l.Elements.Select(e => Eval(e, env)));

            case TupleNode t: return new ValyrianTuple(t.Elements.Select(e => Eval(e, env)));

            case DictNode d:
            {
                var dict = new Dictionary<string, object?>();
                foreach (var (k, v) in d.Entries)
                {
                    var key = Eval(k, env);
                    dict[key as string ?? ValueFormatter.Display(key)] = Eval(v, env);
                }
                return dict;
            }

            case LambdaNode lam: return new ValyrianFunction(lam, env);

            case CallNode c:
            {
                var callee = Eval(c.Callee, env);
                var args = EvalArguments(c.Arguments, env);
                _line = c.Line; _column = c.Column;
                return CallValue(callee, args);
            }

            case MethodCallNode m:
            {
                var target = Eval(m.Target, env);
                var args = EvalArguments(m.Arguments, env);
                _line = m.Line; _column = m.Column;
                return InvokeMethod(target, m.MethodName, args);
            }

            case MemberNode mem:
            {
                var target = Eval(mem.Target, env);
                _line = mem.Line; _column = mem.Column;
                return GetMember(target, mem.Name);
            }

            case IndexNode ix:
            {
                var target = Eval(ix.Target, env);
                var index = Eval(ix.Index, env);
                _line = ix.Line; _column = ix.Column;
                return GetIndex(target, index);
            }

            case AwaitNode a: return Eval(a.Expression, env); // CLR tasks are already awaited by the bridge

            default:
                // statements are not expressions
                throw Fail($"'{node.GetType().Name}' cannot be used as an expression.");
        }
    }

    private object? Lookup(string name, Scope env)
    {
        if (env.TryFind(name, out var v)) return v.Value;

        var close = env.VisibleNames()
            .Where(n => LevenshteinAtMost(n, name, name.Length <= 4 ? 1 : 2))
            .Take(3)
            .ToList();
        throw Fail($"Undefined variable '{name}'." + (close.Count > 0 ? $" Did you mean: {string.Join(", ", close)}?" : ""));
    }

    private static bool LevenshteinAtMost(string a, string b, int max)
    {
        if (Math.Abs(a.Length - b.Length) > max) return false;
        var prev = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            var cur = new int[b.Length + 1];
            cur[0] = i;
            for (int j = 1; j <= b.Length; j++)
                cur[j] = Math.Min(Math.Min(prev[j] + 1, cur[j - 1] + 1), prev[j - 1] + (char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1));
            prev = cur;
        }
        return prev[b.Length] <= max;
    }

    private CallArgs EvalArguments(List<ArgumentNode> arguments, Scope env)
    {
        var positional = new List<object?>();
        Dictionary<string, object?>? named = null;

        foreach (var arg in arguments)
        {
            var value = Eval(arg.Value, env);
            if (arg.Name == null)
            {
                if (named != null) throw Fail("Positional arguments cannot follow named arguments.");
                positional.Add(value);
            }
            else
            {
                named ??= new Dictionary<string, object?>();
                if (!named.TryAdd(arg.Name, value)) throw Fail($"Argument '{arg.Name}' was given twice.");
            }
        }
        return new CallArgs(positional.ToArray(), named);
    }

    public object? CallValue(object? callee, params object?[] args) => CallValue(callee, new CallArgs(args));

    public object? CallValue(object? callee, CallArgs args)
    {
        switch (callee)
        {
            case IValyrianCallable c:
                return c.Call(this, args);

            case Delegate d:
            {
                var ps = d.Method.GetParameters();
                var converted = new object?[args.Count];
                for (int i = 0; i < converted.Length; i++)
                {
                    if (i >= ps.Length || !Interop.ClrInterop.TryConvert(args.Positional[i], ps[i].ParameterType, this, out converted[i], out _))
                        throw Fail("The arguments do not match the .NET delegate's parameters.");
                }
                return Interop.ClrInterop.Normalize(Interop.ClrInterop.UnwrapTask(d.DynamicInvoke(converted)));
            }

            default:
                throw Fail($"A value of type {ValueFormatter.TypeName(callee)} is not callable.");
        }
    }

    // ───────────────────────── Operators ─────────────────────────

    private object? EvalBinary(BinaryNode b, Scope env)
    {
        // short-circuit
        if (b.Operator == TokenType.And)
            return ValueFormatter.IsTruthy(Eval(b.Left, env)) && ValueFormatter.IsTruthy(Eval(b.Right, env));
        if (b.Operator is TokenType.OrInclusive or TokenType.PipePipe)
            return ValueFormatter.IsTruthy(Eval(b.Left, env)) || ValueFormatter.IsTruthy(Eval(b.Right, env));

        var left = Eval(b.Left, env);
        var right = Eval(b.Right, env);
        _line = b.Line; _column = b.Column;

        try
        {
            return Binary(b.Operator, left, right);
        }
        catch (OverflowException)
        {
            throw Fail("Integer overflow.");
        }
    }

    private object? Binary(TokenType op, object? l, object? r)
    {
        switch (op)
        {
            case TokenType.Equal: return ValueFormatter.ValueEquals(l, r);
            case TokenType.NotEqual: return !ValueFormatter.ValueEquals(l, r);
            case TokenType.OrExclusive: return ValueFormatter.IsTruthy(l) ^ ValueFormatter.IsTruthy(r);

            case TokenType.GreaterThan: return Compare(l, r) > 0;
            case TokenType.LessThan: return Compare(l, r) < 0;
            case TokenType.GreaterThanOrEqual: return Compare(l, r) >= 0;
            case TokenType.LessThanOrEqual: return Compare(l, r) <= 0;

            case TokenType.Plus:
                if (l is long a1 && r is long b1) return checked(a1 + b1);
                if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r)) return ValueFormatter.ToDouble(l) + ValueFormatter.ToDouble(r);
                if (l is string || r is string) return ValueFormatter.Display(l) + ValueFormatter.Display(r);
                if (l is List<object?> la && r is List<object?> lb) return new List<object?>(la.Concat(lb));
                if (l is ValyrianTuple ta && r is ValyrianTuple tb) return new ValyrianTuple(ta.Concat(tb));
                break;

            case TokenType.Minus:
                if (l is long a2 && r is long b2) return checked(a2 - b2);
                if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r)) return ValueFormatter.ToDouble(l) - ValueFormatter.ToDouble(r);
                break;

            case TokenType.Multiply:
                if (l is long a3 && r is long b3) return checked(a3 * b3);
                if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r)) return ValueFormatter.ToDouble(l) * ValueFormatter.ToDouble(r);
                if (l is string s && r is long n) return Repeat(s, n);
                if (l is long n2 && r is string s2) return Repeat(s2, n2);
                break;

            case TokenType.Divide:
                if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r))
                {
                    double d = ValueFormatter.ToDouble(r);
                    if (d == 0) throw Fail("Division by zero.");
                    return ValueFormatter.ToDouble(l) / d;
                }
                break;

            case TokenType.IntDivide:
                if (l is long a4 && r is long b4)
                {
                    if (b4 == 0) throw Fail("Division by zero.");
                    long q = checked(a4 / b4);
                    if (a4 % b4 != 0 && (a4 < 0) != (b4 < 0)) q--;
                    return q;
                }
                if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r))
                {
                    double d = ValueFormatter.ToDouble(r);
                    if (d == 0) throw Fail("Division by zero.");
                    return Math.Floor(ValueFormatter.ToDouble(l) / d);
                }
                break;

            case TokenType.Modulo:
                if (l is long a5 && r is long b5)
                {
                    if (b5 == 0) throw Fail("Division by zero.");
                    long m = a5 % b5;
                    return m != 0 && (m < 0) != (b5 < 0) ? m + b5 : m;
                }
                if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r))
                {
                    double d = ValueFormatter.ToDouble(r);
                    if (d == 0) throw Fail("Division by zero.");
                    double x = ValueFormatter.ToDouble(l) % d;
                    return x != 0 && (x < 0) != (d < 0) ? x + d : x;
                }
                break;

            case TokenType.Power:
                if (l is long bs && r is long ex && ex >= 0)
                {
                    try
                    {
                        long result = 1;
                        for (long i = 0; i < ex; i++) result = checked(result * bs);
                        return result;
                    }
                    catch (OverflowException)
                    {
                        return Math.Pow(bs, ex);
                    }
                }
                if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r))
                    return Math.Pow(ValueFormatter.ToDouble(l), ValueFormatter.ToDouble(r));
                break;
        }

        throw Fail($"Operator '{OperatorText(op)}' cannot be applied to {ValueFormatter.TypeName(l)} and {ValueFormatter.TypeName(r)}.");
    }

    private string Repeat(string s, long n)
    {
        if (n < 0) throw Fail("Cannot repeat a string a negative number of times.");
        if (s.Length * n > 100_000_000) throw Fail("The resulting string would be too large.");
        return string.Concat(Enumerable.Repeat(s, (int)n));
    }

    private int Compare(object? l, object? r)
    {
        if (l is long a && r is long b) return a.CompareTo(b);
        if (ValueFormatter.IsNumber(l) && ValueFormatter.IsNumber(r))
            return ValueFormatter.ToDouble(l).CompareTo(ValueFormatter.ToDouble(r));
        if (l is string s && r is string t) return string.CompareOrdinal(s, t);
        throw Fail($"Cannot compare {ValueFormatter.TypeName(l)} with {ValueFormatter.TypeName(r)}.");
    }

    private static string OperatorText(TokenType op) => op switch
    {
        TokenType.Plus => "+", TokenType.Minus => "-", TokenType.Multiply => "*", TokenType.Divide => "/",
        TokenType.IntDivide => "//", TokenType.Modulo => "%", TokenType.Power => "**",
        _ => op.ToString()
    };
}
