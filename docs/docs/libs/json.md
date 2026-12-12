# Json

`Json.parse(text)` creates a mutable JSON value with dotted-path traversal.

| Member | Description |
|---|---|
| `text(path)` | Read text |
| `number(path)` | Read an integer |
| `flag(path)` | Read a boolean |
| `at(path)` | Return a JSON value at a path |
| `has(path)` | Check whether a path exists |
| `items(path)` | Return an array as a list |
| `keys()` | Return object keys |
| `set(key, value)` | Set a string, integer, double, boolean, or Json value |
| `add(key, value)` | Append a string or Json value to an array |

Dotted paths can include object fields and array indexes:
`data.items.0.name`.

```text
Json data = Json.parse("{\"items\":[{\"name\":\"Ada\"}]}")
strg name = data.text("items.0.name")
bool present = data.has("items")
data.set("ready", true)
```
