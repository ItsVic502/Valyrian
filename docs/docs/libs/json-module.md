# JsonModule

`JsonModule` serializes values and parses JSON objects.

| Member | Description |
|---|---|
| `stringify(value)` | Serialize a value to JSON text |
| `parse(json)` | Parse a JSON object into a dictionary |
| `text(obj, key)` | Read a text field from a parsed object or SQL row |

`parse` returns `null` for JSON `null`. It is intended for JSON objects, not
arbitrary arrays or primitive top-level values.

```text
strg text = JsonModule.stringify("hello")
dict data = JsonModule.parse("{\"name\":\"Ada\"}")
strg name = JsonModule.text(data, "name")
```
