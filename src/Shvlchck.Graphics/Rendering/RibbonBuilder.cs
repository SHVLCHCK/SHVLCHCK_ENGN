// 261230_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Makes a band out of pieces with four corners. Neighbors share their corners, so there is no gap and no seam between them.</summary>
/// <remarks>
/// In a sharp turn, the outer corner would be far away. So the outer side goes around the turn there in a round fan, which begins at the inner
/// corner. Nothing is painted twice, which could be seen in a band that is not solid.
/// </remarks>
internal static class RibbonBuilder
{
    /// <summary>A turn is sharp when the cosine of half its angle is below this. That is more than 60 degrees.</summary>
    private const float SharpTurn = 0.866f;

    /// <summary>How many pieces a fan has for half a turn around.</summary>
    private const int FanPiecesForHalfTurn = 10;

    /// <summary>The inner corner is at most so far from the middle, as a part of half the width. In half a turn around, it would have no end.</summary>
    private const float FarthestInnerCorner = 1.5f;

    /// <summary>Adds the pieces of a band to a list.</summary>
    /// <param name="ribbon">How it looks.</param>
    /// <param name="points">Its way.</param>
    /// <param name="camera">The camera, to which it shows its broad side.</param>
    /// <param name="list">Where the pieces go.</param>
    public static void Add(in Ribbon ribbon, ReadOnlySpan<RibbonPoint> points, in CameraPose camera, DrawList list)
    {
        PieceMaker pieces = new(CreateLook(ribbon), ribbon, list);
        Add(points, camera, ref pieces);
    }

    /// <summary>Adds the pieces of a band to wherever they go.</summary>
    /// <typeparam name="TPieces">A struct, so that nothing has to be made for each band.</typeparam>
    /// <param name="points">Its way.</param>
    /// <param name="camera">The camera, to which it shows its broad side.</param>
    /// <param name="pieces">What takes the pieces, in their order.</param>
    public static void Add<TPieces>(ReadOnlySpan<RibbonPoint> points, in CameraPose camera, ref TPieces pieces)
        where TPieces : struct, IBandPieces
    {
        int start = 0;
        int end = FindNext(points, start);

        if (end >= points.Length)
        {
            return;
        }

        Vector3 way = points[end].Position - points[start].Position;
        Vector3 side = FindSide(points[start].Position, points[end].Position, camera);
        BandCorners corners = BandCorners.At(points[start], side);

        while (true)
        {
            ref readonly RibbonPoint point = ref points[end];
            int next = FindNext(points, end);

            if (next >= points.Length)
            {
                pieces.Add(corners, BandCorners.At(point, side), points[start].Color, point.Color);
                return;
            }

            Vector3 nextWay = points[next].Position - point.Position;
            Vector3 nextSide = FindSide(point.Position, points[next].Position, camera);
            Turning turning = new(point, way, nextWay, side, nextSide);
            pieces.Add(corners, turning.Before, points[start].Color, point.Color);

            if (turning.IsSharp)
            {
                AddFan(ref pieces, turning, side, nextSide, way, point);
            }

            (corners, way, side, start, end) = (turning.After, nextWay, nextSide, end, next);
        }
    }

    /// <summary>Adds the pieces of a band between two ways to a list.</summary>
    /// <param name="ribbon">How it looks.</param>
    /// <param name="edges">Both ways.</param>
    /// <param name="camera">The camera, which decides whether pixels of the art are in straight rows.</param>
    /// <param name="list">Where the pieces go.</param>
    public static void Add(in Ribbon ribbon, ReadOnlySpan<RibbonEdge> edges, in CameraPose camera, DrawList list)
    {
        PaintingInstance look = CreateLook(ribbon);
        look.BottomLeft.W = PaintingInstance.BladePattern;
        PieceMaker pieces = new(look, ribbon, list);
        float pixelSize = camera.Eye is null ? ribbon.Look.PixelSize : 0f;

        for (int index = 0; index + 1 < edges.Length; index++)
        {
            RibbonEdge from = edges[index];
            RibbonEdge to = edges[index + 1];

            // Two edges at the same place have nothing between them.
            if (from.Inner == to.Inner && from.Outer == to.Outer)
            {
                continue;
            }

            if (pixelSize > 0f)
            {
                AddSquares(ref pieces, from, to, pixelSize);
            }
            else
            {
                pieces.Add(new BandCorners(from.Outer, from.Inner), new BandCorners(to.Outer, to.Inner), from.Color, to.Color);
            }
        }
    }

