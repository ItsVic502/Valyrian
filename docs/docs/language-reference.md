# Language Reference

Every Valyrian program contains a `Program` class with a `Main` method.

```text
class Program {
    def void Main() {
        print("Hello")
    }
}
```

## Types

| Keyword | Description |
|---|---|
| `intr` / `int` | Integer |
| `flt` | Floating-point number |
| `strg` / `str` | String |
| `bool` | Boolean |
| `list` | Ordered list |
| `tupl` | Tuple-style array |
| `dict` | Dictionary with string keys and object values |

`int` is also accepted for `intr`, and `str` for `strg`. The `tupl` token is
recognized but is not yet mapped for compiled variable declarations; use
`list` for a collection variable that runs.

## Operators

Arithmetic: `+`, `-`, `*`, `/` (`*` and `/` bind more tightly than `+` and `-`)

Comparison: `==`, `!=`, `<`, `<=`, `>`, `>=` (comparisons are evaluated after arithmetic)

Assignment: `=`

Use parentheses to group expressions. `||` is used for union return types; it
is not a boolean OR operator. Boolean `&&` and `||` expressions are not
implemented.

## Methods

Methods are declared inside a class using `def`, a return type, a name, and
typed parameters:

```text
class Calculator {
    def intr add(intr left, intr right) {
        return left + right
    }
}
```

The program entry point is `Main` inside a class named `Program`.

## Lists

Square brackets create a list literal. Items are comma-separated; use
`foreach item in values` to iterate:

```text
list values = [1, 2, 3]
foreach value in values {
    print(value)
}
```

## Imports

Put an `import` directive on its own line to include another source file. A
quoted path names a file, and a dotted name uses folders as modules:

```text
import "helpers.vy"
import helpers
import tools.math
```

These load `helpers.vy`, `helpers.vy`, and `tools/math.vy`, respectively. The
`.vy` extension is added when it is missing. Paths are resolved from the folder
of the file containing the import, so imports can be nested. A file that has
already been imported is only loaded once. See the
[beginner-friendly multi-file example](../pages/getting-started.html).

## Comments

Use `//` for a comment that continues to the end of the line, or `/* ... */`
for a block comment.
