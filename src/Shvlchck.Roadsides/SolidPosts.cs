// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>Makes the triangles of an upright post with six sides and a flat top.</summary>
internal static class SolidPosts
{
    private const int Sides = 6;

    /// <summary>The post begins below the ground, so that there is no gap under it on a slope.</summary>
    private const float Depth = 1f;

    public static IEnumerable<LandTriangle> Create(StandingThing thing, SolidPart solid)
    {
        Vector3[] bottom = new Vector3[Sides];
        Vector3[] top = new Vector3[Sides];

        for (int side = 0; side < Sides; side++)
        {
            (float sine, float cosine) = MathF.SinCos(MathF.Tau * side / Sides);
            Vector3 corner = thing.Foot + Vector3.Transform(new Vector3(cosine, 0f, -sine) * solid.Width * thing.Size / 2f, thing.Rotation);
            bottom[side] = corner - (Vector3.UnitY * Depth);
            top[side] = corner + (Vector3.UnitY * thing.Height);
        }

        for (int side = 0; side < Sides; side++)
        {
            int next = (side + 1) % Sides;
            yield return Create(bottom[side], bottom[next], top[next]);
            yield return Create(bottom[side], top[next], top[side]);

            if (side is > 0 and < Sides - 1)
            {
                yield return Create(top[0], top[side], top[next]);
            }
        }

        LandTriangle Create(Vector3 first, Vector3 second, Vector3 third)
        {
            return new LandTriangle(first, second, third, solid.Surface, IsDark: false);
        }
    }
}
