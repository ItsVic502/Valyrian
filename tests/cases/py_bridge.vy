loads py:math
loads py:json as pyjson
loads py:statistics as stats
loads n:Bridge

print(math.sqrt(16), math.floor(2.7), math.pi)
print(pyjson.dumps({ name: "Ada", langs: ["py", "vy"] }, sort_keys = true))
print(pyjson.loads("{\"a\": [1, 2, {\"b\": null}], \"t\": true}"))
print(stats.mean([2, 4, 6, 9]), stats.median([5, 1, 9]))
py = Bridge.python
py.exec("def double(x):\n    return x * 2")
print(py.eval("double(21)"))
py.set("items", [3, 1, 2])
print(py.eval("sorted(items)"))
d = py.import("datetime").date(2026, 12, 16)
print(d.year, d.isoformat(), type(d))
try { math.sqrt(-1) } except (e) { print("caught:", e) }
