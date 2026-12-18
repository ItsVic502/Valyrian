# Control Flow

## `if` and `else`

Conditions are parenthesized:

```text
if (count > 0) {
    print("positive")
} else if (count == 0) {
    print("zero")
} else {
    print("negative")
}
```

`else` may also start on the line after the closing brace. `0`, `""`, `null`,
`false` and empty collections are false; everything else is true.

## `alonga`

`alonga` is the while loop:

```text
int count = 0
alonga (count < 3) {
    print(count)
    count = count + 1
}
```

The condition is checked before each iteration.

## `for each`

```text
for each item in [10, 20, 30] {
    print(item)
}
for each i in range(3) { print(i) }
for each ch in "abc" { print(ch) }
for each key in { a: 1 } { print(key) }
```

Lists, tuples, strings (characters), dictionaries (keys), Python references and
.NET collections can be iterated. Iterating a list works on a snapshot, so
changing the list inside the loop is safe.

## `break`, `continue` and `return`

`break` leaves the nearest loop, `continue` jumps to its next iteration, and
`return value` leaves the current function:

```text
def int find(list items, int target) {
    for each item in items {
        if (item == target) { return item * 100 }
    }
    return -1
}
```

## `goto`

`goto` accepts a line number and continues at the first statement that starts
on that line or later, inside the same block or an enclosing one:

```text
goto 3
print("Skipped")
print("Reached")
```

A jump backwards creates a loop (and can create an endless one). A loop is
usually clearer.

## `try`, `except`, and `finally`

```text
try {
    print("work")
} except(error) {
    print(error)
} finally {
    print("cleanup")
}
```

The exception variable is optional. `except` catches Valyrian errors, errors
raised by .NET code and errors raised by Python code. `finally` always runs,
including after `return`, `break` and uncaught errors.
