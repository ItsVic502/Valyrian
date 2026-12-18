# Sample C# library

A small .NET library used by `examples/bridge-csharp.vy` and by the bridge tests.
It shows what kinds of C# members Valyrian can call: static methods and
overloads, optional parameters, `IEnumerable<T>` / array / dictionary values,
delegates (`Func<int,int>`), `async` methods, enums, constructors and properties.

Build it, then run the example from the repository root:

```sh
dotnet build examples/csharp-lib/SampleLib -o examples/csharp-lib/out
dotnet run --project src/Valyrian.Cli -- examples/bridge-csharp.vy
```

To use your own library instead, build it as a `.dll` and load it:

```text
loads dll:path/to/MyLibrary.dll as lib
print(lib.MyClass.myMethod(1, "two"))
```
