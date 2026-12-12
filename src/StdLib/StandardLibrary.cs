using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Valyrian.StdLib;

public static class MathModule
{
    public static double sqrt(double val) => Math.Sqrt(val);
    public static double pow(double x, double y) => Math.Pow(x, y);
    public static double abs(double val) => Math.Abs(val);
    public static double floor(double val) => Math.Floor(val);
    public static double ceil(double val) => Math.Ceiling(val);
    public static readonly double PI = Math.PI;
}

public static class RandomModule
{
    private static readonly Random _rand = new();
    public static int intRange(int min, int max) => _rand.Next(min, max);
    public static double flt() => _rand.NextDouble();
}

public static class JsonModule
{
    public static string stringify(object obj) => JsonSerializer.Serialize(obj);
    public static Dictionary<string, object>? parse(string json) 
        => JsonSerializer.Deserialize<Dictionary<string, object>>(json);

    // Reads a key from a parsed object or a SQL row; "" when missing.
    public static string text(object obj, string key)
    {
        if (obj is Dictionary<string, object> d)
            return d.TryGetValue(key, out var v) ? v?.ToString() ?? "" : "";
        if (obj is JsonElement { ValueKind: JsonValueKind.Object } e && e.TryGetProperty(key, out var p))
            return p.ToString();
        return "";
    }
}

public static class SqlModule
{
    // Parameters are referenced as $p0, $p1... Never concatenate user input into SQL.
    public static void execute(string connectionString, string query)
        => execute(connectionString, query, new List<object>());

    public static void execute(string connectionString, string query, List<object> args)
    {
        using var connection = Open(connectionString);
        using var command = Command(connection, query, args);
        command.ExecuteNonQuery();
    }

    public static List<object> query(string connectionString, string sql)
        => query(connectionString, sql, new List<object>());

    public static List<object> query(string connectionString, string sql, List<object> args)
    {
        using var connection = Open(connectionString);
        using var command = Command(connection, sql, args);
        using var reader = command.ExecuteReader();
        var rows = new List<object>();
        while (reader.Read())
        {
            var row = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = reader.IsDBNull(i) ? "" : reader.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }

    private static SqliteConnection Open(string connectionString)
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    private static SqliteCommand Command(SqliteConnection connection, string sql, List<object> args)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        for (int i = 0; i < args.Count; i++)
            command.Parameters.AddWithValue($"$p{i}", args[i]);
        return command;
    }
}
