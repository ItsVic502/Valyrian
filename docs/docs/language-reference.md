# Language Reference

Valyrian source files use the `.vy` extension. The runtime reads the source,
lexes and parses it, generates C#, compiles it in memory with Roslyn, and runs
`Program.Main`.

```text
class Program {
    def void Main() {
        print("Hello")
    }
}
```

## Program structure

The top level contains `class` declarations. The executable entry point is
`Main` inside a class named `Program`.

```text
class Program {
    def void Main() {
        // Statements
    }
}
```

Additional classes can be declared in the entry file or loaded with `import`.
Methods are declared inside a class using `def`, a return type, a name, and
comma-separated typed parameters.

```text
class Calculator {
    def intr add(intr left, intr right) {
        return left + right
    }
}
```

## Types

| Keyword | Generated C# type | Purpose |
|---|---|---|
| `intr` / `int` | `int` | 32-bit integer |
| `flt` | `double` | 64-bit floating-point number |
| `strg` / `str` | `string` | Text |
| `bool` | `bool` | Boolean |
| `list` | `List<object>` | Ordered collection |
| `dict` | `Dictionary<string, object>` | String-keyed dictionary |
| `void` | `void` | Method with no return value |
| `tupl` | — | Reserved; not mapped for variable declarations |

Union return types are mapped to `object`. Separate return types with `||`:

```text
def strg || void findName() {
    return "Ada"
}
```

## Variables

Declare a variable with a type, name, and `=`. Reassign it without repeating
the type. Statements do not use trailing semicolons.

```text
intr count = 10
count = count + 1

strg name = "Ada"
bool active = true
flt ratio = 1.25
```

## Literals

| Kind | Example |
|---|---|
| Integer | `42`, `-7` |
| Floating point | `3.14`, `-0.5` |
| String | `"Ada"` |
| Boolean | `true`, `false` |
| List | `[1, 2, 3]` |
| Empty list | `[]` |

Numbers containing a decimal point are doubles. Whole numbers are integers.
String literals use double quotes.

## Operators

| Category | Operators |
|---|---|
| Arithmetic | `+`, `-`, `*`, `/` |
| Comparison | `==`, `!=`, `<`, `<=`, `>`, `>=` |
| Boolean | `&&`, `||`, `!` |
| Assignment | `=` |

Multiplication and division bind more tightly than addition and subtraction.
Comparisons are evaluated after arithmetic. Use parentheses to group expressions.

```text
intr result = (10 + 5) * 2
bool allowed = result >= 20 && result != 100
```

`||` has two meanings: boolean OR in an expression and union separator in a
method return type.

## Methods and calls

Call a module method with dot syntax:

```text
flt root = MathModule.sqrt(81)
print(root)
```

Construct a class with `ClassName()` and call its methods:

```text
class Helper {
    def void greet() {
        print("Hello")
    }
}

class Program {
    def void Main() {
        Helper h = Helper()
        h.greet()
    }
}
```

Use `return` to return a value and omit it for a `void` method.

## Instance fields

Prefix a dynamic field name with `@`. Fields are stored separately for each
instance of a non-`Program` class.

```text
class Person {
    def void setName(strg name) {
        @name = name
    }

    def strg getName() {
        return @name
    }
}
```

## Lists

Square brackets create a list. Items are comma-separated.

```text
list values = [1, 2, 3]
foreach value in values {
    print(value)
}
```

List values are generated as `List<object>`. Access an item with bracket
notation:

```text
intr first = values[0]
```

## Imports

Put an `import` directive on its own line to include another source file:

```text
import "helpers.vy"
import helpers
import tools.math
```

A quoted path names a file. Dotted names are converted to folders, and a
missing `.vy` suffix is added automatically. Paths resolve relative to the
file containing the directive. Imports are nested and each resolved file is
loaded only once.

## Comments

Use `//` for a line comment or `/* ... */` for a block comment.

```text
// Line comment
print("Code")

/* Block
   comment */
