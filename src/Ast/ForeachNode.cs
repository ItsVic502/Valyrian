using System.Collections.Generic;

namespace Valyrian.Ast;

public class ForeachNode : StatementNode
{
    public string VariableName { get; set; } = string.Empty;
    public ExpressionNode Collection { get; set; } = null!;
    public List<StatementNode> Body { get; set; } = new();
}