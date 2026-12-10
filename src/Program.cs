using System;
using System.IO;
using Valyrian.Codegen;
using Valyrian.Lexer;
using Valyrian.Parser;

class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        if (args.Length == 0)
        {
            Console.WriteLine("Valyrian CLI usage:");
            Console.WriteLine("  valyrian run --file <my_program.vy>");
            Console.WriteLine("  valyrian <my_program.vy>");
            return;
        }

        string filePath = args[0];
        
        if (args[0] == "run" && args.Length >= 3 && args[1] == "--file")
        {
            filePath = args[2];
        }

        if (!File.Exists(filePath))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error: File not found '{filePath}'");
            Console.ResetColor();
            return;
        }

        try
        {
            // Automatically resolve imports and combine the source from multiple files.
            string sourceCode = ModuleLoader.LoadFileWithImports(filePath);

            // 1. Lexer
            var lexer = new Lexer(sourceCode);
            var tokens = lexer.Tokenize();

            // 2. Parser
            var parser = new Parser(tokens);
            var ast = parser.Parse();

            // 3. Code Generation & Execution
            var codegen = new CodeGenerator(ast);
            codegen.CompileAndRun();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n[ERROR]\n{ex.Message}");
            Console.ResetColor();
        }
    }
}