# ProcessModule

`ProcessModule` starts an executable directly, without a shell.

| Member | Description |
|---|---|
| `run(program, args, directory, timeoutSeconds)` | Run a process |
| `run(program, args, directory, timeoutSeconds, input)` | Run with standard input |

The result has `code` and `output` fields.

```text
ProcessResult result = ProcessModule.run(
    "python",
    ["--version"],
    ".",
    10)
print(result.code)
print(result.output)
```

Arguments are passed individually. A timeout throws an exception after the
configured number of seconds.
