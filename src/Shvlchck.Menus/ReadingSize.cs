// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>How large the player wants texts to be. <see cref="TextStyle.WithTextSize"/> and <see cref="MenuStyle.WithTextSize"/> use it.</summary>
[JsonConverter(typeof(DataEnumConverter<ReadingSize>))]
public enum ReadingSize
{
    /// <summary>As the game's data says.</summary>
    Normal,

    /// <summary>A quarter larger.</summary>
    Large,

    /// <summary>Half as large again.</summary>
    Largest,
}
