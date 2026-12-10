namespace Valyrian.Types;

public class IntegerType : IValyrianType
{
    public string TypeName => "intr";
    public int Value { get; }
    object IValyrianType.RawValue => throw new NotImplementedException();

    public IntegerType(int value)
    {
        Value = value;
    }
}