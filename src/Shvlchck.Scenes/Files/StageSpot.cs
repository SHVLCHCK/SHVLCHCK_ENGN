// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>A spot on the stage where one person can stand. The game decides where each one is in its picture.</summary>
[JsonConverter(typeof(DataEnumConverter<StageSpot>))]
public enum StageSpot
{
    /// <summary>At the left edge.</summary>
    FarLeft,

    /// <summary>Between the left edge and the middle.</summary>
    Left,

    /// <summary>In the middle.</summary>
    Middle,

    /// <summary>Between the middle and the right edge.</summary>
    Right,

    /// <summary>At the right edge.</summary>
    FarRight,
}
