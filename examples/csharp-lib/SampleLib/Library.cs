namespace SampleLib;

public enum Color { Red, Green, Blue }

public static class Calculator
{
    public static int Add(int a, int b) => a + b;
    public static double Add(double a, double b) => a + b;
    public static string Greet(string name = "world") => $"Hello, {name}!";
    public static double Average(IEnumerable<double> values) => values.Average();
    public static int Apply(int x, Func<int, int> f) => f(x);
    public static int[] Squares(int n) => Enumerable.Range(1, n).Select(i => i * i).ToArray();
    public static async Task<int> LengthAsync(string text) { await Task.Delay(10); return text.Length; }
    public static string Describe(Color c) => $"color #{(int)c} is {c}";
    public static Dictionary<string, int> Count(string text) =>
        text.Split(' ').GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
}

public class Counter
{
    public int Count { get; set; }
    public string Label { get; set; } = "counter";
    public Counter() { }
    public Counter(int start) => Count = start;
    public int Increment(int by = 1) { Count += by; return Count; }
    public override string ToString() => $"{Label}={Count}";
}
