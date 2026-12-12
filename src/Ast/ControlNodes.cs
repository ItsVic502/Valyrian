using System.Collections.Generic;

namespace Valyrian.Ast;

public class IfStatementNode : StatementNode
{
    public ExpressionNode Condition { get; set; } = null!;
    public List<StatementNode> Then { get; set; } = new();
    public List<StatementNode> Else { get; set; } = new();
}

public class TryNode : StatementNode
{
    public List<StatementNode> Body { get; set; } = new();
    public string ErrorName { get; set; } = "";
    public List<StatementNode> Handler { get; set; } = new();
}

public class UnaryNode : ExpressionNode
{
    public string Operator { get; set; } = "";
    public ExpressionNode Operand { get; set; } = null!;
}

public class JumpNode : StatementNode
{
    public string Keyword { get; set; } = "";
}

public class IndexNode : ExpressionNode
{
    public ExpressionNode Target { get; set; } = null!;
    public ExpressionNode Index { get; set; } = null!;
}
