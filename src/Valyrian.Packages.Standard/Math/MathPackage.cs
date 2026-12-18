using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("Math", Description = "Numeric functions and constants")]
public static class MathPackage
{
    public const double Pi = System.Math.PI;
    public const double E = System.Math.E;

    public static long Abs(long x) => System.Math.Abs(x);
    public static double Abs(double x) => System.Math.Abs(x);
    public static double Pow(double baseVal, double exp) => System.Math.Pow(baseVal, exp);
    public static double Sqrt(double x) => System.Math.Sqrt(x);
    public static double Floor(double x) => System.Math.Floor(x);
    public static double Ceil(double x) => System.Math.Ceiling(x);
    public static double Round(double x, int digits = 0) => System.Math.Round(x, digits);

    public static long Min(long a, long b) => System.Math.Min(a, b);
    public static double Min(double a, double b) => System.Math.Min(a, b);
    public static long Max(long a, long b) => System.Math.Max(a, b);
    public static double Max(double a, double b) => System.Math.Max(a, b);

    public static long Clamp(long x, long min, long max) => x < min ? min : x > max ? max : x;
    public static double Clamp(double x, double min, double max) => x < min ? min : x > max ? max : x;

    public static double Log(double x) => System.Math.Log(x);
    public static double Log10(double x) => System.Math.Log10(x);
    public static double Sin(double x) => System.Math.Sin(x);
    public static double Cos(double x) => System.Math.Cos(x);
    public static double Tan(double x) => System.Math.Tan(x);

    public static double Random() => System.Random.Shared.NextDouble();
    public static int RandomInt(int min, int max) => System.Random.Shared.Next(min, max);
}
