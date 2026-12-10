namespace Valyrian.Ast;

public class AssignmentNode : StatementNode
{
    public string TargetName { get; set; } = string.Empty; // ex: x ou Dawg.@age
    public ExpressionNode Expression { get; set; } = null!;
}