    /// <summary>Fills the outer side of a sharp turn, from the end of one piece to the start of the next one.</summary>
    private static void AddFan<TPieces>(
        ref TPieces pieces, in Turning turning, Vector3 side, Vector3 nextSide, Vector3 way, in RibbonPoint point)
        where TPieces : struct, IBandPieces
    {
        float sign = turning.TurnsLeft ? -1f : 1f;
        Vector3 forward = Vector3.Normalize(way);
        float angle = MathF.Acos(Math.Clamp(Vector3.Dot(side, nextSide), -1f, 1f));
        int count = Math.Max((int)MathF.Ceiling(angle / MathF.PI * FanPiecesForHalfTurn), 1);
        BandCorners last = turning.Before;

        for (int piece = 1; piece <= count; piece++)
        {
            (float sine, float cosine) = MathF.SinCos(angle * piece / count);
            Vector3 outward = (side * sign * cosine) + (forward * sine);
            Vector3 outer = point.Position + (outward * point.Width / 2f);
            BandCorners next = piece == count
                ? turning.After
                : turning.TurnsLeft ? last with { Right = outer } : last with { Left = outer };
            pieces.Add(last, next, point.Color, point.Color);
            last = next;
        }
    }

    /// <summary>Fills a piece between two edges with squares, one for each pixel of the art whose middle is in it.</summary>
    /// <remarks>The pixels of all art in a flat world are in the same rows. A middle is only in one of two neighbors.</remarks>
    /// <typeparam name="TSquares">A struct, so that nothing has to be made for each band.</typeparam>
    /// <param name="squares">What takes the squares.</param>
    /// <param name="from">The first edge.</param>
    /// <param name="to">The second edge.</param>
    /// <param name="pixelSize">How large a pixel of the art is.</param>
    public static void AddSquares<TSquares>(ref TSquares squares, in RibbonEdge from, in RibbonEdge to, float pixelSize)
        where TSquares : struct, IBandSquares
    {
        const int MostSquaresAcross = 512;
        Vector3 lowest = Vector3.Min(Vector3.Min(from.Inner, from.Outer), Vector3.Min(to.Inner, to.Outer)) / pixelSize;
        Vector3 highest = Vector3.Max(Vector3.Max(from.Inner, from.Outer), Vector3.Max(to.Inner, to.Outer)) / pixelSize;
        (int left, int bottom) = ((int)MathF.Round(lowest.X), (int)MathF.Round(lowest.Y));
        int right = Math.Min((int)MathF.Round(highest.X), left + MostSquaresAcross);
        int top = Math.Min((int)MathF.Round(highest.Y), bottom + MostSquaresAcross);

        for (int y = bottom; y < top; y++)
        {
            for (int x = left; x < right; x++)
            {
                Vector2 middle = new Vector2(x + 0.5f, y + 0.5f) * pixelSize;

                if (FindInPiece(middle, from, to) is Vector2 place)
                {
                    squares.AddSquare(new Vector3(middle, from.Outer.Z), pixelSize / 2f, place, Color.Blend(from.Color, to.Color, place.X));
                }
            }
        }
    }

