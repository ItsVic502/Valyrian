# Control Flow

## Implemented control flow

`if`, `else`, `alonga`, `foreach`, `try`, `catch`, `break`, `continue`,
`goto`, and `return` are implemented. `for` is not implemented.

## `if` and `else`

```text
if (count > 0) {
    print("positive")
} else if (count == 0) {
    print("zero")
} else {
    print("negative")
}
```

## `try` and `catch`

```text
try {
    ProcessModule.run("missing-program", [], ".", 10)
} catch (error) {
    print(error)
}
```

## `alonga`

`alonga` checks its condition before each iteration. Update values used by the
condition inside the loop so it can eventually become false:

```text
intr count = 0
alonga (count < 3) {
    count = count + 1
}
```

## Foreach

`foreach` assigns each collection item to the loop variable, then executes the
body once for that item:

```text
list values = [1, 2, 3]
foreach value in values {
    print(value)
}
```

An optional element type can be written before the loop variable:

```text
foreach intr value in values {
    print(value)
}
```

Use `break` to leave a loop and `continue` to skip to its next iteration.

## `return`

`return` exits the current method. Add an expression to return a value:

```text
def intr doubleValue(intr value) {
    return value * 2
}
```

## `goto`

`goto` jumps to a numbered statement in the current method body. Numbering
starts at 1; keep the target within the same method. It is usually clearer to
use a loop when one fits the problem.

```text
class Program {
    def void Main() {
        goto 3
        print("Skipped")
        print("Reached")
    }
}
```

`if`, `else`, `for`, `try`, and `catch` are recognized by the lexer but are not
implemented by the parser yet. They cannot currently be used as executable
statements.
