using System.Collections.Generic;

namespace Valyrian.Ast;

public class InstantiationNode : ExpressionNode
{
    public string ClassName { get; set; } = string.Empty;
    public List<ExpressionNode> Arguments { get; set; } = new();
}