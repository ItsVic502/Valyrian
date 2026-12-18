using System.Text;
using System.Text.RegularExpressions;
using Valyrian.Ast;
using Valyrian.Diagnostics;
using Valyrian.Lexing;

namespace Valyrian.Parsing;

public sealed class Parser
{
    private static readonly HashSet<string> LoadKinds = new() { "n", "f", "py", "dll", "cs" };

    private readonly List<Token> _tokens;
    private int _pos;

    public Parser(List<Token> tokens) => _tokens = tokens;

    public static ProgramCompilationUnit ParseSource(string source) =>
        new Parser(new Lexer(source).Tokenize()).ParseProgram();

    // ───────────── Token helpers ─────────────

    private Token Current => _tokens[_pos];
    private Token PeekAt(int offset) => _tokens[Math.Min(_pos + offset, _tokens.Count - 1)];
    private bool Check(TokenType t) => Current.Type == t;
    private bool IsAtEnd => Current.Type == TokenType.EndOfFile;

    private Token Advance()
    {
        var t = Current;
        if (!IsAtEnd) _pos++;
        return t;
    }

    private bool Match(TokenType t)
    {
        if (!Check(t)) return false;
        Advance();
        return true;
    }

    private Token Expect(TokenType t, string message)
    {
        if (Check(t)) return Advance();
        throw Error(message, Current);
    }

    private static ValyrianException Error(string message, Token at)
    {
        string found = at.Type switch
        {
            TokenType.EndOfFile => "end of file",
            TokenType.NewLine => "end of line",
            _ => $"'{at.Value}'"
        };
        return new ValyrianException($"{message} (found {found})", at.Line, at.Column);
    }

    private void SkipNewlines() { while (Check(TokenType.NewLine)) Advance(); }

    /// <summary>Consumes newlines then a token of type <paramref name="t"/>, or restores the position.</summary>
    private bool MatchAfterNewlines(TokenType t)
    {
        int save = _pos;
        SkipNewlines();
        if (Match(t)) return true;
        _pos = save;
        return false;
    }

    private void EndStatement()
    {
        if (Check(TokenType.NewLine)) { SkipNewlines(); return; }
        if (Check(TokenType.RightBrace) || IsAtEnd) return;
        throw Error("Unexpected token, expected end of statement", Current);
    }

    private static T At<T>(T node, Token t) where T : AstNode
    {
        node.Line = t.Line;
        node.Column = t.Column;
        return node;
    }

    private static bool IsWord(Token t) =>
        t.Value.Length > 0 && (char.IsLetter(t.Value[0]) || t.Value[0] == '_') && t.Type != TokenType.String;

    // ───────────── Program ─────────────

    public ProgramCompilationUnit ParseProgram()
    {
        var unit = new ProgramCompilationUnit();
        SkipNewlines();

        if (Match(TokenType.Namespace))
        {
            Match(TokenType.Colon);
            var sb = new StringBuilder();
            while (!Check(TokenType.NewLine) && !IsAtEnd) sb.Append(Advance().Value);
            unit.Namespace = sb.ToString().Trim();
        }

        while (true)
        {
            SkipNewlines();
            if (IsAtEnd) break;

            var stmt = ParseStatement();
            if (stmt is LoadsNode loads) unit.Imports.Add(loads);
            unit.Statements.Add(stmt);
        }
        return unit;
    }

    // ───────────── Statements ─────────────

    private AstNode ParseStatement()
    {
        var decorators = ParseDecorators();
        var start = Current;

        switch (start.Type)
        {
            case TokenType.Print: return ParsePrint();
            case TokenType.Alonga: return ParseAlonga();
            case TokenType.If: return ParseIf();
            case TokenType.For: return ParseForEach();
            case TokenType.Def:
            case TokenType.Async: return ParseFunction(decorators);
            case TokenType.Class: return ParseClass(decorators);
            case TokenType.Try: return ParseTry();
            case TokenType.Goto: return ParseGoto();
            case TokenType.Return: return ParseReturn();
            case TokenType.Loads: return ParseLoads();
            case TokenType.Break: Advance(); EndStatement(); return At(new BreakNode(), start);
            case TokenType.Continue: Advance(); EndStatement(); return At(new ContinueNode(), start);
        }

        if (decorators.Count > 0)
            throw Error("Decorators can only be applied to a function or a class", start);

        if (IsDeclarationAhead())
            return ParseDeclaration();

        var expr = ParseExpression();

        if (Check(TokenType.Assign))
        {
            if (expr is not (VariableNode or FieldNode or MemberNode or IndexNode))
                throw Error("Invalid assignment target", Current);
            Advance();
            SkipNewlines();
            var value = ParseExpression();
            EndStatement();
            return At(new AssignNode { Target = expr, Value = value }, start);
        }

        EndStatement();
        return expr;
    }

