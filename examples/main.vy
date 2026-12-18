namespace : Valyrian.MainApp
loads n:IO
loads n:Math

class Greeter {
    str greeting = "Hello"
    def void init(str g) { @greeting = g }
    def str greet(str name) { return @greeting + ", " + name + "!" }
}

class Program {
    def void Main() {
        Greeter g = Greeter("Welcome")
        print(g.greet("Valyrian"))

        list squares = range(1, 6).map(n => n * n)
        print("squares:", squares, "sum:", squares.sum())
        print("sqrt(2) =", Math.round(Math.sqrt(2), 3))
    }
}
