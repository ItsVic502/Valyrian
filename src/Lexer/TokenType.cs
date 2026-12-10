namespace Valyrian.Lexer;

public enum TokenType
{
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

    Identifier,          // ex: Dawg, sound, tiles
    AtIdentifier,        // ex: @this, @age, @type
    StringLiteral,       // ex: "dog"
    NumberLiteral,       // ex: 17, 98.5
    BooleanLiteral,      // true, false

    Assign,              // =
    Plus,                // +
    Minus,               // -
    Multiply,            // *
    Divide,              // /
    Dot,                 // . 
    Comma,               // ,
    Colon,               // :
    DoubleColon,         // ::
    OrOperator,          // || (multiple return types ex: (str || void))
    
    LessThan,            // <
    GreaterThan,         // >
    LessEquals,          // <=
    GreaterEquals,       // >=
    Equals,              // ==
    NotEquals,           // !=

    LeftBrace,           // {
    RightBrace,          // }
    LeftParen,           // (
    RightParen,          // )
    LeftBracket,         // [
    RightBracket,        // ]

    EOF                  // End of file
}