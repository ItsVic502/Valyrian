loads dll:SampleLib.dll as lib
loads cs:System.IO.Path as Path
loads cs:System.Text.StringBuilder as StringBuilder

print(lib.Calculator.add(2, 3), lib.Calculator.add(1.5, 2))
print(lib.Calculator.greet(), lib.Calculator.greet(name = "Ada"))
print(lib.Calculator.average([1, 2, 3, 4]))
print(lib.Calculator.apply(5, x => x * 10))
print(lib.Calculator.squares(4), lib.Calculator.length("hello"))
print(lib.Calculator.describe("Blue"), lib.Calculator.describe(1))
print(lib.Calculator.count("a b a"))
c = lib.Counter(10)
c.increment()
c.increment(by = 5)
c.label = "clicks"
print(c.count, c.label, c)
print(Path.getFileName("a/b.txt"), Path.getExtension("x.tar.gz"))
sb = StringBuilder()
sb.append("x").append("y")
print(sb.toString())
