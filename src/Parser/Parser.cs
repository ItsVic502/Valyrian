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

        string returnType = ParseReturnType();

        var nameToken = Consume(TokenType.Identifier, "Expected method name");
        Consume(TokenType.LeftParen, "Expected '(' for method parameters");

        var parameters = new List<ParameterNode>();
        if (Current.Type != TokenType.RightParen)
        {
            do
            {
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
                    paramType = Current.Value;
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
        if (Current.Type == TokenType.If)
        {
            _position++;
            Consume(TokenType.LeftParen, "Expected '(' after if");
            var cond = ParseExpression();
            Consume(TokenType.RightParen, "Expected ')' after if condition");
            var then = ParseBlock();
            var otherwise = new List<StatementNode>();
            if (Match(TokenType.Else) != null)
            {
                if (Current.Type == TokenType.If) otherwise.Add(ParseStatement());
                else otherwise = ParseBlock();
            }
            return new IfStatementNode { Condition = cond, Then = then, Else = otherwise };
        }

        if (Current.Type == TokenType.Try)
        {
            _position++;
            var body = ParseBlock();
            Consume(TokenType.Catch, "Expected 'catch' after try block");
            Consume(TokenType.LeftParen, "Expected '(' after catch");
            var name = Consume(TokenType.Identifier, "Expected error variable name").Value;
            Consume(TokenType.RightParen, "Expected ')' after error variable");
            return new TryNode { Body = body, ErrorName = name, Handler = ParseBlock() };
        }

        if (Current.Type == TokenType.Identifier && Current.Value is "break" or "continue")
        {
            var keyword = Current.Value;
            _position++;
            return new JumpNode { Keyword = keyword };
        }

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
            string elementType = "var";
            if (Peek(1).Type == TokenType.Identifier)
            {
                elementType = Current.Value;
                _position++;
            }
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
            return new ForeachNode { TypeName = elementType, VariableName = varName, Collection = col, Body = body };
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
            }
            if (Current.Type != TokenType.RightBrace && Current.Type != TokenType.Class && Current.Type != TokenType.Def)
            {
                try { expr = ParseExpression(); } catch {}
            }
            return new ReturnNode { Expression = expr };
        }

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

        if (Current.Type == TokenType.Identifier || Current.Type == TokenType.AtIdentifier)
        {
            string targetName = Current.Value;
            _position++;

            if (Current.Type == TokenType.Assign)
            {
                _position++;
                var expr = ParseExpression();
                return new AssignmentNode { TargetName = targetName, Expression = expr };
            }
            else if (Current.Type == TokenType.Dot || Current.Type == TokenType.LeftParen)
            {
                _position--;
                var expr = ParseExpression();
                if (expr is MethodCallNode mc) return mc;
                if (expr is InstantiationNode call)
                    return new MethodCallNode { MethodName = call.ClassName, Arguments = call.Arguments };
            }
        }

        throw new Exception(pidErrorMessage());
    }

    private string pidErrorMessage() => $"Syntax error at line {Current.Line}, col {Current.Column}: Unexpected token '{Current.Value}'";

    private List<StatementNode> ParseBlock()
    {
        Consume(TokenType.LeftBrace, "Expected '{'");
        var body = new List<StatementNode>();
        while (Current.Type != TokenType.RightBrace && Current.Type != TokenType.EOF)
        {
            body.Add(ParseStatement());
        }
        Consume(TokenType.RightBrace, "Expected '}'");
        return body;
    }

    private ExpressionNode ParseExpression()
    {
        return ParseOr();
    }

    private ExpressionNode ParseOr()
    {
        var left = ParseAnd();
        while (Match(TokenType.OrOperator) != null)
            left = new BinaryExpressionNode { Left = left, Operator = "||", Right = ParseAnd() };
        return left;
    }

    private ExpressionNode ParseAnd()
    {
        var left = ParseComparison();
        while (Match(TokenType.AndOperator) != null)
            left = new BinaryExpressionNode { Left = left, Operator = "&&", Right = ParseComparison() };
        return left;
    }

    private ExpressionNode ParseUnary()
    {
        if (Current.Type is TokenType.NotOperator or TokenType.Minus)
        {
            var op = Current.Value;
            _position++;
            return new UnaryNode { Operator = op, Operand = ParseUnary() };
        }
        return ParsePostfix();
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
        var left = ParseUnary();

        while (Current.Type is TokenType.Multiply or TokenType.Divide)
        {
            var op = Current;
            _position++;
            var right = ParseUnary();
            left = new BinaryExpressionNode { Left = left, Operator = op.Value, Right = right };
        }

        return left;
    }

    private ExpressionNode ParsePostfix()
    {
        var expr = ParsePrimary();

        while (true)
        {
            if (Current.Type == TokenType.Dot)
            {
                _position++;
                var memberToken = Consume(TokenType.Identifier, "Expected identifier after '.'");
                
                if (Current.Type == TokenType.LeftParen)
                {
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
                    expr = new BinaryExpressionNode { Left = expr, Operator = ".", Right = new IdentifierNode { Name = memberToken.Value } };
                }
            }
            else if (Current.Type == TokenType.LeftBracket)
            {
                _position++;
                var index = ParseExpression();
                Consume(TokenType.RightBracket, "Expected ']' after index");
                expr = new IndexNode { Target = expr, Index = index };
            }
            else if (Current.Type == TokenType.LeftParen && expr is IdentifierNode idNode)
            {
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