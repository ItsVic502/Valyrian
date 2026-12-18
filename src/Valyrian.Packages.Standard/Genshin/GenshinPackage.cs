using System.Text.Json.Nodes;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("Genshin", Description = "Genshin Impact data from genshin.jmp.blue")]
public static class GenshinPackage
{
    private static readonly HttpClient Client = new();

    public static async Task<JsonObject?> GetCharacterDataAsync(string characterName)
    {
        string name = characterName.ToLowerInvariant().Replace(" ", "-");
        try
        {
            using var response = await Client.GetAsync($"https://genshin.jmp.blue/characters/{name}");
            if (!response.IsSuccessStatusCode) return null;
            return JsonNode.Parse(await response.Content.ReadAsStringAsync())?.AsObject();
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    public static async Task<JsonArray?> GetCharactersAsync()
    {
        using var response = await Client.GetAsync("https://genshin.jmp.blue/characters");
        if (!response.IsSuccessStatusCode) return null;
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())?.AsArray();
    }

    public static async Task<JsonObject?> GetWeaponDataAsync(string weaponName)
    {
        string name = weaponName.ToLowerInvariant().Replace(" ", "-");
        using var response = await Client.GetAsync($"https://genshin.jmp.blue/weapons/{name}");
        if (!response.IsSuccessStatusCode) return null;
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())?.AsObject();
    }
}
