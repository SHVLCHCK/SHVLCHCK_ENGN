// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.FightViews;

/// <summary>How the signs of <see cref="AttackSigns"/> look, which show on the ground of a 3D world where an attack will hit. Use it as the type of a property in a data file.</summary>
public sealed record AttackSignLook
{
    /// <summary>Gets the color of the whole area.</summary>
    [DataValue("The color of the whole area. Its alpha is how much of the ground it covers.")]
    public required Color Area { get; init; }

    /// <summary>Gets the color of the part that grows from the middle until the attack hits.</summary>
    [DataValue("The color of the part that grows from the middle. When it fills the area, the attack hits.")]
    public required Color Growing { get; init; }

    /// <summary>Gets the color of the line around the area.</summary>
    [DataValue("The color of the line around the area.")]
    public required Color Line { get; init; }

    /// <summary>Gets how wide that line is, in tiles.</summary>
    [DataValue("How wide that line is, in tiles.", Minimum = 0.005, Maximum = 1)]
    public required float LineWidth { get; init; }

    /// <summary>Gets the color of the area in the moment in which it hits.</summary>
    [DataValue("The color of the area in the moment in which it hits.")]
    public required Color Hits { get; init; }
}
