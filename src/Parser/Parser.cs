using System;
using System.Collections.Generic;
using Valyrian.Ast;
using Valyrian.Lexer;

namespace Valyrian.Parser;

public class Parser
{
    private readonly List<Token> _tokens;
    private int _position = 0;

    private Token Current => _position < _tokens.Count ? _tokens[_position] : _tokens[^1];

    public Parser(List<Token> tokens)
    {
        _tokens = tokens;
    }

    private Token Consume(TokenType type, string errorMessage)
    {
        if (Current.Type == type)
        {
            var token = Current;
            _position++;
            return token;
        }
        throw new Exception($"Syntax error at line {Current.Line}, col {Current.Column}: {errorMessage} (Found '{Current.Value}' of type {Current.Type})");
    }

    private Token? Match(TokenType type)
    {
        if (Current.Type == type)
        {
            var token = Current;
            _position++;
            return token;
        }
        return null;
    }

    private Token Peek(int offset)
    {
        int pos = _position + offset;
        return pos < _tokens.Count ? _tokens[pos] : _tokens[^1];
    }

    public ProgramNode Parse()
    {
        var program = new ProgramNode();

        while (Current.Type != TokenType.EOF)
        {
            if (Current.Type == TokenType.Class)
            {
                program.Classes.Add(ParseClass());
            }
            else
            {
                throw new Exception($"Syntax error at line {Current.Line}: Expected class definition.");
            }
        }

        return program;
    }

    private ClassNode ParseClass()
    {
        Consume(TokenType.Class, "Expected 'class' keyword");
        var nameToken = Consume(TokenType.Identifier, "Expected class name");
        Consume(TokenType.LeftBrace, "Expected '{' to open class body");

        var classNode = new ClassNode { Name = nameToken.Value };

        while (Current.Type != TokenType.RightBrace && Current.Type != TokenType.EOF)
        {
            if (Current.Type == TokenType.Def || Current.Type == TokenType.Override)
            {
                classNode.Methods.Add(ParseMethod());
            }
            else
            {
                throw new Exception($"Syntax error at line {Current.Line}: Expected method definition inside class '{classNode.Name}'.");
            }
        }

        Consume(TokenType.RightBrace, "Expected '}' to close class body");
        return classNode;
    }

    private MethodNode ParseMethod()
    {
        bool isOverride = Match(TokenType.Override) != null;
        if (!isOverride)
        {
            Consume(TokenType.Def, "Expected 'def' keyword");
        }
        else
        {
            Consume(TokenType.Def, "Expected 'def' after override keyword");
        }

        // Parse a return type (e.g. void, str, or a union such as str || void).
        string returnType = ParseReturnType();

        var nameToken = Consume(TokenType.Identifier, "Expected method name");
        Consume(TokenType.LeftParen, "Expected '(' for method parameters");

        var parameters = new List<ParameterNode>();
        if (Current.Type != TokenType.RightParen)
        {
            do
            {
                // Supports '@this' or a type-name pair (e.g. int age).
                string paramType = "";
                string paramName = "";

                if (Current.Type == TokenType.AtIdentifier)
                {
                    paramType = "@this";
                    paramName = Current.Value;
                    _position++;
                }
                else
                {
                    paramType = Current.Value; // A type or identifier.
                    _position++;
                    paramName = Consume(TokenType.Identifier, "Expected parameter name").Value;
                }

                parameters.Add(new ParameterNode { TypeName = paramType, Name = paramName });

                if (Match(TokenType.Comma) == null) break;
            } 
            while (Current.Type != TokenType.RightParen);
        }

        Consume(TokenType.RightParen, "Expected ')' after method parameters");
        Consume(TokenType.LeftBrace, "Expected '{' to open method body");

        var body = new List<StatementNode>();
        while (Current.Type != TokenType.RightBrace && Current.Type != TokenType.EOF)
        {
            body.Add(ParseStatement());
        }

        Consume(TokenType.RightBrace, "Expected '}' to close method body");

        return new MethodNode
        {
            ReturnType = returnType,
            Name = nameToken.Value,
            IsOverride = isOverride,
            Parameters = parameters,
            Body = body
        };
    }

    private string ParseReturnType()
    {
        // Handle simple or union types (e.g. str || void).
        string typeStr = "";
        
        if (Current.Type == TokenType.TypeVoid || IsTypeToken(Current.Type) || Current.Type == TokenType.Identifier)
        {
            typeStr += Current.Value;
            _position++;
        }

        if (Current.Type == TokenType.OrOperator)
        {
            _position++;
            typeStr += " || " + ParseReturnType();
        }

        return string.IsNullOrEmpty(typeStr) ? "void" : typeStr;
    }

