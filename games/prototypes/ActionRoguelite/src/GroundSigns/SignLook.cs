// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.GroundSigns;

/// <summary>How the signs on the ground look that show where an attack will hit. Use it as the type of a property in a data file.</summary>
internal sealed record SignLook
{
    [DataValue("The color of the whole area. Its alpha is how much of the ground it covers.")]
    public required Color Area { get; init; }

    [DataValue("The color of the part that grows from the middle. When it fills the area, the attack hits.")]
    public required Color Growing { get; init; }

    [DataValue("The color of the line around the area.")]
    public required Color Line { get; init; }

    [DataValue("How wide that line is, in tiles.", Minimum = 0.005, Maximum = 1)]
    public required float LineWidth { get; init; }

    [DataValue("The color of the area in the moment in which it hits.")]
    public required Color Hits { get; init; }
}
