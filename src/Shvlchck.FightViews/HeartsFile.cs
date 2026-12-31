// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.FightViews;

/// <summary>The contents of a file such as <c>hearts.json</c>: how the hearts look that show how much the player can still take.</summary>
public sealed record HeartsFile
{
    /// <summary>Gets the format, with which a game reads the file.</summary>
    public static DataFormat<HeartsFile> Format { get; } = new(
        "hearts", version: 1, "How the hearts look that show how much the player can still take.", FightViewsJson.Default.HeartsFile);

    /// <summary>Gets the rows of one heart from the top to the bottom.</summary>
    [DataValue("The rows of one heart from the top to the bottom. '#' is its edge, 'o' its middle, and '.' is empty.")]
    public required IReadOnlyList<string> Rows { get; init; }

    /// <summary>Gets the color of the edge.</summary>
    [DataValue("The color of the edge.")]
    public required Color Edge { get; init; }

    /// <summary>Gets the color of the middle.</summary>
    [DataValue("The color of the middle.")]
    public required Color Middle { get; init; }

    /// <summary>Gets the color of all of a heart that is lost.</summary>
    [DataValue("The color of all of a heart that is lost.")]
    public required Color Lost { get; init; }

    /// <summary>Gets how high a heart is, as a share of the height of the window.</summary>
    [DataValue("How high a heart is, as a share of the height of the window.", Minimum = 0.01, Maximum = 0.3)]
    public required float HeightShare { get; init; }

    /// <summary>Gets the space around each heart, as a share of the height of the window.</summary>
    [DataValue("The space around each heart, as a share of the height of the window.", Minimum = 0, Maximum = 0.2)]
    public required float MarginShare { get; init; }

    /// <summary>Gets how wide a heart is that lies on the ground, in tiles.</summary>
    [DataValue("How wide a heart is that lies on the ground, in tiles.", Minimum = 0.05, Maximum = 10)]
    public required float TilesWideOnGround { get; init; }
}
