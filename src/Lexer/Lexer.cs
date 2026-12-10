using System;
using System.Collections.Generic;

namespace Valyrian.Lexer;

public class Lexer
{
    private readonly string _source;
    private int _position = 0;
    private int _line = 1;
    private int _column = 1;
    private char? _current => _position < _source.Length ? _source[_position] : null;

    public Lexer(string source)
    {
        _source = source;
    }

    private void Advance()
    {
        if (_current == '\n')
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

    private char? Peek()
    {
        int peekPos = _position + 1;
        return peekPos < _source.Length ? _source[peekPos] : null;
    }

    public List<Token> Tokenize()
    {
        var tokens = new List<Token>();

        while (_current != null)
        {
            // Ignore whitespace.
            if (char.IsWhiteSpace(_current.Value))
            {
                Advance();
                continue;
            }

            // Single-line comments (//).
            if (_current == '/' && Peek() == '/')
            {
                while (_current != null && _current != '\n')
                    Advance();
                continue;
            }

            // C-style multiline comments (/* ... */).
            if (_current == '/' && Peek() == '*')
            {
                Advance(); Advance();
                while (_current != null && !(_current == '*' && Peek() == '/'))
                {
                    Advance();
                }
                if (_current != null) { Advance(); Advance(); }
                continue;
            }

            // Identifiers prefixed with an at sign (e.g. @this, @age).
            if (_current == '@')
            {
                int startCol = _column;
                int startPos = _position;
                Advance(); // Skip '@'.
                while (_current != null && (char.IsLetterOrDigit(_current.Value) || _current == '_'))
                {
                    Advance();
                }
                string val = _source.Substring(startPos, _position - startPos);
                tokens.Add(new Token(TokenType.AtIdentifier, val, _line, startCol));
                continue;
            }

            // Keywords and regular identifiers.
            if (char.IsLetter(_current.Value) || _current == '_')
            {
                tokens.Add(ReadIdentifierOrKeyword());
                continue;
            }

            // Numbers (integers and floating-point values).
            if (char.IsDigit(_current.Value))
            {
                tokens.Add(ReadNumber());
                continue;
            }

            // String literals.
            if (_current == '"')
            {
                tokens.Add(ReadString());
                continue;
            }

            // Multi-character operators (||, ==, <=, >=, !=).
            if (_current == '|' && Peek() == '|')
            {
                int startCol = _column;
                Advance(); Advance();
                tokens.Add(new Token(TokenType.OrOperator, "||", _line, startCol));
                continue;
            }
            if (_current == '=' && Peek() == '=')
            {
                int startCol = _column;
                Advance(); Advance();
                tokens.Add(new Token(TokenType.Equals, "==", _line, startCol));
                continue;
            }
            if (_current == '<' && Peek() == '=')
            {
                int startCol = _column;
                Advance(); Advance();
                tokens.Add(new Token(TokenType.LessEquals, "<=", _line, startCol));
                continue;
            }
            if (_current == '>' && Peek() == '=')
            {
                int startCol = _column;
                Advance(); Advance();
                tokens.Add(new Token(TokenType.GreaterEquals, ">=", _line, startCol));
                continue;
            }
            if (_current == '!' && Peek() == '=')
            {
                int startCol = _column;
                Advance(); Advance();
                tokens.Add(new Token(TokenType.NotEquals, "!=", _line, startCol));
                continue;
            }

            // Single-character symbols.
            var (tokenType, symbolLength) = _current.Value switch
            {
                '{' => (TokenType.LeftBrace, 1),
                '}' => (TokenType.RightBrace, 1),
                '(' => (TokenType.LeftParen, 1),
                ')' => (TokenType.RightParen, 1),
                '[' => (TokenType.LeftBracket, 1),
                ']' => (TokenType.RightBracket, 1),
                ',' => (TokenType.Comma, 1),
                '.' => (TokenType.Dot, 1),
                ':' => (TokenType.Colon, 1),
                '=' => (TokenType.Assign, 1),
                '+' => (TokenType.Plus, 1),
                '-' => (TokenType.Minus, 1),
                '*' => (TokenType.Multiply, 1),
                '/' => (TokenType.Divide, 1),
                '<' => (TokenType.LessThan, 1),
                '>' => (TokenType.GreaterThan, 1),
                _   => (TokenType.EOF, 0)
            };

            if (symbolLength > 0)
            {
                int startCol = _column;
                string val = _source.Substring(_position, symbolLength);
                for (int i = 0; i < symbolLength; i++) Advance();
                tokens.Add(new Token(tokenType, val, _line, startCol));
                continue;
            }

            throw new Exception($"Lexical error: Illegal character '{_current}' at line {_line}, column {_column}");
        }

        tokens.Add(new Token(TokenType.EOF, "", _line, _column));
        return tokens;
    }

    private Token ReadIdentifierOrKeyword()
    {
        int startPos = _position;
        int startCol = _column;

        while (_current != null && (char.IsLetterOrDigit(_current.Value) || _current == '_'))
        {
            Advance();
        }

        string text = _source.Substring(startPos, _position - startPos);

        TokenType type = text switch
        {
            "class" => TokenType.Class,
            "def" => TokenType.Def,
            "override" => TokenType.Override,
            "try" => TokenType.Try,
            "catch" => TokenType.Catch,
            "goto" => TokenType.Goto,
            "if" => TokenType.If,
            "else" => TokenType.Else,
            "for" => TokenType.For,
            "foreach" => TokenType.Foreach,
            "in" => TokenType.In,
            "alonga" => TokenType.Alonga,
            "return" => TokenType.Return,
            "inst" => TokenType.InstKeyword,
            "str" or "strg" => TokenType.TypeStrg,
            "int" or "intr" => TokenType.TypeIntr,
            "flt" => TokenType.TypeFlt,
            "bool" => TokenType.TypeBool,
            "list" => TokenType.TypeList,
            "dict" => TokenType.TypeDict,
            "tupl" => TokenType.TypeTupl,
            "void" => TokenType.TypeVoid,
            "true" or "false" => TokenType.BooleanLiteral,
            _ => TokenType.Identifier
        };

        return new Token(type, text, _line, startCol);
    }

    private Token ReadNumber()
    {
        int startPos = _position;
        int startCol = _column;
        bool isDecimal = false;

        while (_current != null && (char.IsDigit(_current.Value) || _current == '.'))
        {
            if (_current == '.')
            {
                if (isDecimal) break;
                isDecimal = true;
            }
            Advance();
        }

        string val = _source.Substring(startPos, _position - startPos);
        return new Token(TokenType.NumberLiteral, val, _line, startCol);
    }

    private Token ReadString()
    {
        int startCol = _column;
        Advance(); // Skip the opening quotation mark.
        int startPos = _position;

        while (_current != null && _current != '"')
        {
            Advance();
        }

        string subVal = _source.Substring(startPos, _position - startPos);

        if (_current == '"')
        {
            Advance();
        }
        else
        {
            throw new Exception($"Lexical error: Unclosed string at line {_line}");
        }

        return new Token(TokenType.StringLiteral, subVal, _line, startCol);
    }
}