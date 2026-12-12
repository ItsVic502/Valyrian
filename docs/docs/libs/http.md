# HttpModule

`HttpModule` sends HTTP requests and returns response text.

| Member | Description |
|---|---|
| `get(url)` | Send a GET request |
| `get(url, header, value)` | Send a GET request with one custom header |
| `post(url, json)` | Send a POST request with JSON content |

```text
strg response = HttpModule.get("https://example.com")
strg created = HttpModule.post("https://example.com/api",
    "{\"name\":\"Ada\"}")
```

A non-successful HTTP status throws an exception.
