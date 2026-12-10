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
}

public static class SqlModule
{
    public static void execute(string connectionString, string query)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = query;
        command.ExecuteNonQuery();
        Console.WriteLine($"[SqlModule] Query executed successfully on database.");
    }
}