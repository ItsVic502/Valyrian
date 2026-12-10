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

The parse method returns a dictionary for JSON objects; it is not a general
query API for every JSON shape.

## SqlModule

`execute(connectionString, query)` opens a SQLite connection and executes a
statement that does not return rows, such as `CREATE TABLE`, `INSERT`, `UPDATE`,
or `DELETE`. The connection closes after each call. It does not return results
from `SELECT` queries.

```text
SqlModule.execute("Data Source=app.db", "CREATE TABLE notes (text TEXT)")
```

## UIModule

`startWindow(title, width, height)` opens a desktop window with the given title
and dimensions. The call runs the desktop application until the window closes.

```text
UIModule.startWindow("Valyrian app", 800, 600)
```

See the [website reference](../pages/standard-library.html).
