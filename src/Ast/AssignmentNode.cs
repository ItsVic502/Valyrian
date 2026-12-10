namespace Valyrian.Ast;

public class AssignmentNode : StatementNode
{
    public string TargetName { get; set; } = string.Empty;
    public ExpressionNode Expression { get; set; } = null!;
}