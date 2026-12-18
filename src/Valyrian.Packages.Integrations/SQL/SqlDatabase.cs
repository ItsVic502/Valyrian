using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace Valyrian.Packages.SQL
{
    public class SqlDatabase
    {
        private readonly string _connectionString;

        public SqlDatabase(string dbPath)
        {
            _connectionString = $"Data Source={dbPath}";
        }

        // Execute a command with no result set (CREATE, INSERT, UPDATE, DELETE)
        public void Execute(string query)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.ExecuteNonQuery();
        }

        // Execute a SELECT query and return rows as dictionaries
        public List<Dictionary<string, object>> Query(string query)
        {
            var results = new List<Dictionary<string, object>>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = query;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    row[reader.GetName(i)] = reader.GetValue(i);
                }
                results.Add(row);
            }
            return results;
        }

        public void Execute(string query, IReadOnlyDictionary<string, object?> parameters)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = query;
            AddParameters(command, parameters);
            command.ExecuteNonQuery();
        }

        public List<Dictionary<string, object>> Query(
            string query,
            IReadOnlyDictionary<string, object?> parameters)
        {
            var results = new List<Dictionary<string, object>>();
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = query;
            AddParameters(command, parameters);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < reader.FieldCount; i++)
                    row[reader.GetName(i)] = reader.GetValue(i);
                results.Add(row);
            }
            return results;
        }

        public object? Scalar(string query)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = query;
            return command.ExecuteScalar();
        }

        private static void AddParameters(
            Microsoft.Data.Sqlite.SqliteCommand command,
            IReadOnlyDictionary<string, object?> parameters)
        {
            foreach (var (name, value) in parameters)
            {
                string parameterName = name.StartsWith("@") ? name : $"@{name}";
                command.Parameters.AddWithValue(parameterName, value ?? DBNull.Value);
            }
        }
    }
}