    private bool IsTypeToken(TokenType type)
    {
        return type is TokenType.TypeStrg 
            or TokenType.TypeIntr 
            or TokenType.TypeFlt 
            or TokenType.TypeBool 
            or TokenType.TypeList 
            or TokenType.TypeDict 
            or TokenType.TypeTupl
            or TokenType.TypeVoid;
    }

    private StatementNode ParseStatement()
    {
        if (Current.Type == TokenType.Alonga)
        {
            _position++;
            Consume(TokenType.LeftParen, "Expected '(' after alonga");
            var cond = ParseExpression();
            Consume(TokenType.RightParen, "Expected ')' after alonga condition");
            Consume(TokenType.LeftBrace, "Expected '{' to open alonga body");
            
            var body = new List<StatementNode>();
            while (Current.Type != TokenType.RightBrace && Current.Type != TokenType.EOF)
            {
                body.Add(ParseStatement());
            }
            Consume(TokenType.RightBrace, "Expected '}' to close alonga body");
            return new AlongaNode { Condition = cond, Body = body };
        }

        if (Current.Type == TokenType.Foreach)
        {
            _position++;
            var varName = Consume(TokenType.Identifier, "Expected variable name in foreach").Value;
            Consume(TokenType.In, "Expected 'in' keyword in foreach");
            var col = ParseExpression();
            Consume(TokenType.LeftBrace, "Expected '{' to open foreach body");

            var body = new List<StatementNode>();
            while (Current.Type != TokenType.RightBrace && Current.Type != TokenType.EOF)
            {
                body.Add(ParseStatement());
            }
            Consume(TokenType.RightBrace, "Expected '}' to close foreach body");
            return new ForeachNode { VariableName = varName, Collection = col, Body = body };
        }

        if (Current.Type == TokenType.Goto)
        {
            _position++;
            var lineToken = Consume(TokenType.NumberLiteral, "Expected line number after goto");
            return new GotoNode { LineNumber = int.Parse(lineToken.Value) };
        }

        if (Current.Type == TokenType.Return)
        {
            _position++;
            ExpressionNode? expr = null;
            if (Current.Type != TokenType.RightBrace && Current.Type != TokenType.Identifier && Current.Type != TokenType.NumberLiteral && Current.Type != TokenType.StringLiteral)
            {
                // The return value may be empty or an expression.
            }
            // If the next token is not a closing token, parse a return expression.
            if (Current.Type != TokenType.RightBrace && Current.Type != TokenType.Class && Current.Type != TokenType.Def)
            {
                // Check whether parsing can continue without consuming too far.
                // Parse an expression unless the current token closes a block.
                try { expr = ParseExpression(); } catch {}
            }
            return new ReturnNode { Expression = expr };
        }

        // Type declaration (e.g. intr age = 25 or inst Dawg = Dawg(...)).
        if (IsTypeToken(Current.Type) || Current.Type == TokenType.InstKeyword || (Current.Type == TokenType.Identifier && Peek(1).Type == TokenType.Identifier))
        {
            string typeName = Current.Value;
            _position++;
            
            var varName = Consume(TokenType.Identifier, "Expected variable name").Value;
            Consume(TokenType.Assign, "Expected '=' in variable declaration");
            var expr = ParseExpression();

            return new VarDeclNode
            {
                TypeName = typeName,
                VariableName = varName,
                Expression = expr
            };
        }

        // Simple assignment or method call used as a statement (e.g. Dawg.sound() or @age = age).
        if (Current.Type == TokenType.Identifier || Current.Type == TokenType.AtIdentifier)
        {
            string targetName = Current.Value;
            _position++;

            // Handle a field assignment or member access (e.g. @age = ... or Dawg.@age = ...).
            // Handle a basic target = expression assignment or method call.
            if (Current.Type == TokenType.Assign)
            {
                _position++;
                var expr = ParseExpression();
                return new AssignmentNode { TargetName = targetName, Expression = expr };
            }
            else if (Current.Type == TokenType.Dot || Current.Type == TokenType.LeftParen)
            {
                // Backtrack and let ParseExpression handle the call.
                _position--;
                var expr = ParseExpression();
                if (expr is MethodCallNode mc) return mc;
            }
        }

        throw new Exception(pidErrorMessage());
    }

    private string pidErrorMessage() => $"Syntax error at line {Current.Line}, col {Current.Column}: Unexpected token '{Current.Value}'";

    private ExpressionNode ParseExpression()
    {
        return ParseComparison();
    }

    private ExpressionNode ParseComparison()
    {
        var left = ParseAdditive();

        while (Current.Type is TokenType.LessThan or TokenType.GreaterThan or TokenType.LessEquals or TokenType.GreaterEquals or TokenType.Equals or TokenType.NotEquals)
        {
            var op = Current;
            _position++;
            var right = ParseAdditive();
            left = new BinaryExpressionNode { Left = left, Operator = op.Value, Right = right };
        }

        return left;
    }

