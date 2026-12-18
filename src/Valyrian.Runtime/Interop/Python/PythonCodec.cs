using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Valyrian.Diagnostics;

namespace Valyrian.Runtime.Interop.Python;

/// <summary>JSON wire format between Valyrian values and the Python worker.</summary>
internal static class PythonCodec
{
    public static JsonNode? Encode(object? value, int generation)
    {
        switch (value)
        {
            case null: return null;
            case string s: return JsonValue.Create(s);
            case bool b: return JsonValue.Create(b);
            case long l: return JsonValue.Create(l);
            case double d:
                return double.IsFinite(d)
                    ? JsonValue.Create(d)
                    : new JsonObject { ["__vy_float__"] = double.IsNaN(d) ? "nan" : d > 0 ? "inf" : "-inf" };
            case List<object?> list:
                return new JsonArray(list.Select(x => Encode(x, generation)).ToArray());
            case ValyrianTuple t:
                return new JsonObject { ["__vy_tuple__"] = new JsonArray(t.Select(x => Encode(x, generation)).ToArray()) };
            case Dictionary<string, object?> dict:
            {
                var o = new JsonObject();
                foreach (var (k, v) in dict) o[k] = Encode(v, generation);
                return o;
            }
            case PyRef r:
                if (r.Generation != generation)
                    throw new ValyrianException("This Python object belongs to a Python process that has since been restarted.");
                return new JsonObject { ["__vy_ref__"] = r.Handle };
            case byte[] bytes:
                return new JsonObject { ["__vy_bytes__"] = Convert.ToBase64String(bytes) };
            case Enum e:
                return JsonValue.Create(e.ToString());
            default:
                throw new ValyrianException(
                    $"A value of type {ValueFormatter.TypeName(value)} cannot be sent to Python. " +
                    "Supported: null, bool, int, flt, str, list, tupl, dict, bytes and Python references.");
        }
    }

    public static object? Decode(JsonElement el, int generation)
    {
        switch (el.ValueKind)
        {
            case JsonValueKind.Null or JsonValueKind.Undefined: return null;
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            case JsonValueKind.String: return el.GetString();
            case JsonValueKind.Number: return el.TryGetInt64(out var l) ? (object)l : el.GetDouble();
            case JsonValueKind.Array:
                return new List<object?>(el.EnumerateArray().Select(x => Decode(x, generation)));
            case JsonValueKind.Object:
            {
                if (el.TryGetProperty("__vy_ref__", out var h))
                {
                    return new PyRef(
                        h.GetInt64(), generation,
                        el.TryGetProperty("type", out var t) ? t.GetString() ?? "object" : "object",
                        el.TryGetProperty("repr", out var r) ? r.GetString() ?? "" : "",
                        el.TryGetProperty("callable", out var c) && c.GetBoolean());
                }
                if (el.TryGetProperty("__vy_tuple__", out var tup))
                    return new ValyrianTuple(tup.EnumerateArray().Select(x => Decode(x, generation)));
                if (el.TryGetProperty("__vy_bytes__", out var bytes))
                    return Convert.FromBase64String(bytes.GetString() ?? "");
                if (el.TryGetProperty("__vy_float__", out var f))
                    return f.GetString() switch { "nan" => double.NaN, "inf" => double.PositiveInfinity, "-inf" => double.NegativeInfinity, var x => double.Parse(x!, CultureInfo.InvariantCulture) };

                var dict = new Dictionary<string, object?>();
                foreach (var p in el.EnumerateObject()) dict[p.Name] = Decode(p.Value, generation);
                return dict;
            }
            default: return null;
        }
    }
}
