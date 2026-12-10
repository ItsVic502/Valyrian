namespace Valyrian.Types;

public class StringType : IValyrianType
{
    public string TypeName => "strg";
    public string Value { get; }
    object IValyrianType.RawValue => Value;

    public StringType(string value)
    {
        Value = value ?? string.Empty;
    }
}