    private ExpressionNode ParseAdditive()
    {
        var left = ParseMultiplicative();

        while (Current.Type is TokenType.Plus or TokenType.Minus)
        {
            var op = Current;
            _position++;
            var right = ParseMultiplicative();
            left = new BinaryExpressionNode { Left = left, Operator = op.Value, Right = right };
        }

        return left;
    }

    private ExpressionNode ParseMultiplicative()
    {
        var left = ParsePostfix();

        while (Current.Type is TokenType.Multiply or TokenType.Divide)
        {
            var op = Current;
            _position++;
            var right = ParsePostfix();
            left = new BinaryExpressionNode { Left = left, Operator = op.Value, Right = right };
        }

        return left;
    }

    // Handle member access (e.g. Dawg.@age or object.method()) and instantiation (Dawg(17, "dog")).
    private ExpressionNode ParsePostfix()
    {
        var expr = ParsePrimary();

        while (true)
        {
            if (Current.Type == TokenType.Dot)
            {
                _position++; // Consume '.'.
                var memberToken = Consume(TokenType.Identifier, "Expected identifier after '.'");
                
                // Check whether this is a method call (followed by '(').
                if (Current.Type == TokenType.LeftParen)
                {
                    _position++; // Consume '('.
                    var args = new List<ExpressionNode>();
                    if (Current.Type != TokenType.RightParen)
                    {
                        do
                        {
                            args.Add(ParseExpression());
                            if (Match(TokenType.Comma) == null) break;
                        } 
                        while (Current.Type != TokenType.RightParen);
                    }
                    Consume(TokenType.RightParen, "Expected ')' after arguments");

                    expr = new MethodCallNode
                    {
                        Target = expr,
                        MethodName = memberToken.Value,
                        Arguments = args
                    };
                }
                else
                {
                    // This is a field or member access (e.g. Dawg.@age or object.member).
                    // Represent it as a BinaryExpression with "." or as a dedicated node.
                    expr = new BinaryExpressionNode { Left = expr, Operator = ".", Right = new IdentifierNode { Name = memberToken.Value } };
                }
            }
            else if (Current.Type == TokenType.LeftParen && expr is IdentifierNode idNode)
            {
                // Class instantiation or function call (e.g. Dawg(17, "dog")).
                _position++;
                var args = new List<ExpressionNode>();
                if (Current.Type != TokenType.RightParen)
                {
                    do
                    {
                        args.Add(ParseExpression());
                        if (Match(TokenType.Comma) == null) break;
                    } 
                    while (Current.Type != TokenType.RightParen);
                }
                Consume(TokenType.RightParen, "Expected ')' after instantiation arguments");

                expr = idNode.Name == "print"
                    ? new MethodCallNode { MethodName = idNode.Name, Arguments = args }
                    : new InstantiationNode { ClassName = idNode.Name, Arguments = args };
            }
            else
            {
                break;
            }
        }

        return expr;
    }

    private ExpressionNode ParsePrimary()
    {
        if (Current.Type == TokenType.NumberLiteral)
        {
            var token = Current;
            _position++;
            object val = token.Value.Contains('.') 
                ? double.Parse(token.Value, System.AppDomain.CurrentDomain.FriendlyName == "" ? null : System.Globalization.CultureInfo.InvariantCulture) 
                : int.Parse(token.Value);
            return new LiteralNode { Value = val, RawType = token.Value };
        }

        if (Current.Type == TokenType.StringLiteral)
        {
            var token = Current;
            _position++;
            return new LiteralNode { Value = token.Value, RawType = "strg" };
        }

        if (Current.Type == TokenType.BooleanLiteral)
        {
            var token = Current;
            _position++;
            return new LiteralNode { Value = bool.Parse(token.Value), RawType = "bool" };
        }

        if (Current.Type == TokenType.Identifier || Current.Type == TokenType.AtIdentifier)
        {
            var token = Current;
            _position++;
            return new IdentifierNode { Name = token.Value };
        }

        if (Current.Type == TokenType.LeftBracket)
        {
            _position++;
            var elements = new List<ExpressionNode>();
            if (Current.Type != TokenType.RightBracket)
            {
                do
                {
                    elements.Add(ParseExpression());
                    if (Match(TokenType.Comma) == null) break;
                } 
                while (Current.Type != TokenType.RightBracket);
            }
            Consume(TokenType.RightBracket, "Expected ']' to close list");
            return new ListNode { Elements = elements };
        }

        if (Current.Type == TokenType.LeftParen)
        {
            _position++;
            var expr = ParseExpression();
            Consume(TokenType.RightParen, "Expected ')'");
            return expr;
        }

        throw new Exception($"Syntax error at line {Current.Line}: Unexpected expression '{Current.Value}'");
    }
}