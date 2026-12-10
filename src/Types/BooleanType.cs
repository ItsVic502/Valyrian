namespace Valyrian.Types;

public class BooleanType : IValyrianType
{
    public string TypeName => "bool";
    public bool Value { get; }
    object IValyrianType.RawValue => Value;

    public BooleanType(bool value)
    {
        Value = value;
    }
}