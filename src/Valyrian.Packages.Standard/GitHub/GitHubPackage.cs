using System.Net.Http.Headers;
using System.Net.Http.Json;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("GitHub", Description = "GitHub REST API")]
public static class GitHubPackage
{
    private static readonly HttpClient Client = new();

    static GitHubPackage()
    {
        Client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ValyrianLang", "1.2"));
    }

    private static async Task<string> Read(HttpResponseMessage response)
    {
        using (response)
        {
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
    }

    /// <summary>Public repository information, e.g. "owner/repo".</summary>
    public static async Task<string> GetRepoInfoAsync(string ownerAndRepo) =>
        await Read(await Client.GetAsync($"https://api.github.com/repos/{ownerAndRepo}"));

    public static async Task<string> GetUserAsync(string username) =>
        await Read(await Client.GetAsync($"https://api.github.com/users/{username}"));

    public static async Task<string> GetIssuesAsync(string ownerAndRepo, string? state = null)
    {
        var url = $"https://api.github.com/repos/{ownerAndRepo}/issues";
        if (!string.IsNullOrWhiteSpace(state)) url += $"?state={Uri.EscapeDataString(state)}";
        return await Read(await Client.GetAsync(url));
    }

    /// <summary>Creates an issue (needs a personal access token). Title and body are JSON-escaped.</summary>
    public static async Task<string> CreateIssueAsync(string ownerAndRepo, string token, string title, string body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.github.com/repos/{ownerAndRepo}/issues");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new { title, body });
        return await Read(await Client.SendAsync(request));
    }

    public static async Task<string> UpdateIssueAsync(string ownerAndRepo, string token, int issueNumber, string title, string body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"https://api.github.com/repos/{ownerAndRepo}/issues/{issueNumber}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new { title, body });
        return await Read(await Client.SendAsync(request));
    }
}
