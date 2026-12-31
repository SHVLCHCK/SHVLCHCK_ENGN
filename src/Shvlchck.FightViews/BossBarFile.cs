// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.FightViews;

/// <summary>The contents of a file such as <c>boss-bar.json</c>: how the bar looks that shows how much a boss can still take.</summary>
public sealed record BossBarFile
{
    /// <summary>Gets the format, with which a game reads the file.</summary>
    public static DataFormat<BossBarFile> Format { get; } = new(
        "boss-bar", version: 1, "How the bar looks that shows how much a boss can still take.", FightViewsJson.Default.BossBarFile);

    /// <summary>Gets how wide it is, as a share of the height of the window.</summary>
    [DataValue("How wide it is, as a share of the height of the window.", Minimum = 0.1, Maximum = 1)]
    public required float WidthShare { get; init; }

    /// <summary>Gets how high it is, as a share of the height of the window.</summary>
    [DataValue("How high it is, as a share of the height of the window.", Minimum = 0.005, Maximum = 0.2)]
    public required float HeightShare { get; init; }

    /// <summary>Gets how far its middle is from the lower edge, as a share of the height of the window.</summary>
    [DataValue("How far its middle is from the lower edge, as a share of the height of the window.", Minimum = 0, Maximum = 1)]
    public required float UpShare { get; init; }

    /// <summary>Gets the space around it and between its parts, as a share of the height of the window.</summary>
    [DataValue("The space around it and between its parts, as a share of the height of the window.", Minimum = 0, Maximum = 0.1)]
    public required float GapShare { get; init; }

    /// <summary>Gets the color of what is left.</summary>
    [DataValue("The color of what is left.")]
    public required Color Left { get; init; }

    /// <summary>Gets the color of what is lost.</summary>
    [DataValue("The color of what is lost.")]
    public required Color Lost { get; init; }

    /// <summary>Gets the color behind it.</summary>
    [DataValue("The color behind it.")]
    public required Color Panel { get; init; }
}
