using System.Globalization;
using System.Text;
using Valyrian.Diagnostics;

namespace Valyrian.Lexing;

public sealed class Lexer
{
    private static readonly Dictionary<string, TokenType> Keywords = new()
    {
        ["int"] = TokenType.TypeKeyword, ["flt"] = TokenType.TypeKeyword, ["str"] = TokenType.TypeKeyword,
        ["bool"] = TokenType.TypeKeyword, ["list"] = TokenType.TypeKeyword, ["tupl"] = TokenType.TypeKeyword,
        ["dict"] = TokenType.TypeKeyword, ["void"] = TokenType.TypeKeyword, ["inst"] = TokenType.TypeKeyword,
        ["var"] = TokenType.Var, ["dyn"] = TokenType.Dyn, ["print"] = TokenType.Print,
        ["true"] = TokenType.Boolean, ["false"] = TokenType.Boolean, ["null"] = TokenType.Null,
        ["if"] = TokenType.If, ["else"] = TokenType.Else, ["for"] = TokenType.For,
        ["each"] = TokenType.Each, ["in"] = TokenType.In, ["alonga"] = TokenType.Alonga,
        ["def"] = TokenType.Def, ["class"] = TokenType.Class, ["try"] = TokenType.Try,
        ["except"] = TokenType.Except, ["finally"] = TokenType.Finally, ["goto"] = TokenType.Goto,
        ["return"] = TokenType.Return, ["break"] = TokenType.Break, ["continue"] = TokenType.Continue,
        ["namespace"] = TokenType.Namespace, ["loads"] = TokenType.Loads,
        ["async"] = TokenType.Async, ["await"] = TokenType.Await,
    };

    // Longest operators first.
    private static readonly (string Text, TokenType Type)[] Operators =
    {
        ("|?|", TokenType.OrInclusive), ("|x|", TokenType.OrExclusive),
        ("=>", TokenType.Arrow), ("==", TokenType.Equal), ("!=", TokenType.NotEqual),
        (">=", TokenType.GreaterThanOrEqual), ("<=", TokenType.LessThanOrEqual),
        ("||", TokenType.PipePipe), ("&&", TokenType.And), ("**", TokenType.Power), ("//", TokenType.IntDivide),
        ("(", TokenType.LeftParen), (")", TokenType.RightParen), ("{", TokenType.LeftBrace), ("}", TokenType.RightBrace),
        ("[", TokenType.LeftBracket), ("]", TokenType.RightBracket), (":", TokenType.Colon), (",", TokenType.Comma),
        (".", TokenType.Dot), ("@", TokenType.At), ("\\", TokenType.Backslash), ("$", TokenType.Dollar),
        ("=", TokenType.Assign), ("!", TokenType.Not), (">", TokenType.GreaterThan), ("<", TokenType.LessThan),
        ("+", TokenType.Plus), ("-", TokenType.Minus), ("*", TokenType.Multiply), ("/", TokenType.Divide),
        ("%", TokenType.Modulo),
    };

    private readonly string _src;
    private int _pos;
    private int _line = 1;
    private int _col = 1;
    private int _parenDepth; // newlines inside () and [] are not significant

    public Lexer(string source) => _src = source;

    public List<Token> Tokenize()
    {
        var tokens = new List<Token>();
        bool space = false;

        while (_pos < _src.Length)
        {
            char c = _src[_pos];

            if (c == ' ' || c == '\t' || c == '\r') { Advance(); space = true; continue; }

            if (c == '\n')
            {
                if (_parenDepth == 0)
                    tokens.Add(Make(TokenType.NewLine, "\n", _line, _col, space));
                Advance();
                space = false;
                continue;
            }

            if (c == '#') // line comment
            {
                while (_pos < _src.Length && _src[_pos] != '\n') Advance();
                continue;
            }

            int line = _line, col = _col;

            if (c == '"') { tokens.Add(ReadString(line, col, space)); space = false; continue; }
            if (char.IsDigit(c)) { tokens.Add(ReadNumber(line, col, space)); space = false; continue; }
            if (char.IsLetter(c) || c == '_') { tokens.Add(ReadWord(line, col, space)); space = false; continue; }

            var op = MatchOperator();
            if (op is null)
                throw new ValyrianException($"Unknown character '{c}'", line, col);

            if (op.Value.Type is TokenType.LeftParen or TokenType.LeftBracket) _parenDepth++;
            if (op.Value.Type is TokenType.RightParen or TokenType.RightBracket && _parenDepth > 0) _parenDepth--;

            for (int i = 0; i < op.Value.Text.Length; i++) Advance();
            tokens.Add(Make(op.Value.Type, op.Value.Text, line, col, space));
            space = false;
        }

        tokens.Add(Make(TokenType.EndOfFile, "", _line, _col, false));
        return tokens;
    }

    private (string Text, TokenType Type)? MatchOperator()
    {
        foreach (var op in Operators)
        {
            if (string.CompareOrdinal(_src, _pos, op.Text, 0, op.Text.Length) == 0)
                return op;
        }
        return null;
    }

    private Token ReadString(int line, int col, bool space)
    {
        Advance(); // opening quote
        var sb = new StringBuilder();
        while (true)
        {
            if (_pos >= _src.Length || _src[_pos] == '\n')
                throw new ValyrianException("Unterminated string literal", line, col);

            char c = _src[_pos];
            if (c == '"') { Advance(); break; }

            if (c == '\\' && _pos + 1 < _src.Length)
            {
                Advance();
                char e = _src[_pos];
                sb.Append(e switch
                {
                    'n' => '\n', 't' => '\t', 'r' => '\r', '0' => '\0', '"' => '"', '\\' => '\\',
                    _ => throw new ValyrianException($"Unknown escape sequence '\\{e}'", _line, _col - 1)
                });
                Advance();
                continue;
            }

            sb.Append(c);
            Advance();
        }
        return Make(TokenType.String, sb.ToString(), line, col, space);
    }

    private Token ReadNumber(int line, int col, bool space)
    {
        int start = _pos;
        while (_pos < _src.Length && char.IsDigit(_src[_pos])) Advance();
        if (_pos + 1 < _src.Length && _src[_pos] == '.' && char.IsDigit(_src[_pos + 1]))
        {
            Advance();
            while (_pos < _src.Length && char.IsDigit(_src[_pos])) Advance();
        }
        return Make(TokenType.Number, _src[start.._pos], line, col, space);
    }

    private Token ReadWord(int line, int col, bool space)
    {
        int start = _pos;
        while (_pos < _src.Length && (char.IsLetterOrDigit(_src[_pos]) || _src[_pos] == '_')) Advance();
        string word = _src[start.._pos];
        var type = Keywords.TryGetValue(word, out var kw) ? kw : TokenType.Identifier;
        return Make(type, word, line, col, space);
    }

    private static Token Make(TokenType type, string value, int line, int col, bool space) =>
        new() { Type = type, Value = value, Line = line, Column = col, SpaceBefore = space };

    private void Advance()
    {
        if (_src[_pos] == '\n') { _line++; _col = 1; }
        else _col++;
        _pos++;
    }

    public static object ParseNumber(string text)
    {
        if (!text.Contains('.') && long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var l))
            return l;
        return double.Parse(text, CultureInfo.InvariantCulture);
    }
}
