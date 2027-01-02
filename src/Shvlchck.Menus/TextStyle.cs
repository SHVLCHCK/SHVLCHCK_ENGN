// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>The size and color of a text, for data files.</summary>
public sealed record TextStyle
{
    /// <summary>Gets the distance from one line to the next.</summary>
    [DataValue("The distance from one line to the next. The letters are a bit smaller.", Minimum = 0.1, Maximum = 1000)]
    public required float LineHeight { get; init; }

    /// <summary>Gets the color.</summary>
    [DataValue("The color.")]
    public required Color Color { get; init; }

    /// <summary>Gives the same text in the size that the player chose.</summary>
    /// <param name="size">The player's choice, such as <see cref="PlayerSettings.TextSize"/>. Without one, nothing changes.</param>
    /// <returns>The text with another height.</returns>
    public TextStyle WithTextSize(ReadingSize? size)
    {
        return this with { LineHeight = LineHeight * PlayerSettings.GetTextScale(size) };
    }
}
