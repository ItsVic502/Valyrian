# Getting Started

## Prerequisites

Install the .NET 8 SDK, then verify the installation:

```powershell
dotnet --version
```

## Run a source file

From the repository root, run a `.vy` file through the CLI project:

```powershell
dotnet run --project src/Valyrian.Cli -- path/to/program.vy
```

Once built or installed, the executable takes the same arguments:

```text
valyrian program.vy
```

## Create your first program

Create `hello.vy`:

```text
class Program {
    def void Main() {
        str message = "Hello, Valyrian!"
        print(message)
    }
}
```

Run it:

```powershell
dotnet run --project src/Valyrian.Cli -- hello.vy
```

## Load files or packages

Use `namespace` once at the top of a compilation unit:

```text
namespace : Valyrian.MainApp
```

Load a named package or a source file with `loads`:

```text
loads n:IO
loads f:packages\Genshin\db.vy
```

- `n:` loads a package (`valyrian packages` lists them).
- `f:` loads a source file, relative to the file that loads it. Both `/` and `\`
  work as separators, and the `.vy` extension may be left out.
- `py:` loads a Python module, `dll:` a .NET assembly and `cs:` a .NET type.
  See [Bridges](bridges.md).

Each form accepts `as alias`: `loads py:numpy as np`.

Lines starting with `#` are comments.
