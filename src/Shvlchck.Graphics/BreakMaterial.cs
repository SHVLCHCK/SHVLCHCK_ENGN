// 270102_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>What something is made of, which decides the shape of its pieces when it breaks.</summary>
[JsonConverter(typeof(DataEnumConverter<BreakMaterial>))]
public enum BreakMaterial
{
    /// <summary>Long, sharp splinters around the place of the hit.</summary>
    Glass = 0,

    /// <summary>A few thick, uneven pieces.</summary>
    Clay = 1,

    /// <summary>A few long plates.</summary>
    Metal = 2,

    /// <summary>Many small crumbs.</summary>
    Earth = 3,
}
