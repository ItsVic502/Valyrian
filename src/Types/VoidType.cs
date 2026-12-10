namespace Valyrian.Types;

public class VoidType : IValyrianType
{
    public string TypeName => "void";
    public object? RawValue => null;

    // A single instance avoids unnecessary allocations.
    public static readonly VoidType Instance = new();

    private VoidType() { }
}