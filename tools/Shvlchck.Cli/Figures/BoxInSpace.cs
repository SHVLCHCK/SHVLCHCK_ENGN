// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Cli.Figures;

/// <summary>Where a line of sight meets a box.</summary>
/// <param name="Nearness">How near it is to the viewer.</param>
/// <param name="Side">The way out of the side that it meets.</param>
/// <param name="ToEdge">How far the nearest edge of that side is.</param>
internal readonly record struct BoxHit(float Nearness, Vector3 Side, float ToEdge);

/// <summary>A box whose sides point forward, up and to the right of a figure.</summary>
/// <param name="Middle">Its middle.</param>
/// <param name="Half">Half its size.</param>
/// <param name="Color">Its color.</param>
internal readonly record struct BoxInSpace(Vector3 Middle, Vector3 Half, Color Color)
{
    private const int Axes = 3;
    private const float AlmostNothing = 1e-6f;

    public IEnumerable<Vector3> ListCorners()
    {
        for (int corner = 0; corner < 1 << Axes; corner++)
        {
            Vector3 sides = new((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
            yield return Middle + (Half * sides);
        }
    }

    /// <summary>Finds where the viewer sees the box along a line.</summary>
    /// <param name="start">A place on the line.</param>
    /// <param name="toward">The way along the line to the viewer.</param>
    /// <returns>Where it is, or null when the line misses the box.</returns>
    public BoxHit? Meet(Vector3 start, Vector3 toward)
    {
        float leaves = float.PositiveInfinity;
        float enters = float.NegativeInfinity;
        int sideAxis = 0;

        for (int axis = 0; axis < Axes; axis++)
        {
            float away = start[axis] - Middle[axis];

            if (MathF.Abs(toward[axis]) < AlmostNothing)
            {
                if (MathF.Abs(away) > Half[axis])
                {
                    return null;
                }

                continue;
            }

            float one = (-Half[axis] - away) / toward[axis];
            float other = (Half[axis] - away) / toward[axis];
            enters = MathF.Max(enters, MathF.Min(one, other));

            if (MathF.Max(one, other) < leaves)
            {
                leaves = MathF.Max(one, other);
                sideAxis = axis;
            }
        }

        if (enters > leaves)
        {
            return null;
        }

        Vector3 inside = Half - Vector3.Abs(start + (toward * leaves) - Middle);
        Vector3 side = Vector3.Zero;
        side[sideAxis] = MathF.Sign(toward[sideAxis]);
        inside[sideAxis] = float.PositiveInfinity;
        return new BoxHit(leaves, side, MathF.Min(inside.X, MathF.Min(inside.Y, inside.Z)));
    }
}
