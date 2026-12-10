namespace Valyrian.Ast;

public class VarDeclNode : StatementNode
{
    public string TypeName { get; set; } = string.Empty;
    public string VariableName { get; set; } = string.Empty;
    public ExpressionNode Expression { get; set; } = null!;
}