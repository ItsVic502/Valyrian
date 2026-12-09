using System.Globalization;
using Valyrian.Ast;
using Valyrian.Types;

namespace Valyrian;

public sealed class Parser
{
    private readonly IReadOnlyList<Token> _tokens;
    private int _position;

    public Parser(IReadOnlyList<Token> tokens)
    {
        _tokens = tokens;
    }

    private Token Current => _position < _tokens.Count ? _tokens[_position] : _tokens[^1];

    public ProgramNode Parse()
    {
        if (Current.Type == TokenType.EOF)
            throw SyntaxError("The source file is empty");

        var mainFunction = ParseMainFunction();
        if (Current.Type != TokenType.EOF)
            throw SyntaxError($"Unexpected content after Main()");

        return new ProgramNode { MainFunction = mainFunction };
    }

    private MainNode ParseMainFunction()
    {
        Consume(TokenType.Main, "Expected 'Main'");
        Consume(TokenType.LeftParen, "Expected '(' after Main");
        Consume(TokenType.RightParen, "Expected ')' after Main(");
        return new MainNode { Body = ParseBlock() };
    }

    private List<StatementNode> ParseBlock()
    {
        Consume(TokenType.LeftBrace, "Expected '{' to open a block");
        var body = new List<StatementNode>();

        while (Current.Type != TokenType.RightBrace && Current.Type != TokenType.EOF)
        {
            body.Add(ParseStatement());
            Match(TokenType.Semicolon);
        }

        Consume(TokenType.RightBrace, "Expected '}' to close the block");
        return body;
    }

    private StatementNode ParseStatement()
    {
        return Current.Type switch
        {
            TokenType.Print => ParsePrint(),
            TokenType.Alonga => ParseAlonga(),
            TokenType.For => ParseFor(),
            TokenType.If => ParseIf(),
            TokenType.Try => ParseTryCatch(),
            TokenType.Goto => ParseGoto(),
            var type when IsTypeToken(type) => ParseVarDecl(),
            var type when type == TokenType.Identifier && Peek(1).Type == TokenType.Assign => ParseAssignment(),
            _ => throw SyntaxError($"Unexpected statement '{Current.Value}'")
        };
    }

    private PrintNode ParsePrint()
    {
        Consume(TokenType.Print, "Expected 'print'");
        Consume(TokenType.LeftParen, "Expected '(' after print");
        var expression = ParseExpression();
        Consume(TokenType.RightParen, "Expected ')' after print expression");
        return new PrintNode { Expression = expression };
    }

    private VarDeclNode ParseVarDecl()
    {
        var typeToken = Current;
        _position++;
        var name = Consume(TokenType.Identifier, "Expected a variable name after the type").Value;
        Consume(TokenType.Assign, $"Expected '=' after '{name}'");
        var expression = ParseExpression();
        return new VarDeclNode { TypeName = typeToken.Value, VariableName = name, Expression = expression };
    }

    private AssignmentNode ParseAssignment()
    {
        var name = Consume(TokenType.Identifier, "Expected a variable name").Value;
        Consume(TokenType.Assign, $"Expected '=' after '{name}'");
        return new AssignmentNode { VariableName = name, Expression = ParseExpression() };
    }

    private GotoNode ParseGoto()
    {
        Consume(TokenType.Goto, "Expected 'goto'");
        var line = Consume(TokenType.NumberLiteral, "Expected a line number after goto").Value;
        return new GotoNode { LineNumber = int.Parse(line, CultureInfo.InvariantCulture) };
    }

    private AlongaNode ParseAlonga()
    {
        Consume(TokenType.Alonga, "Expected 'alonga'");
        Consume(TokenType.LeftParen, "Expected '(' after alonga");
        var condition = ParseExpression();
        Consume(TokenType.RightParen, "Expected ')' after the condition");
        return new AlongaNode { Condition = condition, Body = ParseBlock() };
    }

    private IfNode ParseIf()
    {
        Consume(TokenType.If, "Expected 'if'");
        Consume(TokenType.LeftParen, "Expected '(' after if");
        var condition = ParseExpression();
        Consume(TokenType.RightParen, "Expected ')' after the condition");

        var thenBody = ParseBlock();
        List<IfNode>? elseIfBranches = null;
        List<StatementNode>? elseBody = null;

        while (Current.Type == TokenType.Else)
        {
            _position++;
            if (Current.Type == TokenType.If)
            {
                _position++;
                Consume(TokenType.LeftParen, "Expected '(' after else if");
                var elseIfCondition = ParseExpression();
                Consume(TokenType.RightParen, "Expected ')' after else-if condition");
                elseIfBranches ??= new List<IfNode>();
                elseIfBranches.Add(new IfNode
                {
                    Condition = elseIfCondition,
                    ThenBody = ParseBlock()
                });
            }
            else
            {
                elseBody = ParseBlock();
                break;
            }
        }

        return new IfNode
        {
            Condition = condition,
            ThenBody = thenBody,
            ElseIfBranches = elseIfBranches,
            ElseBody = elseBody
        };
    }

    private TryCatchNode ParseTryCatch()
    {
        Consume(TokenType.Try, "Expected 'try'");
        var tryBody = ParseBlock();
        Consume(TokenType.Catch, "Expected 'catch' after try");
        Consume(TokenType.LeftParen, "Expected '(' after catch");
        var exceptionName = Consume(TokenType.Identifier, "Expected an exception variable name").Value;
        Consume(TokenType.RightParen, "Expected ')' after catch");

        return new TryCatchNode
        {
            TryBody = tryBody,
            ExceptionVariableName = exceptionName,
            CatchBody = ParseBlock()
        };
    }

