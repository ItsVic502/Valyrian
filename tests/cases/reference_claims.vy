int unset
str s0
list l0
dict d0
bool b0
print(unset, "[" + s0 + "]", l0, d0, b0)

var score = 100
dyn flexible = "x"
flexible = 42
print(type(score), type(flexible))

def void greet(name) { print("hi", name) }
greet("Ada")
greet(5)

list values = [3, 1, 2]
values[1] = 10
print(values[0], values[-1], len(values), values.length, values.first, values.last)
dict user = { name: "Ada" }
user.age = 36
print(user["name"], user.name, user.age, user.keys, user.has("age"))

if (0) { print("0 is true") } else { print("0 is false") }
if ("") { print("empty is true") } else { print("empty is false") }
if (null) { print("null is true") } else { print("null is false") }
if ([]) { print("[] is true") }
else { print("[] is false") }

for each ch in "abc" { print(ch) }
for each key in { a: 1, b: 2 } { print(key) }
for each pair in { a: 1 }.items() { print(pair) }
print(range(3), range(1, 10, 3), range(5, 0, -2))

now = () => 42
print(now())
print("a" + 1, [1] + [2], "ab" * 3, 2 ** 64)
print("abc".ToUpper(), "a,b".split(","), "hello".substring(1, 3), "x".repeat(3))
print([5, 1, 4].slice(1), [1, 2, 3, 4].any(x => x > 3), [1, 2].all(x => x > 1))

class Box {
    int w = 1
    def int area() { return @Box.w * 2 }
    def void set(int n) { @w = n }
}
Box bx = Box()
bx.set(21)
print(bx.area())

def int boom() { return 1 // 0 }
try { boom() } except (e) { print("error:", e) } finally { print("finally") }
