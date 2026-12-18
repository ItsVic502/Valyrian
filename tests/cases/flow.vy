int i = 0
alonga (i < 10) {
    i = i + 1
    if (i == 2) { continue }
    if (i > 4) { break }
    print("i", i)
}
for each x in [1, 2, 3] {
    if (x == 2) { continue }
    print("x", x)
}
def int find(list items, int target) {
    for each item in items {
        if (item == target) { return item * 100 }
    }
    return -1
}
print(find([4, 5, 6], 5), find([4], 9))

def void guarded() {
    try {
        print("body")
        return
    } finally {
        print("cleanup")
    }
}
guarded()

try {
    try { print(undefinedThing) } finally { print("inner finally") }
} except (e) {
    print("outer caught:", e)
}

goto 38
print("skipped")
print("reached")
