// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>The surface of a lake, a puddle or a river. Draw it with <see cref="Frame.Draw(in Water)"/>. For waves, see <see cref="Sea"/>.</summary>
/// <remarks>
/// It mirrors the world and shows the ground below it. The world is drawn a second time for the mirror, but only once for all waters at the
/// same height. When there are others at another height, they mirror only the sky.<br/>
/// It needs a perspective camera.
/// </remarks>
/// <param name="Mesh">
/// The outline of the water. All of its corners must have the same Y, but not when it has a <see cref="River"/>. Its colors make no
/// difference.
/// </param>
/// <param name="Look">What the water looks like.</param>
public readonly record struct Water(Mesh Mesh, WaterLook Look)
{
    /// <summary>Gets where the center of the mesh is. X points right, Y points up and Z points toward the viewer.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets how much time went by, in seconds. The ripples move with it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets the rings on the water, or null for none.</summary>
    public WaterRings? Rings { get; init; }

    /// <summary>Gets the river whose <see cref="River.CreateSurface"/> made the mesh, or null for still water. The ripples and foam flow along it.</summary>
    public River? River { get; init; }

    /// <summary>
    /// Gets the wind, or null when the <see cref="Look"/> alone decides. The ripples run with it, and its gusts take the place of the
    /// <see cref="WaterLook.Gusts"/>. They are as strong as the look says in a wind of 8 units each second, and the water is flat without wind.
    /// </summary>
    /// <remarks>Turn the wind slowly, because ripples that are far from the middle of the world move sideways then.</remarks>
    public Wind? Wind { get; init; }

    /// <summary>Gets the draw layer. The water shows what is on its layer and on those below.</summary>
    public int Layer { get; init; }
}