    private bool IsDeclarationAhead()
    {
        var t = Current;
        bool typed = (t.Type == TokenType.TypeKeyword && t.Value != "void")
                     || t.Type is TokenType.Var or TokenType.Dyn
                     || t.Type == TokenType.Identifier;
        if (!typed || PeekAt(1).Type != TokenType.Identifier) return false;

        var after = PeekAt(2).Type;
        return after is TokenType.Assign
            || (t.Type != TokenType.Identifier
                && after is TokenType.NewLine or TokenType.RightBrace or TokenType.EndOfFile);
    }

    private AstNode ParseDeclaration()
    {
        var typeTok = Advance();
        var nameTok = Advance();
        AstNode? init = null;

        if (Match(TokenType.Assign))
        {
            SkipNewlines();
            init = ParseExpression();
        }
        else if (typeTok.Type is TokenType.Var)
        {
            throw Error($"'var {nameTok.Value}' needs an initial value", nameTok);
        }

        EndStatement();
        return At(new DeclarationNode { TypeName = typeTok.Value, Name = nameTok.Value, Initializer = init }, typeTok);
    }

    private List<DecoratorNode> ParseDecorators()
    {
        var list = new List<DecoratorNode>();
        while (Check(TokenType.Dollar))
        {
            Advance();
            var name = Expect(TokenType.Identifier, "Decorator name expected after '$'");
            var deco = new DecoratorNode { Name = name.Value };

            if (Match(TokenType.LeftParen))
            {
                while (!Check(TokenType.RightParen) && !IsAtEnd)
                {
                    var param = Expect(TokenType.Identifier, "Decorator parameter name expected");
                    Expect(TokenType.Assign, "'=' expected after the decorator parameter name");
                    deco.Arguments.Add(new DecoratorArgumentNode { ParamName = param.Value, Value = ParseExpression() });
                    if (!Match(TokenType.Comma)) break;
                }
                Expect(TokenType.RightParen, "Expected ')' in decorator");
            }

            Expect(TokenType.Dollar, "Expected '$' to close the decorator");
            list.Add(deco);
            SkipNewlines();
        }
        return list;
    }

    private AstNode ParseLoads()
    {
        var start = Advance(); // loads
        var parts = new List<Token>();
        while (!Check(TokenType.NewLine) && !IsAtEnd) parts.Add(Advance());
        EndStatement();

        if (parts.Count == 0)
            throw Error("Expected a target after 'loads'", start);

        string text;
        if (parts.Count == 1 && parts[0].Type == TokenType.String)
        {
            text = parts[0].Value;
        }
        else
        {
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                if (i > 0 && parts[i].SpaceBefore) sb.Append(' ');
                sb.Append(parts[i].Type == TokenType.String ? parts[i].Value : parts[i].Value);
            }
            text = sb.ToString().Trim();
        }

        var m = Regex.Match(text, @"^(?<kind>[A-Za-z]+):(?<rest>.+)$");
        if (!m.Success || !LoadKinds.Contains(m.Groups["kind"].Value))
            throw new ValyrianException(
                $"Invalid loads target '{text}'. Use n:<package>, f:<file.vy>, py:<python module>, dll:<file.dll> or cs:<Type.Name>.",
                start.Line, start.Column);

        string target = m.Groups["rest"].Value.Trim();
        string? alias = null;
        var am = Regex.Match(target, @"^(?<t>.+?)\s+as\s+(?<a>[A-Za-z_]\w*)$");
        if (am.Success)
        {
            target = am.Groups["t"].Value.Trim();
            alias = am.Groups["a"].Value;
        }

