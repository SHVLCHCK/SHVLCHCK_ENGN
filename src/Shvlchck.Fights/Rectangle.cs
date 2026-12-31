// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>A rectangle whose sides are level and upright, such as the body of a fighter.</summary>
/// <param name="Lowest">The lower left corner.</param>
/// <param name="Highest">The upper right corner.</param>
internal readonly record struct Rectangle(Vector2 Lowest, Vector2 Highest)
{
    public static Rectangle OfBody(Vector2 feet, Vector2 size)
    {
        float halfWidth = size.X / 2f;
        return new Rectangle(new Vector2(feet.X - halfWidth, feet.Y), new Vector2(feet.X + halfWidth, feet.Y + size.Y));
    }

    public Rectangle Grow(float around)
    {
        Vector2 more = new(around, around);
        return new Rectangle(Lowest - more, Highest + more);
    }

    public bool Overlaps(Rectangle other)
    {
        return Lowest.X <= other.Highest.X && other.Lowest.X <= Highest.X && Lowest.Y <= other.Highest.Y && other.Lowest.Y <= Highest.Y;
    }

    /// <summary>Finds the place in the rectangle that is nearest to another place.</summary>
    public Vector2 FindNearest(Vector2 place)
    {
        return new Vector2(
            MathF.Min(MathF.Max(place.X, Lowest.X), Highest.X), MathF.Min(MathF.Max(place.Y, Lowest.Y), Highest.Y));
    }
}
