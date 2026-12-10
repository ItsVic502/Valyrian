namespace Valyrian.Ast;

public class ReturnNode : StatementNode
{
    public ExpressionNode? Expression { get; set; }
}