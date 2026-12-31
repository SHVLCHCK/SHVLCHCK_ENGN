// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>Finds from which side a figure is seen.</summary>
internal static class FigureSides
{
    /// <summary>Finds how far a figure is turned for the viewer: 0 looks at the viewer, 90 to the right side of the picture, and -90 to the left.</summary>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="camera">The camera, which can be turned around the room.</param>
    public static float GetDegrees(Vector2 heading, Camera camera)
    {
        Vector3 toRight = Vector3.Transform(Vector3.UnitX, camera.Rotation);
        Vector3 toViewer = Vector3.Cross(toRight, Vector3.UnitY);
        Vector3 way = new(heading.X, 0f, heading.Y);
        return float.RadiansToDegrees(MathF.Atan2(Vector3.Dot(way, toRight), Vector3.Dot(way, toViewer)));
    }
}
