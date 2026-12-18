using System.Collections;
using System.Globalization;
using System.Text;

namespace Valyrian.Runtime;

/// <summary>Display, equality and type-name helpers shared by the interpreter and the bridges.</summary>
public static class ValueFormatter
{
    public static string Display(object? value) => Format(value, topLevel: true, 0);

    public static string Inspect(object? value) => Format(value, topLevel: false, 0);

    private static string Format(object? v, bool topLevel, int depth)
    {
        if (depth > 8) return "...";
        switch (v)
        {
            case null: return "null";
            case string s: return topLevel ? s : Quote(s);
            case bool b: return b ? "true" : "false";
            case long l: return l.ToString(CultureInfo.InvariantCulture);
            case double d: return FormatDouble(d);
            case List<object?> list:
                return "[" + string.Join(", ", list.Select(x => Format(x, false, depth + 1))) + "]";
            case ValyrianTuple t:
                return t.Count == 1
                    ? "(" + Format(t[0], false, depth + 1) + ",)"
                    : "(" + string.Join(", ", t.Select(x => Format(x, false, depth + 1))) + ")";
            case Dictionary<string, object?> dict:
                return "{" + string.Join(", ", dict.Select(kv => Quote(kv.Key) + ": " + Format(kv.Value, false, depth + 1))) + "}";
            case ValyrianInstance inst: return $"<{inst.Class.Name} instance>";
            case ValyrianClass cls: return $"<class {cls.Name}>";
            case IValyrianCallable f when v is not Interop.ClrType and not Interop.Python.PyRef: return $"<function {f.Name}>";
            case Interop.ClrType ct: return $"<clr type {ct.Type.FullName}>";
            case Interop.Python.PyRef py: return py.Repr;
            case IFormattable f: return f.ToString(null, CultureInfo.InvariantCulture);
            default: return v.ToString() ?? "null";
        }
    }

    public static string FormatDouble(double d)
    {
        if (double.IsNaN(d)) return "nan";
        if (double.IsPositiveInfinity(d)) return "inf";
        if (double.IsNegativeInfinity(d)) return "-inf";
        string s = d.ToString("R", CultureInfo.InvariantCulture);
        return s.Contains('.') || s.Contains('E') ? s : s + ".0";
    }

    private static string Quote(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            sb.Append(c switch
            {
                '"' => "\\\"", '\\' => "\\\\", '\n' => "\\n", '\t' => "\\t", '\r' => "\\r",
                _ => c.ToString()
            });
        }
        return sb.Append('"').ToString();
    }

    public static string TypeName(object? v) => v switch
    {
        null => "null",
        long => "int",
        double => "flt",
        string => "str",
        bool => "bool",
        List<object?> => "list",
        ValyrianTuple => "tupl",
        Dictionary<string, object?> => "dict",
        ValyrianInstance i => i.Class.Name,
        ValyrianClass => "class",
        Interop.ClrType => "clr-type",
        Interop.Python.PyRef p => "py:" + p.TypeName,
        IValyrianCallable => "function",
        _ => "clr:" + v.GetType().FullName
    };

    public static bool IsNumber(object? v) => v is long or double;
    public static double ToDouble(object? v) => v is long l ? l : (double)v!;

    public static bool IsTruthy(object? v) => v switch
    {
        null => false,
        bool b => b,
        long l => l != 0,
        double d => d != 0,
        string s => s.Length > 0,
        List<object?> l => l.Count > 0,
        Dictionary<string, object?> d => d.Count > 0,
        ValyrianTuple t => t.Count > 0,
        _ => true
    };

    public static bool ValueEquals(object? a, object? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;

        if (a is long la && b is long lb) return la == lb;
        if (IsNumber(a) && IsNumber(b)) return ToDouble(a) == ToDouble(b);
        if (a is string sa && b is string sb) return string.Equals(sa, sb, StringComparison.Ordinal);
        if (a is bool ba && b is bool bb) return ba == bb;

        if (a is Enum ea && b is string es) return string.Equals(ea.ToString(), es, StringComparison.OrdinalIgnoreCase);
        if (a is string es2 && b is Enum eb) return string.Equals(eb.ToString(), es2, StringComparison.OrdinalIgnoreCase);

        if (a is IReadOnlyList<object?> xa && b is IReadOnlyList<object?> xb
            && (a is ValyrianTuple) == (b is ValyrianTuple))
        {
            if (xa.Count != xb.Count) return false;
            for (int i = 0; i < xa.Count; i++)
                if (!ValueEquals(xa[i], xb[i])) return false;
            return true;
        }

        if (a is Dictionary<string, object?> da && b is Dictionary<string, object?> db)
        {
            if (da.Count != db.Count) return false;
            foreach (var kv in da)
                if (!db.TryGetValue(kv.Key, out var other) || !ValueEquals(kv.Value, other)) return false;
            return true;
        }

        if (a is Interop.Python.PyRef pa && b is Interop.Python.PyRef pb) return pa.Handle == pb.Handle && pa.Generation == pb.Generation;
        return a.Equals(b);
    }
}
