// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>How fast the player wants the words of a story to appear.</summary>
/// <remarks>A game with conversations gives it to the <c>At</c> method of its <c>TypingSpeed</c>.</remarks>
[JsonConverter(typeof(DataEnumConverter<ReadingSpeed>))]
public enum ReadingSpeed
{
    /// <summary>As the game's data says. It is first, so that it is what a game gets that does not ask.</summary>
    Normal,

    /// <summary>A good half as fast.</summary>
    Slow,

    /// <summary>Twice as fast.</summary>
    Fast,

    /// <summary>All words are there at once.</summary>
    AtOnce,
}
