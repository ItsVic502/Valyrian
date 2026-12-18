# Language Reference

Valyrian source files use the `.vy` extension. A source file is tokenized,
parsed into a `ProgramCompilationUnit` (namespace, imports and statements) and
executed by a tree-walking interpreter.

## Program structure

A file may start with a namespace, then contains `loads` directives, classes,
functions and statements. Top-level statements run in order. After that, if a
class named `Program` has a `Main` method, it is executed.

```text
namespace : Valyrian.MainApp
loads n:IO

class Program {
    def void Main() {
        print("Hello")
    }
}
```

The `Program` class may only contain `Main`. Scripts without a `Program` class
simply run their statements.

Lines starting with `#` are comments (also after code on the same line).
There are no semicolons. A statement ends at the end of the line, but a line
ending with a binary operator, or a line break inside `(...)` or `[...]`,
continues the expression.

## Variables

```text
int count = 10
flt ratio = 1.25
str name = "Ada"
bool active = true
int unset            # no initial value: 0 ("" for str, false, [], {} ...)

var score = 100      # the type is taken from the value and then fixed
dyn flexible = "x"   # any type, can change
flexible = 42
```

Declared types are checked when a variable is declared or assigned, when a
function is called and when it returns. An `int` is accepted where `flt` is
expected and converted. Assigning to a name that was never declared creates a
`dyn` variable.

## Types

| Keyword | Purpose |
|---|---|
| `int` | 64-bit integer |
| `flt` | Floating-point number |
| `str` | String |
| `bool` | Boolean |
| `list` | Ordered, mutable collection |
| `tupl` | Immutable tuple |
| `dict` | Dictionary with string keys |
| `void` | Function returns nothing |
| `inst` | Any object (an instance, a .NET object or a Python reference) |
| `var` | Type inferred from the initial value |
| `dyn` | Dynamic |

Class names are types too: `Helper h = Helper()`. Unions are written
`(int||str)` in return types. `type(x)` returns the name of a value's type.

## Literals

| Kind | Example |
|---|---|
| Integer | `42`, `-7` |
| Floating point | `3.14`, `-0.5` |
| String | `"Ada"` with escapes `\n \t \r \0 \" \\` |
| Boolean | `true`, `false` |
| Null | `null` |
| List | `[1, 2, 3]` |
| Tuple | `(1, "one")`, `(1,)`, `()` |
| Dictionary | `{ name: "Ada", "age": 36 }` |

Numbers are printed with a dot and no locale: `1.5`, never `1,5`. A `flt` always
prints with a decimal point (`4.0`).

## Operators

| Category | Operators |
|---|---|
| Arithmetic | `+`, `-`, `*`, `/`, `//`, `%`, `**` |
| Comparison | `==`, `!=`, `<`, `<=`, `>`, `>=` |
| Boolean | `&&`, `!`, `\|?\|` or `\|\|` (or), `\|x\|` (exclusive or) |
| Assignment | `=` |
| Lambda | `=>` |

- `/` always gives a `flt`; `//` is floor division and `%` follows the sign of
  the right operand (`-7 // 2` is `-4`, `-7 % 3` is `2`).
- `**` is right-associative and binds tighter than unary minus: `2 ** 3 ** 2`
  is `512`, `-2 ** 2` is `-4`. Integer overflow is an error, except for `**`
  which then continues as `flt`.
- `+` joins strings (`"a" + 1` is `"a1"`) and concatenates two lists or two
  tuples. `"ab" * 3` repeats a string.
- `&&` and `||` stop as soon as the result is known.

Precedence, from highest: unary `-` / `!`, `**`, `* / // %`, `+ -`, comparisons,
`&&`, `|?|` `|x|` `||`.

## Functions

```text
def int add(int left, int right) {
    left + right                  # the last expression is the result
}

def int fact(int n) {
    if (n <= 1) { return 1 }
    return n * fact(n - 1)
}

print(add(2, 3), add(left = 1, right = 2))   # named arguments
```

- The return type comes first; without one it is `void`. Parameters may omit
  their type (`def void greet(name)`), which makes them `dyn`.
- A `void` function returns `null`.
- Return-type unions: `def (int||str) findValue()`.
- Recursion is limited to 400 nested calls; going deeper is an error.
- `async` and `await` are accepted; calls run synchronously, and .NET `Task`
  results are awaited for you.

## Classes

```text
class Animal {
    str name = "unknown"          # field with a default
    def void init(str n) { @name = n }
    def str speak() { return @name + " makes a sound" }
}

class Bird : Animal {             # inheritance
    def str speak() { return @name + " sings" }
}

b = Bird("Tweety")                # calling the class creates an instance
print(b.speak(), b.name)
b.name = "Polly"

def void @Animal.rename(str n) { @name = n }   # add a method from outside
```

- `@name` is the field `name` of the current instance. `@Scope.name` is also
  accepted.
- If a class defines `init`, the arguments of `Class(...)` go to it; otherwise
  it takes none.
- Fields are initialized base class first.

## Lists, tuples and dictionaries

```text
list values = [3, 1, 2]
print(values[0], values[-1], len(values))
values[1] = 10
dict user = { name: "Ada" }
print(user["name"], user.name)    # user.name is user["name"]
user.age = 36
```

Indexes start at 0; negative indexes count from the end. Reading a missing
dictionary key is an error.

Built-in methods:

| Value | Methods |
|---|---|
| `list` | `add`/`push`, `insert`, `pop`, `remove`, `clear`, `length`, `contains`, `indexOf`, `first`, `last`, `join`, `reverse`, `sort`, `slice`, `map`, `filter`, `each`, `any`, `all`, `reduce`, `sum`, `min`, `max` |
| `str` | `length`, `upper`, `lower`, `trim`, `split`, `replace`, `contains`, `startsWith`, `endsWith`, `indexOf`, `repeat`, `substring` |
| `dict` | `keys`, `values`, `items`, `has`, `get`, `set`, `remove`, `clear`, `length` |
| `tupl` | `length` |

`map`, `filter` and `each` pass `(item)` or `(item, index)` depending on how many
parameters the callback has. Other methods of .NET strings and lists are also
reachable (`"abc".ToUpper()`).

Global functions: `len`, `type`, `range`, `str`, `int`, `flt`, `bool`, `list`,
`tupl`, `dict`. `range(3)` is `[0, 1, 2]`; `range(1, 10, 3)` is `[1, 4, 7]`.

## Lambda expressions

```text
list doubled = rawData.map(val => val * 2)
sum = (left, right) => left + right
now = () => 42
```

A lambda body is a single expression and captures the variables around it.

## Imports

```text
loads n:IO                        # a package
loads f:lib/util.vy               # a Valyrian file (relative to this file)
loads py:numpy as np              # a Python module
loads dll:libs/My.dll as my       # a .NET assembly
loads cs:System.IO.Path as Path   # a .NET type
```

Loading the same file twice has no effect. `py:`, `dll:` and `cs:` are
described in [Bridges](bridges.md).

## Decorators

Decorators can be applied to functions or classes and use `$name(...)$` syntax:

```text
$authorize(role = "Admin", strict = true)$
def void Main() {
}
```

They are parsed and kept in the syntax tree. They do not change execution yet.

## Errors

A runtime error stops the program and prints the file, line and column. Use
`try` / `except` to handle errors (see [Control flow](control-flow.md)). The error
value is a `str` holding the message.
