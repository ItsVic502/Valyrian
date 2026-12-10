# Control Flow

## Conditions

```text
if (score >= 70) {
    print("Passing")
} else {
    print("Try again")
}
```

## `alonga`

```text
intr count = 0
alonga (count < 3) {
    count = count + 1
}
```

## `for`

```text
for (intr i = 1; i <= 3; i = i + 1) {
    print(i)
}
```

## Foreach

```text
list values = [1, 2, 3]
for value in values {
    print(value)
}
```

## Exceptions

```text
try {
    intr result = 10 / 0
} catch (error) {
    print(error)
}
```
