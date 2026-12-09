using System.Collections.Generic;

namespace Valyrian.Ast;

public class ProgramNode
{
    public MainNode MainFunction { get; init; } = null!;
}

public class MainNode
{
    public List<StatementNode> Body { get; init; } = new();
}

public abstract class StatementNode { }

public class VarDeclNode : StatementNode
{
    public required string TypeName { get; init; }
    public required string VariableName { get; init; }
    public required ExpressionNode Expression { get; init; }
}

public class AssignmentNode : StatementNode
{
    public required string VariableName { get; init; }
    public required ExpressionNode Expression { get; init; }
}

public abstract class ExpressionNode { }

public class LiteralNode : ExpressionNode
{
    public required object Value { get; init; }
}

public class IdentifierNode : ExpressionNode
{
    public required string Name { get; init; }
}

public class ListNode : ExpressionNode
{
    public List<ExpressionNode> Elements { get; init; } = new();
}

public class TupleNode : ExpressionNode
{
    public List<ExpressionNode> Elements { get; init; } = new();
}

public class BinaryExpressionNode : ExpressionNode
{
    public required ExpressionNode Left { get; init; }
    public required string Operator { get; init; }
    public required ExpressionNode Right { get; init; }
}

public class PrintNode : StatementNode
{
    public required ExpressionNode Expression { get; init; }
}

public class AlongaNode : StatementNode
{
    public required ExpressionNode Condition { get; init; }
    public List<StatementNode> Body { get; init; } = new();
}

public class ForNode : StatementNode
{
    public required StatementNode Initialization { get; init; }
    public required ExpressionNode Condition { get; init; }
    public required StatementNode Increment { get; init; }
    public List<StatementNode> Body { get; init; } = new();
}

public class ForeachNode : StatementNode
{
    public required string VariableName { get; init; }
    public required ExpressionNode Collection { get; init; }
    public List<StatementNode> Body { get; init; } = new();
}

public class IfNode : StatementNode
{
    public required ExpressionNode Condition { get; init; }
    public List<StatementNode> ThenBody { get; init; } = new();
    public List<IfNode>? ElseIfBranches { get; init; }
    public List<StatementNode>? ElseBody { get; init; }
}

public class TryCatchNode : StatementNode
{
    public List<StatementNode> TryBody { get; init; } = new();
    public required string ExceptionVariableName { get; init; }
    public List<StatementNode> CatchBody { get; init; } = new();
}

public class GotoNode : StatementNode
{
    public required int LineNumber { get; init; }
}