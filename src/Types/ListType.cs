using System;
using System.Collections.Generic;

namespace Valyrian.Types;

public class ListType : IValyrianType
{
    public string TypeName => "list";
    public string ElementType { get; } // e.g. "intr", "strg", etc.
    public List<IValyrianType> Elements { get; }

    object IValyrianType.RawValue => Elements;

    public ListType(string elementType, IEnumerable<IValyrianType>? elements = null)
    {
        ElementType = elementType ?? "object";
        Elements = elements != null ? new List<IValyrianType>(elements) : new List<IValyrianType>();
    }
}