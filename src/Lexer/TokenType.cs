namespace Valyrian.Lexer;

public enum TokenType
{
    AndOperator,
    NotOperator,
    Class,
    Def,
    Override,
    Try,
    Catch,
    Goto,
    If,
    Else,
    For,
    Foreach,
    In,
    Alonga,
    Return,
    InstKeyword,

    TypeStrg,
    TypeIntr,
    TypeFlt,
    TypeBool,
    TypeList,
    TypeDict,
    TypeTupl,
    TypeVoid,

    Identifier,
    AtIdentifier,
    StringLiteral,
    NumberLiteral,
    BooleanLiteral,

    Assign,
    Plus,
    Minus,
    Multiply,
    Divide,
    Dot,
    Comma,
    Colon,
    DoubleColon,
    OrOperator,
    
    LessThan,
    GreaterThan,
    LessEquals,
    GreaterEquals,
    Equals,
    NotEquals,

    LeftBrace,
    RightBrace,
    LeftParen,
    RightParen,
    LeftBracket,
    RightBracket,

    EOF
}