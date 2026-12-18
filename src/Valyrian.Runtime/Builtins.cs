using System.Collections;
using System.Globalization;
using Valyrian.Runtime.Interop.Python;

namespace Valyrian.Runtime;

/// <summary>Global functions (len, range, int, ...) and the methods of lists, strings, dictionaries and tuples.</summary>
public static class Builtins
{
    public static void Install(Scope globals)
    {
        void Def(string name, Func<Interpreter, CallArgs, object?> impl) =>
            globals.Declare(name, new NativeFunction(name, impl));

        Def("len", (i, a) => Length(i, One(i, a, "len")));
        Def("type", (i, a) => ValueFormatter.TypeName(One(i, a, "type")));
        Def("str", (i, a) => ValueFormatter.Display(One(i, a, "str")));
        Def("bool", (i, a) => ValueFormatter.IsTruthy(One(i, a, "bool")));
        Def("int", (i, a) => ToInt(i, One(i, a, "int")));
        Def("flt", (i, a) => ToFlt(i, One(i, a, "flt")));
        Def("list", (i, a) => a.Count == 0 ? new List<object?>() : new List<object?>(i.Iterate(One(i, a, "list"))));
        Def("tupl", (i, a) => a.Count == 0 ? new ValyrianTuple(Array.Empty<object?>()) : new ValyrianTuple(i.Iterate(One(i, a, "tupl"))));
        Def("dict", (i, a) => ToDict(i, a));
        Def("range", Range);
    }

    public static object? DefaultFor(string type) => type switch
    {
        "int" => 0L,
        "flt" => 0.0,
        "str" => "",
        "bool" => false,
        "list" => new List<object?>(),
        "dict" => new Dictionary<string, object?>(),
        "tupl" => new ValyrianTuple(Array.Empty<object?>()),
        _ => null
    };

    // ───────────────────────── Global functions ─────────────────────────

    private static object? One(Interpreter i, CallArgs a, string name)
    {
        if (a.Count != 1 || a.Named != null) throw i.Fail($"{name}() takes exactly one argument.");
        return a.Positional[0];
    }

    private static object? Length(Interpreter i, object? v) => v switch
    {
        string s => (long)s.Length,
        List<object?> l => (long)l.Count,
        ValyrianTuple t => (long)t.Count,
        Dictionary<string, object?> d => (long)d.Count,
        PyRef p => PythonHost.Shared.Length(p),
        ICollection c => (long)c.Count,
        null => throw i.Fail("len() of null."),
        _ => throw i.Fail($"A value of type {ValueFormatter.TypeName(v)} has no length.")
    };

    private static object? ToInt(Interpreter i, object? v)
    {
        switch (v)
        {
            case long l: return l;
            case bool b: return b ? 1L : 0L;
            case double d:
                if (double.IsNaN(d) || double.IsInfinity(d) || Math.Abs(d) >= 9.2e18) throw i.Fail($"Cannot convert {ValueFormatter.FormatDouble(d)} to int.");
                return (long)Math.Truncate(d);
            case string s:
                if (long.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) return parsed;
                throw i.Fail($"Cannot convert \"{s}\" to int.");
            default:
                throw i.Fail($"Cannot convert {ValueFormatter.TypeName(v)} to int.");
        }
    }

