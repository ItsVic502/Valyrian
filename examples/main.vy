import "utils.vy"

class Program {
    def void override Main() {
        inst h = Helper()
        h.printHello()
        print("Multi-files support is fully working!")
    }
}