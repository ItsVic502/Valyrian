using System.Collections.Generic;

namespace Valyrian.Ast;

public class MethodNode
{
    public string ReturnType { get; set; } = "void"; // Can be a union type, e.g. "str || void".
    public string Name { get; set; } = string.Empty;
    public bool IsOverride { get; set; }
    public List<ParameterNode> Parameters { get; set; } = new();
    public List<StatementNode> Body { get; set; } = new();
}

public class ParameterNode
{
    public string TypeName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}