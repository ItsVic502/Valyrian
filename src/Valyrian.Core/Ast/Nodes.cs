using Valyrian.Lexing;

namespace Valyrian.Ast;

public abstract class AstNode
{
    public int Line { get; set; }
    public int Column { get; set; }
}

// ───────────── Expressions ─────────────

public sealed class LiteralNode : AstNode
{
    /// <summary>null, bool, long, double or string.</summary>
    public object? Value { get; init; }
}

public sealed class VariableNode : AstNode
{
    public required string Name { get; init; }
}

/// <summary>Instance field: <c>@name</c> or <c>@Scope.name</c>.</summary>
public sealed class FieldNode : AstNode
{
    public string? Scope { get; init; }
    public required string Name { get; init; }
}

public sealed class BinaryNode : AstNode
{
    public required AstNode Left { get; init; }
    public required TokenType Operator { get; init; }
    public required AstNode Right { get; init; }
}

public sealed class UnaryNode : AstNode
{
    public required TokenType Operator { get; init; }
    public required AstNode Operand { get; init; }
}

public sealed class ListNode : AstNode
{
    public required List<AstNode> Elements { get; init; }
}

public sealed class TupleNode : AstNode
{
    public required List<AstNode> Elements { get; init; }
}

public sealed class DictNode : AstNode
{
    public required List<(AstNode Key, AstNode Value)> Entries { get; init; }
}

public sealed class LambdaNode : AstNode
{
    public required List<string> Parameters { get; init; }
    public required AstNode Body { get; init; }
}

/// <summary>A call argument, optionally named: <c>f(1, indent = 2)</c>.</summary>
public sealed class ArgumentNode
{
    public string? Name { get; init; }
    public required AstNode Value { get; init; }
}

public sealed class CallNode : AstNode
{
    public required AstNode Callee { get; init; }
    public required List<ArgumentNode> Arguments { get; init; }
}

/// <summary><c>target.name(args)</c></summary>
public sealed class MethodCallNode : AstNode
{
    public required AstNode Target { get; init; }
    public required string MethodName { get; init; }
    public required List<ArgumentNode> Arguments { get; init; }
}

/// <summary><c>target.name</c> (no parentheses)</summary>
public sealed class MemberNode : AstNode
{
    public required AstNode Target { get; init; }
    public required string Name { get; init; }
}

public sealed class IndexNode : AstNode
{
    public required AstNode Target { get; init; }
    public required AstNode Index { get; init; }
}

public sealed class AwaitNode : AstNode
{
    public required AstNode Expression { get; init; }
}

// ───────────── Statements ─────────────

public sealed class PrintNode : AstNode
{
    public required List<AstNode> Arguments { get; init; }
}

/// <summary><c>int x = 1</c>, <c>var y = 2</c>, <c>dyn z = "a"</c>, or <c>int x</c> (default value).</summary>
public sealed class DeclarationNode : AstNode
{
    public required string TypeName { get; init; }
    public required string Name { get; init; }
    public AstNode? Initializer { get; init; }
}

/// <summary><c>x = 1</c>, <c>@field = 1</c>, <c>obj.prop = 1</c>, <c>list[0] = 1</c></summary>
public sealed class AssignNode : AstNode
{
    public required AstNode Target { get; init; }
    public required AstNode Value { get; init; }
}

public sealed class IfNode : AstNode
{
    public required AstNode Condition { get; init; }
    public required List<AstNode> ThenBranch { get; init; }
    public List<AstNode>? ElseBranch { get; init; }
}

public sealed class AlongaNode : AstNode
{
    public required AstNode Condition { get; init; }
    public required List<AstNode> Body { get; init; }
}

public sealed class ForEachNode : AstNode
{
    public required string ItemName { get; init; }
    public required AstNode Iterable { get; init; }
    public required List<AstNode> Body { get; init; }
}

public sealed class ParameterNode
{
    public required string Type { get; init; }
    public required string Name { get; init; }
}

public sealed class DecoratorArgumentNode
{
    public required string ParamName { get; init; }
    public required AstNode Value { get; init; }
}

public sealed class DecoratorNode
{
    public required string Name { get; init; }
    public List<DecoratorArgumentNode> Arguments { get; init; } = new();
}

public sealed class FunctionDeclNode : AstNode
{
    public required string ReturnType { get; init; }
    public required string Name { get; init; }
    public required List<ParameterNode> Parameters { get; init; }
    public required List<AstNode> Body { get; init; }
    public string? ClassContext { get; init; }
    public List<DecoratorNode> Decorators { get; init; } = new();
    public bool IsAsync { get; init; }
}

public sealed class ClassDeclNode : AstNode
{
    public required string Name { get; init; }
    public string? BaseClass { get; init; }
    public required List<AstNode> Members { get; init; }
    public List<DecoratorNode> Decorators { get; init; } = new();
    public bool IsEntryPoint => Name == "Program";
}

public sealed class TryNode : AstNode
{
    public required List<AstNode> TryBlock { get; init; }
    public List<AstNode>? ExceptBlock { get; init; }
    public string? ExceptionVariable { get; init; }
    public List<AstNode>? FinallyBlock { get; init; }
}

public sealed class GotoNode : AstNode
{
    public required int TargetLine { get; init; }
}

public sealed class ReturnNode : AstNode
{
    public AstNode? Value { get; init; }
}

public sealed class BreakNode : AstNode { }
public sealed class ContinueNode : AstNode { }

/// <summary>
/// <c>loads n:IO</c>, <c>loads f:lib/util.vy</c>, <c>loads py:math</c>,
/// <c>loads dll:libs/My.dll as my</c>, <c>loads cs:System.IO.Path as Path</c>.
/// </summary>
public sealed class LoadsNode : AstNode
{
    /// <summary>"n", "f", "py", "dll" or "cs".</summary>
    public required string LoadType { get; init; }
    public required string TargetPath { get; init; }
    public string? Alias { get; init; }
}

public sealed class ProgramCompilationUnit
{
    public string? Namespace { get; set; }
    public List<LoadsNode> Imports { get; } = new();
    public List<AstNode> Statements { get; } = new();
}
