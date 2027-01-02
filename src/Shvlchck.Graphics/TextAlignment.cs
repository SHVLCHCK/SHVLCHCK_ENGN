// 270102_code
// 261226_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Which part of each line of a <see cref="Text"/> is at the text's position.</summary>
[JsonConverter(typeof(DataEnumConverter<TextAlignment>))]
public enum TextAlignment
{
    /// <summary>The lines start at the position.</summary>
    Left,

    /// <summary>The middle of each line is at the position.</summary>
    Center,

    /// <summary>The lines end at the position.</summary>
    Right,
}