        return At(new LoadsNode { LoadType = m.Groups["kind"].Value, TargetPath = target, Alias = alias }, start);
    }

    private AstNode ParsePrint()
    {
        var start = Advance(); // print
        Expect(TokenType.LeftParen, "Expected '(' after print");
        var args = new List<AstNode>();
        while (!Check(TokenType.RightParen) && !IsAtEnd)
        {
            args.Add(ParseExpression());
            if (!Match(TokenType.Comma)) break;
        }
        Expect(TokenType.RightParen, "Expected ')' after print arguments");
        EndStatement();
        return At(new PrintNode { Arguments = args }, start);
    }

    private AstNode ParseAlonga()
    {
        var start = Advance();
        Expect(TokenType.LeftParen, "Expected '(' after alonga");
        var cond = ParseExpression();
        Expect(TokenType.RightParen, "Expected ')' after the condition");
        return At(new AlongaNode { Condition = cond, Body = ParseBlock() }, start);
    }

    private AstNode ParseIf()
    {
        var start = Advance();
        Expect(TokenType.LeftParen, "Expected '(' after if");
        var cond = ParseExpression();
        Expect(TokenType.RightParen, "Expected ')' after the condition");
        var then = ParseBlock();

        List<AstNode>? otherwise = null;
        if (MatchAfterNewlines(TokenType.Else))
        {
            if (Check(TokenType.If)) otherwise = new List<AstNode> { ParseIf() };
            else otherwise = ParseBlock();
        }
        return At(new IfNode { Condition = cond, ThenBranch = then, ElseBranch = otherwise }, start);
    }

    private AstNode ParseForEach()
    {
        var start = Advance(); // for
        Match(TokenType.Each);
        var item = Expect(TokenType.Identifier, "Expected a loop variable name");
        Expect(TokenType.In, "Expected 'in' after the loop variable");
        var iterable = ParseExpression();
        return At(new ForEachNode { ItemName = item.Value, Iterable = iterable, Body = ParseBlock() }, start);
    }

    private AstNode ParseTry()
    {
        var start = Advance();
        var tryBlock = ParseBlock();
        List<AstNode>? except = null, fin = null;
        string? exVar = null;

        if (MatchAfterNewlines(TokenType.Except))
        {
            if (Match(TokenType.LeftParen))
            {
                exVar = Expect(TokenType.Identifier, "Expected the exception variable name").Value;
                Expect(TokenType.RightParen, "Expected ')' after the exception variable");
            }
            except = ParseBlock();
        }
        if (MatchAfterNewlines(TokenType.Finally)) fin = ParseBlock();

        if (except == null && fin == null)
            throw Error("A 'try' block needs an 'except' or a 'finally' block", Current);

        return At(new TryNode { TryBlock = tryBlock, ExceptBlock = except, ExceptionVariable = exVar, FinallyBlock = fin }, start);
    }

    private AstNode ParseGoto()
    {
        var start = Advance();
        var num = Expect(TokenType.Number, "A line number is expected after goto");
        if (!int.TryParse(num.Value, out int line))
            throw Error("goto needs an integer line number", num);
        EndStatement();
        return At(new GotoNode { TargetLine = line }, start);
    }

    private AstNode ParseReturn()
    {
        var start = Advance();
        AstNode? value = null;
        if (!Check(TokenType.NewLine) && !Check(TokenType.RightBrace) && !IsAtEnd)
            value = ParseExpression();
        EndStatement();
        return At(new ReturnNode { Value = value }, start);
    }

    private AstNode ParseClass(List<DecoratorNode> decorators)
    {
        var start = Advance(); // class
        var name = Expect(TokenType.Identifier, "Class name expected");
        string? baseClass = null;
        if (Match(TokenType.Colon))
            baseClass = Expect(TokenType.Identifier, "Base class name expected").Value;

        var members = ParseBlock();

        if (name.Value == "Program")
        {
            foreach (var m in members)
            {
                if (m is not FunctionDeclNode f)
                    throw new ValyrianException("The 'Program' class can only contain the Main() function", m.Line, m.Column);
                if (f.Name != "Main")
                    throw new ValyrianException($"The 'Program' class can only contain Main(); found '{f.Name}'", f.Line, f.Column);
            }
        }

        return At(new ClassDeclNode { Name = name.Value, BaseClass = baseClass, Members = members, Decorators = decorators }, start);
    }

    private AstNode ParseFunction(List<DecoratorNode> decorators)
    {
        var start = Current;
        bool isAsync = Match(TokenType.Async);
        Expect(TokenType.Def, "Expected 'def'");
        if (Match(TokenType.Async)) isAsync = true;

        string returnType = "void";
        if (Check(TokenType.TypeKeyword) || Check(TokenType.Var) || Check(TokenType.Dyn))
        {
            returnType = Advance().Value;
        }
        else if (Check(TokenType.LeftParen))
        {
            Advance();
            var sb = new StringBuilder();
            while (!Check(TokenType.RightParen) && !IsAtEnd) sb.Append(Advance().Value);
            Expect(TokenType.RightParen, "Expected ')' after the return type");
            returnType = sb.ToString();
        }
        else if (Check(TokenType.Identifier) && PeekAt(1).Type is TokenType.Identifier or TokenType.At)
        {
            returnType = Advance().Value;
        }

        string? classContext = null;
        if (Match(TokenType.At))
        {
            classContext = Expect(TokenType.Identifier, "Class name expected after '@'").Value;
            Expect(TokenType.Dot, "Expected '.' after the class name");
        }

        var name = Expect(TokenType.Identifier, "Function name expected");
        Expect(TokenType.LeftParen, $"Expected '(' after function name '{name.Value}'");

        var parameters = new List<ParameterNode>();
        while (!Check(TokenType.RightParen) && !IsAtEnd)
        {
            string type = "dyn";
            if (Check(TokenType.TypeKeyword) || Check(TokenType.Var) || Check(TokenType.Dyn)
                || (Check(TokenType.Identifier) && PeekAt(1).Type == TokenType.Identifier))
                type = Advance().Value;

            var pname = Expect(TokenType.Identifier, "Parameter name expected");
            parameters.Add(new ParameterNode { Type = type, Name = pname.Value });
            if (!Match(TokenType.Comma)) break;
        }
        Expect(TokenType.RightParen, "Expected ')' after the parameters");

        return At(new FunctionDeclNode
        {
            ReturnType = returnType,
            Name = name.Value,
            Parameters = parameters,
            Body = ParseBlock(),
            ClassContext = classContext,
            Decorators = decorators,
            IsAsync = isAsync
        }, start);
    }

    private List<AstNode> ParseBlock()
    {
        SkipNewlines();
        Expect(TokenType.LeftBrace, "Expected '{'");
        var statements = new List<AstNode>();
        while (true)
        {
            SkipNewlines();
            if (Check(TokenType.RightBrace)) break;
            if (IsAtEnd) throw Error("Expected '}' to close the block", Current);
            statements.Add(ParseStatement());
        }
        Expect(TokenType.RightBrace, "Expected '}'");
        return statements;
    }

    // ───────────── Expressions ─────────────

    public AstNode ParseExpression() => ParseOr();

    private AstNode ParseOr()
    {
        var node = ParseAnd();
        while (Check(TokenType.OrInclusive) || Check(TokenType.OrExclusive) || Check(TokenType.PipePipe))
        {
            var op = Advance();
            SkipNewlines(); // an operator at the end of a line continues the expression
            node = At(new BinaryNode { Left = node, Operator = op.Type, Right = ParseAnd() }, op);
        }
        return node;
    }

    private AstNode ParseAnd()
    {
        var node = ParseComparison();
        while (Check(TokenType.And))
        {
            var op = Advance();
            SkipNewlines(); // an operator at the end of a line continues the expression
            node = At(new BinaryNode { Left = node, Operator = op.Type, Right = ParseComparison() }, op);
        }
        return node;
    }

    private AstNode ParseComparison()
    {
        var node = ParseAdditive();
        while (Current.Type is TokenType.Equal or TokenType.NotEqual or TokenType.GreaterThan or TokenType.LessThan
               or TokenType.GreaterThanOrEqual or TokenType.LessThanOrEqual)
        {
            var op = Advance();
            SkipNewlines(); // an operator at the end of a line continues the expression
            node = At(new BinaryNode { Left = node, Operator = op.Type, Right = ParseAdditive() }, op);
        }
        return node;
    }

    private AstNode ParseAdditive()
    {
        var node = ParseMultiplicative();
        while (Check(TokenType.Plus) || Check(TokenType.Minus))
        {
            var op = Advance();
            SkipNewlines(); // an operator at the end of a line continues the expression
            node = At(new BinaryNode { Left = node, Operator = op.Type, Right = ParseMultiplicative() }, op);
        }
        return node;
    }

    private AstNode ParseMultiplicative()
    {
        var node = ParseUnary();
        while (Current.Type is TokenType.Multiply or TokenType.Divide or TokenType.IntDivide or TokenType.Modulo)
        {
            var op = Advance();
            SkipNewlines(); // an operator at the end of a line continues the expression
            node = At(new BinaryNode { Left = node, Operator = op.Type, Right = ParseUnary() }, op);
        }
        return node;
    }

    private AstNode ParseUnary()
    {
        if (Check(TokenType.Not) || Check(TokenType.Minus))
        {
            var op = Advance();
            return At(new UnaryNode { Operator = op.Type, Operand = ParseUnary() }, op);
        }
        return ParsePower();
    }

    private AstNode ParsePower()
    {
        var node = ParsePostfix();
        if (Check(TokenType.Power))
        {
            var op = Advance();
            SkipNewlines();
            // right-associative: 2 ** 3 ** 2 == 2 ** 9
            node = At(new BinaryNode { Left = node, Operator = op.Type, Right = ParseUnary() }, op);
        }
        return node;
    }

    private AstNode ParsePostfix()
    {
        var node = ParseAtom();
        while (true)
        {
            var t = Current;
            if (t.Type == TokenType.Dot)
            {
                Advance();
                if (!IsWord(Current)) throw Error("A member name is expected after '.'", Current);
                var name = Advance();
                if (Match(TokenType.LeftParen))
                    node = At(new MethodCallNode { Target = node, MethodName = name.Value, Arguments = ParseArguments() }, name);
                else
                    node = At(new MemberNode { Target = node, Name = name.Value }, name);
            }
            else if (t.Type == TokenType.LeftParen)
            {
                Advance();
                node = At(new CallNode { Callee = node, Arguments = ParseArguments() }, t);
            }
            else if (t.Type == TokenType.LeftBracket)
            {
                Advance();
                var index = ParseExpression();
                Expect(TokenType.RightBracket, "Expected ']' after the index");
                node = At(new IndexNode { Target = node, Index = index }, t);
            }
            else break;
        }
        return node;
    }

    /// <summary>Parses call arguments; the opening '(' is already consumed.</summary>
    private List<ArgumentNode> ParseArguments()
    {
        var args = new List<ArgumentNode>();
        while (!Check(TokenType.RightParen) && !IsAtEnd)
        {
            if (Check(TokenType.Identifier) && PeekAt(1).Type == TokenType.Assign)
            {
                string name = Advance().Value;
                Advance(); // =
                args.Add(new ArgumentNode { Name = name, Value = ParseExpression() });
            }
            else
            {
                args.Add(new ArgumentNode { Value = ParseExpression() });
            }
            if (!Match(TokenType.Comma)) break;
        }
        Expect(TokenType.RightParen, "Expected ')' after the arguments");
        return args;
    }

    private AstNode ParseAtom()
    {
        var t = Current;

        switch (t.Type)
        {
            case TokenType.Await:
                Advance();
                return At(new AwaitNode { Expression = ParsePostfix() }, t);

            case TokenType.Number:
                Advance();
                return At(new LiteralNode { Value = Lexer.ParseNumber(t.Value) }, t);

            case TokenType.String:
                Advance();
                return At(new LiteralNode { Value = t.Value }, t);

            case TokenType.Boolean:
                Advance();
                return At(new LiteralNode { Value = t.Value == "true" }, t);

            case TokenType.Null:
                Advance();
                return At(new LiteralNode { Value = null }, t);

            case TokenType.At:
            {
                Advance();
                var first = Expect(TokenType.Identifier, "A field name is expected after '@'");
                if (Check(TokenType.Dot) && PeekAt(1).Type == TokenType.Identifier && PeekAt(2).Type != TokenType.LeftParen)
                {
                    Advance();
                    var second = Advance();
                    return At(new FieldNode { Scope = first.Value, Name = second.Value }, t);
                }
                return At(new FieldNode { Name = first.Value }, t);
            }

            case TokenType.Identifier:
                if (PeekAt(1).Type == TokenType.Arrow)
                {
                    Advance(); Advance();
                    return At(new LambdaNode { Parameters = new List<string> { t.Value }, Body = ParseExpression() }, t);
                }
                Advance();
                return At(new VariableNode { Name = t.Value }, t);

            case TokenType.TypeKeyword when PeekAt(1).Type == TokenType.LeftParen && t.Value != "void":
                // conversion call: int("42"), str(3.5), list(x)
                Advance();
                return At(new VariableNode { Name = t.Value }, t);

            case TokenType.LeftBracket:
            {
                Advance();
                var items = new List<AstNode>();
                while (!Check(TokenType.RightBracket) && !IsAtEnd)
                {
                    items.Add(ParseExpression());
                    if (!Match(TokenType.Comma)) break;
                }
                Expect(TokenType.RightBracket, "Missing ']' to close the list");
                return At(new ListNode { Elements = items }, t);
            }

            case TokenType.LeftBrace:
                return ParseDictLiteral();

            case TokenType.LeftParen:
                return ParseParenthesized();
        }

        throw Error("Unexpected token in expression", t);
    }

    private AstNode ParseDictLiteral()
    {
        var start = Advance(); // {
        var entries = new List<(AstNode, AstNode)>();
        SkipNewlines();
        while (!Check(TokenType.RightBrace) && !IsAtEnd)
        {
            AstNode key;
            if (Check(TokenType.Identifier) && PeekAt(1).Type == TokenType.Colon)
            {
                var k = Advance();
                key = At(new LiteralNode { Value = k.Value }, k);
            }
            else key = ParseExpression();

            Expect(TokenType.Colon, "Expected ':' after the dictionary key");
            SkipNewlines();
            entries.Add((key, ParseExpression()));
            SkipNewlines();
            if (!Match(TokenType.Comma)) break;
            SkipNewlines();
        }
        SkipNewlines();
        Expect(TokenType.RightBrace, "Missing '}' to close the dictionary");
        return At(new DictNode { Entries = entries }, start);
    }

    private AstNode ParseParenthesized()
    {
        var start = Advance(); // (

        // Lambda with a parameter list: (a, b) => ...
        if (IsLambdaParameterList())
        {
            var ps = new List<string>();
            while (!Check(TokenType.RightParen))
            {
                ps.Add(Expect(TokenType.Identifier, "Expected a parameter name").Value);
                if (!Match(TokenType.Comma)) break;
            }
            Expect(TokenType.RightParen, "Expected ')'");
            Expect(TokenType.Arrow, "Expected '=>'");
            return At(new LambdaNode { Parameters = ps, Body = ParseExpression() }, start);
        }

        // Lambda without parameters: () => ...
        if (Check(TokenType.RightParen) && PeekAt(1).Type == TokenType.Arrow)
        {
            Advance(); Advance();
            return At(new LambdaNode { Parameters = new List<string>(), Body = ParseExpression() }, start);
        }

        if (Match(TokenType.RightParen))
            return At(new TupleNode { Elements = new List<AstNode>() }, start);

        var first = ParseExpression();
        if (Check(TokenType.Comma))
        {
            var items = new List<AstNode> { first };
            while (Match(TokenType.Comma))
            {
                if (Check(TokenType.RightParen)) break;
                items.Add(ParseExpression());
            }
            Expect(TokenType.RightParen, "Missing ')' to close the tuple");
            return At(new TupleNode { Elements = items }, start);
        }

        Expect(TokenType.RightParen, "Missing ')'");
        return first;
    }

    /// <summary>Called after '(' was consumed: is this "a, b) =>" ?</summary>
    private bool IsLambdaParameterList()
    {
        int i = _pos;
        while (i < _tokens.Count)
        {
            var t = _tokens[i];
            if (t.Type == TokenType.Identifier || t.Type == TokenType.Comma) { i++; continue; }
            if (t.Type == TokenType.RightParen)
                return i + 1 < _tokens.Count && _tokens[i + 1].Type == TokenType.Arrow && i > _pos;
            return false;
        }
        return false;
    }
}
