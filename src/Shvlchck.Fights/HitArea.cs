// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>The shapes in which an attack can be shown on the ground. They are those of the warning areas in the library of effects.</summary>
public enum HitAreaShape
{
    /// <summary>A whole circle around <see cref="HitArea.Place"/>.</summary>
    Circle,

    /// <summary>A slice of a circle with its tip at <see cref="HitArea.Place"/>.</summary>
    Slice,

    /// <summary>A straight strip that begins at <see cref="HitArea.Place"/>.</summary>
    Strip,
}

/// <summary>An area that an attack hits or will hit, for a warning on the ground.</summary>
/// <param name="Shape">Its shape.</param>
/// <param name="Place">The middle of a circle, the tip of a slice, or the middle of the side at which a strip begins, in tiles.</param>
/// <param name="Direction">Where it points, one tile long. A circle looks the same in every direction.</param>
/// <param name="Tiles">How far it reaches from its place.</param>
/// <param name="TilesWide">How wide a strip is. It is 0 for the others.</param>
/// <param name="Degrees">How far a slice is open. It is 360 for a circle and 0 for a strip.</param>
public readonly record struct HitArea(HitAreaShape Shape, Vector2 Place, Vector2 Direction, float Tiles, float TilesWide, float Degrees)
{
    /// <summary>
    /// Gets whether this is only a piece of the way through the air of a jump. The pieces cover each other, and the place where the jump ends
    /// comes after them as an area of its own. So a picture is easier to read when it shows the pieces as a row of dots, and only the end as a
    /// whole warning.
    /// </summary>
    public bool IsWayOfJump { get; init; }

    internal static HitArea Circle(Vector2 middle, float tiles)
    {
        return new HitArea(HitAreaShape.Circle, middle, new Vector2(1f, 0f), tiles, TilesWide: 0f, Degrees: 360f);
    }

    internal static HitArea Strip(Vector2 begin, Vector2 direction, float tiles, float tilesWide)
    {
        return new HitArea(HitAreaShape.Strip, begin, direction, tiles, tilesWide, Degrees: 0f);
    }

    internal static HitArea OfRectangle(Rectangle rectangle)
    {
        Vector2 size = rectangle.Highest - rectangle.Lowest;
        return Strip(new Vector2(rectangle.Lowest.X, rectangle.Lowest.Y + (size.Y / 2f)), new Vector2(1f, 0f), size.X, size.Y);
    }
}
