// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Roadsides;

/// <summary>Where a <see cref="ThingRow"/> stands, in the direction of driving.</summary>
[JsonConverter(typeof(DataEnumConverter<RowSide>))]
public enum RowSide
{
    /// <summary>To the left of the road.</summary>
    Left,

    /// <summary>To the right of the road.</summary>
    Right,

    /// <summary>On both sides.</summary>
    Both,
}
