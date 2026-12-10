using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Valyrian.Ast;

namespace Valyrian.Codegen;

public class CodeGenerator
{
    private readonly ProgramNode _ast;

    public CodeGenerator(ProgramNode ast)
    {
        _ast = ast;
    }

    public void CompileAndRun()
    {
        string csharpCode = GenerateCSharpCode();

        var syntaxTree = CSharpSyntaxTree.ParseText(csharpCode);
        string assemblyName = "ValyrianRuntime_" + Guid.NewGuid().ToString("N");

        var trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        var referencePaths = string.IsNullOrWhiteSpace(trustedAssemblies)
            ? AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
                .Select(a => a.Location)
            : trustedAssemblies.Split(Path.PathSeparator);

        var references = referencePaths
            .Select(path => MetadataReference.CreateFromFile(path))
            .Cast<MetadataReference>()
            .ToList();

        var compilation = CSharpCompilation.Create(
            assemblyName,
            new[] { syntaxTree },
            references,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication)
        );

        using var memoryStream = new MemoryStream();
        var emitResult = compilation.Emit(memoryStream);

        if (!emitResult.Success)
        {
            var errors = string.Join(Environment.NewLine, emitResult.Diagnostics.Select(d => d.ToString()));
            throw new Exception($"Transpilation error to C#:\n{errors}\n\nGenerated Code:\n{csharpCode}");
        }

        memoryStream.Seek(0, SeekOrigin.Begin);
        Assembly assembly = Assembly.Load(memoryStream.ToArray());
        
        var programType = assembly.GetType("Program");
        var mainMethod = programType?.GetMethod("Main", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

        if (mainMethod == null)
        {
            throw new Exception("Entry point 'Main' not found in the 'Program' class.");
        }

        try
        {
            mainMethod.Invoke(null, new object[] { Array.Empty<string>() });
        }
        catch (TargetInvocationException ex)
        {
            throw ex.InnerException ?? ex;
        }
    }

