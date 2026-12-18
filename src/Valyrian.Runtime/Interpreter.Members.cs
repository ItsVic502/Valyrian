using System.Collections;
using System.Text;
using Valyrian.Runtime.Interop;
using Valyrian.Runtime.Interop.Python;
using Valyrian.Runtime.Modules;

namespace Valyrian.Runtime;

/// <summary>Member access, indexing and iteration: this is where Valyrian values meet C# and Python objects.</summary>
public sealed partial class Interpreter
{
    public object? InvokeMethod(object? target, string name, CallArgs args)
    {
        switch (target)
        {
            case null:
                throw Fail($"Cannot call '{name}' on null.");

            case ValyrianInstance inst:
            {
                var method = inst.Class.FindMethod(name);
                if (method != null) return CallFunction(method.Bind(inst), args);
                if (inst.Fields.TryGetValue(name, out var field) && field is IValyrianCallable callable)
                    return callable.Call(this, args);
                throw Fail($"'{inst.Class.Name}' has no method '{name}'.");
            }

            case ModuleValue module:
                return ClrInterop.InvokeStatic(module.Types, name, args, this);

            case ClrType type:
                if (name.Equals("new", StringComparison.OrdinalIgnoreCase)) return type.Call(this, args);
                return ClrInterop.InvokeStatic(new[] { type.Type }, name, args, this);

            case AssemblyModule asm:
            {
                // lib.Counter(10) constructs the type
                var type = asm.FindType(name)
                           ?? throw Fail($"The assembly '{asm.Name}' has no public type '{name}'. Available: {string.Join(", ", asm.TypeNames.Take(10))}");
                return type.Call(this, args);
            }

            case PyRef py:
                return PythonHost.Shared.CallMethod(py, name, args);

            default:
                if (Builtins.TryInvoke(this, target, name, args, out var result)) return result;
                RequireSafeTarget(target);
                return ClrInterop.InvokeInstance(target, name, args, this);
        }
    }

    public object? GetMember(object? target, string name)
    {
        switch (target)
        {
            case null:
                throw Fail($"Cannot read '{name}' of null.");

            case ValyrianInstance inst:
            {
                if (inst.Fields.TryGetValue(name, out var value)) return value;
                var method = inst.Class.FindMethod(name);
                if (method != null) return method.Bind(inst);
                throw Fail($"'{inst.Class.Name}' has no field or method '{name}'.");
            }

            case ModuleValue module:
                if (ClrInterop.TryGetStatic(module.Types, name, out var m)) return m;
                throw Fail($"The package '{module.Name}' has no member '{name}'.");

            case ClrType type:
                if (ClrInterop.TryGetStatic(new[] { type.Type }, name, out var s)) return s;
                throw Fail($"{type.Type.Name} has no public static member '{name}'.");

            case AssemblyModule asm:
            {
                var t = asm.FindType(name);
                if (t != null) return t;
                throw Fail($"The assembly '{asm.Name}' has no public type '{name}'. Available: {string.Join(", ", asm.TypeNames.Take(10))}");
            }

            case PyRef py:
                return PythonHost.Shared.GetAttr(py, name);

            default:
                if (Builtins.TryGetMember(this, target, name, out var b)) return b;
                RequireSafeTarget(target);
                if (ClrInterop.TryGetInstance(target, name, out var v)) return v;
                throw Fail($"A value of type {ValueFormatter.TypeName(target)} has no member '{name}'.");
        }
    }

    private void SetMember(object? target, string name, object? value)
    {
        switch (target)
        {
            case null:
                throw Fail($"Cannot set '{name}' on null.");
            case ValyrianInstance inst:
                inst.Fields[name] = value;
                return;
            case PyRef py:
                PythonHost.Shared.SetAttr(py, name, value);
                return;
            case Dictionary<string, object?> dict:
                dict[name] = value; // user.age = 37
                return;
            case ModuleValue or ClrType or AssemblyModule:
                throw Fail($"Cannot assign to '{name}' on a package or type.");
            default:
                RequireSafeTarget(target);
                if (!ClrInterop.TrySetInstance(target, name, value, this))
                    throw Fail($"{ValueFormatter.TypeName(target)} has no settable member '{name}'.");
                return;
        }
    }

    private object? GetIndex(object? target, object? index)
    {
        switch (target)
        {
            case List<object?> list:
                return list[NormalizeIndex(index, list.Count)];
            case ValyrianTuple tuple:
                return tuple[NormalizeIndex(index, tuple.Count)];
            case string s:
                return s[NormalizeIndex(index, s.Length)].ToString();
            case Dictionary<string, object?> dict:
            {
                string key = index as string ?? ValueFormatter.Display(index);
                return dict.TryGetValue(key, out var v) ? v : throw Fail($"Key '{key}' not found in the dictionary.");
            }
            case PyRef py:
                return PythonHost.Shared.GetItem(py, index);
            case null:
                throw Fail("Cannot index null.");
            default:
                RequireSafeTarget(target);
                if (target is IList clrList && index is long)
                    return ClrInterop.Normalize(clrList[NormalizeIndex(index, clrList.Count)]);
                if (ClrInterop.TryGetIndex(target, index, this, out var value)) return value;
                throw Fail($"A value of type {ValueFormatter.TypeName(target)} cannot be indexed.");
        }
    }

    private void SetIndex(object? target, object? index, object? value)
    {
        switch (target)
        {
            case List<object?> list:
                list[NormalizeIndex(index, list.Count)] = value;
                return;
            case Dictionary<string, object?> dict:
                dict[index as string ?? ValueFormatter.Display(index)] = value;
                return;
            case PyRef py:
                PythonHost.Shared.SetItem(py, index, value);
                return;
            case ValyrianTuple or string:
                throw Fail($"A {ValueFormatter.TypeName(target)} is immutable.");
            default:
                throw Fail($"A value of type {ValueFormatter.TypeName(target)} does not support item assignment.");
        }
    }

    private int NormalizeIndex(object? index, int count)
    {
        if (index is not long i)
            throw Fail($"An index must be an int, not {ValueFormatter.TypeName(index)}.");
        long real = i < 0 ? i + count : i;
        if (real < 0 || real >= count)
            throw Fail($"Index {i} is out of range (size {count}).");
        return (int)real;
    }

    public IEnumerable<object?> Iterate(object? value)
    {
        switch (value)
        {
            case List<object?> list: return list.ToArray();
            case ValyrianTuple tuple: return tuple.ToArray();
            case string s: return s.Select(c => (object?)c.ToString()).ToArray();
            case Dictionary<string, object?> dict: return dict.Keys.Cast<object?>().ToArray();
            case PyRef py: return PythonHost.Shared.Iterate(py);
            case null: throw Fail("Cannot iterate over null.");
            case IEnumerable seq when value is not IValyrianCallable:
                RequireSafeTarget(value);
                return seq.Cast<object?>().Select(ClrInterop.Normalize).ToArray();
            default:
                throw Fail($"A value of type {ValueFormatter.TypeName(value)} is not iterable.");
        }
    }

    private void RequireSafeTarget(object target)
    {
        if (Options.AllowInterop) return;
        bool safe = target is string or bool or long or double or DateTime or DateTimeOffset or TimeSpan or Guid
                    or StringBuilder or IList or IDictionary;
        if (!safe)
            throw Fail($"Accessing .NET objects of type {target.GetType().Name} is disabled (--no-interop).");
    }
}
