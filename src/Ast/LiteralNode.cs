namespace Valyrian.Ast;

public class LiteralNode : ExpressionNode
{
    public object Value { get; set; } = null!;
    public string RawType { get; set; } = string.Empty;
}