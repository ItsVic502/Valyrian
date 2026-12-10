using System.Collections.Generic;

namespace Valyrian.Ast;

public class ClassNode
{
    public string Name { get; set; } = string.Empty;
    public List<MethodNode> Methods { get; set; } = new();
}