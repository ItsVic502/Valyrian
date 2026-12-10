namespace Valyrian.Types;

public class FloatType : IValyrianType
{
    public string TypeName => "flt";
    public double Value { get; }
    object IValyrianType.RawValue => Value;

    public FloatType(double value)
    {
        Value = value;
    }
}