    /// <summary>Gives how far from one edge to the next a place is, and how far from the inner way to the outer one, or null outside.</summary>
    private static Vector2? FindInPiece(Vector2 place, in RibbonEdge from, in RibbonEdge to)
    {
        Vector2 inner = ToFlat(from.Inner);
        Vector2 outer = ToFlat(from.Outer);
        Vector2 nextInner = ToFlat(to.Inner);
        Vector2 nextOuter = ToFlat(to.Outer);

        // Two triangles, as on the graphics card. The line between them belongs to the first one.
        if (FindShares(place, inner, outer, nextOuter) is Vector3 first && first.X >= 0f && first.Y >= 0f && first.Z > 0f)
        {
            return new Vector2(first.Z, first.Y + first.Z);
        }

        return FindShares(place, inner, nextInner, nextOuter) is Vector3 second && second.X > 0f && second.Y > 0f && second.Z >= 0f
            ? new Vector2(second.Y + second.Z, second.Z)
            : null;
    }

    /// <summary>Gives how much each corner of a triangle counts at a place, or null when the triangle has no area.</summary>
    private static Vector3? FindShares(Vector2 place, Vector2 first, Vector2 second, Vector2 third)
    {
        float area = Cross(second - first, third - first);

        if (area == 0f)
        {
            return null;
        }

        float shareOfSecond = Cross(place - first, third - first) / area;
        float shareOfThird = Cross(second - first, place - first) / area;
        return new Vector3(1f - shareOfSecond - shareOfThird, shareOfSecond, shareOfThird);
    }

    private static float Cross(Vector2 first, Vector2 second)
    {
        return (first.X * second.Y) - (first.Y * second.X);
    }

    private static Vector2 ToFlat(Vector3 place)
    {
        return new Vector2(place.X, place.Y);
    }

    /// <summary>Two places at the same spot have no direction between them, so the later one is left out.</summary>
    private static int FindNext(ReadOnlySpan<RibbonPoint> points, int from)
    {
        const float SmallestSquaredWay = 1e-10f;
        int next = from + 1;

        while (next < points.Length && Vector3.DistanceSquared(points[from].Position, points[next].Position) < SmallestSquaredWay)
        {
            next++;
        }

        return next;
    }

    /// <summary>Gives the direction to the left side of the band, straight across its way as the camera sees it.</summary>
    private static Vector3 FindSide(Vector3 from, Vector3 to, in CameraPose camera)
    {
        const float SmallestSquaredLength = 1e-12f;
        Vector3 view = camera.Eye is Vector3 eye ? ((from + to) / 2f) - eye : camera.Forward;
        Vector3 side = Vector3.Cross(view, to - from);

        // A band that flies straight at the camera has no side. Any one is right then.
        return side.LengthSquared() < SmallestSquaredLength ? camera.Up : Vector3.Normalize(side);
    }

    private static PaintingInstance CreateLook(in Ribbon ribbon)
    {
        PaintingLook look = ribbon.Look;

        return new PaintingInstance
        {
            BottomLeft = new Vector4(0f, 0f, 0f, PaintingInstance.BandPattern),
            Area = new Vector4(0f, -1f, 1f, 1f),
            Blocks = new Vector4(1f, 1f, 0f, look.ColorSteps),
            Look = new Vector4(ribbon.Heat, 0f, 0f, 0f),
            Shine = new Vector4(ribbon.Brightness, ribbon.Halo, look.HasHardEdges ? 1f : 0f, ribbon.LightCover),
            HotColor = PackedColor.From(ribbon.HotColor),
        };
    }