    private string GenerateCSharpCode()
    {
        var sb = new StringBuilder();
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using Valyrian.StdLib;");
        sb.AppendLine();

        foreach (var classNode in _ast.Classes)
        {
            GenerateClass(sb, classNode);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private void GenerateClass(StringBuilder sb, ClassNode classNode)
    {
        sb.AppendLine($"public class {classNode.Name} {{");

        if (classNode.Name != "Program")
        {
            sb.AppendLine("    private readonly Dictionary<string, object> _fields = new Dictionary<string, object>();");
            sb.AppendLine("    public object GetField(string name) => _fields.ContainsKey(name) ? _fields[name] : null;");
            sb.AppendLine("    public void SetField(string name, object val) => _fields[name] = val;");
            sb.AppendLine();
        }

        foreach (var method in classNode.Methods)
        {
            GenerateMethod(sb, method, classNode.Name == "Program");
            sb.AppendLine();
        }

        sb.AppendLine("}");
    }

    private void GenerateMethod(StringBuilder sb, MethodNode method, bool isProgramClass)
    {
        string returnType = MapTypeName(method.ReturnType);
        string modifiers = isProgramClass ? "public static" : "public";
        if (method.IsOverride) modifiers = "public static";

        sb.Append($"    {modifiers} {returnType} {method.Name}(");

        var csharpParams = new List<string>();
        foreach (var p in method.Parameters)
        {
            if (p.TypeName == "@this")
            {
                continue; 
            }
            csharpParams.Add($"{MapTypeName(p.TypeName)} {p.Name}");
        }

        if (isProgramClass && method.Name == "Main")
        {
            sb.Append("string[] args");
        }
        else
        {
            sb.Append(string.Join(", ", csharpParams));
        }

        sb.AppendLine(") {");

        int lineCounter = 1;
        foreach (var stmt in method.Body)
        {
            sb.AppendLine($"        line_{lineCounter}: ;");
            GenerateStatement(sb, stmt, "        ");
            lineCounter++;
        }

        sb.AppendLine("    }");
    }

    private void GenerateStatement(StringBuilder sb, StatementNode statement, string indent)
    {
        if (statement is VarDeclNode varDecl)
        {
            string csharpType = MapTypeName(varDecl.TypeName);
            sb.Append($"{indent}{csharpType} {varDecl.VariableName} = ");
            AppendExpression(sb, varDecl.Expression);
            sb.AppendLine(";");
        }
        else if (statement is AssignmentNode assignment)
        {
            if (assignment.TargetName.StartsWith("@"))
            {
                sb.Append($"{indent}SetField(\"{assignment.TargetName}\", ");
                AppendExpression(sb, assignment.Expression);
                sb.AppendLine(");");
            }
            else
            {
                sb.Append($"{indent}{assignment.TargetName} = ");
                AppendExpression(sb, assignment.Expression);
                sb.AppendLine(";");
            }
        }
        else if (statement is MethodCallNode methodCall)
        {
            sb.Append(indent);
            AppendMethodCall(sb, methodCall);
            sb.AppendLine(";");
        }
        else if (statement is AlongaNode alonga)
        {
            sb.Append($"{indent}while (");
            AppendExpression(sb, alonga.Condition);
            sb.AppendLine(") {");
            foreach (var sub in alonga.Body)
                GenerateStatement(sb, sub, indent + "    ");
            sb.AppendLine($"{indent}}}");
        }
        else if (statement is ForeachNode fe)
        {
            sb.Append($"{indent}foreach (var {fe.VariableName} in ");
            AppendExpression(sb, fe.Collection);
            sb.AppendLine(") {");
            foreach (var sub in fe.Body)
                GenerateStatement(sb, sub, indent + "    ");
            sb.AppendLine($"{indent}}}");
        }
        else if (statement is GotoNode gt)
        {
            sb.AppendLine($"{indent}goto line_{gt.LineNumber};");
        }
        else if (statement is ReturnNode ret)
        {
            sb.Append($"{indent}return");
            if (ret.Expression != null)
            {
                sb.Append(" ");
                AppendExpression(sb, ret.Expression);
            }
            sb.AppendLine(";");
        }
    }

    private void AppendExpression(StringBuilder sb, ExpressionNode expr)
    {
        if (expr is LiteralNode lit)
        {
            if (lit.Value is string sVal)
            {
                sb.Append('"').Append(sVal.Replace("\"", "\\\"")).Append('"');
            }
            else if (lit.Value is bool bVal)
            {
                sb.Append(bVal ? "true" : "false");
            }
            else
            {
                sb.Append(lit.RawType);
            }
        }
        else if (expr is IdentifierNode id)
        {
            if (id.Name.StartsWith("@"))
            {
                sb.Append($"GetField(\"{id.Name}\")");
            }
            else
            {
                sb.Append(id.Name);
            }
        }
        else if (expr is BinaryExpressionNode bin)
        {
            if (bin.Operator == ".")
            {
                sb.Append("(");
                AppendExpression(sb, bin.Left);
                if (bin.Right is IdentifierNode rid && rid.Name.StartsWith("@"))
                {
                    sb.Append($".GetField(\"{rid.Name}\")");
                }
                else
                {
                    sb.Append(".");
                    AppendExpression(sb, bin.Right);
                }
                sb.Append(")");
            }
            else
            {
                sb.Append("(");
                AppendExpression(sb, bin.Left);
                sb.Append($" {bin.Operator} ");
                AppendExpression(sb, bin.Right);
                sb.Append(")");
            }
        }
        else if (expr is InstantiationNode inst)
        {
            sb.Append($"new {inst.ClassName}()");
        }
        else if (expr is MethodCallNode mc)
        {
            AppendMethodCall(sb, mc);
        }
        else if (expr is ListNode ln)
        {
            sb.Append("new List<object> { ");
            for (int i = 0; i < ln.Elements.Count; i++)
            {
                AppendExpression(sb, ln.Elements[i]);
                if (i < ln.Elements.Count - 1) sb.Append(", ");
            }
            sb.Append(" }");
        }
    }

    private void AppendMethodCall(StringBuilder sb, MethodCallNode mc)
    {
        if (mc.Target != null)
        {
            AppendExpression(sb, mc.Target);
            sb.Append($".{mc.MethodName}(");
        }
        else
        {
            if (mc.MethodName == "print")
                sb.Append("Console.WriteLine(");
            else
                sb.Append($"{mc.MethodName}(");
        }

        for (int i = 0; i < mc.Arguments.Count; i++)
        {
            AppendExpression(sb, mc.Arguments[i]);
            if (i < mc.Arguments.Count - 1) sb.Append(", ");
        }
        sb.Append(")");
    }

    private string MapTypeName(string valyrianType)
    {
        if (valyrianType.Contains("||")) return "object";
        return valyrianType switch
        {
            "int" or "intr" => "int",
            "flt" => "double",
            "str" or "strg" => "string",
            "bool" => "bool",
            "void" => "void",
            "list" => "List<object>",
            "dict" => "Dictionary<string, object>",
            _ => valyrianType
        };
    }
}