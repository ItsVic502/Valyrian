using System;
using System.Collections.Generic;

namespace Valyrian.Types;

public class InstanceType : IValyrianType
{
    public string TypeName => "inst";
    public string ClassName { get; }
    
    // Internal storage for instance fields (e.g. "@age" -> value).
    private readonly Dictionary<string, object?> _fields = new(StringComparer.Ordinal);

    object IValyrianType.RawValue => _fields;

    public InstanceType(string className)
    {
        ClassName = className ?? throw new ArgumentNullException(nameof(className));
    }

    public void SetField(string fieldName, object? value)
    {
        _fields[fieldName] = value;
    }

    public object? GetField(string fieldName)
    {
        if (_fields.TryGetValue(fieldName, out var value))
            return value;
        throw new KeyNotFoundException($"Field '{fieldName}' not found on instance of class '{ClassName}'.");
    }

    public bool HasField(string fieldName) => _fields.ContainsKey(fieldName);
}