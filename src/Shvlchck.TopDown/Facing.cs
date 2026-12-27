// 261226_code
// 261226_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.TopDown;

/// <summary>The side of the picture to which somebody looks. Someone who looks up shows the back.</summary>
[JsonConverter(typeof(DataEnumConverter<Facing>))]
public enum Facing
{
    /// <summary>To the lower side, toward the player.</summary>
    Down,

    /// <summary>To the upper side, away from the player.</summary>
    Up,

    /// <summary>To the left.</summary>
    Left,

    /// <summary>To the right.</summary>
    Right,
}
