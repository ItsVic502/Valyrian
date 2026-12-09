namespace Valyrian.Types;

public enum TokenType
{
    Main,
    LeftBrace,
    RightBrace,
    LeftParen,
    RightParen,
    LeftBracket,
    RightBracket,
    Comma,
    Colon,
    Semicolon,
    Assign,

    Plus,
    Minus,
    Multiply,
    Divide,

    For,
    In,
    Alonga,

    LessThan,
    GreaterThan,
    LessEquals,
    GreaterEquals,
    Equals,
    NotEquals,

    TypeStrg,
    TypeIntr,
    TypeFlt,
    TypeBool,
    TypeList,
    TypeDict,
    TypeTupl,

    Identifier,
    StringLiteral,
    NumberLiteral,
    BooleanLiteral,

    Print,

    If,
    Else,
    Try,
    Catch,
    Goto,

    EOF
}

public record Token(TokenType Type, string Value, int Line, int Column);