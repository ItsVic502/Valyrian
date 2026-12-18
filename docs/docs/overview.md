# Valyrian Overview

Valyrian is a small, interpreted-style programming language for `.vy` source
files. The reference implementation uses a lexer and recursive-descent parser
written in C#, and it builds an abstract syntax tree (AST) for each source file.
A tree-walking interpreter then runs it.

## Source layout

| Folder | Contents |
|---|---|
| `src/Valyrian.Core` | Lexer, parser, AST, diagnostics |
| `src/Valyrian.Runtime` | Interpreter, values, package registry, C# and Python bridges |
| `src/Valyrian.Packages.Standard` | Packages with no external dependencies |
| `src/Valyrian.Packages.Integrations` | SQL, Discord and UI (NuGet dependencies) |
| `src/Valyrian.Cli` | The `valyrian` command |
| `tests` | Golden-file programs and bridge tests |
| `examples` | Example programs and a sample C# library |
| `editors/vscode` | VS Code extension |
| `installer`, `scripts` | Windows installer and build scripts |

A package is a public static C# class marked `[ValyrianModule("Name")]`; its
public static members become the package's functions.

## Documentation

- [Getting started](getting-started.md)
- [Language reference](language-reference.md)
- [Control flow](control-flow.md)
- [Standard library](standard-library.md)
- [Bridges: C# and Python](bridges.md)
- [Command-line interface](cli.md)
- [VS Code extension](extension-install.md)

## Source structure

A Valyrian compilation unit can contain an optional namespace, package or file
imports, and class declarations:

```text
namespace : Valyrian.MainApp
loads n:IO

class Program {
    def void Main() {
        print("Hello")
    }
}
```

The conventional entry point is `Main` in a class named `Program`.
