using System.Globalization;
using Valyrian.Types;

namespace Valyrian;

public sealed class Lexer
{
    private readonly string _source;
    private int _position;
    private int _line = 1;
    private int _column = 1;

    public Lexer(string source)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public List<Token> Tokenizer()
    {
        var tokens = new List<Token>();

        while (!IsAtEnd)
        {
            if (char.IsWhiteSpace(Current))
            {
                Advance();
                continue;
            }

            if (Current == '/' && Peek == '/')
            {
                while (!IsAtEnd && Current != '\n')
                    Advance();
                continue;
            }

            if (char.IsLetter(Current) || Current == '_')
            {
                tokens.Add(ReadIdentifierOrKeyword());
                continue;
            }

            if (char.IsDigit(Current))
            {
                tokens.Add(ReadNumber());
                continue;
            }

            if (Current == '"')
            {
                tokens.Add(ReadString());
                continue;
            }

            if (TryReadOperator(tokens))
                continue;

            throw new ValyrianException(
                $"Lexical error: unknown character '{Current}' at line {_line}, column {_column}");
        }

        tokens.Add(new Token(TokenType.EOF, string.Empty, _line, _column));
        return tokens;
    }

    private char Current => IsAtEnd ? '\0' : _source[_position];
    private char? Peek => _position + 1 < _source.Length ? _source[_position + 1] : null;
    private bool IsAtEnd => _position >= _source.Length;

    private void Advance()
    {
        if (IsAtEnd)
            return;

        if (Current == '\n')
        {
            _line++;
            _column = 1;
        }
        else
        {
            _column++;
        }

        _position++;
    }

    private bool TryReadOperator(List<Token> tokens)
    {
        var twoCharacterTokens = new Dictionary<(char, char), TokenType>
        {
            [('=', '=')] = TokenType.Equals,
            [('<', '=')] = TokenType.LessEquals,
            [('>', '=')] = TokenType.GreaterEquals,
            [('!', '=')] = TokenType.NotEquals
        };

        if (Peek is char next && twoCharacterTokens.TryGetValue((Current, next), out var pairType))
        {
            var line = _line;
            var column = _column;
            var value = _source.Substring(_position, 2);
            Advance();
            Advance();
            tokens.Add(new Token(pairType, value, line, column));
            return true;
        }

        var singleCharacterTokens = new Dictionary<char, TokenType>
        {
            ['{'] = TokenType.LeftBrace,
            ['}'] = TokenType.RightBrace,
            ['('] = TokenType.LeftParen,
            [')'] = TokenType.RightParen,
            ['['] = TokenType.LeftBracket,
            [']'] = TokenType.RightBracket,
            [','] = TokenType.Comma,
            [';'] = TokenType.Semicolon,
            [':'] = TokenType.Colon,
            ['='] = TokenType.Assign,
            ['+'] = TokenType.Plus,
            ['-'] = TokenType.Minus,
            ['*'] = TokenType.Multiply,
            ['/'] = TokenType.Divide,
            ['<'] = TokenType.LessThan,
            ['>'] = TokenType.GreaterThan
        };

        if (!singleCharacterTokens.TryGetValue(Current, out var type))
            return false;

        var startLine = _line;
        var startColumn = _column;
        var symbol = Current.ToString();
        Advance();
        tokens.Add(new Token(type, symbol, startLine, startColumn));
        return true;
    }

    private Token ReadIdentifierOrKeyword()
    {
        var start = _position;
        var startColumn = _column;

        while (!IsAtEnd && (char.IsLetterOrDigit(Current) || Current == '_'))
            Advance();

        var text = _source[start.._position];
        var type = text switch
        {
            "Main" => TokenType.Main,
            "print" => TokenType.Print,
            "for" => TokenType.For,
            "in" => TokenType.In,
            "alonga" => TokenType.Alonga,
            "strg" => TokenType.TypeStrg,
            "intr" => TokenType.TypeIntr,
            "flt" => TokenType.TypeFlt,
            "bool" => TokenType.TypeBool,
            "list" => TokenType.TypeList,
            "dict" => TokenType.TypeDict,
            "tupl" => TokenType.TypeTupl,
            "true" or "false" => TokenType.BooleanLiteral,
            "if" => TokenType.If,
            "else" => TokenType.Else,
            "try" => TokenType.Try,
            "catch" => TokenType.Catch,
            "goto" => TokenType.Goto,
            _ => TokenType.Identifier
        };

        return new Token(type, text, _line, startColumn);
    }

    private Token ReadNumber()
    {
        var start = _position;
        var startColumn = _column;
        var hasDecimalPoint = false;

        while (!IsAtEnd && (char.IsDigit(Current) || Current == '.'))
        {
            if (Current == '.')
            {
                if (hasDecimalPoint)
                    break;
                hasDecimalPoint = true;
            }

            Advance();
        }

        return new Token(
            TokenType.NumberLiteral,
            _source[start.._position],
            _line,
            startColumn);
    }

    private Token ReadString()
    {
        var startLine = _line;
        var startColumn = _column;
        Advance();
        var value = new System.Text.StringBuilder();

        while (!IsAtEnd && Current != '"')
        {
            if (Current == '\\')
            {
                Advance();
                if (IsAtEnd)
                    break;

                value.Append(Current switch
                {
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    '"' => '"',
                    '\\' => '\\',
                    var other => other
                });
                Advance();
            }
            else
            {
                value.Append(Current);
                Advance();
            }
        }

        if (IsAtEnd)
            throw new ValyrianException($"Lexical error: unterminated string at line {startLine}, column {startColumn}");

        Advance();
        return new Token(TokenType.StringLiteral, value.ToString(), startLine, startColumn);
    }
}
