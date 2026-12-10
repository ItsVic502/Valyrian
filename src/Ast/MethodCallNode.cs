using System.Collections.Generic;

namespace Valyrian.Ast;

public class MethodCallNode : ExpressionNode, StatementNode
{
    public ExpressionNode? Target { get; set; } // Null for a global function call (e.g. print), or the target object (e.g. Dawg).
    public string MethodName { get; set; } = string.Empty;
    public List<ExpressionNode> Arguments { get; set; } = new();
}