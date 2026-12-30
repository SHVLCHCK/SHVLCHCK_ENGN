// 261227_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>A building beside a road, for data files. It has straight walls and a flat roof.</summary>
public sealed record RoadBuilding
{
    /// <summary>Gets how high its roof is above the highest ground below it, which is measured along its walls.</summary>
    [DataValue("How high its roof is above the highest ground below it.", Minimum = 0.5, Maximum = 500)]
    public required float Height { get; init; }

    /// <summary>Gets the name of the surface that it is made of.</summary>
    [DataValue("What it is made of. It is the name of a surface.")]
    public required string Surface { get; init; }

    /// <summary>Gets its corners in order, seen from above. The last one leads back to the first one.</summary>
    [DataValue("Its corners in order, seen from above. The last one leads back to the first one.")]
    public required IReadOnlyList<OutlineCorner> Outline { get; init; }

    /// <summary>A file was checked by its schema already, but a plan can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Height, 0.5f, 500f, nameof(Height));

        foreach (OutlineCorner corner in Outline)
        {
            corner.ThrowIfWrong();
        }
    }
}
