# Standard Library

Standard-library modules are available to every Valyrian program. Put calls
inside a method in a class; no `import` directive is needed.

```text
class Program {
    def void Main() {
        flt root = MathModule.sqrt(81)
        print(root)
    }
}
```

The `import` directive imports other `.vy` source files, not standard-library
modules.

## Library reference

- [MathModule](libs/math.md) - square roots, powers, rounding, and pi
- [RandomModule](libs/random.md) - integer ranges and random floats
- [JsonModule](libs/json-module.md) - JSON serialization and object parsing
- [Json](libs/json.md) - mutable JSON values and dotted paths
- [SqlModule](libs/sql.md) - SQLite statements and parameterized queries
- [EnvModule](libs/env.md) - environment files and variables
- [HttpModule](libs/http.md) - HTTP GET and POST requests
- [FernetModule](libs/fernet.md) - Fernet-compatible encryption
- [ProcessModule](libs/process.md) - process execution
- [SystemModule](libs/system.md) - Linux system metrics
- [DiscordModule](libs/discord.md) - Discord gateway, REST, and interactions
- [UIModule](libs/ui.md) - Avalonia desktop window
