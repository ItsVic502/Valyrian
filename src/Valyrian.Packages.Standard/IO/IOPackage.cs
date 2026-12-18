using Valyrian.Runtime;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

/// <summary>Console input and output. Loaded with <c>loads n:IO</c>.</summary>
[ValyrianModule("IO", Description = "Console and file input/output")]
public static class ConsoleIO
{
    public static void Print(object? value) => Console.WriteLine(ValueFormatter.Display(value));

    public static string Input(string prompt = "")
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? string.Empty;
    }
}

/// <summary>File helpers, part of the IO package.</summary>
[ValyrianModule("IO")]
public static class FileManager
{
    public static string Read(string path) =>
        File.Exists(path) ? File.ReadAllText(path) : throw new FileNotFoundException($"File '{path}' was not found.");

    public static void Write(string path, string content) => File.WriteAllText(path, content);
    public static void Append(string path, string content) => File.AppendAllText(path, content);
    public static bool Exists(string path) => File.Exists(path);

    public static void Delete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }

    public static void Copy(string source, string destination, bool overwrite = false) =>
        File.Copy(source, destination, overwrite);

    public static void Move(string source, string destination) => File.Move(source, destination);
    public static string[] ReadLines(string path) => File.ReadAllLines(path);
    public static void WriteLines(string path, IEnumerable<string> lines) => File.WriteAllLines(path, lines);
    public static long Size(string path) => new FileInfo(path).Length;
}
