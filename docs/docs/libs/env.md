# EnvModule

`EnvModule` loads `.env`-style files and reads process environment variables.

| Member | Description |
|---|---|
| `load(path)` | Load a file without overriding variables already set |
| `get(key)` | Read a variable, or return an empty string |

```text
EnvModule.load(".env")
strg token = EnvModule.get("APP_TOKEN")
```

Lines use `KEY=value` syntax. Empty lines and `#` comment lines are ignored.
