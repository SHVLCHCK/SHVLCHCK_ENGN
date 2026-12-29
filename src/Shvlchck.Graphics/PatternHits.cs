// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>The places where a <see cref="PatternPainting"/> was hit a moment ago. A ripple spreads from each of them.</summary>
/// <remarks>It keeps up to <see cref="Most"/> of them. It is a value, so a copy has hits of its own.</remarks>
public record struct PatternHits
{
    /// <summary>The most hits at once. One more takes the place of the oldest.</summary>
    public const int Most = 8;

    private const uint LargestAge = (1 << 13) - 1;
    private const uint LargestPart = (1 << 9) - 1;
    private const int AgeBits = 13;
    private const int PartBits = 9;

    /// <summary>The highest bit says that there is a hit at all.</summary>
    private const uint IsThere = 1u << 31;

    private PackedFour first;
    private PackedFour second;

    /// <summary>Adds a hit.</summary>
    /// <param name="direction">
    /// Where it is, seen from the middle. On a ball, only its direction counts. On something flat, X and Y go from -1 to 1, from the left and the
    /// bottom to the right and the top.
    /// </param>
    /// <param name="age">How much of the time of the ripple is over, from 0 to 1.</param>
    /// <param name="isOnBall">Whether it is on a ball.</param>
    public void Add(Vector3 direction, float age, bool isOnBall)
    {
        Span<uint> hits =
        [
            first.First, first.Second, first.Third, first.Fourth, second.First, second.Second, second.Third, second.Fourth,
        ];
        uint oldest = 0;
        int place = 0;

        for (int index = 0; index < Most; index++)
        {
            uint hit = hits[index];

            if ((hit & IsThere) == 0)
            {
                place = index;
                break;
            }

            if ((hit & LargestAge) >= oldest)
            {
                oldest = hit & LargestAge;
                place = index;
            }
        }

        hits[place] = Pack(isOnBall ? Unfold(direction) : new Vector2(direction.X, direction.Y), age);
        first = new PackedFour(hits[0], hits[1], hits[2], hits[3]);
        second = new PackedFour(hits[4], hits[5], hits[6], hits[7]);
    }

    internal readonly (PackedFour First, PackedFour Second) GetPacked()
    {
        return (first, second);
    }

    private static uint Pack(Vector2 place, float age)
    {
        return IsThere
            | ToWhole(age, LargestAge)
            | (ToWhole((place.X + 1f) / 2f, LargestPart) << AgeBits)
            | (ToWhole((place.Y + 1f) / 2f, LargestPart) << (AgeBits + PartBits));
    }

    private static uint ToWhole(float part, uint largest)
    {
        return (uint)MathF.Round(Math.Clamp(part, 0f, 1f) * largest);
    }

    /// <summary>Lays a direction on a square: the front half of a ball is a diamond in its middle, and the corners are folded back.</summary>
    private static Vector2 Unfold(Vector3 direction)
    {
        float sum = MathF.Abs(direction.X) + MathF.Abs(direction.Y) + MathF.Abs(direction.Z);

        if (sum < 1e-6f)
        {
            return Vector2.Zero;
        }

        Vector2 place = new Vector2(direction.X, direction.Y) / sum;
        return direction.Z >= 0f
            ? place
            : new Vector2((1f - MathF.Abs(place.Y)) * Sign(place.X), (1f - MathF.Abs(place.X)) * Sign(place.Y));
    }

    private static float Sign(float value)
    {
        return value < 0f ? -1f : 1f;
    }
}

/// <summary>Four whole numbers that go to the graphics card together.</summary>
internal readonly record struct PackedFour(uint First, uint Second, uint Third, uint Fourth);
