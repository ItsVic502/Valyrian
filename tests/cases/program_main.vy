namespace : Valyrian.MainApp
loads n:Math

class Helper {
    def void greet() { print("Hello from Helper") }
}

class Program {
    def void Main() {
        flt root = MathModule.sqrt(81)
        print(root)
        Helper h = Helper()
        h.greet()
    }
}
