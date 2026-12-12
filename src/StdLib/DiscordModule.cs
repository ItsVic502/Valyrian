using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Valyrian.StdLib;

// Several bots in one process, gateway + REST, no NuGet dependency.
public static class DiscordModule
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private static readonly ConcurrentDictionary<string, Bot> Bots = new();
    private static readonly BlockingCollection<DiscordEvent> Events = new(5000);
    private static readonly List<(string name, Func<TimeSpan> delay, bool now)> Timers = new();
    private static string _api = "https://discord.com/api/v10";

    private sealed class Bot
    {
        public string Name = "", Token = "", AppId = "", Gateway = "";
        public int Intents;
        public string? Session, ResumeUrl;
        public long? Sequence;
        public volatile bool Acked = true, Dead;
        public ClientWebSocket? Socket;
        public JsonObject? Presence;
        public readonly SemaphoreSlim SendLock = new(1, 1);
    }

    private static Bot Get(string name)
        => Bots.TryGetValue(name, out var b) ? b : throw new Exception($"Unknown bot '{name}'");

    // Intents: 1 guilds, 128 voice states, 512 messages, 4096 DMs, 32768 message content (privileged).
    public static void add(string name, string token, int intents)
    {
        if (string.IsNullOrWhiteSpace(token)) throw new Exception($"Empty token for bot '{name}'");
        // Test override, localhost only so tokens cannot be redirected elsewhere.
        var test = Environment.GetEnvironmentVariable("VALYRIAN_DISCORD_API");
        if (test != null && test.StartsWith("http://127.0.0.1:")) _api = test;

        var bot = new Bot { Name = name, Token = token, Intents = intents };
        bot.AppId = Call(bot, "GET", "/oauth2/applications/@me")!["id"]!.ToString();
        bot.Gateway = Call(bot, "GET", "/gateway/bot")!["url"]!.ToString();
        if (!Bots.TryAdd(name, bot)) throw new Exception($"Bot '{name}' already added");
        Task.Run(() => Connect(bot));
    }

    // ---------- Event loop ----------

    public static void every(string timer, int minutes)
    {
        if (minutes < 1) throw new Exception("Timer interval must be at least 1 minute");
        Timers.Add((timer, () => TimeSpan.FromMinutes(minutes), true));
    }

    public static void dailyAt(string timer, int hour, int minute, string timeZone)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        Timers.Add((timer, () =>
        {
            var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime;
            var at = now.Date.AddHours(hour).AddMinutes(minute);
            if (at <= now.AddSeconds(1)) at = at.AddDays(1);
            return TimeZoneInfo.ConvertTimeToUtc(at, zone) - DateTime.UtcNow;
        }, false));
    }

    // Calls a static "def void handler(DiscordEvent ev)" for each event, concurrently.
    public static void run(string className, string handler)
    {
        var method = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name?.StartsWith("ValyrianRuntime_") == true)
            .Select(a => a.GetType(className)?.GetMethod(handler, BindingFlags.Public | BindingFlags.Static))
            .FirstOrDefault(m => m != null)
            ?? throw new Exception($"Handler {className}.{handler} not found");

        var running = new ConcurrentDictionary<string, bool>();
        var waiting = new HashSet<string>(Bots.Keys);
        bool timersStarted = false;
        if (waiting.Count == 0) StartTimers();

        foreach (var ev in Events.GetConsumingEnumerable())
        {
            // a timer still running is skipped rather than overlapped
            if (ev.kind == "timer" && !running.TryAdd(ev.name, true)) continue;
            Task.Run(() =>
            {
                try { method.Invoke(null, new object[] { ev }); }
                catch (TargetInvocationException e)
                {
                    Console.Error.WriteLine($"[{ev.bot} {ev.kind} {ev.name}] {e.InnerException}");
                }
                finally { if (ev.kind == "timer") running.TryRemove(ev.name, out _); }
            });
            if (!timersStarted && ev.kind == "ready")
            {
                waiting.Remove(ev.bot);
                if (waiting.Count == 0) { timersStarted = true; StartTimers(); }
            }
        }
        throw new Exception("All bots disconnected");
    }

    private static void StartTimers()
    {
        foreach (var (name, delay, now) in Timers)
            _ = Task.Run(async () =>
            {
                if (now) Events.TryAdd(new DiscordEvent { kind = "timer", name = name });
                while (!Events.IsAddingCompleted)
                {
                    await Task.Delay(delay());
                    if (!Events.IsAddingCompleted) Events.TryAdd(new DiscordEvent { kind = "timer", name = name });
                }
            });
    }

    // ---------- Actions ----------

    public static List<object> bots() => Bots.Keys.OrderBy(k => k).Cast<object>().ToList();
    public static bool isOnline(string bot) => Get(bot) is { Dead: false, Socket.State: WebSocketState.Open };

    // Drops the gateway connection; a fresh session is opened automatically.
    public static void restart(string bot)
    {
        var b = Get(bot);
        b.Session = null;
        b.ResumeUrl = null;
        b.Sequence = null;
        b.Socket?.Abort();
    }

    public static void register(string bot, List<object> commands)
    {
        var b = Get(bot);
        var body = new JsonArray(commands.Select(c => (JsonNode?)((Command)c).Data.DeepClone()).ToArray());
        Call(b, "PUT", $"/applications/{b.AppId}/commands", body);
    }

    public static string send(string bot, string channelId, Message m)
        => Call(Get(bot), "POST", $"/channels/{channelId}/messages", m.Build(false))!["id"]?.ToString() ?? "";

    public static void edit(string bot, string channelId, string messageId, Message m)
        => Call(Get(bot), "PATCH", $"/channels/{channelId}/messages/{messageId}", m.Build(true));

    public static string dm(string bot, string userId, Message m)
    {
        var channel = Call(Get(bot), "POST", "/users/@me/channels",
            new JsonObject { ["recipient_id"] = userId })!["id"]!.ToString();
        return send(bot, channel, m);
    }

    public static void react(string bot, string channelId, string messageId, string emoji)
        => Call(Get(bot), "PUT",
            $"/channels/{channelId}/messages/{messageId}/reactions/{Uri.EscapeDataString(emoji)}/@me");

    public static void defer(DiscordEvent ev) => Defer(ev, false);
    public static void deferPrivate(DiscordEvent ev) => Defer(ev, true);

    private static void Defer(DiscordEvent ev, bool ephemeral)
    {
        if (ev.Token == "" || ev.Deferred || ev.Answered) return;
        // a button or select defers its own message; a command shows "thinking"
        var body = new JsonObject { ["type"] = ev.kind is "button" or "select" ? 6 : 5 };
        if (ephemeral) body["data"] = new JsonObject { ["flags"] = 64 };
        Callback(ev, body);
        ev.Deferred = true;
    }

    public static void reply(DiscordEvent ev, string text) => reply(ev, new Message(text));

    public static void reply(DiscordEvent ev, Message m)
    {
        var b = Get(ev.bot);
        var body = m.Build(false);
        if (ev.Token == "")
        {
            if (ev.messageId != "") body["message_reference"] = new JsonObject { ["message_id"] = ev.messageId };
            Call(b, "POST", $"/channels/{ev.channelId}/messages", body);
        }
        // after a deferred component, @original is the clicked message: post a follow-up instead
        else if (ev.Answered || (ev.Deferred && ev.kind is "button" or "select"))
            Call(b, "POST", $"/webhooks/{b.AppId}/{ev.Token}", body);
        else if (ev.Deferred)
            Call(b, "PATCH", $"/webhooks/{b.AppId}/{ev.Token}/messages/@original", body);
        else
            Callback(ev, new JsonObject { ["type"] = 4, ["data"] = body });
        ev.Answered = true;
    }

    // Replace the message carrying the clicked component (or the original response).
    public static void update(DiscordEvent ev, Message m)
    {
        var b = Get(ev.bot);
        if (ev.Deferred || ev.Answered)
            Call(b, "PATCH", $"/webhooks/{b.AppId}/{ev.Token}/messages/@original", m.Build(true));
        else
            Callback(ev, new JsonObject { ["type"] = 7, ["data"] = m.Build(true) });
        ev.Answered = true;
    }

    public static void showModal(DiscordEvent ev, Modal modal)
    {
        Callback(ev, new JsonObject { ["type"] = 9, ["data"] = modal.Data.DeepClone() });
        ev.Answered = true;
    }

    public static void suggest(DiscordEvent ev, List<object> values)
    {
        var choices = new JsonArray(values.Take(25).Select(v =>
            (JsonNode?)new JsonObject { ["name"] = v.ToString(), ["value"] = v.ToString() }).ToArray());
        Callback(ev, new JsonObject { ["type"] = 8, ["data"] = new JsonObject { ["choices"] = choices } });
    }

    private static void Callback(DiscordEvent ev, JsonObject body)
        => Call(Get(ev.bot), "POST", $"/interactions/{ev.Id}/{ev.Token}/callback", body);

    // Deletes up to "limit" recent messages (0 = all). Bulk delete only accepts messages under 14 days old.
    public static int purge(string bot, string channelId, int limit)
    {
        var b = Get(bot);
        int deleted = 0;
        string before = "";
        while (limit == 0 || deleted < limit)
        {
            int size = limit == 0 ? 100 : Math.Min(100, limit - deleted);
            var page = (JsonArray)Call(b, "GET", $"/channels/{channelId}/messages?limit={size}{before}")!;
            if (page.Count == 0) break;
            var ids = page.Select(m => m!["id"]!.ToString()).ToList();
            before = "&before=" + ids[^1];
            var cutoff = DateTimeOffset.UtcNow.AddDays(-13.9).ToUnixTimeMilliseconds();
            var recent = ids.Where(id => (long)(ulong.Parse(id) >> 22) + 1420070400000 > cutoff).ToList();
            if (recent.Count > 1)
                Call(b, "POST", $"/channels/{channelId}/messages/bulk-delete",
                    new JsonObject { ["messages"] = new JsonArray(recent.Select(i => (JsonNode?)JsonValue.Create(i)).ToArray()) });
            foreach (var id in recent.Count > 1 ? ids.Except(recent) : ids)
                Call(b, "DELETE", $"/channels/{channelId}/messages/{id}");
            deleted += ids.Count;
        }
        return deleted;
    }

    // Any other REST endpoint (members, bans, threads, roles...).
    public static Json api(string bot, string method, string path) => new(Call(Get(bot), method, path));
    public static Json api(string bot, string method, string path, Json body)
        => new(Call(Get(bot), method, path, body.Node));

    // status: online, idle, dnd. type: 0 playing, 2 listening, 3 watching, 5 competing.
    public static void presence(string bot, int type, string text, string status)
    {
        var b = Get(bot);
        b.Presence = new JsonObject
        {
            ["since"] = null, ["afk"] = false, ["status"] = status,
            ["activities"] = new JsonArray((JsonNode)new JsonObject { ["name"] = text, ["type"] = type })
        };
        SendIfOpen(b, new JsonObject { ["op"] = 3, ["d"] = b.Presence.DeepClone() });
    }

    // Shows the bot in a voice channel, muted and deafened (no audio). Call on "ready".
    public static void joinVoice(string bot, string guildId, string channelId)
        => SendIfOpen(Get(bot), new JsonObject
        {
            ["op"] = 4,
            ["d"] = new JsonObject
            { ["guild_id"] = guildId, ["channel_id"] = channelId, ["self_mute"] = true, ["self_deaf"] = true }
        });

    private static void SendIfOpen(Bot b, JsonNode packet)
    {
        if (b.Socket is { State: WebSocketState.Open } s) Send(b, s, packet).GetAwaiter().GetResult();
    }

    // ---------- REST ----------

    private static JsonNode? Call(Bot bot, string method, string path, JsonNode? body = null)
    {
        for (int attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), _api + path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bot", bot.Token);
            request.Headers.TryAddWithoutValidation("User-Agent", "DiscordBot (https://github.com/ItsVic502/Valyrian, 0.3)");
            if (body != null)
                request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            using var response = Http.Send(request);
            var text = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if ((int)response.StatusCode == 429 && attempt < 5)
            {
                Thread.Sleep(TimeSpan.FromSeconds(JsonNode.Parse(text)?["retry_after"]?.GetValue<double>() ?? 1));
                continue;
            }
            // paths are not printed: interaction paths contain tokens
            if (!response.IsSuccessStatusCode)
                throw new Exception($"Discord API {(int)response.StatusCode}: {text}");
            return text.Length == 0 ? null : JsonNode.Parse(text);
        }
    }

    // ---------- Gateway ----------

    private static async Task Connect(Bot b)
    {
        int delay = 1;
        while (!b.Dead)
        {
            using var socket = new ClientWebSocket();
            using var stop = new CancellationTokenSource();
            try
            {
                await socket.ConnectAsync(new Uri((b.ResumeUrl ?? b.Gateway) + "?v=10&encoding=json"), stop.Token);
                b.Socket = socket;
                while (socket.State == WebSocketState.Open)
                {
                    var packet = await Receive(socket, stop.Token);
                    if (packet == null) break;
                    int op = packet["op"]!.GetValue<int>();
                    if (op == 10)
                    {
                        b.Acked = true;
                        _ = Heartbeat(b, socket, packet["d"]!["heartbeat_interval"]!.GetValue<int>(), stop);
                        await Send(b, socket, b.Session == null ? Identify(b) : Resume(b));
                    }
                    else if (op == 11) b.Acked = true;
                    else if (op == 1) await Send(b, socket, new JsonObject { ["op"] = 1, ["d"] = b.Sequence });
                    else if (op == 7) break;
                    else if (op == 9)
                    {
                        if (!packet["d"]!.GetValue<bool>()) { b.Session = null; b.ResumeUrl = null; b.Sequence = null; }
                        await Task.Delay(Random.Shared.Next(1000, 5000));
                        break;
                    }
                    else if (op == 0)
                    {
                        b.Sequence = packet["s"]!.GetValue<long>();
                        delay = 1;
                        Dispatch(b, packet["t"]!.GetValue<string>(), packet["d"]!);
                    }
                }
                var code = (int?)socket.CloseStatus;
                if (code is 4004 or 4010 or 4011 or 4012 or 4013 or 4014)
                {
                    b.Dead = true;
                    Console.Error.WriteLine($"[{b.Name}] gateway closed: {code} {socket.CloseStatusDescription}");
                }
            }
            catch (Exception ex) { Console.Error.WriteLine($"[{b.Name}] reconnecting: {ex.Message}"); }
            stop.Cancel();
            b.Socket = null;
            if (b.Dead) break;
            await Task.Delay(TimeSpan.FromSeconds(delay));
            delay = Math.Min(delay * 2, 60);
        }
        if (Bots.Values.All(x => x.Dead)) Events.CompleteAdding();
    }

    private static JsonObject Identify(Bot b)
    {
        var data = new JsonObject
        {
            ["token"] = b.Token, ["intents"] = b.Intents,
            ["properties"] = new JsonObject { ["os"] = "linux", ["browser"] = "valyrian", ["device"] = "valyrian" }
        };
        if (b.Presence != null) data["presence"] = b.Presence.DeepClone();
        return new JsonObject { ["op"] = 2, ["d"] = data };
    }

    private static JsonObject Resume(Bot b) => new()
    {
        ["op"] = 6,
        ["d"] = new JsonObject { ["token"] = b.Token, ["session_id"] = b.Session, ["seq"] = b.Sequence }
    };

    private static async Task Heartbeat(Bot b, ClientWebSocket socket, int interval, CancellationTokenSource stop)
    {
        try
        {
            await Task.Delay((int)(interval * Random.Shared.NextDouble()), stop.Token);
            while (true)
            {
                if (!b.Acked) { stop.Cancel(); return; }
                b.Acked = false;
                await Send(b, socket, new JsonObject { ["op"] = 1, ["d"] = b.Sequence });
                await Task.Delay(interval, stop.Token);
            }
        }
        catch (Exception) { /* connection torn down */ }
    }

    private static async Task Send(Bot b, ClientWebSocket socket, JsonNode packet)
    {
        await b.SendLock.WaitAsync();
        try
        {
            await socket.SendAsync(Encoding.UTF8.GetBytes(packet.ToJsonString()),
                WebSocketMessageType.Text, true, CancellationToken.None);
        }
        finally { b.SendLock.Release(); }
    }

    private static async Task<JsonNode?> Receive(ClientWebSocket socket, CancellationToken token)
    {
        var buffer = new byte[16 * 1024];
        using var message = new MemoryStream();
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
            if (result.MessageType == WebSocketMessageType.Close) return null;
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);
        return JsonNode.Parse(Encoding.UTF8.GetString(message.ToArray()));
    }

    // ---------- Dispatch ----------

    private static string Str(JsonNode? node) => node?.ToString() ?? "";
    private static long Bits(JsonNode? node) => long.TryParse(Str(node), out var v) ? v : 0;

    private static void Dispatch(Bot b, string type, JsonNode d)
    {
        DiscordEvent ev;
        if (type == "READY")
        {
            b.Session = Str(d["session_id"]);
            b.ResumeUrl = Str(d["resume_gateway_url"]);
            ev = new DiscordEvent { bot = b.Name, kind = "ready", userName = Str(d["user"]?["username"]), raw = new Json(d.DeepClone()) };
        }
        else if (type == "MESSAGE_CREATE")
        {
            ev = new DiscordEvent
            {
                bot = b.Name, kind = "message", content = Str(d["content"]),
                userName = Str(d["author"]?["username"]), userId = Str(d["author"]?["id"]),
                isBot = d["author"]?["bot"]?.GetValue<bool>() ?? false,
                channelId = Str(d["channel_id"]), guildId = Str(d["guild_id"]), messageId = Str(d["id"]),
                raw = new Json(d.DeepClone())
            };
        }
        else if (type == "INTERACTION_CREATE")
        {
            int t = d["type"]!.GetValue<int>();
            var data = d["data"]!;
            var user = d["member"]?["user"] ?? d["user"];
            var kind = t switch
            {
                2 => "command", 3 => Str(data["component_type"]) == "2" ? "button" : "select",
                4 => "autocomplete", 5 => "modal", _ => ""
            };
            if (kind == "") return;
            ev = new DiscordEvent
            {
                bot = b.Name, kind = kind, name = Str(t is 2 or 4 ? data["name"] : data["custom_id"]),
                userName = Str(user?["username"]), userId = Str(user?["id"]),
                channelId = Str(d["channel_id"]), guildId = Str(d["guild_id"]),
                messageId = Str(d["message"]?["id"]), raw = new Json(d.DeepClone()),
                values = (data["values"] as JsonArray)?.Select(v => (object)Str(v)).ToList() ?? new()
            };
            ev.Id = Str(d["id"]);
            ev.Token = Str(d["token"]);
            ev.Permissions = Bits(d["member"]?["permissions"]);
            ev.AppPermissions = Bits(d["app_permissions"]);
            ReadOptions(ev, data["options"] as JsonArray);
            if (t == 5)
                foreach (var row in data["components"]!.AsArray())
                    foreach (var input in row!["components"]!.AsArray())
                        ev.Values[Str(input!["custom_id"])] = Str(input["value"]);
        }
        else return;
        // never block the gateway reader, or heartbeat ACKs stop being read
        if (!Events.IsAddingCompleted && !Events.TryAdd(ev)) Console.Error.WriteLine("Event queue full, event dropped");
    }

    private static void ReadOptions(DiscordEvent ev, JsonArray? options)
    {
        if (options == null) return;
        foreach (var o in options)
        {
            if (Str(o!["type"]) is "1" or "2")
            {
                ev.name += " " + Str(o["name"]);
                ReadOptions(ev, o["options"] as JsonArray);
                continue;
            }
            ev.Values[Str(o["name"])] = Str(o["value"]);
            if (o["focused"]?.GetValue<bool>() == true)
            {
                ev.focused = Str(o["value"]);
                ev.focusedName = Str(o["name"]);
            }
        }
    }
}
