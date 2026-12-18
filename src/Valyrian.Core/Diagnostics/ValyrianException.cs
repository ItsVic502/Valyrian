using System.Text;

namespace Valyrian.Diagnostics;

/// <summary>
/// Error raised by the lexer, the parser or the runtime. Carries a source position
/// so the CLI can show the offending line.
/// </summary>
public class ValyrianException : Exception
{
    public int Line { get; }
    public int Column { get; }
    public string? File { get; set; }

    public ValyrianException(string message, int line = 0, int column = 0, Exception? inner = null)
        : base(message, inner)
    {
        Line = line;
        Column = column;
    }

    /// <summary>Formats the error with file, position and a source excerpt.</summary>
    public string Format(string? source = null)
    {
        var sb = new StringBuilder();
        sb.Append("error: ").AppendLine(Message);

        if (Line > 0)
        {
            sb.Append("  --> ").Append(File ?? "<input>").Append(':').Append(Line);
            if (Column > 0) sb.Append(':').Append(Column);
            sb.AppendLine();

            if (source != null)
            {
                var lines = source.Replace("\r\n", "\n").Split('\n');
                if (Line <= lines.Length)
                {
                    string text = lines[Line - 1];
                    string gutter = Line.ToString();
                    string pad = new(' ', gutter.Length);
                    sb.Append(pad).AppendLine(" |");
                    sb.Append(gutter).Append(" | ").AppendLine(text);
                    if (Column > 0)
                        sb.Append(pad).Append(" | ").Append(new string(' ', Math.Max(0, Column - 1))).AppendLine("^");
                }
            }
        }
        return sb.ToString().TrimEnd();
    }
}
