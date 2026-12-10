using System;
using System.Collections.Generic;

namespace Valyrian.Types;

public class TupleType : IValyrianType
{
    public string TypeName => "tupl";
    public List<IValyrianType> Elements { get; }

    object IValyrianType.RawValue => Elements;

    public TupleType(IEnumerable<IValyrianType>? elements = null)
    {
        Elements = elements != null ? new List<IValyrianType>(elements) : new List<IValyrianType>();
    }
}