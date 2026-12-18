# Basics
loads n:Math
loads n:IO

int count = 3
flt ratio = 2.5
str name = "Valyrian"
list nums = [1, 2, 3, 4]
dict user = { name: "Ada", age: 36 }

print("Hello,", name)
print(nums.map(n => n * 2))
print(user["name"], user.age)

def int add(int a, int b) { a + b }
def int fact(int n) {
    if (n <= 1) { return 1 }
    return n * fact(n - 1)
}

print("add:", add(2, 3), " fact(10):", fact(10))
print("sqrt:", Math.sqrt(81), " pi:", Math.pi)

for each i in range(3) { print("i =", i) }

class Counter {
    int total = 0
    def void init(int start) { @total = start }
    def int bump() {
        @total = @total + 1
        return @total
    }
}
Counter c = Counter(10)
c.bump()
print("counter:", c.bump())

try { print(1 / 0) } except (e) { print("caught:", e) }
