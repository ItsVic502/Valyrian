using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Valyrian.StdLib;

// Mutable JSON value with dotted paths ("data.items.0.name"), usable from .vy.
public class Json
{
    internal JsonNode Node;
    public Json() => Node = new JsonObject();
    internal Json(JsonNode? node) => Node = node ?? new JsonObject();

    public static Json parse(string text) => new(JsonNode.Parse(text));
    public override string ToString() => Node.ToJsonString();

    private JsonNode? Find(string path)
    {
        JsonNode? current = Node;
        foreach (var part in path.Split('.'))
        {
            if (current is JsonObject o) current = o[part];
            else if (current is JsonArray a && int.TryParse(part, out var i) && i >= 0 && i < a.Count) current = a[i];
            else return null;
        }
        return current;
    }

    public bool has(string path) => Find(path) != null;
    public string text(string path) => Find(path)?.ToString() ?? "";
    public int number(string path) => int.TryParse(text(path), out var v) ? v : 0;
    public bool flag(string path) => text(path) == "true";
    public Json at(string path) => new(Find(path)?.DeepClone());
    public List<object> items(string path)
    {
        var node = path == "" ? Node : Find(path);
        return node is JsonArray a ? a.Select(x => (object)new Json(x?.DeepClone())).ToList() : new();
    }
    public List<object> keys() => Node is JsonObject o ? o.Select(p => (object)p.Key).ToList() : new();

    public void set(string key, string value) => Node[key] = value;
    public void set(string key, int value) => Node[key] = value;
    public void set(string key, double value) => Node[key] = value;
    public void set(string key, bool value) => Node[key] = value;
    public void set(string key, Json value) => Node[key] = value.Node.DeepClone();
    public void add(string key, Json value) => Array(key).Add(value.Node.DeepClone());
    public void add(string key, string value) => Array(key).Add((JsonNode)value);

    private JsonArray Array(string key)
    {
        if (Node[key] is not JsonArray a) Node[key] = a = new JsonArray();
        return a;
    }
}
