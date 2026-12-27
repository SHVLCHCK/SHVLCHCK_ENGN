// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Grids;

/// <summary>What the player does to point at a tile in one step, for <see cref="GridPointer.Step"/>.</summary>
public readonly record struct GridPointerInput
{
    /// <summary>Gets -1 for left, 1 for right, and 0 for neither.</summary>
    public int StepsRight { get; init; }

    /// <summary>Gets -1 for down, 1 for up, and 0 for neither.</summary>
    public int StepsUp { get; init; }

    /// <summary>Gets where the mouse is in the world, or null when it is not over the map, such as over a button.</summary>
    public Vector2? MousePlace { get; init; }

    /// <summary>
    /// Gets whether the mouse moved or a button of it was pressed. Then the mouse leads until a direction is pressed.
    /// </summary>
    public bool IsMouseUsed { get; init; }
}
