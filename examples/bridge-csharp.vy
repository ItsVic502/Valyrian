# Using C# from Valyrian
loads dll:csharp-lib/out/SampleLib.dll as lib
loads cs:System.IO.Path as Path
loads cs:System.Text.StringBuilder as StringBuilder

print(lib.Calculator.add(2, 3))              # int overload
print(lib.Calculator.add(1.5, 2))            # double overload
print(lib.Calculator.greet())                # default argument
print(lib.Calculator.greet(name = "Ada"))    # named argument
print(lib.Calculator.average([1, 2, 3, 4]))  # list -> IEnumerable<double>
print(lib.Calculator.apply(5, x => x * 10))  # lambda -> Func<int,int>
print(lib.Calculator.squares(5))             # int[] -> list
print(lib.Calculator.length("hello bridge")) # async Task<int> is awaited
print(lib.Calculator.describe("Blue"))       # string -> enum
print(lib.Calculator.count("a b a c a"))     # Dictionary -> dict

c = lib.Counter(10)                          # constructor
c.increment()
c.increment(by = 5)
print(c.count, c.label, c)
c.label = "clicks"                           # property setter
print(c)

print(Path.combine("a", "b", "c.txt"))
sb = StringBuilder()
sb.append("x").append("y")
print(sb.toString())
