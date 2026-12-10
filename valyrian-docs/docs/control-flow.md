# Control Flow

## Implemented control flow

`alonga`, `foreach`, `goto`, and `return` are currently implemented.
`if`, `else`, `for`, `try`, and `catch` are recognized by the lexer but are
not yet implemented by the parser.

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
