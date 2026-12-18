# Using Python from Valyrian
loads py:math
loads py:json as pyjson
loads py:statistics as stats
loads n:Bridge

print(math.sqrt(16), math.pi)
print(math.floor(2.7), math.pow(2, 10))

# keyword arguments, nested data in and out
text = pyjson.dumps({ name: "Ada", langs: ["py", "vy"] }, indent = 2, sort_keys = true)
print(text)
data = pyjson.loads("{\"a\": [1, 2, {\"b\": null}], \"t\": true}")
print(data)

print(stats.mean([2, 4, 6, 9]), stats.median([5, 1, 9]))

# running arbitrary Python
py = Bridge.python
py.exec("def double(x):\n    return x * 2\nprint('printed from python')")
print(py.eval("double(21)"))
py.set("items", [3, 1, 2])
print(py.eval("sorted(items)"))

# python objects stay references
dt = py.import("datetime")
d = dt.date(2026, 12, 16)
print(d.year, d.isoformat(), type(d))

# errors become Valyrian errors
try { math.sqrt(-1) } except (e) { print("caught:", e) }
try { py.eval("1 / 0") } except (e) { print("caught:", e) }
print("python:", py.version().split(" ")[0])
