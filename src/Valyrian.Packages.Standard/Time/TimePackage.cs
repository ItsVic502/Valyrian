using System.Diagnostics;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("Time", Description = "Clocks, delays and measuring")]
public static class TimePackage
{
    /// <summary>Current Unix timestamp in milliseconds.</summary>
    public static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public static long UnixSeconds() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static string IsoUtc() => DateTimeOffset.UtcNow.ToString("O");

    public static void Wait(int milliseconds) => Thread.Sleep(milliseconds);
    public static async Task WaitAsync(int milliseconds) => await Task.Delay(milliseconds);

    /// <summary>Runs the callback and returns how many milliseconds it took.</summary>
    public static long Measure(Action action)
    {
        var sw = Stopwatch.StartNew();
        action();
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public static DateTimeOffset FromUnixMilliseconds(long milliseconds) => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
    public static string Format(DateTimeOffset value, string format) =>
        value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
}
