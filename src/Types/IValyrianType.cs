namespace Valyrian.Types;

public interface IValyrianType
{
    string TypeName { get; }
    object RawValue { get; }
}