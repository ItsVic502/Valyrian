<div align="center">
  <img src="docs/assets/images/icon.png" alt="Valyrian logo" width="144">
  <h1>Valyrian</h1>
  <p><strong>A small language. A direct route from source to execution.</strong></p>
  <p>
    An interpreted programming language and runtime for <code>.vy</code> files,
    with a standard library, C# and Python bridges, and Visual Studio Code support.
  </p>
  <p>
    <a href="https://itsvic502.github.io/Valyrian/"><strong>Explore the documentation</strong></a>
    &nbsp;·&nbsp;
    <a href="examples/">Browse examples</a>
    &nbsp;·&nbsp;
    <a href="ISSUES.md">Report a bug or request a feature</a>
    &nbsp;·&nbsp;
    <a href="https://www.patreon.com/cw/ItsVic502">Support on Patreon</a>
  </p>
  <p>
    <a href="https://dotnet.microsoft.com/">
      <img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 8">
    </a>
    <a href="LICENSE.txt">
      <img src="https://img.shields.io/badge/license-MIT-2ea44f?style=flat-square" alt="MIT License">
    </a>
    <a href="https://code.visualstudio.com/">
      <img src="https://img.shields.io/badge/VS%20Code-language%20support-007ACC?style=flat-square&logo=visualstudiocode&logoColor=white" alt="Visual Studio Code language support">
    </a>
  </p>
</div>

---

## Get started

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), clone
this repository, then run the sample:

```sh
git clone https://github.com/ItsVic502/Valyrian.git
cd Valyrian
dotnet run --project src/Valyrian.Cli -- examples/main.vy
```

Other commands: `valyrian repl`, `valyrian check file.vy`, `valyrian packages`
(see [the CLI guide](docs/docs/cli.md)).

## Use C# and Python from Valyrian

```text
loads py:statistics                       # any Python module
loads dll:libs/MyLib.dll as lib           # any .NET assembly
loads cs:System.IO.Path as Path           # any .NET type

print(statistics.mean([2, 4, 6, 9]))      # 5.25
print(lib.Calculator.add(2, 3))
print(Path.getFileName("a/b.txt"))
```

Python needs version 3.8 or newer. See [Bridges](docs/docs/bridges.md) and the
programs in [`examples/`](examples/). Programs that must not run foreign code
can be started with `--no-interop`.

## Repository layout

| Folder | Contents |
| --- | --- |
| `src/Valyrian.Core` | Lexer, parser, syntax tree, diagnostics |
| `src/Valyrian.Runtime` | Interpreter, package registry, C# and Python bridges |
| `src/Valyrian.Packages.Standard` | Packages without external dependencies (IO, JSON, Math, Bridge, ...) |
| `src/Valyrian.Packages.Integrations` | SQL, Discord and UI packages (they need NuGet packages) |
| `src/Valyrian.Cli` | The `valyrian` command |
| `tests` | Golden-file programs (`tests/cases`) and bridge tests |
| `examples` | Example programs and a sample C# library |
| `editors/vscode` | Visual Studio Code extension |
| `installer`, `scripts` | Windows installer and build scripts |
| `docs` | Documentation website and Markdown sources |

To add a package, write a public static class and mark it
`[ValyrianModule("Name")]`; its public static members become the package's
functions.

## Build and test

```sh
dotnet build Valyrian.sln
dotnet run --project tests/Valyrian.Tests
```

On Windows, `scripts\build.bat` publishes the classic (framework-dependent) and
portable (self-contained) builds into `builds\classic\win-x64` and
`builds\portable\win-x64`; `installer\build-installer.ps1` creates the installer
(needs [Inno Setup](https://jrsoftware.org/isinfo.php)). Add
`-p:ValyrianIntegrations=false` to build without the SQL, Discord and UI packages.

## Project links

| Resource | Link |
| --- | --- |
| Documentation and language reference | [Valyrian website](https://itsvic502.github.io/Valyrian/) |
| Language reference (Markdown) | [docs/docs](docs/docs/) |
| Standard library | [Library reference](https://itsvic502.github.io/Valyrian/pages/standard-library.html) |
| Visual Studio Code support | [Extension source](editors/vscode/) |
| Issue reports and project scope | [How to open an issue](ISSUES.md) |
| Examples | [Example programs](examples/) |
| Support the project | [Patreon](https://www.patreon.com/cw/ItsVic502) |
| License | [MIT License](LICENSE.txt) |
