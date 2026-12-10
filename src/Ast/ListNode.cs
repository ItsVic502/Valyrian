using System.Collections.Generic;

namespace Valyrian.Ast;

public class ListNode : ExpressionNode
{
    public List<ExpressionNode> Elements { get; set; } = new();
}
