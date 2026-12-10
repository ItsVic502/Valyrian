using System.Collections.Generic;

namespace Valyrian.Ast;

public class ProgramNode
{
    public List<ClassNode> Classes { get; set; } = new();
}