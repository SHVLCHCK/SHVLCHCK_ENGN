// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Floating;

/// <summary>Where a body takes up room in the water. It consists of balls and boxes, which can differ a little from what the body hits with.</summary>
/// <remarks>
/// What is far from the middle turns a body with the waves. A shape whose middle is above the middle of the body keeps it upright, as the
/// heavy keel of a boat does.
/// </remarks>
public sealed class FloatShape
{
    /// <summary>Boxes are cut into so many pieces along each side at most.</summary>
    private const int MostPiecesPerSide = 6;

    private readonly FloatPart[] parts;

    private FloatShape(FloatPart[] parts)
    {
        this.parts = parts;
        Volume = parts.Sum(part => part.Volume);
    }

    /// <summary>Gets how much room it takes, in cubes with sides of one unit.</summary>
    public float Volume { get; }

    internal ReadOnlySpan<FloatPart> Parts => parts;

    /// <summary>Makes a ball.</summary>
    /// <param name="radius">The distance from its middle to its surface.</param>
    /// <param name="place">Where its middle is, seen from the middle of the body.</param>
    /// <returns>The shape.</returns>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    public static FloatShape CreateBall(float radius, Vector3 place = default)
    {
        NumberCheck.ThrowIfNotAboveZero(radius, nameof(radius));
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        return new FloatShape([new FloatPart(place, radius, 4f / 3f * MathF.PI * radius * radius * radius, IsRound: true)]);
    }

    /// <summary>Makes a box. It is cut into pieces, so that a wave can lift one side of it.</summary>
    /// <param name="size">Its width (X), height (Y) and depth (Z).</param>
    /// <param name="place">Where its middle is, seen from the middle of the body.</param>
    /// <returns>The shape.</returns>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    public static FloatShape CreateBox(Vector3 size, Vector3 place = default)
    {
        NumberCheck.ThrowIfNotAboveZero(size.X, nameof(size));
        NumberCheck.ThrowIfNotAboveZero(size.Y, nameof(size));
        NumberCheck.ThrowIfNotAboveZero(size.Z, nameof(size));
        NumberCheck.ThrowIfNotFinite(place, nameof(place));

        // Two pieces are the least that can turn a box. Long sides have more, so that they follow a wave.
        float shortest = MathF.Min(size.X, MathF.Min(size.Y, size.Z));
        (int across, int up, int along) = (CountPieces(size.X, shortest), CountPieces(size.Y, shortest), CountPieces(size.Z, shortest));
        Vector3 piece = size / new Vector3(across, up, along);

        // A piece can lie on any side, so its reach is that of a cube that is as large.
        float volume = piece.X * piece.Y * piece.Z;
        float reach = MathF.Cbrt(volume) / 2f;
        List<FloatPart> parts = [];

        for (int x = 0; x < across; x++)
        {
            for (int y = 0; y < up; y++)
            {
                for (int z = 0; z < along; z++)
                {
                    Vector3 middle = place - (size / 2f) + (piece * new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));
                    parts.Add(new FloatPart(middle, reach, volume, IsRound: false));
                }
            }
        }

        return new FloatShape([.. parts]);
    }

    /// <summary>Makes a round bar that lies along X, such as a log.</summary>
    /// <param name="length">How long it is.</param>
    /// <param name="radius">The distance from its middle line to its side.</param>
    /// <param name="place">Where its middle is, seen from the middle of the body.</param>
    /// <returns>The shape.</returns>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    public static FloatShape CreateBar(float length, float radius, Vector3 place = default)
    {
        NumberCheck.ThrowIfNotAboveZero(length, nameof(length));
        NumberCheck.ThrowIfNotAboveZero(radius, nameof(radius));
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        int count = Math.Clamp((int)MathF.Round(length / (radius * 2f)), 2, MostPiecesPerSide);
        float volume = MathF.PI * radius * radius * length / count;
        FloatPart[] parts = new FloatPart[count];

        for (int index = 0; index < count; index++)
        {
            float along = (((index + 0.5f) / count) - 0.5f) * length;
            parts[index] = new FloatPart(place + new Vector3(along, 0f, 0f), radius, volume, IsRound: true);
        }

        return new FloatShape(parts);
    }

    /// <summary>Puts several shapes together, such as the two hulls of a raft.</summary>
    /// <param name="shapes">The shapes. Where they overlap, the room counts twice.</param>
    /// <returns>One shape.</returns>
    /// <exception cref="ArgumentException">Thrown when there are none.</exception>
    public static FloatShape Combine(params ReadOnlySpan<FloatShape> shapes)
    {
        if (shapes.IsEmpty)
        {
            throw new ArgumentException("There are no shapes to put together.", nameof(shapes));
        }

        List<FloatPart> parts = [];

        foreach (FloatShape shape in shapes)
        {
            parts.AddRange(shape.parts);
        }

        return new FloatShape([.. parts]);
    }

    private static int CountPieces(float length, float shortest)
    {
        return Math.Clamp((int)MathF.Round(length / shortest) + 1, 2, MostPiecesPerSide);
    }
}

/// <summary>One piece of a <see cref="FloatShape"/>.</summary>
/// <param name="Place">Its middle, seen from the middle of the body.</param>
/// <param name="Reach">How far it reaches above and below its middle.</param>
/// <param name="Volume">How much room it takes.</param>
/// <param name="IsRound">Whether it is a ball, which has more room in its middle than at its top and bottom.</param>
internal readonly record struct FloatPart(Vector3 Place, float Reach, float Volume, bool IsRound)
{
    /// <summary>Gives which part of the room is below the water, from 0 to 1.</summary>
    /// <param name="depth">How far below the surface the middle is. Above it, this is below 0.</param>
    public float FindShareInWater(float depth)
    {
        float part = Math.Clamp(depth / Reach, -1f, 1f);
        return IsRound ? (2f + (3f * part) - (part * part * part)) / 4f : (1f + part) / 2f;
    }
}
