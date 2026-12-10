using System.Collections.Generic;

namespace Valyrian.Ast;

public class IfNode : StatementNode
{
    public ExpressionNode Condition { get; set; } = null!;
    public List<StatementNode> ThenBody { get; set; } = new();
    public List<IfNode>? ElseIfBranches { get; set; }
    public List<StatementNode>? ElseBody { get; set; }
}