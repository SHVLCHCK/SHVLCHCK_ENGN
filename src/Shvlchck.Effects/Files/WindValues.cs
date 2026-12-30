// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of a wind in the file of an effect. <see cref="EffectWind"/> uses them.</summary>
public sealed record WindValues
{
    /// <summary>Gets how fast it blows on average.</summary>
    [DataValue("How fast it blows on average, in units each second. In meters, 3 is a light breeze, 8 is fresh and 20 is a storm.", Minimum = 0, Maximum = 100)]
    public required float Speed { get; init; }

    /// <summary>Gets where it blows to, or null for the right.</summary>
    [DataValue("Where it blows to, seen from above, in degrees. 0 is right, which also counts without this value, 90 away from the viewer, 180 left and 270 toward the viewer.", Minimum = 0, Maximum = 360)]
    public float? Degrees { get; init; }

    /// <summary>Gets how uneven it is, or null for 0.5.</summary>
    [DataValue("How uneven it is. 0 is the same wind everywhere, and 1 has calm places and gusts of almost twice the speed. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Gusts { get; init; }

    /// <summary>Gets how far it is from one gust to the next, or null for 14.</summary>
    [DataValue("About how far it is from one gust to the next, in units. Without it, this is 14.", Minimum = 0.1, Maximum = 1000)]
    public float? GustSize { get; init; }

    /// <summary>Gets how much of far things its dust hides, or null for no dust.</summary>
    [DataValue("How much of what is far away the dust hides that it carries, such as the sand of a storm. 1 hides all of it. It takes the place of the haze of a sky. Without it, the wind carries nothing that hides the view.", Minimum = 0, Maximum = 1)]
    public float? Haze { get; init; }

    /// <summary>Gets the name of the color of the dust.</summary>
    [DataValue("The name of the color of that dust. It is needed with 'haze'.")]
    public string? HazeColor { get; init; }

    /// <summary>Gets how far away the dust begins to hide things, or null for at once.</summary>
    [DataValue("How far from the viewer the dust begins to hide things, in units. Without it, it begins at once.", Minimum = 0, Maximum = 10000)]
    public float? HazeStart { get; init; }

    /// <summary>Gets after how many more units half of the view is hidden, or null for 10.</summary>
    [DataValue("After how many more units the dust hides half of what it can hide. Without it, this is 10.", Minimum = 0.1, Maximum = 10000)]
    public float? HazeHalf { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        yield return ("hazeColor", HazeColor);
    }
}
