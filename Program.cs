using System.Text;

namespace Valyrian;

internal static class Program
{
    private static readonly string[] HelpLines =
    [
        "Valyrian 0.2.0",
        "Usage:",
        "  valyrian run --file <program.vy>",
        "  valyrian run <program.vy>",
        "Options:",
        "  --help, -h       Show this help",
        "  --version        Show the version"
    ];

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
        {
            PrintHelp();
            return 0;
        }

        if (args.Contains("--version"))
        {
            Console.WriteLine("Valyrian 0.2.0");
            return 0;
        }

        if (!TryReadFilePath(args, out var filePath))
        {
            Console.Error.WriteLine("Invalid usage.");
            PrintHelp();
            return 2;
        }

        if (!File.Exists(filePath))
        {
            Console.Error.WriteLine($"File not found: '{filePath}'");
            return 1;
        }

        try
        {
            var source = File.ReadAllText(filePath);
            var tokens = new Lexer(source).Tokenizer();
            var program = new Parser(tokens).Parse();
            new CodeGenerator(program).CompileAndRun();
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Error: {exception.Message}");
            return 1;
        }
    }

    private static bool TryReadFilePath(string[] args, out string filePath)
    {
        filePath = string.Empty;

        if (args.Length == 2 && args[0] == "run")
        {
            filePath = args[1];
            return true;
        }

        if (args.Length == 3 &&
            args[0] == "run" &&
            args[1] == "--file")
        {
            filePath = args[2];
            return true;
        }

        return false;
    }

    private static void PrintHelp()
    {
        Console.WriteLine(string.Join(Environment.NewLine, HelpLines));
    }
}
