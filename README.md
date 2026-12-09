<div align="center">

<img src="valyrian-vscode/icon.png" width="128" height="128" alt="Valyrian icon">

# Valyrian

**A small, portable `.vy` programming language with a direct interpreter runtime.**

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Version](https://img.shields.io/badge/version-0.2.0-blue?style=flat-square)](https://github.com/ItsVic502/Valyrian)
[![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-lightgrey?style=flat-square)](#portable-publishing)

</div>

## Overview

Valyrian is a lightweight interpreted language for learning, scripting, and
experimenting with language implementation concepts. Source files use the
`.vy` extension and must contain a `Main()` entry point.

The interpreter:

- Runs directly without a C# or Roslyn transpilation step.
- Targets .NET 8.
- Supports Windows, Linux, and macOS through .NET cross-platform builds.
- Can be installed as a .NET global tool.
- Includes a VS Code extension for syntax highlighting.

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) for building,
  running, and packing Valyrian.
- [.NET 8 runtime](https://dotnet.microsoft.com/download/dotnet/8.0) for
  framework-dependent builds.

## Quick Start

From the repository root:

```powershell
dotnet run -- run --file .\examples\sample.vy
```

Expected output:

```text
Total:
6
```

## Installation

### Build a local package

```powershell
dotnet pack -c Release
dotnet tool install --global --add-source .\nupkg ValyrianLang
```

### Update or uninstall

```powershell
dotnet tool update --global ValyrianLang --add-source .\nupkg
dotnet tool uninstall --global ValyrianLang
```

### Run an installed tool

```text
valyrian run --file program.vy
valyrian run program.vy
valyrian --help
valyrian --version
```

## Language Guide

Every program starts with `Main()`:

```text
Main() {
    print("Hello, Valyrian!")
}
```

### Variables

Supported declarations:

| Keyword | .NET type | Example |
|---|---|---|
| `intr` | Integer | `intr age = 25` |
| `flt` | Floating-point number | `flt score = 98.5` |
| `strg` | String | `strg name = "Ada"` |
| `bool` | Boolean | `bool active = true` |
| `list` | List | `list values = [1, 2, 3]` |
| `tupl` | Tuple-style array | `tupl pair = [1, "one"]` |
| `dict` | Dictionary | `dict` is currently reserved |

Variables can be reassigned:

```text
intr count = 1
count = count + 1
```

Semicolons are optional. Comments start with `//`.

### Output

```text
print("Text")
print(42)
print(true)
```

### Conditions

```text
if (score >= 90) {
    print("Excellent")
} else if (score >= 70) {
    print("Good")
} else {
    print("Keep practicing")
}
```

Supported comparison operators are `==`, `!=`, `<`, `<=`, `>`, and `>=`.
Supported arithmetic operators are `+`, `-`, `*`, and `/`.

### Loops

#### `alonga`

`alonga` means "as long as".

```text
intr count = 0
alonga (count < 3) {
    print(count)
    count = count + 1
}
```

#### C-style `for`

```text
for (intr i = 1; i <= 3; i = i + 1) {
    print(i)
}
```

#### Foreach

```text
list values = [10, 20, 30]

for value in values {
    print(value)
}
```

### Exceptions

```text
try {
    intr result = 10 / 0
} catch (error) {
    print(error)
}
```

### goto

```text
Main() {
    goto 3
    print("This is skipped")
    print("This is executed")
}
```

Line numbers refer to statements in the `Main()` body, starting at `1`.

## Complete Example

```text
Main() {
    list values = [1, 2, 3]
    intr total = 0

    for value in values {
        total = total + value
    }

    if (total == 6) {
        print("The total is 6")
    } else {
        print("Unexpected total")
    }
}
```

## Portable Publishing

Publish a framework-independent, self-contained executable:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish/win-x64
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o publish/linux-x64
dotnet publish -c Release -r osx-x64 --self-contained true -p:PublishSingleFile=true -o publish/osx-x64
```

Repository helper scripts publish all three targets:

- [tools/publish-portable.ps1](./tools/publish-portable.ps1)
- [tools/publish-portable.sh](./tools/publish-portable.sh)

Run the published Windows executable with:

```powershell
.\publish\win-x64\Valyrian.exe run --file .\examples\sample.vy
```

## VS Code Extension

The extension is located in [valyrian-vscode/](./valyrian-vscode).

It provides:

- `.vy` file association.
- Syntax highlighting.
- Comment and bracket support.
- File and language icons.

Install from source:

```powershell
code --install-extension .\valyrian-vscode\valyrian-lang-0.2.0.vsix
```

## Project Structure

```text
Valyrian/
├── Program.cs                 # CLI entry point
├── Valyrian.csproj            # .NET project and global tool configuration
├── README.md                  # Project documentation
├── src/                       # Lexer, parser, AST, and interpreter
├── examples/                  # Example Valyrian programs
├── tools/                     # Portable publishing scripts
├── valyrian-vscode/           # VS Code language extension
├── bin/                       # Build output
├── obj/                       # Intermediate build output
├── nupkg/                     # Packed .NET tool
└── publish/                   # Portable published executables
```

## Development

```powershell
dotnet restore
dotnet build -c Release
dotnet run -c Release -- run --file .\examples\sample.vy
dotnet pack -c Release
```

## License

Valyrian is licensed under the [MIT License](./LICENSE.txt).
