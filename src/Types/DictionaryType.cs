using System;
using System.Collections.Generic;

namespace Valyrian.Types;

public class DictionaryType : IValyrianType
{
    public string TypeName => "dict";
    public string KeyType { get; }
    public string ValueType { get; }
    public Dictionary<IValyrianType, IValyrianType> Entries { get; }

    object IValyrianType.RawValue => Entries;

    public DictionaryType(string keyType, string valueType)
    {
        KeyType = keyType ?? "object";
        ValueType = valueType ?? "object";
        Entries = new Dictionary<IValyrianType, IValyrianType>();
    }
}