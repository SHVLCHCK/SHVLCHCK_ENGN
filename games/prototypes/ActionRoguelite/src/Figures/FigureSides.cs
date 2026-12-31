// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>Chooses which drawn side of a figure is seen.</summary>
internal static class FigureSides
{
    private const float FullTurn = 360f;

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

    /// <summary>Finds the drawn side that is nearest. A side to the left is the mirrored picture of one to the right.</summary>
    /// <param name="sides">The drawn sides in degrees, from 0 to 180.</param>
    /// <param name="degrees">How far the figure is turned.</param>
    /// <returns>Its number, and whether it is mirrored.</returns>
    public static (int Index, bool IsMirrored) Find(IReadOnlyList<float> sides, float degrees)
    {
        (int Index, bool IsMirrored) nearest = default;
        float smallestTurn = float.MaxValue;

        for (int index = 0; index < sides.Count; index++)
        {
            float turn = GetTurnBetween(sides[index], degrees);
            float mirroredTurn = GetTurnBetween(-sides[index], degrees);

            if (turn < smallestTurn)
            {
                (nearest, smallestTurn) = ((index, false), turn);
            }

            if (mirroredTurn < smallestTurn)
            {
                (nearest, smallestTurn) = ((index, true), mirroredTurn);
            }
        }

        return nearest;
    }

    private static float GetTurnBetween(float first, float second)
    {
        return MathF.Abs(MathF.IEEERemainder(first - second, FullTurn));
    }
}
