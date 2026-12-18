using System.Text.Json;
using System.Text.Json.Nodes;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("JSON", Aliases = new[] { "Json" }, Description = "Parse and produce JSON")]
public static class JsonPackage
{
    /// <summary>Parses JSON text into dictionaries, lists, numbers, strings, booleans and null.</summary>
    public static JsonNode? Parse(string jsonString) => JsonNode.Parse(jsonString);

    /// <summary>Converts a Valyrian value to indented JSON text.</summary>
    public static string Stringify(object? obj) => Stringify(obj, true);

    public static string Stringify(object? obj, bool writeIndented) =>
        JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = writeIndented });

    /// <summary>True when the text is valid JSON.</summary>
    public static bool IsValid(string jsonString)
    {
        try { JsonNode.Parse(jsonString); return true; }
        catch (JsonException) { return false; }
    }

    public static string? GetValue(string jsonString, string key) => JsonNode.Parse(jsonString)?[key]?.ToString();

    public static string? Get(string jsonString, string key) =>
        JsonNode.Parse(jsonString) is JsonObject obj && obj.TryGetPropertyValue(key, out var value)
            ? value?.ToJsonString()
            : null;
}
