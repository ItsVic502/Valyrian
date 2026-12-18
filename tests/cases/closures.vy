loads n:IO
def dyn makeAdder(int n) {
    return x => x + n
}
add5 = makeAdder(5)
print(add5(10))
print([1, 2, 3, 4].map(x => x * x).filter(x => x > 4))
print([1, 2, 3].map((x, i) => x * 10 + i))
print([1, 2, 3, 4].reduce((acc, x) => acc + x, 0), [5, 3, 8].sum(), [5, 3, 8].max(), [3, 1, 2].sort())
total = 0
[1, 2, 3].each(x => IO.print(x * 100))
def int twice(dyn f, int x) { f(f(x)) }
print(twice(x => x * 3, 2))
print(add5(x = 1))
