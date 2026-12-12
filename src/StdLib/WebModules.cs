using System;
using System.IO;
using System.Net.Http;
using System.Text;

namespace Valyrian.StdLib;

public static class EnvModule
{
    // Variables already set in the environment win over the file.
    public static void load(string path)
    {
        if (!File.Exists(path)) return;
        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            int eq = line.IndexOf('=');
            if (line.StartsWith('#') || eq < 1) continue;
            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim().Trim('"', '\'');
            if (Environment.GetEnvironmentVariable(key) == null)
                Environment.SetEnvironmentVariable(key, value);
        }
    }

    public static string get(string key) => Environment.GetEnvironmentVariable(key) ?? "";
}

public static class HttpModule
{
    private static readonly HttpClient Client = Create();

    private static HttpClient Create()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DiscordBotEcosystem/1.0");
        return client;
    }

    public static string get(string url) => Send(new HttpRequestMessage(HttpMethod.Get, url));

    public static string get(string url, string header, string value)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation(header, value);
        return Send(request);
    }

    public static string post(string url, string json) => Send(new HttpRequestMessage(HttpMethod.Post, url)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    });

    private static string Send(HttpRequestMessage request)
    {
        using var response = Client.Send(request);
        if (!response.IsSuccessStatusCode)
            throw new Exception($"{request.RequestUri?.Host} returned HTTP {(int)response.StatusCode}");
        return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
    }
}
