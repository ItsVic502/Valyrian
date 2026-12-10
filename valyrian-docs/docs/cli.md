# Command-Line Interface

Run a Valyrian program:

```text
valyrian run --file program.vy
valyrian program.vy
```

Run with the .NET SDK:

```text
dotnet run -- run --file program.vy
```

Run the CLI without arguments to display usage:

```text
Valyrian CLI usage:
  valyrian run --file <my_program.vy>
  valyrian <my_program.vy>
```

Usage output does not pause for a key press.

Build both Windows versions from the repository root:

```text
dev\build.bat
```

The script writes the framework-dependent classic build to
`builds\classic\win-x64` and the self-contained portable build to
`builds\portable\win-x64`.

To publish the portable version directly:

```text
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o builds/portable/win-x64
```
