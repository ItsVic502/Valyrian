using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("Random", Description = "Random numbers, choices and shuffling")]
public static class RandomPackage
{
    private static readonly Random Rand = Random.Shared;

    /// <summary>Random integer between min (inclusive) and max (exclusive).</summary>
    public static int NextInt(int min, int max) => Rand.Next(min, max);

    public static double NextFloat() => Rand.NextDouble();
    public static bool NextBool() => Rand.Next(2) == 1;

    public static double NextDouble(double min, double max)
    {
        if (max < min) throw new ArgumentOutOfRangeException(nameof(max), "max must be >= min");
        return min + Rand.NextDouble() * (max - min);
    }

    /// <summary>A random element of the list, or null for an empty list.</summary>
    public static object? Choice(List<object?> list) =>
        list == null || list.Count == 0 ? null : list[Rand.Next(list.Count)];

    /// <summary>Shuffles the list in place.</summary>
    public static void Shuffle(List<object?> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Rand.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public static string Guid() => System.Guid.NewGuid().ToString();
}
