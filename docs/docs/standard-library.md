# Standard Library

Standard-library modules are available to every Valyrian program without an
`import` directive. Use `import` to include another `.vy` source file. Put
calls inside a method in a class:

```text
class Program {
    def void Main() {
        flt root = MathModule.sqrt(81)
        print(root)
    }
}
```

## MathModule

- `sqrt(value)`, `pow(value, exponent)`, `abs(value)`, `floor(value)`, and
  `ceil(value)` provide common math operations.
- `PI` is the value of pi.

## RandomModule

- `intRange(min, max)` returns an integer from `min` inclusive to `max`
  exclusive.
- `flt()` returns a floating-point value in the range `[0, 1)`.

## JsonModule

- `stringify(value)` serializes a value to JSON.
- `parse(json)` parses a JSON object into a dictionary. It returns `null` when
  the JSON value is `null`.
- `text(obj, key)` reads a string field from a parsed object or SQL row.

The parse method returns a dictionary for JSON objects; it is not a general
query API for every JSON shape.

## SqlModule

`execute(connectionString, query)` and `execute(connectionString, query, args)`
execute statements that do not return rows.
`query(connectionString, sql)` and `query(connectionString, sql, args)` return
result rows as a list of dictionaries.

```text
SqlModule.execute("Data Source=app.db", "CREATE TABLE notes (text TEXT)")
```

Use `$p0`, `$p1`, and so on for positional parameters. Pass values as a list:

```text
SqlModule.execute("Data Source=app.db",
    "INSERT INTO notes (text) VALUES ($p0)",
    ["hello"])
list rows = SqlModule.query("Data Source=app.db", "SELECT text FROM notes")
```

## Json

`Json.parse(text)` creates a mutable JSON value. It supports dotted paths,
arrays, and object fields:

- `text(path)`, `number(path)`, `flag(path)`, and `at(path)`
- `has(path)`, `items(path)`, and `keys()`
- `set(key, value)` and `add(key, value)`

## EnvModule

- `EnvModule.load(path)` loads an environment file. Existing variables take
  precedence.
- `EnvModule.get(key)` returns an environment variable, or an empty string.

## HttpModule

- `get(url)` sends an HTTP GET request.
- `get(url, header, value)` sends a GET request with one custom header.
- `post(url, json)` sends an HTTP POST request with a JSON content type.

## FernetModule

`encrypt(key, text)` and `decrypt(key, token)` use a 32-byte base64url Fernet
key compatible with Python's Fernet format.

## ProcessModule

`run(program, args, directory, timeoutSeconds)` runs a program without a shell.
An optional fifth argument provides standard input. The result exposes `code`
and `output`.

## SystemModule

The Linux module provides CPU temperature and percentage, memory and disk
usage, process memory, and system uptime.

## DiscordModule

Discord support includes bot setup and event handling, REST API calls, messages,
embeds, components, modals, slash commands, autocomplete, reactions, timers,
voice joins, presence updates, and message purging.

## UIModule

`startWindow(title, width, height)` opens a desktop window with the given title
and dimensions. The call runs the desktop application until the window closes.

```text
UIModule.startWindow("Valyrian app", 800, 600)
```

See the [website reference](../pages/standard-library.html).
