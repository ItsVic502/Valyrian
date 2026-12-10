using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Valyrian.Parser;

public static class ModuleLoader
{
    private static readonly Regex ImportRegex = new(
        "^\\s*import\\s+(?:\"(?<path>[^\"]+)\"|(?<module>[A-Za-z_][A-Za-z0-9_]*(?:\\.[A-Za-z_][A-Za-z0-9_]*)*))\\s*(?://.*)?$",
        RegexOptions.Compiled);
    private static readonly Regex ImportPrefixRegex = new(@"^\s*import(?:\s|$)", RegexOptions.Compiled);

    public static string LoadFileWithImports(string rootFilePath)
    {
        var pathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var processedFiles = new HashSet<string>(pathComparer);
        return ResolveImportsRecursive(rootFilePath, processedFiles);
    }

    private static string ResolveImportsRecursive(string filePath, HashSet<string> processedFiles)
    {
        string fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Import error: Could not find source file '{filePath}' resolved to '{fullPath}'.");
        }

        if (!processedFiles.Add(fullPath))
        {
            return string.Empty;
        }

        string directory = Path.GetDirectoryName(fullPath) ?? string.Empty;
        var source = new StringBuilder();
        string[] lines = File.ReadAllLines(fullPath);
        bool insideBlockComment = false;

        for (int lineNumber = 0; lineNumber < lines.Length; lineNumber++)
        {
            string line = lines[lineNumber];
            if (!insideBlockComment)
            {
                var match = ImportRegex.Match(line);
                if (match.Success)
                {
                    string importPath = ResolveImportPath(match);
                    string targetPath = Path.GetFullPath(Path.Combine(directory, importPath));

                    if (!File.Exists(targetPath))
                    {
                        throw new FileNotFoundException(
                            $"Import error in '{fullPath}' at line {lineNumber + 1}: " +
                            $"could not find '{match.Value.Trim()}'. Looked for '{targetPath}'.");
                    }

                    source.AppendLine(ResolveImportsRecursive(targetPath, processedFiles));
                    UpdateBlockCommentState(line, ref insideBlockComment);
                    continue;
                }

                if (ImportPrefixRegex.IsMatch(line))
                {
                    throw new FormatException(
                        $"Import error in '{fullPath}' at line {lineNumber + 1}: " +
                        "write an import as import \"file.vy\" or import package.module.");
                }
            }

            source.AppendLine(line);
            UpdateBlockCommentState(line, ref insideBlockComment);
        }

        return source.ToString();
    }

    private static void UpdateBlockCommentState(string line, ref bool insideBlockComment)
    {
        bool insideString = false;
        for (int index = 0; index < line.Length - 1; index++)
        {
            if (insideBlockComment)
            {
                if (line[index] == '*' && line[index + 1] == '/')
                {
                    insideBlockComment = false;
                    index++;
                }
            }
            else if (insideString)
            {
                if (line[index] == '"')
                {
                    insideString = false;
                }
            }
            else if (line[index] == '"')
            {
                insideString = true;
            }
            else if (line[index] == '/' && line[index + 1] == '*')
            {
                insideBlockComment = true;
                index++;
            }
            else if (line[index] == '/' && line[index + 1] == '/')
            {
                break;
            }
        }
    }

    private static string ResolveImportPath(Match match)
    {
        if (match.Groups["path"].Success)
        {
            string path = match.Groups["path"].Value;
            return Path.HasExtension(path) ? path : path + ".vy";
        }

        string modulePath = match.Groups["module"].Value.Replace('.', Path.DirectorySeparatorChar);
        return modulePath + ".vy";
    }
}
