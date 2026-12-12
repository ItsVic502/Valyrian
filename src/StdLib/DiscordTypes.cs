using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Valyrian.StdLib;

public class Embed
{
    internal readonly JsonObject Data = new();
    public Embed() { }
    public Embed(string title, string description, int color)
    {
        if (title != "") Data["title"] = title;
        if (description != "") Data["description"] = description;
        Data["color"] = color;
    }
    public void field(string name, string value, bool inline)
    {
        if (Data["fields"] is not JsonArray f) Data["fields"] = f = new JsonArray();
        f.Add((JsonNode)new JsonObject { ["name"] = name, ["value"] = value, ["inline"] = inline });
    }
    public void footer(string text) => Data["footer"] = new JsonObject { ["text"] = text };
    public void author(string name, string iconUrl)
    {
        var a = new JsonObject { ["name"] = name };
        if (iconUrl != "") a["icon_url"] = iconUrl;
        Data["author"] = a;
    }
    public void thumbnail(string url) => Data["thumbnail"] = new JsonObject { ["url"] = url };
    public void image(string url) => Data["image"] = new JsonObject { ["url"] = url };
}

public class Message
{
    private string _content = "";
    private bool _private;
    private readonly List<Embed> _embeds = new();
    private readonly List<JsonArray> _rows = new();

    public Message() { }
    public Message(string content) => _content = content;

    public void embed(Embed e) => _embeds.Add(e);
    public void ephemeral() => _private = true;

    // styles: 1 blue, 2 grey, 3 green, 4 red. State belongs in the id ("trial:died:123").
    public void button(string id, string label, int style) => button(id, label, style, "", false);
    public void button(string id, string label, int style, string emoji, bool disabled)
    {
        var b = new JsonObject { ["type"] = 2, ["style"] = style, ["custom_id"] = id, ["disabled"] = disabled };
        if (label != "") b["label"] = label;
        if (emoji != "") b["emoji"] = new JsonObject { ["name"] = emoji };
        if (_rows.Count == 0 || _rows[^1].Count >= 5 || (int)_rows[^1][0]!["type"]! != 2) row();
        _rows[^1].Add((JsonNode)b);
    }
    public void row() { if (_rows.Count == 0 || _rows[^1].Count > 0) _rows.Add(new JsonArray()); }
    public void select(string id, string placeholder)
    {
        row();
        _rows[^1].Add((JsonNode)new JsonObject
        { ["type"] = 3, ["custom_id"] = id, ["placeholder"] = placeholder, ["options"] = new JsonArray() });
    }
    public void choice(string label, string value)
        => ((JsonArray)_rows[^1][0]!["options"]!).Add((JsonNode)new JsonObject { ["label"] = label, ["value"] = value });

    // An edit always sends components, so an empty list removes old buttons.
    internal JsonObject Build(bool edit)
    {
        var body = new JsonObject
        {
            ["content"] = _content,
            ["embeds"] = new JsonArray(_embeds.Select(e => (JsonNode?)e.Data.DeepClone()).ToArray()),
            ["allowed_mentions"] = new JsonObject { ["parse"] = new JsonArray((JsonNode)"users") }
        };
        var rows = _rows.Where(r => r.Count > 0)
            .Select(r => (JsonNode?)new JsonObject { ["type"] = 1, ["components"] = r.DeepClone() }).ToArray();
        if (edit || rows.Length > 0) body["components"] = new JsonArray(rows);
        if (_private && !edit) body["flags"] = 64;
        return body;
    }
}

public class Modal
{
    internal readonly JsonObject Data;
    public Modal(string id, string title)
        => Data = new JsonObject { ["custom_id"] = id, ["title"] = title, ["components"] = new JsonArray() };

    public void input(string id, string label, bool required, int maxLength, bool paragraph)
        => ((JsonArray)Data["components"]!).Add((JsonNode)new JsonObject
        {
            ["type"] = 1,
            ["components"] = new JsonArray((JsonNode)new JsonObject
            {
                ["type"] = 4, ["custom_id"] = id, ["label"] = label, ["style"] = paragraph ? 2 : 1,
                ["required"] = required, ["max_length"] = maxLength
            })
        });
}

public class Command
{
    internal readonly JsonObject Data;
    private JsonArray _options = new();
    private JsonObject? _last;

    public Command(string name, string description)
    {
        Data = new JsonObject { ["name"] = name, ["description"] = description, ["options"] = _options };
    }

    private void Add(int type, string name, string description, bool required)
    {
        _last = new JsonObject
        { ["type"] = type, ["name"] = name, ["description"] = description, ["required"] = required };
        _options.Add((JsonNode)_last);
    }
    public void text(string name, string description, bool required) => Add(3, name, description, required);
    public void number(string name, string description, bool required, int min, int max)
    {
        Add(4, name, description, required);
        _last!["min_value"] = min;
        _last["max_value"] = max;
    }
    public void boolean(string name, string description, bool required) => Add(5, name, description, required);
    public void user(string name, string description, bool required) => Add(6, name, description, required);
    public void channel(string name, string description, bool required) => Add(7, name, description, required);
    public void choice(string label, string value)
    {
        if (_last!["choices"] is not JsonArray c) _last["choices"] = c = new JsonArray();
        c.Add((JsonNode)new JsonObject { ["name"] = label, ["value"] = value });
    }
    public void autocomplete() => _last!["autocomplete"] = true;
    // Following options belong to this subcommand.
    public void sub(string name, string description)
    {
        var options = new JsonArray();
        ((JsonArray)Data["options"]!).Add((JsonNode)new JsonObject
        { ["type"] = 1, ["name"] = name, ["description"] = description, ["options"] = options });
        _options = options;
    }
}

public class DiscordEvent
{
    public string bot { get; init; } = "";
    public string kind { get; init; } = "";   // ready, message, command, autocomplete, button, select, modal, timer
    public string name { get; internal set; } = "";   // command, component/modal id, or timer name
    public string content { get; init; } = "";
    public string userId { get; init; } = "";
    public string userName { get; init; } = "";
    public bool isBot { get; init; }
    public string channelId { get; init; } = "";
    public string guildId { get; init; } = "";
    public string messageId { get; init; } = "";
    public string focused { get; internal set; } = "";   // autocomplete: text typed so far
    public string focusedName { get; internal set; } = "";
    public List<object> values { get; init; } = new();   // select menu
    public Json raw { get; init; } = new();

    internal string Id = "", Token = "";
    internal long Permissions, AppPermissions;
    internal bool Deferred, Answered;
    internal readonly Dictionary<string, string> Values = new();

    public string option(string key) => Values.GetValueOrDefault(key, "");
    public string field(string id) => Values.GetValueOrDefault(id, "");
    public bool has(string key) => Values.ContainsKey(key);
    // "trial:died:123".arg(1) == "died"
    public string arg(int index) => name.Split(':').ElementAtOrDefault(index) ?? "";

    public bool can(string permission) => Allows(Permissions, permission);
    public bool botCan(string permission) => Allows(AppPermissions, permission);

    private static bool Allows(long bits, string permission)
    {
        int bit = permission switch
        {
            "kick_members" => 1, "ban_members" => 2, "administrator" => 3, "manage_channels" => 4,
            "view_channel" => 10, "send_messages" => 11, "manage_messages" => 13,
            "read_message_history" => 16, "moderate_members" => 40,
            _ => throw new Exception($"Unknown permission '{permission}'")
        };
        return (bits & (1L << 3)) != 0 || (bits & (1L << bit)) != 0;
    }
}
