# Valyrian

Valyrian is a small, class-based programming language for `.vy` files. Programs
define a `Main` method and use familiar types, expressions, and control flow.

```valyrian
class Program {
    def void Main() {
        strg greeting = "Hello, Valyrian!"
        print(greeting)
    }
}
```

The language includes integers (`intr`), floating-point values (`flt`), strings
(`strg`), booleans (`bool`), lists (`list`), conditionals, and loops.
