using Valyrian.Packages.DiscordPkg;
using Valyrian.Packages.SQL;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

/// <summary>SQLite databases: <c>db = SQL.open("app.db")</c>, then <c>db.execute(...)</c> / <c>db.query(...)</c>.</summary>
[ValyrianModule("SQL", Description = "SQLite databases")]
public static class SqlPackage
{
    public static SqlDatabase Open(string path) => new(path);
}

/// <summary>Discord bots: <c>bot = Discord.createBot()</c>, then <c>bot.start(token)</c>.</summary>
[ValyrianModule("Discord", Description = "Discord bots")]
public static class DiscordPackage
{
    public static ValyrianBot CreateBot() => new();
}
