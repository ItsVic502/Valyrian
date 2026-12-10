namespace Valyrian.Types;

public class VoidType : IValyrianType
{
    public string TypeName => "void";
    public object? RawValue => null;

    public static readonly VoidType Instance = new();

    private VoidType() { }
}