using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Valyrian.Parser;

public static class ModuleLoader
{
    private static readonly Regex ImportRegex = new(@"^\s*import\s+""([^""]+)""\s*", RegexOptions.Compiled);

    public static string LoadFileWithImports(string rootFilePath)
    {
        var processedFiles = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
        return ResolveImportsRecursive(rootFilePath, processedFiles);
    }

    private static string ResolveImportsRecursive(string filePath, HashSet<string> processedFiles)
    {
        string fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Import error: Could not find imported file '{filePath}' resolved to '{fullPath}'.");
        }

        if (processedFiles.Contains(fullPath))
        {
            return string.Empty; // Prevent infinite import loops.
        }

        processedFiles.Add(fullPath);
        string directory = Path.GetDirectoryName(fullPath) ?? string.Empty;

        var sb = new System.Text.StringBuilder();
        string[] lines = File.ReadAllLines(fullPath);

        foreach (string line in lines)
        {
            var match = ImportRegex.Match(line);
            if (match.Success)
            {
                string relativeImportPath = match.Groups[1].Value;
                string targetPath = Path.Combine(directory, relativeImportPath);
                
                sb.AppendLine($"// --- Begin Import: {relativeImportPath} ---");
                sb.AppendLine(ResolveImportsRecursive(targetPath, processedFiles));
                sb.AppendLine($"// --- End Import: {relativeImportPath} ---");
            }
            else
            {
                sb.AppendLine(line);
            }
        }

        return sb.ToString();
    }
}