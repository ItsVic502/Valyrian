# Standard Library

Standard-library and integration packages are exposed as package modules. Package
names available in the package catalog include:

| Package | Purpose |
|---|---|
| `Bridge` | Call [C# and Python](bridges.md) from Valyrian |
| `Crypto` | GUID, hashing, hexadecimal, and random-key helpers |
| `Discord` | Discord gateway and REST integration |
| `Env` | Environment variables and the working directory |
| `Genshin` | Genshin API data |
| `GitHub` | GitHub repository, issue, and user operations |
| `IO` | Console and file operations |
| `JSON` | JSON parsing and serialization |
| `Math` | Mathematical operations |
| `Path` | File and folder path helpers |
| `Process` | Run external programs |
| `Random` | Random values and collection selection |
| `SQL` | SQLite queries and statements |
| `System` | Operating system and runtime information |
| `Time` | Timestamps, waiting, and elapsed-time helpers |
| `UI` | Avalonia desktop windows |
| `VNET` | HTTP GET, POST, PUT, DELETE, and PATCH requests |

Load a package with `loads n:...`:

```text
loads n:IO
loads n:Math
loads n:Time
```

Call package methods with dot syntax:

```text
class Program {
    def void Main() {
        flt root = MathModule.sqrt(81)
        print(root)
    }
}
```

Run `valyrian packages` to list them and `valyrian packages Math` to see the
functions of one package. Function names are written in camelCase
(`Math.sqrt`); the C# spelling (`Math.Sqrt`) also works. Methods that return a
`Task` (such as `VNET.get`) are awaited automatically.

Packages marked `[interop]` in `valyrian packages` (`Bridge`, `Process`) run
arbitrary code and are refused by `--no-interop`.
