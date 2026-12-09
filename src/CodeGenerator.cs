using System.Globalization;
using Valyrian.Ast;

namespace Valyrian;

public sealed class ValyrianException : Exception
{
    public ValyrianException(string message) : base(message) { }
}

public sealed class CodeGenerator
{
    private readonly ProgramNode _program;
    private readonly Dictionary<string, object?> _variables = new(StringComparer.Ordinal);

    public CodeGenerator(ProgramNode program, string outputFileName = "")
    {
        _program = program;
    }

    public void CompileAndRun()
    {
        try
        {
            ExecuteStatements(_program.MainFunction.Body);
        }
        catch (GotoException gotoException)
        {
            ExecuteMainFrom(gotoException.LineNumber);
        }
    }

    private void ExecuteMainFrom(int requestedLine)
    {
        var body = _program.MainFunction.Body;
        var index = Math.Clamp(requestedLine - 1, 0, body.Count);

        while (index < body.Count)
        {
            try
            {
                ExecuteStatement(body[index]);
                index++;
            }
            catch (GotoException gotoException)
            {
                index = Math.Clamp(gotoException.LineNumber - 1, 0, body.Count);
            }
        }
    }

    private void ExecuteStatements(IEnumerable<StatementNode> statements)
    {
        foreach (var statement in statements)
            ExecuteStatement(statement);
    }

    private void ExecuteStatement(StatementNode statement)
    {
        switch (statement)
        {
            case VarDeclNode declaration:
                _variables[declaration.VariableName] =
                    ConvertDeclaredValue(declaration.TypeName, Evaluate(declaration.Expression));
                break;
            case AssignmentNode assignment:
                if (!_variables.ContainsKey(assignment.VariableName))
                    throw new ValyrianException($"Runtime error: variable '{assignment.VariableName}' is not defined");
                _variables[assignment.VariableName] = Evaluate(assignment.Expression);
                break;
            case PrintNode print:
                Console.WriteLine(ToDisplayString(Evaluate(print.Expression)));
                break;
            case AlongaNode loop:
                while (IsTruthy(Evaluate(loop.Condition)))
                    ExecuteStatements(loop.Body);
                break;
            case ForeachNode foreachNode:
                var collection = Evaluate(foreachNode.Collection);
                if (collection is not IEnumerable<object?> items)
                    throw new ValyrianException(
                        $"Runtime error: cannot iterate over {ToDisplayString(collection)}");

                foreach (var item in items)
                {
                    _variables[foreachNode.VariableName] = item;
                    ExecuteStatements(foreachNode.Body);
                }
                break;
            case ForNode forNode:
                ExecuteStatement(forNode.Initialization);
                while (IsTruthy(Evaluate(forNode.Condition)))
                {
                    ExecuteStatements(forNode.Body);
                    ExecuteStatement(forNode.Increment);
                }
                break;
            case IfNode ifNode:
                if (IsTruthy(Evaluate(ifNode.Condition)))
                {
                    ExecuteStatements(ifNode.ThenBody);
                    break;
                }

                var matchedElseIf = ifNode.ElseIfBranches?.FirstOrDefault(
                    branch => IsTruthy(Evaluate(branch.Condition)));
                if (matchedElseIf is not null)
                {
                    ExecuteStatements(matchedElseIf.ThenBody);
                }
                else if (ifNode.ElseBody is not null)
                {
                    ExecuteStatements(ifNode.ElseBody);
                }
                break;
            case TryCatchNode tryCatch:
                try
                {
                    ExecuteStatements(tryCatch.TryBody);
                }
                catch (Exception exception) when (
                    exception is ValyrianException or DivideByZeroException or InvalidOperationException)
                {
                    _variables[tryCatch.ExceptionVariableName] = exception.Message;
                    ExecuteStatements(tryCatch.CatchBody);
                }
                break;
            case GotoNode gotoNode:
                throw new GotoException(gotoNode.LineNumber);
            default:
                throw new ValyrianException(
                    $"Runtime error: unsupported statement '{statement.GetType().Name}'");
        }
    }

    private object? Evaluate(ExpressionNode expression)
    {
        return expression switch
        {
            LiteralNode literal => literal.Value,
            IdentifierNode identifier => _variables.TryGetValue(identifier.Name, out var value)
                ? value
                : throw new ValyrianException($"Runtime error: variable '{identifier.Name}' is not defined"),
            ListNode list => list.Elements.Select(Evaluate).ToList(),
            BinaryExpressionNode binary => EvaluateBinary(
                Evaluate(binary.Left),
                binary.Operator,
                Evaluate(binary.Right)),
            _ => throw new ValyrianException(
                $"Runtime error: unsupported expression '{expression.GetType().Name}'")
        };
    }

