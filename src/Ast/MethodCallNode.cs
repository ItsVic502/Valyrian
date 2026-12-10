using System.Collections.Generic;

namespace Valyrian.Ast;

public class MethodCallNode : ExpressionNode, StatementNode
{
    public ExpressionNode? Target { get; set; }
    public string MethodName { get; set; } = string.Empty;
    public List<ExpressionNode> Arguments { get; set; } = new();
}