    private StatementNode ParseFor()
    {
        Consume(TokenType.For, "Expected 'for'");
        var hasParentheses = Match(TokenType.LeftParen);

        if (Current.Type == TokenType.Identifier && Peek(1).Type == TokenType.In)
        {
            var variableName = Consume(TokenType.Identifier, "Expected a foreach variable").Value;
            Consume(TokenType.In, "Expected 'in'");
            var collection = ParseExpression();
            if (hasParentheses)
                Consume(TokenType.RightParen, "Expected ')' after foreach expression");
            return new ForeachNode
            {
                VariableName = variableName,
                Collection = collection,
                Body = ParseBlock()
            };
        }

        var initialization = ParseStatement();
        Consume(TokenType.Semicolon, "Expected ';' after for initialization");
        var condition = ParseExpression();
        Consume(TokenType.Semicolon, "Expected ';' after for condition");
        var increment = ParseStatement();
        if (hasParentheses)
            Consume(TokenType.RightParen, "Expected ')' after for increment");

        return new ForNode
        {
            Initialization = initialization,
            Condition = condition,
            Increment = increment,
            Body = ParseBlock()
        };
    }

    private ExpressionNode ParseExpression() => ParseComparison();

    private ExpressionNode ParseComparison()
    {
        var left = ParseAdditive();
        while (IsComparisonOperator(Current.Type))
        {
            var operatorToken = Current;
            _position++;
            left = new BinaryExpressionNode
            {
                Left = left,
                Operator = operatorToken.Value,
                Right = ParseAdditive()
            };
        }
        return left;
    }

    private ExpressionNode ParseAdditive()
    {
        var left = ParseMultiplicative();
        while (Current.Type is TokenType.Plus or TokenType.Minus)
        {
            var operatorToken = Current;
            _position++;
            left = new BinaryExpressionNode
            {
                Left = left,
                Operator = operatorToken.Value,
                Right = ParseMultiplicative()
            };
        }
        return left;
    }

    private ExpressionNode ParseMultiplicative()
    {
        var left = ParsePrimary();
        while (Current.Type is TokenType.Multiply or TokenType.Divide)
        {
            var operatorToken = Current;
            _position++;
            left = new BinaryExpressionNode
            {
                Left = left,
                Operator = operatorToken.Value,
                Right = ParsePrimary()
            };
        }
        return left;
    }

    private ExpressionNode ParsePrimary()
    {
        if (Current.Type == TokenType.NumberLiteral)
        {
            var token = Consume(TokenType.NumberLiteral, "Expected a number");
            object value = token.Value.Contains('.')
                ? double.Parse(token.Value, CultureInfo.InvariantCulture)
                : int.Parse(token.Value, CultureInfo.InvariantCulture);
            return new LiteralNode { Value = value };
        }

        if (Current.Type == TokenType.StringLiteral)
            return new LiteralNode { Value = Consume(TokenType.StringLiteral, "Expected a string").Value };

        if (Current.Type == TokenType.BooleanLiteral)
            return new LiteralNode
            {
                Value = bool.Parse(Consume(TokenType.BooleanLiteral, "Expected a boolean").Value)
            };

        if (Match(TokenType.LeftParen))
        {
            var expression = ParseExpression();
            Consume(TokenType.RightParen, "Expected a closing ')'");
            return expression;
        }

        if (Match(TokenType.LeftBracket))
        {
            var elements = new List<ExpressionNode>();
            if (!Match(TokenType.RightBracket))
            {
                elements.Add(ParseExpression());
                while (Match(TokenType.Comma))
                    elements.Add(ParseExpression());
                Consume(TokenType.RightBracket, "Expected ']' after list elements");
            }
            return new ListNode { Elements = elements };
        }

        if (Current.Type == TokenType.Identifier)
            return new IdentifierNode
            {
                Name = Consume(TokenType.Identifier, "Expected an identifier").Value
            };

        throw SyntaxError($"Unexpected expression '{Current.Value}'");
    }

    private Token Consume(TokenType type, string message)
    {
        if (Current.Type == type)
        {
            var token = Current;
            _position++;
            return token;
        }

        throw SyntaxError($"{message}. Found '{Current.Value}'");
    }

    private bool Match(TokenType type)
    {
        if (Current.Type != type)
            return false;
        _position++;
        return true;
    }

    private Token Peek(int offset)
    {
        var position = _position + offset;
        return position >= 0 && position < _tokens.Count ? _tokens[position] : _tokens[^1];
    }

    private static bool IsTypeToken(TokenType type) =>
        type is TokenType.TypeStrg
            or TokenType.TypeIntr
            or TokenType.TypeFlt
            or TokenType.TypeBool
            or TokenType.TypeList
            or TokenType.TypeDict
            or TokenType.TypeTupl;

    private static bool IsComparisonOperator(TokenType type) =>
        type is TokenType.LessThan
            or TokenType.GreaterThan
            or TokenType.LessEquals
            or TokenType.GreaterEquals
            or TokenType.Equals
            or TokenType.NotEquals;

    private ValyrianException SyntaxError(string message) =>
        new($"Syntax error at line {Current.Line}, column {Current.Column}: {message}");
}
