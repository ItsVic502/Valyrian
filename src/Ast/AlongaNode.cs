using System.Collections.Generic;

namespace Valyrian.Ast;

public class AlongaNode : StatementNode
{
    public ExpressionNode Condition { get; set; } = null!;
    public List<StatementNode> Body { get; set; } = new();
}