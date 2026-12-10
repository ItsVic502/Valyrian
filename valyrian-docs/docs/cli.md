# Command-Line Interface

## Run a program

From the repository root, run a sample using the .NET 10 SDK:

```powershell
dotnet run -- run --file .\examples\main.vy
```

The CLI also accepts the input path directly:

```powershell
dotnet run -- .\examples\main.vy
```

The `--` separates options for `dotnet run` from arguments passed to Valyrian.
If you have the executable available, substitute `valyrian` for
`dotnet run --`. Quote file paths containing spaces.

Run the CLI with no arguments to display supported command forms:

```text
Valyrian CLI usage:
  valyrian run --file <my_program.vy>
  valyrian <my_program.vy>
```

There are no separate `--help` or version commands at this time. Missing files
and parse or runtime failures are printed as errors in the terminal.

## Imports

An `import "relative-path.vy"` directive loads source relative to the file
containing the import. Imports can be nested. See the `examples/main.vy` and
`examples/utils.vy` pair.

## Build for Windows

Run the build script from the repository root:

```powershell
.\dev\build.bat
```

It publishes a framework-dependent build to `builds\classic\win-x64` and a
self-contained build to `builds\portable\win-x64`. The former requires the
matching .NET runtime on its destination machine; the latter includes it.
This script targets Windows x64.

To publish the portable version directly:

```powershell
dotnet publish .\Valyrian.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o .\builds\portable\win-x64
```
