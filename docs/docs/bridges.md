# Bridges: C# and Python

Bridges let a Valyrian program use code that already exists in other
ecosystems: any .NET library, and any Python module.

```text
loads dll:libs/MyLib.dll as lib       # a .NET assembly
loads cs:System.IO.Path as Path       # one .NET type
loads py:math                         # a Python module
loads py:numpy as np                  # ... with an alias
loads n:Bridge                        # the Bridge package (Bridge.python, Bridge.type, ...)
```

> Bridges run arbitrary code with your permissions. Only load libraries and
> modules you trust. Run a program with `valyrian --no-interop file.vy` to
> refuse `py:`, `dll:`, `cs:`, `Bridge` and `Process`.

## C#

### Loading

| Form | Result |
|---|---|
| `loads dll:path/Lib.dll as lib` | `lib.TypeName` reaches the public types of the assembly. Without `as`, the alias is the last part of the assembly name. Dependencies next to the DLL are found automatically. |
| `loads cs:System.Text.StringBuilder as StringBuilder` | Binds one type. Without `as`, the alias is the type name. |
| `Bridge.type("System.Math")` | Same as `cs:`, as an expression. Generic types use the .NET syntax: `Bridge.type("System.Collections.Generic.List`1[System.String]")`. |
| `Bridge.loadDll(path)` | Same as `dll:`, as an expression. |

Relative DLL paths are resolved from the running file's folder, then from the
working directory.

### Using types

```text
loads dll:csharp-lib/out/SampleLib.dll as lib
loads cs:System.IO.Path as Path

print(lib.Calculator.add(2, 3))              # static method, picks the int overload
print(lib.Calculator.greet(name = "Ada"))    # named argument
print(lib.Calculator.greet())                # optional argument

c = lib.Counter(10)                          # calling a type constructs it
c.increment(by = 5)                          # instance method
c.label = "clicks"                           # property setter
print(c.count, c)                            # property getter, ToString()

print(Path.getFileName("a/b.txt"))
```

- Member names are matched case-insensitively: `add` finds `Add`.
- `Foo` also matches `FooAsync`. Methods that return a `Task` are awaited, so
  `await` is optional.
- When several overloads fit, the one needing the fewest conversions wins.
  When none fits, the error lists the candidates.
- A misspelled member produces a "Did you mean ..." hint.
- Exceptions thrown by .NET code are normal Valyrian errors and can be caught
  with `try` / `except`.

### Converting values

| Valyrian | Accepted where .NET expects |
|---|---|
| `int` | `byte` ... `long`, `float`, `double`, `decimal`, enums |
| `flt` | `float`, `double`, `decimal`; integer types only when the value is whole |
| `str` | `string`, `char` (1 character), enums (by name), `Guid`, `Uri`, `DateTime`, `DateTimeOffset`, `TimeSpan`, `byte[]` (UTF-8) |
| `bool`, `null` | `bool`, any reference or nullable type |
| `list`, `tupl` | `T[]`, `List<T>`, `IEnumerable<T>`, `IList<T>`, `HashSet<T>` (elements are converted too) |
| `dict` | `Dictionary<K,V>`, `IDictionary<K,V>`, `IReadOnlyDictionary<K,V>` |
| function or lambda | any delegate: `Func<>`, `Action<>`, `Comparison<>` ... |

Results come back as follows: integer types become `int`; `float`, `double`
and `decimal` become `flt`; `char` becomes `str`; arrays, `List<T>`, LINQ
results and other collections become a `list` (a copy); dictionaries become a
`dict` (a copy); `JsonNode` becomes `dict` / `list` / values. Everything else
stays a .NET object that you can keep calling methods on.

### Not supported

`ref` / `out` parameters, events, extension methods, and generic methods whose
type arguments cannot be `object`. Collections are copied when they cross the
bridge, so changing a returned list does not change the .NET object.

## Python

### Requirements

Python 3.8 or newer. Valyrian looks for it in this order: the
`VALYRIAN_PYTHON` environment variable, `python3`, `python`, `py -3`. Check
with `Bridge.python.available()` and `Bridge.python.executable()`.

### Loading modules

```text
loads py:math
loads py:json as pyjson
loads py:os.path as ospath

print(math.sqrt(16), math.pi)
print(pyjson.dumps({ name: "Ada" }, indent = 2))   # keyword arguments work
```

### The `Bridge.python` object

```text
loads n:Bridge
py = Bridge.python

py.exec("def double(x):\n    return x * 2")   # run statements
print(py.eval("double(21)"))                   # evaluate an expression
py.set("items", [3, 1, 2])                     # define a Python variable
print(py.eval("sorted(items)"))
print(py.get("items"))                         # read it back
py.addPath("libs")                             # make ./libs importable
m = py.import("mymodule")                      # same as loads py:mymodule
```

| Method | Purpose |
|---|---|
| `import(name)` | Import a module and return a reference |
| `eval(expression)` | Evaluate an expression and return the value |
| `exec(code)` | Execute statements in the shared Python namespace |
| `set(name, value)`, `get(name)` | Write and read variables of that namespace |
| `addPath(directory)` | Add a folder to Python's module search path |
| `script(path, args...)` | Run a script file as a separate process and return its output. A non-zero exit code is an error that includes stderr. |
| `version()`, `available()`, `executable()` | Information about the interpreter |
| `useExecutable(path)` | Choose the interpreter (restarts the worker) |
| `timeout(milliseconds)` | Limit for one call; `0` removes the limit. Default: 60 s |
| `release(ref)` | Free a Python reference you no longer need |
| `close()` | Stop the Python process |

### How it works

Valyrian starts one long-lived Python process the first time it is needed and
talks to it with JSON messages. State (imported modules, variables, objects)
lives as long as that process does. What the Python code prints appears in the
terminal in the right order, interleaved with Valyrian's own output.

### Converting values

| Valyrian | Python |
|---|---|
| `int`, `flt`, `str`, `bool`, `null` | `int`, `float`, `str`, `bool`, `None` |
| `list` | `list` |
| `tupl` | `tuple` |
| `dict` | `dict` |
| Python reference | the same Python object |

Coming back, `int`, `float` (including `inf` and `nan`), `str`, `bool`, `None`,
`bytes`, and the exact built-in `list`, `tuple`, `set`, `dict` types are
**copied** into Valyrian values. Every other object (modules, functions,
instances, `Counter`, `OrderedDict`, `namedtuple`, numpy arrays, ...) stays in
Python and is represented by a reference. You can read attributes, call
methods, index, assign, iterate and take `len()` of a reference:

```text
loads py:collections
c = collections.Counter("abracadabra")
print(c.most_common(2), len(c))     # [("a", 5), ("b", 2)] 5
```

### Errors

An exception raised by Python is a Valyrian error that can be caught:

```text
try { math.sqrt(-1) } except (e) { print(e) }   # Python error: ValueError: math domain error
```

Set `VALYRIAN_DEBUG=1` to see the Python traceback when a program fails.

If a call exceeds the time limit, the Python process is stopped; the next call
starts a fresh one. References obtained before that point are rejected with an
error instead of pointing at the wrong object.

### Not supported

Passing Valyrian functions to Python (callbacks), reading from standard input
in Python (`input()` sees an empty stream), integers beyond 64 bits (they
arrive as `flt`), and sharing one object between two different Python
processes.

## Choosing between the bridges and packages

Use a built-in package (`IO`, `JSON`, `Math`, `VNET`, ...) when one exists.
Reach for a bridge when you need a library that has no Valyrian package, such
as an existing .NET assembly or a Python library like `statistics` or `numpy`.
