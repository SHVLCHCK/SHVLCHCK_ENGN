// 261228_code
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
        int start = 0;
        int end = FindNext(points, start);

        if (end >= points.Length)
        {
            return;
        }

        PieceMaker pieces = new(CreateLook(ribbon), ribbon.Layer, list);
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
                pieces.AddFan(turning, side, nextSide, way, point);
            }

            (corners, way, side, start, end) = (turning.After, nextWay, nextSide, end, next);
        }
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

    /// <summary>The two sides of a band at one place of its way.</summary>
    private readonly record struct BandCorners(Vector3 Left, Vector3 Right)
    {
        public static BandCorners At(in RibbonPoint point, Vector3 side)
        {
            Vector3 toLeft = side * (point.Width / 2f);
            return new BandCorners(point.Position + toLeft, point.Position - toLeft);
        }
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
    private readonly struct PieceMaker(PaintingInstance look, int layer, DrawList list)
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
            list.Add(piece, layer, isLit: false);
        }

        /// <summary>Fills the outer side of a sharp turn, from the end of one piece to the start of the next one.</summary>
        public void AddFan(in Turning turning, Vector3 side, Vector3 nextSide, Vector3 way, in RibbonPoint point)
        {
            float sign = turning.TurnsLeft ? -1f : 1f;
            Vector3 forward = Vector3.Normalize(way);
            float angle = MathF.Acos(Math.Clamp(Vector3.Dot(side, nextSide), -1f, 1f));
            int pieces = Math.Max((int)MathF.Ceiling(angle / MathF.PI * FanPiecesForHalfTurn), 1);
            BandCorners last = turning.Before;

            for (int piece = 1; piece <= pieces; piece++)
            {
                (float sine, float cosine) = MathF.SinCos(angle * piece / pieces);
                Vector3 outward = (side * sign * cosine) + (forward * sine);
                Vector3 outer = point.Position + (outward * point.Width / 2f);
                BandCorners next = piece == pieces
                    ? turning.After
                    : turning.TurnsLeft ? last with { Right = outer } : last with { Left = outer };
                Add(last, next, point.Color, point.Color);
                last = next;
            }
        }
    }
}
