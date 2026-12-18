namespace Valyrian.Lexing;

public enum TokenType
{
    // Words
    TypeKeyword, Identifier, Var, Dyn, Print,
    // Literals
    Number, String, Boolean, Null,
    // Layout
    NewLine, EndOfFile,
    // Punctuation
    LeftParen, RightParen, LeftBrace, RightBrace, LeftBracket, RightBracket,
    Colon, Comma, Dot, At, Backslash, Dollar, Arrow, Assign,
    // Operators
    Plus, Minus, Multiply, Divide, IntDivide, Modulo, Power,
    Equal, NotEqual, GreaterThan, LessThan, GreaterThanOrEqual, LessThanOrEqual,
    And, PipePipe, OrInclusive, OrExclusive, Not,
    // Keywords
    For, Each, In, Alonga, If, Else, Def, Class,
    Try, Except, Finally, Goto, Return, Break, Continue,
    Namespace, Loads, Async, Await
}

public sealed class Token
{
    public TokenType Type { get; init; }
    public required string Value { get; init; }
    public int Line { get; init; }
    public int Column { get; init; }

    /// <summary>True when whitespace separated this token from the previous one.</summary>
    public bool SpaceBefore { get; init; }

    public override string ToString() => $"{Type}('{Value}')@{Line}:{Column}";
}
