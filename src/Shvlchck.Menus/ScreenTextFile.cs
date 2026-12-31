// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>The contents of a file such as <c>screen-text.json</c>: how the texts look that a game writes on the screen.</summary>
public sealed record ScreenTextFile
{
    /// <summary>Gets the format, with which a game reads the file.</summary>
    public static DataFormat<ScreenTextFile> Format { get; } = new(
        "screen-text", version: 1, "How the texts look that a game writes on the screen.", MenusJson.Default.ScreenTextFile);

    /// <summary>Gets the font.</summary>
    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    /// <summary>Gets the height of a line, as a share of the height of the window.</summary>
    [DataValue("The height of a line, as a share of the height of the window.", Minimum = 0.01, Maximum = 0.2)]
    public required float LineShare { get; init; }

    /// <summary>Gets the space around a text, as a share of the height of the window.</summary>
    [DataValue("The space around a text, as a share of the height of the window.", Minimum = 0, Maximum = 0.2)]
    public required float MarginShare { get; init; }

    /// <summary>Gets the color of the text.</summary>
    [DataValue("The color of the text.")]
    public required Color Color { get; init; }

    /// <summary>Gets the color behind it.</summary>
    [DataValue("The color behind it.")]
    public required Color Panel { get; init; }
}