    private static object? EvaluateBinary(object? left, string operatorText, object? right)
    {
        if (operatorText is "+" && left is string leftText)
            return leftText + ToDisplayString(right);

        if (operatorText is "+" && right is string rightText)
            return ToDisplayString(left) + rightText;

        if (operatorText is "+" or "-" or "*" or "/" or "<" or ">" or "<=" or ">=")
        {
            if (TryGetDouble(left, out var leftNumber) &&
                TryGetDouble(right, out var rightNumber))
            {
                return operatorText switch
                {
                    "+" => leftNumber + rightNumber,
                    "-" => leftNumber - rightNumber,
                    "*" => leftNumber * rightNumber,
                    "/" => rightNumber == 0
                        ? throw new DivideByZeroException("Division by zero")
                        : leftNumber / rightNumber,
                    "<" => leftNumber < rightNumber,
                    ">" => leftNumber > rightNumber,
                    "<=" => leftNumber <= rightNumber,
                    ">=" => leftNumber >= rightNumber,
                    _ => throw new InvalidOperationException($"Unknown operator '{operatorText}'")
                };
            }
        }

        return operatorText switch
        {
            "==" => Equals(left, right),
            "!=" => !Equals(left, right),
            "+" => throw new ValyrianException(
                $"Runtime error: cannot add {ToDisplayString(left)} and {ToDisplayString(right)}"),
            "-" => throw new ValyrianException($"Runtime error: invalid subtraction"),
            "*" => throw new ValyrianException($"Runtime error: invalid multiplication"),
            "/" => throw new ValyrianException($"Runtime error: invalid division"),
            "<" or ">" or "<=" or ">=" => Compare(left, right, operatorText),
            _ => throw new ValyrianException($"Runtime error: unknown operator '{operatorText}'")
        };
    }

    private static bool Compare(object? left, object? right, string operatorText)
    {
        if (left is IComparable leftComparable)
        {
            var comparison = leftComparable.CompareTo(right);
            return operatorText switch
            {
                "<" => comparison < 0,
                ">" => comparison > 0,
                "<=" => comparison <= 0,
                ">=" => comparison >= 0,
                _ => false
            };
        }

        throw new ValyrianException(
            $"Runtime error: cannot compare {ToDisplayString(left)} and {ToDisplayString(right)}");
    }

    private static bool TryGetDouble(object? value, out double number)
    {
        number = 0;
        return value switch
        {
            int integer => (number = integer) == integer,
            double decimalNumber => (number = decimalNumber) == decimalNumber,
            _ => false
        };
    }

    private static object? ConvertDeclaredValue(string typeName, object? value)
    {
        return typeName switch
        {
            "intr" => Convert.ToInt32(value, CultureInfo.InvariantCulture),
            "flt" => Convert.ToDouble(value, CultureInfo.InvariantCulture),
            "strg" => ToDisplayString(value),
            "bool" => Convert.ToBoolean(value, CultureInfo.InvariantCulture),
            "list" when value is IEnumerable<object?> list => list.ToList(),
            "list" => new List<object?> { value },
            "tupl" when value is IEnumerable<object?> tuple => tuple.ToArray(),
            "tupl" => new[] { value },
            "dict" when value is Dictionary<string, object?> dictionary => dictionary,
            _ => value
        };
    }

    private static bool IsTruthy(object? value) =>
        value switch
        {
            null => false,
            bool boolean => boolean,
            int integer => integer != 0,
            double number => number != 0,
            string text => text.Length > 0,
            _ => true
        };

    private static string ToDisplayString(object? value)
    {
        return value switch
        {
            null => "null",
            bool boolean => boolean ? "true" : "false",
            string text => text,
            int integer => integer.ToString(CultureInfo.InvariantCulture),
            double number => number.ToString(CultureInfo.InvariantCulture),
            IEnumerable<object?> list => "[" + string.Join(", ", list.Select(ToDisplayString)) + "]",
            _ => value.ToString() ?? string.Empty
        };
    }

    private sealed class GotoException : Exception
    {
        public GotoException(int lineNumber)
        {
            LineNumber = lineNumber;
        }

        public int LineNumber { get; }
    }
}
