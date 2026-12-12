using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Valyrian.StdLib;

// Same token format as Python's cryptography.fernet, so existing encrypted rows stay readable.
public static class FernetModule
{
    public static string encrypt(string key, string text)
    {
        var (signing, secret) = Keys(key);
        using var aes = Aes.Create();
        aes.Key = secret;
        var iv = RandomNumberGenerator.GetBytes(16);
        var time = BitConverter.GetBytes(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        if (BitConverter.IsLittleEndian) Array.Reverse(time);
        var body = new byte[] { 0x80 }.Concat(time).Concat(iv)
            .Concat(aes.EncryptCbc(Encoding.UTF8.GetBytes(text), iv)).ToArray();
        return Encode(body.Concat(HMACSHA256.HashData(signing, body)).ToArray());
    }

    public static string decrypt(string key, string token)
    {
        var (signing, secret) = Keys(key);
        var data = Decode(token);
        if (data.Length < 73 || data[0] != 0x80) throw new Exception("Invalid Fernet token");
        var body = data[..^32];
        if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(signing, body), data[^32..]))
            throw new Exception("Invalid Fernet token");
        using var aes = Aes.Create();
        aes.Key = secret;
        return Encoding.UTF8.GetString(aes.DecryptCbc(body[25..], body[9..25]));
    }

    private static (byte[], byte[]) Keys(string key)
    {
        var raw = Decode(key);
        if (raw.Length != 32) throw new Exception("Fernet key must be 32 bytes, base64url encoded");
        return (raw[..16], raw[16..]);
    }
    private static byte[] Decode(string s) => Convert.FromBase64String(s.Replace('-', '+').Replace('_', '/'));
    private static string Encode(byte[] b) => Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_');
}

public class ProcessResult
{
    public int code { get; init; }
    public string output { get; init; } = "";
}

public static class ProcessModule
{
    // No shell: arguments are passed as is, so user input cannot inject commands.
    public static ProcessResult run(string program, List<object> args, string directory, int timeoutSeconds)
        => run(program, args, directory, timeoutSeconds, "");

    public static ProcessResult run(string program, List<object> args, string directory, int timeoutSeconds, string input)
    {
        var info = new ProcessStartInfo(program)
        {
            WorkingDirectory = directory, RedirectStandardOutput = true,
            RedirectStandardError = true, RedirectStandardInput = true
        };
        foreach (var a in args) info.ArgumentList.Add(a.ToString()!);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        if (!process.WaitForExit(timeoutSeconds * 1000))
        {
            process.Kill(true);
            throw new Exception($"{program} timed out after {timeoutSeconds}s");
        }
        var text = output.GetAwaiter().GetResult();
        // stderr is kept apart on success so that stdout stays parseable
        if (process.ExitCode != 0) text += error.GetAwaiter().GetResult();
        return new ProcessResult { code = process.ExitCode, output = text.Trim() };
    }
}

// Linux only (Raspberry Pi), read from /proc and /sys.
public static class SystemModule
{
    public static double cpuTemperature()
    {
        const string file = "/sys/class/thermal/thermal_zone0/temp";
        return File.Exists(file) ? double.Parse(File.ReadAllText(file), CultureInfo.InvariantCulture) / 1000 : -1;
    }

    public static double cpuPercent()
    {
        var (idle1, total1) = Cpu();
        System.Threading.Thread.Sleep(400);
        var (idle2, total2) = Cpu();
        return total2 == total1 ? 0 : Math.Round(100.0 * (1 - (double)(idle2 - idle1) / (total2 - total1)), 1);
    }

    private static (long, long) Cpu()
    {
        var v = File.ReadLines("/proc/stat").First().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).Take(8).Select(long.Parse).ToArray();
        return (v[3] + v[4], v.Sum());
    }

    private static long Memory(string key) => long.Parse(File.ReadLines("/proc/meminfo")
        .First(l => l.StartsWith(key + ":")).Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]) / 1024;

    public static int memoryTotalMb() => (int)Memory("MemTotal");
    public static int memoryUsedMb() => (int)(Memory("MemTotal") - Memory("MemAvailable"));
    public static int processMemoryMb() => (int)(Environment.WorkingSet / 1048576);
    public static double diskTotalGb() => Math.Round(new DriveInfo("/").TotalSize / 1e9, 1);
    public static double diskFreeGb() => Math.Round(new DriveInfo("/").AvailableFreeSpace / 1e9, 1);
    public static int uptimeSeconds()
        => (int)double.Parse(File.ReadAllText("/proc/uptime").Split(' ')[0], CultureInfo.InvariantCulture);
}