    private static object? ToFlt(Interpreter i, object? v)
    {
        switch (v)
        {
            case double d: return d;
            case long l: return (double)l;
            case bool b: return b ? 1.0 : 0.0;
            case string s:
                if (double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)) return parsed;
                throw i.Fail($"Cannot convert \"{s}\" to flt.");
            default:
                throw i.Fail($"Cannot convert {ValueFormatter.TypeName(v)} to flt.");
        }
    }

    private static object? ToDict(Interpreter i, CallArgs a)
    {
        var result = new Dictionary<string, object?>();
        if (a.Count == 0) return result;
        var source = One(i, a, "dict");
        if (source is Dictionary<string, object?> d)
        {
            foreach (var kv in d) result[kv.Key] = kv.Value;
            return result;
        }
        foreach (var item in i.Iterate(source))
        {
            if (item is IReadOnlyList<object?> pair && pair.Count == 2)
                result[pair[0] as string ?? ValueFormatter.Display(pair[0])] = pair[1];
            else
                throw i.Fail("dict() expects a dictionary or a list of (key, value) pairs.");
        }
        return result;
    }

    private static object? Range(Interpreter i, CallArgs a)
    {
        long start = 0, stop, step = 1;
        long L(object? v) => v as long? ?? throw i.Fail("range() arguments must be int.");

        switch (a.Count)
        {
            case 1: stop = L(a.Positional[0]); break;
            case 2: start = L(a.Positional[0]); stop = L(a.Positional[1]); break;
            case 3: start = L(a.Positional[0]); stop = L(a.Positional[1]); step = L(a.Positional[2]); break;
            default: throw i.Fail("range() takes 1 to 3 arguments.");
        }
        if (step == 0) throw i.Fail("range() step cannot be 0.");
        if (Math.Abs((stop - start) / step) > 10_000_000) throw i.Fail("range() is too large.");

        var list = new List<object?>();
        for (long n = start; step > 0 ? n < stop : n > stop; n += step) list.Add(n);
        return list;
    }

    // ───────────────────────── Members (no parentheses) ─────────────────────────

    public static bool TryGetMember(Interpreter i, object target, string name, out object? result)
    {
        result = null;
        string n = name.ToLowerInvariant();
        switch (target)
        {
            case List<object?> list:
                switch (n)
                {
                    case "length" or "count": result = (long)list.Count; return true;
                    case "first": result = list.Count > 0 ? list[0] : null; return true;
                    case "last": result = list.Count > 0 ? list[^1] : null; return true;
                }
                break;
            case string s when n == "length":
                result = (long)s.Length;
                return true;
            case ValyrianTuple t when n is "length" or "count":
                result = (long)t.Count;
                return true;
            case Dictionary<string, object?> d:
                switch (n)
                {
                    case "length" or "count": result = (long)d.Count; return true;
                    case "keys": result = new List<object?>(d.Keys); return true;
                    case "values": result = new List<object?>(d.Values); return true;
                }
                // JSON-style access: user.age is user["age"]
                if (d.TryGetValue(name, out var item)) { result = item; return true; }
                break;
        }
        return false;
    }

    // ───────────────────────── Methods ─────────────────────────

    public static bool TryInvoke(Interpreter i, object target, string name, CallArgs args, out object? result)
    {
        result = null;
        string n = name.ToLowerInvariant();
        switch (target)
        {
            case List<object?> list: return ListMethod(i, list, n, args, out result);
            case string s: return StringMethod(i, s, n, args, out result);
            case Dictionary<string, object?> d: return DictMethod(i, d, n, args, out result);
            case ValyrianTuple t when n is "length" or "count":
                result = (long)t.Count;
                return true;
        }
        return false;
    }

    private static object? Arg(Interpreter i, CallArgs a, int index, string method)
    {
        if (index >= a.Count) throw i.Fail($"{method}() is missing argument {index + 1}.");
        return a.Positional[index];
    }

    private static string StrArg(Interpreter i, CallArgs a, int index, string method) =>
        Arg(i, a, index, method) as string ?? throw i.Fail($"{method}() expects a str for argument {index + 1}.");

    private static long IntArg(Interpreter i, CallArgs a, int index, string method) =>
        Arg(i, a, index, method) as long? ?? throw i.Fail($"{method}() expects an int for argument {index + 1}.");

    /// <summary>Calls a callback with (item) or (item, index) depending on how many parameters it declares.</summary>
    private static object? Callback(Interpreter i, object? fn, object? item, int index)
    {
        int arity = fn switch
        {
            ValyrianFunction { Lambda: { } l } => l.Parameters.Count,
            ValyrianFunction { Declaration: { } d } => d.Parameters.Count,
            _ => 1
        };
        return arity >= 2 ? i.CallValue(fn, item, (long)index) : i.CallValue(fn, item);
    }

    private static bool ListMethod(Interpreter i, List<object?> list, string n, CallArgs a, out object? result)
    {
        result = null;
        switch (n)
        {
            case "add" or "push" or "append": list.Add(Arg(i, a, 0, n)); return true;
            case "insert": list.Insert((int)Math.Clamp(IntArg(i, a, 0, n), 0, list.Count), Arg(i, a, 1, n)); return true;
            case "pop":
            {
                if (list.Count == 0) throw i.Fail("pop() on an empty list.");
                int idx = a.Count > 0 ? (int)IntArg(i, a, 0, n) : list.Count - 1;
                if (idx < 0) idx += list.Count;
                if (idx < 0 || idx >= list.Count) throw i.Fail("pop() index out of range.");
                result = list[idx];
                list.RemoveAt(idx);
                return true;
            }
            case "remove":
            {
                var item = Arg(i, a, 0, n);
                int idx = list.FindIndex(x => ValueFormatter.ValueEquals(x, item));
                if (idx >= 0) list.RemoveAt(idx);
                result = idx >= 0;
                return true;
            }
            case "clear": list.Clear(); return true;
            case "length" or "count": result = (long)list.Count; return true;
            case "contains": { var item = Arg(i, a, 0, n); result = list.Any(x => ValueFormatter.ValueEquals(x, item)); return true; }
            case "indexof": { var item = Arg(i, a, 0, n); result = (long)list.FindIndex(x => ValueFormatter.ValueEquals(x, item)); return true; }
            case "first": result = list.Count > 0 ? list[0] : null; return true;
            case "last": result = list.Count > 0 ? list[^1] : null; return true;
            case "join":
                result = string.Join(a.Count > 0 ? StrArg(i, a, 0, n) : ",", list.Select(ValueFormatter.Display));
                return true;
            case "reverse": list.Reverse(); result = list; return true;
            case "sort":
            {
                var fn = a.Count > 0 ? a.Positional[0] : null;
                var sorted = fn == null
                    ? list.OrderBy(x => x, Comparer<object?>.Create((x, y) => DefaultCompare(i, x, y))).ToList()
                    : list.OrderBy(x => x, Comparer<object?>.Create((x, y) => (int)(i.CallValue(fn, x, y) as long? ?? 0))).ToList();
                list.Clear();
                list.AddRange(sorted);
                result = list;
                return true;
            }
            case "slice":
            {
                int start = (int)Math.Clamp(IntArg(i, a, 0, n), 0, list.Count);
                int end = a.Count > 1 ? (int)Math.Clamp(IntArg(i, a, 1, n), start, list.Count) : list.Count;
                result = list.GetRange(start, end - start);
                return true;
            }
            case "map":
            {
                var fn = Arg(i, a, 0, n);
                var output = new List<object?>(list.Count);
                for (int k = 0; k < list.Count; k++) output.Add(Callback(i, fn, list[k], k));
                result = output;
                return true;
            }
            case "filter":
            {
                var fn = Arg(i, a, 0, n);
                var output = new List<object?>();
                for (int k = 0; k < list.Count; k++)
                    if (ValueFormatter.IsTruthy(Callback(i, fn, list[k], k))) output.Add(list[k]);
                result = output;
                return true;
            }
            case "each" or "foreach":
            {
                var fn = Arg(i, a, 0, n);
                for (int k = 0; k < list.Count; k++) Callback(i, fn, list[k], k);
                return true;
            }
            case "any": { var fn = Arg(i, a, 0, n); result = list.Where((x, k) => ValueFormatter.IsTruthy(Callback(i, fn, x, k))).Any(); return true; }
            case "all": { var fn = Arg(i, a, 0, n); result = list.Select((x, k) => ValueFormatter.IsTruthy(Callback(i, fn, x, k))).All(b => b); return true; }
            case "reduce":
            {
                var fn = Arg(i, a, 0, n);
                int start = 0;
                object? acc;
                if (a.Count > 1) acc = a.Positional[1];
                else if (list.Count > 0) { acc = list[0]; start = 1; }
                else throw i.Fail("reduce() of an empty list needs an initial value.");
                for (int k = start; k < list.Count; k++) acc = i.CallValue(fn, acc, list[k]);
                result = acc;
                return true;
            }
            case "sum":
            {
                object? acc = 0L;
                foreach (var x in list)
                {
                    if (acc is long l && x is long m) acc = checked(l + m);
                    else if (ValueFormatter.IsNumber(acc) && ValueFormatter.IsNumber(x)) acc = ValueFormatter.ToDouble(acc) + ValueFormatter.ToDouble(x);
                    else throw i.Fail("sum() needs a list of numbers.");
                }
                result = acc;
                return true;
            }
            case "min" or "max":
            {
                if (list.Count == 0) throw i.Fail($"{n}() of an empty list.");
                var best = list[0];
                foreach (var x in list.Skip(1))
                {
                    int c = DefaultCompare(i, x, best);
                    if (n == "min" ? c < 0 : c > 0) best = x;
                }
                result = best;
                return true;
            }
        }
        return false;
    }

    private static int DefaultCompare(Interpreter i, object? x, object? y)
    {
        if (x is long a && y is long b) return a.CompareTo(b);
        if (ValueFormatter.IsNumber(x) && ValueFormatter.IsNumber(y)) return ValueFormatter.ToDouble(x).CompareTo(ValueFormatter.ToDouble(y));
        if (x is string s && y is string t) return string.CompareOrdinal(s, t);
        throw i.Fail($"Cannot order {ValueFormatter.TypeName(x)} and {ValueFormatter.TypeName(y)}.");
    }

    private static bool StringMethod(Interpreter i, string s, string n, CallArgs a, out object? result)
    {
        result = null;
        switch (n)
        {
            case "length": result = (long)s.Length; return true;
            case "upper" or "toupper": result = s.ToUpperInvariant(); return true;
            case "lower" or "tolower": result = s.ToLowerInvariant(); return true;
            case "trim": result = s.Trim(); return true;
            case "split":
                result = new List<object?>(s.Split(StrArg(i, a, 0, n)).Cast<object?>());
                return true;
            case "replace": result = s.Replace(StrArg(i, a, 0, n), StrArg(i, a, 1, n)); return true;
            case "contains": result = s.Contains(StrArg(i, a, 0, n), StringComparison.Ordinal); return true;
            case "startswith": result = s.StartsWith(StrArg(i, a, 0, n), StringComparison.Ordinal); return true;
            case "endswith": result = s.EndsWith(StrArg(i, a, 0, n), StringComparison.Ordinal); return true;
            case "indexof": result = (long)s.IndexOf(StrArg(i, a, 0, n), StringComparison.Ordinal); return true;
            case "repeat":
            {
                long count = IntArg(i, a, 0, n);
                if (count < 0 || s.Length * count > 100_000_000) throw i.Fail("repeat(): invalid count.");
                result = string.Concat(Enumerable.Repeat(s, (int)count));
                return true;
            }
            case "substring":
            {
                int start = (int)IntArg(i, a, 0, n);
                if (start < 0 || start > s.Length) throw i.Fail("substring(): start is out of range.");
                int len = a.Count > 1 ? (int)IntArg(i, a, 1, n) : s.Length - start;
                if (len < 0 || start + len > s.Length) throw i.Fail("substring(): length is out of range.");
                result = s.Substring(start, len);
                return true;
            }
        }
        return false;
    }

    private static bool DictMethod(Interpreter i, Dictionary<string, object?> d, string n, CallArgs a, out object? result)
    {
        result = null;
        string Key(int idx) => Arg(i, a, idx, n) is { } k ? (k as string ?? ValueFormatter.Display(k)) : "null";

        switch (n)
        {
            case "length" or "count": result = (long)d.Count; return true;
            case "keys": result = new List<object?>(d.Keys); return true;
            case "values": result = new List<object?>(d.Values); return true;
            case "items": result = new List<object?>(d.Select(kv => (object?)new ValyrianTuple(new object?[] { kv.Key, kv.Value }))); return true;
            case "has" or "containskey": result = d.ContainsKey(Key(0)); return true;
            case "get": result = d.TryGetValue(Key(0), out var v) ? v : (a.Count > 1 ? a.Positional[1] : null); return true;
            case "set": d[Key(0)] = Arg(i, a, 1, n); return true;
            case "remove": result = d.Remove(Key(0)); return true;
            case "clear": d.Clear(); return true;
        }
        return false;
    }
}
