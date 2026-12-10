namespace Valyrian.Ast;

public class BinaryExpressionNode : ExpressionNode
{
    public ExpressionNode Left { get; set; } = null!;
    public string Operator { get; set; } = string.Empty;
    public ExpressionNode Right { get; set; } = null!;
}