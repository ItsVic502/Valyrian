class Animal {
    str name = "unknown"
    int legs = 4
    def void init(str n) { @name = n }
    def str speak() { return @name + " makes a sound" }
    def str describe() { return @name + " has " + str(@legs) + " legs" }
}
class Bird : Animal {
    int legs = 2
    def str speak() { return @name + " sings" }
}
a = Animal("Rex")
b = Bird("Tweety")
print(a.speak(), "|", b.speak())
print(a.describe(), "|", b.describe())
print(a.name, b.legs, type(b))
b.name = "Polly"
print(b.speak())
def void @Animal.rename(str n) { @name = n }
a.rename("Max")
print(a.name)
