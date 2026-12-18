# Command-Line Interface

Run a source file with the Valyrian CLI project:

```powershell
dotnet run --project src/Valyrian.Cli -- examples/hello.vy
```

Once built or installed, use the executable directly:

```text
valyrian program.vy
valyrian run program.vy          # same thing (also: valyrian run --file program.vy)
```

## Commands

| Command | Purpose |
|---|---|
| `valyrian <file.vy>` / `valyrian run <file.vy>` | Run a program |
| `valyrian check <file.vy>` | Parse only and show namespace, imports and statement count |
| `valyrian repl` | Interactive prompt (also what you get with no arguments) |
| `valyrian packages` | List the available packages |
| `valyrian packages <Name>` | List the functions of one package |
| `valyrian version`, `valyrian help` | Version and usage |

## Options

| Option | Effect |
|---|---|
| `--no-interop` | Refuse `loads py:`, `loads dll:`, `loads cs:` and the `Bridge` and `Process` packages |

## Environment

| Variable | Effect |
|---|---|
| `VALYRIAN_PYTHON` | Python interpreter used by the Python bridge |
| `VALYRIAN_DEBUG=1` | Show Python tracebacks and .NET stack traces for internal errors |

## Errors

Syntax and runtime errors show the file, line and column with the offending
line:

```text
error: Undefined variable 'countr'. Did you mean: counter?
  --> main.vy:2:7
  |
2 | print(countr)
  |       ^
```

The exit code is `0` on success, `1` for a Valyrian error and `2` for wrong usage.

## Build

```powershell
dotnet build Valyrian.sln
dotnet run --project tests/Valyrian.Tests        # run the tests
scripts\build.bat                                # Windows: classic + portable builds
installer\build-installer.ps1                    # Windows installer (needs Inno Setup)
```

The SQL, Discord and UI packages need NuGet packages. To build without them, add
`-p:ValyrianIntegrations=false`.
