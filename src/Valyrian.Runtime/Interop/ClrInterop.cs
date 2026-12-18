using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Valyrian.Diagnostics;

namespace Valyrian.Runtime.Interop;

/// <summary>
/// Reflection-based bridge between Valyrian values and .NET objects: member lookup,
/// overload resolution, argument conversion and result normalization.
/// </summary>
public static class ClrInterop
{
    private const BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;
    private const BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.Instance;

    // ───────────────────────── Type resolution ─────────────────────────

    public static Type ResolveType(string name)
    {
        var t = Type.GetType(name, throwOnError: false);
        if (t != null) return t;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            t = asm.GetType(name, throwOnError: false);
            if (t != null) return t;
        }

        // "System.Text.Json.JsonSerializer" -> try assemblies System.Text.Json, System.Text, System
        var parts = name.Split('.');
        for (int n = parts.Length - 1; n >= 1; n--)
        {
            try
            {
                var asm = System.Reflection.Assembly.Load(string.Join('.', parts.Take(n)));
                t = asm.GetType(name, throwOnError: false);
                if (t != null) return t;
            }
            catch (Exception) { /* keep probing */ }
        }

        throw new ValyrianException($"The .NET type '{name}' was not found. Use its full name, e.g. System.IO.Path.");
    }

    // ───────────────────────── Invocation ─────────────────────────

    public static object? InvokeStatic(IEnumerable<Type> types, string name, CallArgs args, Interpreter interpreter)
    {
        var typeList = types.ToList();
        var methods = typeList.SelectMany(t => FindMethods(t, name, StaticFlags)).ToList();
        if (methods.Count == 0)
            throw NoMember(typeList.First(), name, StaticFlags, "method");

        string display = typeList.Count == 1 ? $"{typeList[0].Name}.{name}" : name;
        return Dispatch(methods, null, args, interpreter, display, name);
    }

    public static object? InvokeInstance(object target, string name, CallArgs args, Interpreter interpreter)
    {
        var type = target.GetType();
        var methods = FindMethods(type, name, InstanceFlags).ToList();

        if (methods.Count == 0)
        {
            // a property or field that holds a delegate: obj.callback(1)
            if (TryGetInstance(target, name, out var member) && member is Delegate or IValyrianCallable)
                return member is IValyrianCallable c ? c.Call(interpreter, args) : Normalize(((Delegate)member!).DynamicInvoke(args.Positional));
            throw NoMember(type, name, InstanceFlags, "method");
        }
        return Dispatch(methods, target, args, interpreter, $"{type.Name}.{name}", name);
    }

    public static object? Construct(Type type, CallArgs args, Interpreter interpreter)
    {
        if (type.IsAbstract || type.IsInterface)
            throw new ValyrianException($"Cannot create an instance of {(type.IsInterface ? "interface" : "abstract type")} {type.Name}.");

        var ctors = type.GetConstructors(InstanceFlags).Cast<MethodBase>().ToList();
        if (ctors.Count == 0)
        {
            if (type.IsValueType && args.Count == 0 && args.Named == null)
                return Normalize(Activator.CreateInstance(type));
            throw new ValyrianException($"{type.Name} has no public constructor.");
        }
        return Dispatch(ctors, null, args, interpreter, type.Name + " constructor", type.Name);
    }

    private static IEnumerable<MethodBase> FindMethods(Type type, string name, BindingFlags flags)
    {
        string asyncName = name + "Async";
        var found = type.GetMethods(flags)
            .Where(m => !m.IsSpecialName
                        && (m.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                            || m.Name.Equals(asyncName, StringComparison.OrdinalIgnoreCase)));

        // Interfaces do not expose inherited members through GetMethods.
        if (type.IsInterface)
            found = found.Concat(type.GetInterfaces().SelectMany(i => i.GetMethods(flags))
                .Where(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));

        return found.Cast<MethodBase>();
    }

    // ───────────────────────── Overload resolution ─────────────────────────

    private sealed class Binding
    {
        public required MethodBase Method { get; init; }
        public required object?[] Args { get; init; }
        public int Cost { get; init; }
    }

    private static object? Dispatch(List<MethodBase> candidates, object? target, CallArgs args,
                                    Interpreter interpreter, string display, string requestedName)
    {
        Binding? best = null;
        foreach (var m in candidates)
        {
            var b = TryBind(m, args, interpreter);
            if (b == null) continue;

            bool better = best == null
                          || b.Cost < best.Cost
                          || (b.Cost == best.Cost && PrefersExactName(b.Method, best.Method, requestedName));
            if (better) best = b;
        }

        if (best == null)
        {
            var sb = new StringBuilder();
            sb.Append($"No overload of '{display}' accepts ({DescribeArgs(args)}).");
            sb.Append(" Candidates:");
            foreach (var m in candidates.Take(8)) sb.Append("\n  ").Append(Signature(m));
            throw new ValyrianException(sb.ToString());
        }

        object? result;
        try
        {
            result = best.Method switch
            {
                ConstructorInfo ci => ci.Invoke(best.Args),
                MethodInfo mi => mi.Invoke(mi.IsStatic ? null : target, best.Args),
                _ => throw new InvalidOperationException()
            };
        }
        catch (TargetInvocationException tie) when (tie.InnerException != null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
            throw;
        }

        return Normalize(UnwrapTask(result));
    }

    private static bool PrefersExactName(MethodBase candidate, MethodBase current, string requested)
    {
        bool c = candidate.Name.Equals(requested, StringComparison.Ordinal);
        bool k = current.Name.Equals(requested, StringComparison.Ordinal);
        return c && !k;
    }

    private static Binding? TryBind(MethodBase method, CallArgs args, Interpreter interpreter)
    {
        if (method is MethodInfo { IsGenericMethodDefinition: true } generic)
        {
            try
            {
                method = generic.MakeGenericMethod(generic.GetGenericArguments().Select(_ => typeof(object)).ToArray());
            }
            catch (ArgumentException) { return null; }
        }

        var ps = method.GetParameters();
        if (ps.Any(p => p.ParameterType.IsByRef)) return null; // ref/out are not supported

        bool hasParams = ps.Length > 0 && ps[^1].IsDefined(typeof(ParamArrayAttribute), false);
        int fixedCount = hasParams ? ps.Length - 1 : ps.Length;
        var values = new object?[ps.Length];
        var filled = new bool[ps.Length];
        int cost = 0;

        var positional = args.Positional;
        int direct = Math.Min(positional.Length, fixedCount);

        for (int i = 0; i < direct; i++)
        {
            if (!TryConvert(positional[i], ps[i].ParameterType, interpreter, out values[i], out int c)) return null;
            filled[i] = true;
            cost += c;
        }

        if (positional.Length > fixedCount)
        {
            if (!hasParams) return null;
            var elemType = ps[^1].ParameterType.GetElementType()!;
            var rest = positional.Skip(fixedCount).ToArray();

            // a single array argument can be passed as-is
            if (rest.Length == 1 && TryConvert(rest[0], ps[^1].ParameterType, interpreter, out var asArray, out int ac) && rest[0] is not null
                && ps[^1].ParameterType.IsInstanceOfType(rest[0]))
            {
                values[^1] = asArray;
                cost += ac;
            }
            else
            {
                var arr = Array.CreateInstance(elemType, rest.Length);
                for (int i = 0; i < rest.Length; i++)
                {
                    if (!TryConvert(rest[i], elemType, interpreter, out var conv, out int c)) return null;
                    arr.SetValue(conv, i);
                    cost += c;
                }
                values[^1] = arr;
                cost += 1;
            }
            filled[^1] = true;
        }

        if (args.Named != null)
        {
            foreach (var (name, value) in args.Named)
            {
                int idx = Array.FindIndex(ps, p => p.Name != null && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (idx < 0 || idx >= fixedCount || filled[idx]) return null;
                if (!TryConvert(value, ps[idx].ParameterType, interpreter, out values[idx], out int c)) return null;
                filled[idx] = true;
                cost += c;
            }
        }

        for (int i = 0; i < fixedCount; i++)
        {
            if (filled[i]) continue;
            if (!ps[i].HasDefaultValue) return null;

            object? def = ps[i].DefaultValue;
            if (def == null && ps[i].ParameterType.IsValueType && Nullable.GetUnderlyingType(ps[i].ParameterType) == null)
                def = Activator.CreateInstance(ps[i].ParameterType);
            values[i] = def;
            cost += 1;
        }

        if (hasParams && !filled[^1])
            values[^1] = Array.CreateInstance(ps[^1].ParameterType.GetElementType()!, 0);

        return new Binding { Method = method, Args = values, Cost = cost };
    }

    // ───────────────────────── Conversion Valyrian → CLR ─────────────────────────

    public static bool TryConvert(object? v, Type target, Interpreter? interpreter, out object? result, out int cost)
    {
        result = null;
        cost = 0;

        if (target.IsByRef) return false;

        if (target == typeof(object))
        {
            result = v;
            cost = 3;
            return true;
        }

        var nullable = Nullable.GetUnderlyingType(target);
        if (v is null)
        {
            cost = 1;
            return !target.IsValueType || nullable != null;
        }
        if (nullable != null) target = nullable;

        if (v is ClrType ct && target == typeof(Type))
        {
            result = ct.Type;
            cost = 1;
            return true;
        }

        if (target.IsInstanceOfType(v))
        {
            result = v;
            return true;
        }

        if (v is long or double)
            return TryConvertNumber(v, target, out result, out cost);

        if (v is string s)
            return TryConvertString(s, target, out result, out cost);

        if (target.IsEnum && v is long)
            return TryConvertNumber(v, target, out result, out cost);

        if (v is IEnumerable and not IDictionary && v is not string)
            return TryConvertSequence((IEnumerable)v, target, interpreter, out result, out cost);

        if (v is Dictionary<string, object?> dict)
            return TryConvertDictionary(dict, target, interpreter, out result, out cost);

        if (v is IValyrianCallable fn && interpreter != null && typeof(Delegate).IsAssignableFrom(target))
        {
            result = DelegateBridge.Create(target, fn, interpreter);
            cost = 2;
            return true;
        }

        return false;
    }

    private static bool TryConvertNumber(object v, Type target, out object? result, out int cost)
    {
        result = null;
        cost = 1;
        try
        {
            if (target.IsEnum)
            {
                if (v is not long l) return false;
                result = Enum.ToObject(target, l);
                cost = 2;
                return true;
            }

            var code = Type.GetTypeCode(target);
            switch (code)
            {
                case TypeCode.SByte: case TypeCode.Byte: case TypeCode.Int16: case TypeCode.UInt16:
                case TypeCode.Int32: case TypeCode.UInt32: case TypeCode.Int64: case TypeCode.UInt64:
                    if (v is long l1)
                    {
                        result = Convert.ChangeType(l1, code, CultureInfo.InvariantCulture);
                        cost = code == TypeCode.Int64 ? 0 : 1;
                        return true;
                    }
                    else if (v is double d1 && d1 == Math.Floor(d1) && !double.IsInfinity(d1))
                    {
                        result = Convert.ChangeType(d1, code, CultureInfo.InvariantCulture);
                        cost = 2;
                        return true;
                    }
                    return false;

                case TypeCode.Single: case TypeCode.Double: case TypeCode.Decimal:
                    result = Convert.ChangeType(v, code, CultureInfo.InvariantCulture);
                    cost = code == TypeCode.Double && v is double ? 0 : 1;
                    return true;
            }
        }
        catch (Exception e) when (e is OverflowException or InvalidCastException or FormatException)
        {
            return false;
        }
        return false;
    }

    private static bool TryConvertString(string s, Type target, out object? result, out int cost)
    {
        result = null;
        cost = 2;

        if (target == typeof(char) && s.Length == 1) { result = s[0]; return true; }
        if (target.IsEnum && Enum.TryParse(target, s, ignoreCase: true, out var e)) { result = e; return true; }
        if (target == typeof(Guid) && Guid.TryParse(s, out var g)) { result = g; return true; }
        if (target == typeof(Uri) && Uri.TryCreate(s, UriKind.RelativeOrAbsolute, out var u)) { result = u; return true; }
        if (target == typeof(TimeSpan) && TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out var ts)) { result = ts; return true; }
        if (target == typeof(DateTime) && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)) { result = dt; return true; }
        if (target == typeof(DateTimeOffset) && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto)) { result = dto; return true; }
        if (target == typeof(byte[])) { result = Encoding.UTF8.GetBytes(s); cost = 3; return true; }
        return false;
    }

    private static bool TryConvertSequence(IEnumerable source, Type target, Interpreter? interpreter, out object? result, out int cost)
    {
        result = null;
        cost = 2;

        Type? elem = null;
        Type? container = null; // List<T> or HashSet<T> to build

        if (target.IsArray)
        {
            elem = target.GetElementType();
        }
        else if (target.IsGenericType)
        {
            var def = target.GetGenericTypeDefinition();
            var arg = target.GetGenericArguments()[0];
            if (def == typeof(IEnumerable<>) || def == typeof(ICollection<>) || def == typeof(IList<>)
                || def == typeof(IReadOnlyCollection<>) || def == typeof(IReadOnlyList<>) || def == typeof(List<>))
            {
                elem = arg;
                container = typeof(List<>).MakeGenericType(arg);
            }
            else if (def == typeof(HashSet<>) || def == typeof(ISet<>))
            {
                elem = arg;
                container = typeof(HashSet<>).MakeGenericType(arg);
            }
        }

        if (elem == null) return false;

        var converted = new List<object?>();
        foreach (var item in source)
        {
            if (!TryConvert(item, elem, interpreter, out var c, out int ic)) return false;
            converted.Add(c);
            cost += ic;
        }

        if (target.IsArray)
        {
            var arr = Array.CreateInstance(elem, converted.Count);
            for (int i = 0; i < converted.Count; i++) arr.SetValue(converted[i], i);
            result = arr;
            return true;
        }

        var instance = Activator.CreateInstance(container!)!;
        if (instance is IList list)
        {
            foreach (var c in converted) list.Add(c);
        }
        else
        {
            var add = container!.GetMethod("Add")!;
            foreach (var c in converted) add.Invoke(instance, new[] { c });
        }

        if (!target.IsInstanceOfType(instance)) return false;
        result = instance;
        return true;
    }

    private static bool TryConvertDictionary(Dictionary<string, object?> source, Type target, Interpreter? interpreter, out object? result, out int cost)
    {
        result = null;
        cost = 2;

        if (!target.IsGenericType) return false;
        var def = target.GetGenericTypeDefinition();
        if (def != typeof(Dictionary<,>) && def != typeof(IDictionary<,>) && def != typeof(IReadOnlyDictionary<,>))
            return false;

        var args = target.GetGenericArguments();
        var concrete = typeof(Dictionary<,>).MakeGenericType(args);
        var dict = (IDictionary)Activator.CreateInstance(concrete)!;

        foreach (var (k, val) in source)
        {
            if (!TryConvert(k, args[0], interpreter, out var key, out int kc)) return false;
            if (!TryConvert(val, args[1], interpreter, out var value, out int vc)) return false;
            dict[key!] = value;
            cost += kc + vc;
        }

        if (!target.IsInstanceOfType(dict)) return false;
        result = dict;
        return true;
    }

    // ───────────────────────── Members ─────────────────────────

    public static bool TryGetStatic(IEnumerable<Type> types, string name, out object? value)
    {
        foreach (var type in types)
        {
            if (TryGetMember(type, null, name, StaticFlags, out value)) return true;
            var nested = type.GetNestedTypes(BindingFlags.Public)
                .FirstOrDefault(n => n.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (nested != null) { value = new ClrType(nested); return true; }
        }
        value = null;
        return false;
    }

    public static bool TryGetInstance(object target, string name, out object? value) =>
        TryGetMember(target.GetType(), target, name, InstanceFlags, out value);

    private static bool TryGetMember(Type type, object? target, string name, BindingFlags flags, out object? value)
    {
        var prop = FindProperty(type, name, flags);
        if (prop is { CanRead: true })
        {
            value = Normalize(UnwrapTask(Invoke(() => prop.GetValue(target))));
            return true;
        }

        var field = FindField(type, name, flags);
        if (field != null)
        {
            value = Normalize(field.GetValue(target));
            return true;
        }

        if (FindMethods(type, name, flags).Any())
        {
            // method group used as a value: var f = obj.method
            value = new NativeFunction(name, (interp, args) =>
                target == null
                    ? InvokeStatic(new[] { type }, name, args, interp)
                    : InvokeInstance(target, name, args, interp));
            return true;
        }

        value = null;
        return false;
    }

    public static bool TrySetInstance(object target, string name, object? value, Interpreter interpreter)
    {
        var type = target.GetType();
        var prop = FindProperty(type, name, InstanceFlags);
        if (prop is { CanWrite: true })
        {
            if (!TryConvert(value, prop.PropertyType, interpreter, out var converted, out _))
                throw new ValyrianException($"Cannot assign {ValueFormatter.TypeName(value)} to {type.Name}.{prop.Name} ({prop.PropertyType.Name}).");
            Invoke(() => { prop.SetValue(target, converted); return null; });
            return true;
        }

        var field = FindField(type, name, InstanceFlags);
        if (field is { IsInitOnly: false, IsLiteral: false })
        {
            if (!TryConvert(value, field.FieldType, interpreter, out var converted, out _))
                throw new ValyrianException($"Cannot assign {ValueFormatter.TypeName(value)} to {type.Name}.{field.Name} ({field.FieldType.Name}).");
            field.SetValue(target, converted);
            return true;
        }

        return false;
    }

    private static PropertyInfo? FindProperty(Type type, string name, BindingFlags flags)
    {
        var props = type.GetProperties(flags).Where(p => p.GetIndexParameters().Length == 0).ToList();
        return props.FirstOrDefault(p => p.Name == name)
               ?? props.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private static FieldInfo? FindField(Type type, string name, BindingFlags flags)
    {
        var fields = type.GetFields(flags);
        return fields.FirstOrDefault(f => f.Name == name)
               ?? fields.FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private static object? Invoke(Func<object?> action)
    {
        try { return action(); }
        catch (TargetInvocationException tie) when (tie.InnerException != null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
            throw;
        }
    }

    // ───────────────────────── Indexers ─────────────────────────

    public static bool TryGetIndex(object target, object? index, Interpreter interpreter, out object? value)
    {
        var type = target.GetType();
        foreach (var p in type.GetProperties(InstanceFlags))
        {
            var ip = p.GetIndexParameters();
            if (ip.Length != 1 || !p.CanRead) continue;
            if (!TryConvert(index, ip[0].ParameterType, interpreter, out var key, out _)) continue;
            value = Normalize(Invoke(() => p.GetValue(target, new[] { key })));
            return true;
        }
        value = null;
        return false;
    }

    // ───────────────────────── Normalization CLR → Valyrian ─────────────────────────

    public static object? UnwrapTask(object? result)
    {
        if (result is Task task)
        {
            task.GetAwaiter().GetResult();
            var type = task.GetType();
            if (!type.IsGenericType) return null;
            var value = type.GetProperty("Result")?.GetValue(task);
            return value?.GetType().Name == "VoidTaskResult" ? null : value;
        }

        if (result != null)
        {
            var type = result.GetType();
            if (type == typeof(ValueTask))
            {
                ((ValueTask)result).AsTask().GetAwaiter().GetResult();
                return null;
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>))
                return UnwrapTask(type.GetMethod("AsTask")!.Invoke(result, null));
        }
        return result;
    }

    public static object? Normalize(object? v)
    {
        switch (v)
        {
            case null or string or bool or long or double:
            case List<object?> or ValyrianTuple or Dictionary<string, object?>:
            case byte[]:
                return v;
            case int i: return (long)i;
            case short s: return (long)s;
            case sbyte sb: return (long)sb;
            case byte b: return (long)b;
            case ushort us: return (long)us;
            case uint ui: return (long)ui;
            case ulong ul: return ul <= long.MaxValue ? (object)(long)ul : (double)ul;
            case float f: return (double)f;
            case decimal m: return (double)m;
            case char c: return c.ToString();
            case JsonNode node: return FromJson(node);
            case JsonElement el: return FromJson(el);
            case Task or ValueTask: return Normalize(UnwrapTask(v));
            case IDictionary dict:
            {
                var result = new Dictionary<string, object?>();
                foreach (DictionaryEntry de in dict)
                    result[de.Key?.ToString() ?? "null"] = Normalize(de.Value);
                return result;
            }
            case Array or IList:
                return new List<object?>(((IEnumerable)v).Cast<object?>().Select(Normalize));
            case IEnumerable seq when IsPlainCollection(v.GetType()):
                return new List<object?>(seq.Cast<object?>().Select(Normalize));
            default:
                return v;
        }
    }

    private static bool IsPlainCollection(Type t)
    {
        string ns = t.Namespace ?? "";
        return ns.StartsWith("System.Collections", StringComparison.Ordinal)
               || ns.StartsWith("System.Linq", StringComparison.Ordinal);
    }

    public static object? FromJson(JsonNode node)
    {
        switch (node)
        {
            case JsonObject o:
            {
                var d = new Dictionary<string, object?>();
                foreach (var kv in o) d[kv.Key] = kv.Value == null ? null : FromJson(kv.Value);
                return d;
            }
            case JsonArray a:
                return new List<object?>(a.Select(x => x == null ? null : FromJson(x)));
            default:
                return FromJson(JsonSerializer.SerializeToElement(node));
        }
    }

    public static object? FromJson(JsonElement el)
    {
        switch (el.ValueKind)
        {
            case JsonValueKind.Object:
            {
                var d = new Dictionary<string, object?>();
                foreach (var p in el.EnumerateObject()) d[p.Name] = FromJson(p.Value);
                return d;
            }
            case JsonValueKind.Array:
                return new List<object?>(el.EnumerateArray().Select(FromJson));
            case JsonValueKind.String: return el.GetString();
            case JsonValueKind.Number: return el.TryGetInt64(out var l) ? (object)l : el.GetDouble();
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            default: return null;
        }
    }

    // ───────────────────────── Diagnostics ─────────────────────────

    private static string DescribeArgs(CallArgs args)
    {
        var parts = args.Positional.Select(ValueFormatter.TypeName).ToList();
        if (args.Named != null)
            parts.AddRange(args.Named.Select(kv => $"{kv.Key}={ValueFormatter.TypeName(kv.Value)}"));
        return string.Join(", ", parts);
    }

    private static string Signature(MethodBase m)
    {
        string ps = string.Join(", ", m.GetParameters().Select(p => $"{FriendlyName(p.ParameterType)} {p.Name}"));
        string ret = m is MethodInfo mi ? FriendlyName(mi.ReturnType) + " " : "";
        return $"{ret}{m.Name}({ps})";
    }

    private static string FriendlyName(Type t)
    {
        if (t == typeof(void)) return "void";
        if (t.IsArray) return FriendlyName(t.GetElementType()!) + "[]";
        if (!t.IsGenericType) return t.Name;
        string name = t.Name[..t.Name.IndexOf('`')];
        return $"{name}<{string.Join(", ", t.GetGenericArguments().Select(FriendlyName))}>";
    }

    private static ValyrianException NoMember(Type type, string name, BindingFlags flags, string kind)
    {
        var names = type.GetMembers(flags)
            .Where(m => m.MemberType is MemberTypes.Method or MemberTypes.Property or MemberTypes.Field)
            .Select(m => m.Name)
            .Where(n => !n.StartsWith("get_") && !n.StartsWith("set_") && !n.StartsWith("op_"))
            .Distinct()
            .ToList();

        var close = names
            .Where(n => n.Contains(name, StringComparison.OrdinalIgnoreCase) || Distance(n.ToLowerInvariant(), name.ToLowerInvariant()) <= 2)
            .Take(6)
            .ToList();

        string hint = close.Count > 0 ? $" Did you mean: {string.Join(", ", close)}?" : "";
        return new ValyrianException($"{type.Name} has no public {kind} '{name}'.{hint}");
    }

    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }
}