    /// <summary>Where the corners are at a place at which the band turns.</summary>
    private readonly struct Turning
    {
        public Turning(in RibbonPoint point, Vector3 way, Vector3 nextWay, Vector3 side, Vector3 nextSide)
        {
            float half = point.Width / 2f;
            float cosine = MathF.Sqrt(MathF.Max((1f + Vector3.Dot(side, nextSide)) / 2f, 0f));
            IsSharp = cosine < SharpTurn;
            TurnsLeft = Vector3.Dot(way, nextSide) < 0f;

            if (!IsSharp)
            {
                // The corners lie between the two directions and a little farther out, so that the band stays as wide.
                Vector3 between = Vector3.Normalize(side + nextSide) / cosine;
                Before = BandCorners.At(point, between);
                After = Before;
                return;
            }

            // The inner corner lies on both pieces, so it must not be beyond the end of the shorter one.
            Vector3 back = Vector3.Normalize(Vector3.Normalize(nextWay) - Vector3.Normalize(way));
            float shorter = MathF.Sqrt(MathF.Min(way.LengthSquared(), nextWay.LengthSquared()));
            float farthest = MathF.Min(half * FarthestInnerCorner, shorter);
            Inner = point.Position + (back * MathF.Min(half / MathF.Max(cosine, 0.001f), farthest));

            Before = BandCorners.At(point, side);
            After = BandCorners.At(point, nextSide);
            Before = TurnsLeft ? Before with { Left = Inner } : Before with { Right = Inner };
            After = TurnsLeft ? After with { Left = Inner } : After with { Right = Inner };
        }

        public bool IsSharp { get; }

        public bool TurnsLeft { get; }

        /// <summary>The corner that both pieces share in a sharp turn.</summary>
        public Vector3 Inner { get; }

        /// <summary>The end of the piece before the turn.</summary>
        public BandCorners Before { get; }

        /// <summary>The start of the piece after it.</summary>
        public BandCorners After { get; }
    }

    /// <summary>Puts pieces of one band into the list.</summary>
    private readonly struct PieceMaker(PaintingInstance look, Ribbon ribbon, DrawList list) : IBandPieces, IBandSquares
    {
        public void Add(in BandCorners start, in BandCorners end, Color startColor, Color endColor)
        {
            PaintingInstance piece = look;
            piece.BottomLeft = new Vector4(start.Right, look.BottomLeft.W);
            piece.BottomRight = new Vector4(end.Right, 0f);
            piece.TopLeft = new Vector4(start.Left, 0f);
            piece.TopRight = new Vector4(end.Left, 0f);
            piece.Color = PackedColor.From(startColor);
            piece.GlowColor = PackedColor.From(endColor);
            list.Add(piece, ribbon.Layer, isLit: false, isBelowOthers: ribbon.IsBelowOthers);
        }

        public void AddSquare(Vector3 middle, float halfSize, Vector2 place, Color color)
        {
            PaintingInstance square = look;
            square.BottomLeft = new Vector4(middle.X - halfSize, middle.Y - halfSize, middle.Z, look.BottomLeft.W);
            square.BottomRight = new Vector4(middle.X + halfSize, middle.Y - halfSize, middle.Z, 0f);
            square.TopLeft = new Vector4(middle.X - halfSize, middle.Y + halfSize, middle.Z, 0f);
            square.TopRight = new Vector4(middle.X + halfSize, middle.Y + halfSize, middle.Z, 0f);

            // All of a square has the same color, so all its corners show the same place of the band.
            float across = (place.Y * 2f) - 1f;
            square.Area = new Vector4(place.X, across, place.X, across);
            square.Shine.Z = 1f;
            square.Color = PackedColor.From(color);
            square.GlowColor = square.Color;
            list.Add(square, ribbon.Layer, isLit: false, isBelowOthers: ribbon.IsBelowOthers);
        }
    }
}

/// <summary>The two sides of a band at one place of its way.</summary>
internal readonly record struct BandCorners(Vector3 Left, Vector3 Right)
{
    public static BandCorners At(in RibbonPoint point, Vector3 side)
    {
        Vector3 toLeft = side * (point.Width / 2f);
        return new BandCorners(point.Position + toLeft, point.Position - toLeft);
    }
}

/// <summary>Takes the pieces of a band, one after the other along its way.</summary>
internal interface IBandPieces
{
    void Add(in BandCorners start, in BandCorners end, Color startColor, Color endColor);
}

/// <summary>Takes the pixels of the art that fill a piece of a band.</summary>
internal interface IBandSquares
{
    /// <param name="middle">The middle of the pixel.</param>
    /// <param name="halfSize">Half of its size.</param>
    /// <param name="place">How far it is from the first edge to the second one, and from the inner way to the outer one, from 0 to 1.</param>
    /// <param name="color">The color of the band there.</param>
    void AddSquare(Vector3 middle, float halfSize, Vector2 place, Color color);
}
