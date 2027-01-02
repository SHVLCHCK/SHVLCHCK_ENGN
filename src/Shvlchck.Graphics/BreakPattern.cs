// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics.Breaking;

namespace Shvlchck.Graphics;

/// <summary>How something flat falls into pieces, such as a sprite. Each place of it belongs to exactly one piece.</summary>
/// <remarks>
/// Make it once, for example for each figure that can break, and call <see cref="Break"/> when that happens. This makes no garbage. Then draw
/// the figure once for each piece with a <see cref="BrokenPiece"/>. All pieces together, before they move, are exactly the whole figure.
/// </remarks>
public sealed class BreakPattern
{
    /// <summary>The most pieces that something can have.</summary>
    public const int MostPieces = 32;

    /// <summary>A line cuts at most one corner of a piece and gives two, so the box with four corners never gets more than this.</summary>
    private const int MostCorners = MostPieces + 4;

    private readonly Vector2[] seeds = new Vector2[MostPieces];
    private readonly PieceShape[] shapes = new PieceShape[MostPieces];
    private Vector2[] corners = new Vector2[MostCorners];
    private Vector2[] cutCorners = new Vector2[MostCorners];

    /// <summary>Gets how many pieces there are, or 0 before the first <see cref="Break"/>. A piece at the edge can be empty.</summary>
    public int Count { get; private set; }

    /// <summary>Gets what it is made of.</summary>
    public BreakMaterial Material { get; private set; }

    /// <summary>Gets the place of the hit, seen from the middle of the thing.</summary>
    public Vector2 Hit { get; private set; }

    /// <summary>Gets the width and height of the thing.</summary>
    public Vector2 Size { get; private set; }

    /// <summary>Gets a number that is different for each time that something breaks.</summary>
    internal float Chance { get; private set; }

    /// <summary>How ragged the pieces are, in units of the world.</summary>
    internal float Raggedness { get; private set; }

    /// <summary>How much less a way up counts than one to the side. Below 1, the pieces are higher than wide.</summary>
    internal float HeightWeight { get; private set; } = 1f;

    internal ReadOnlySpan<Vector2> Seeds => seeds.AsSpan(0, Count);

    /// <summary>Works out new pieces. The same numbers always give the same ones.</summary>
    /// <param name="material">What the thing is made of.</param>
    /// <param name="size">Its width and height, in units of the world.</param>
    /// <param name="hit">Where it was hit, seen from its middle. The pieces of glass are smallest there.</param>
    /// <param name="seed">A number from 0 to 1 that makes these pieces different from others.</param>
    /// <param name="mostPieces">How many pieces there are at most, from 2 to <see cref="MostPieces"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the size is not above 0, or the number of pieces is outside of its range.</exception>
    /// <exception cref="ArgumentException">Thrown when another number is not an ordinary one.</exception>
    public void Break(BreakMaterial material, Vector2 size, Vector2 hit, float seed, int mostPieces = 24)
    {
        NumberCheck.ThrowIfNotAboveZero(size.X, nameof(size));
        NumberCheck.ThrowIfNotAboveZero(size.Y, nameof(size));
        NumberCheck.ThrowIfNotFinite(hit, nameof(hit));
        NumberCheck.ThrowIfNotFinite(seed, nameof(seed));
        ArgumentOutOfRangeException.ThrowIfLessThan(mostPieces, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(mostPieces, MostPieces);

        Material = material;
        Size = size;
        Hit = Vector2.Clamp(hit, -size / 2f, size / 2f);
        Chance = seed;
        Raggedness = BreakSeeds.FindRaggedness(material) * MathF.Min(size.X, size.Y);
        HeightWeight = BreakSeeds.FindHeightWeight(material, isSolid: false);
        Count = BreakSeeds.Place(seeds, material, size, Hit, seed, mostPieces, isSolid: false);

        for (int index = 0; index < Count; index++)
        {
            shapes[index] = MeasurePiece(index);
        }
    }

    /// <summary>Gives the middle of a piece, seen from the middle of the thing. The piece turns around it.</summary>
    public Vector2 GetCenter(int piece)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)piece, (uint)Count, nameof(piece));
        return shapes[piece].Center;
    }

    /// <summary>Gives how large a piece is, in square units of the world. An empty piece has 0.</summary>
    public float GetArea(int piece)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)piece, (uint)Count, nameof(piece));
        return shapes[piece].Area;
    }

    /// <summary>Gives how far it is from the middle of a piece to its farthest corner.</summary>
    internal float GetReach(int piece)
    {
        return shapes[piece].Reach + Raggedness;
    }

    /// <summary>Cuts everything off the box that is nearer to the seed of another piece.</summary>
    private PieceShape MeasurePiece(int piece)
    {
        Vector2 half = Size / 2f;
        corners[0] = new Vector2(-half.X, -half.Y);
        corners[1] = new Vector2(half.X, -half.Y);
        corners[2] = new Vector2(half.X, half.Y);
        corners[3] = new Vector2(-half.X, half.Y);
        int count = 4;
        Vector2 weights = new(1f, HeightWeight * HeightWeight);

        for (int other = 0; other < Count && count > 0; other++)
        {
            if (other != piece)
            {
                Vector2 toOther = (seeds[other] - seeds[piece]) * weights;
                float border = Vector2.Dot(toOther, (seeds[other] + seeds[piece]) / 2f);
                count = CutOff(count, toOther, border);
            }
        }

        return PieceShape.Measure(corners.AsSpan(0, count));
    }

    /// <summary>Keeps the part of the corners on the near side of a line, and gives how many corners that has.</summary>
    private int CutOff(int count, Vector2 direction, float border)
    {
        int kept = 0;

        for (int index = 0; index < count; index++)
        {
            Vector2 from = corners[index];
            Vector2 to = corners[(index + 1) % count];
            float fromSide = Vector2.Dot(from, direction) - border;
            float toSide = Vector2.Dot(to, direction) - border;

            if (fromSide <= 0f)
            {
                cutCorners[kept++] = from;
            }

            if ((fromSide < 0f && toSide > 0f) || (fromSide > 0f && toSide < 0f))
            {
                cutCorners[kept++] = Vector2.Lerp(from, to, fromSide / (fromSide - toSide));
            }
        }

        (corners, cutCorners) = (cutCorners, corners);
        return kept;
    }

    /// <summary>What a game needs to know to let a piece fly.</summary>
    /// <param name="Center">Its middle.</param>
    /// <param name="Area">How large it is.</param>
    /// <param name="Reach">How far its farthest corner is away from the middle.</param>
    private readonly record struct PieceShape(Vector2 Center, float Area, float Reach)
    {
        public static PieceShape Measure(ReadOnlySpan<Vector2> corners)
        {
            float doubleArea = 0f;
            Vector2 sum = Vector2.Zero;

            for (int index = 0; index < corners.Length; index++)
            {
                Vector2 from = corners[index];
                Vector2 to = corners[(index + 1) % corners.Length];
                float part = (from.X * to.Y) - (from.Y * to.X);
                doubleArea += part;
                sum += (from + to) * part;
            }

            if (doubleArea <= 0.0000001f)
            {
                return default;
            }

            Vector2 center = sum / (3f * doubleArea);
            float reach = 0f;

            foreach (Vector2 corner in corners)
            {
                reach = MathF.Max(reach, Vector2.Distance(center, corner));
            }

            return new PieceShape(center, doubleArea / 2f, reach);
        }
    }
}
