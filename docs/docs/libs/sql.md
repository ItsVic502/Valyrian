# SqlModule

`SqlModule` executes SQLite statements and queries.

| Member | Description |
|---|---|
| `execute(connectionString, query)` | Execute a statement with no parameters |
| `execute(connectionString, query, args)` | Execute a parameterized statement |
| `query(connectionString, sql)` | Return rows as a list of dictionaries |
| `query(connectionString, sql, args)` | Return parameterized query rows |

Use `$p0`, `$p1`, and so on for positional parameters. Pass values in a list.

```text
SqlModule.execute("Data Source=app.db",
    "CREATE TABLE notes (text TEXT)")

SqlModule.execute("Data Source=app.db",
    "INSERT INTO notes (text) VALUES ($p0)",
    ["hello"])

list rows = SqlModule.query("Data Source=app.db",
    "SELECT text FROM notes")
```

Always use parameters for untrusted values instead of concatenating SQL text.
