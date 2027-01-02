// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>Draws the pieces of something that goes on over the tiles of a map, such as a fence.</summary>
/// <remarks>
/// Each piece is drawn as a part of a long fence and then cut, so what comes to a border always fits what begins there, with its lines. To the right and the
/// left the cut is the side of the tile. Up and down it is a level line a little higher, because whatever is high covers a part of the tile behind it: below
/// that line is everything that goes to the sides, and above it the next piece goes on.
/// </remarks>
internal static class CartoonMapRows
{
    private const int HalfTile = CartoonMapView.PixelsPerTile / 2;

    /// <summary>A piece goes on so far below the cut, where the next one covers it. So no ground shows between them.</summary>
    private const int Overlap = 3;

    /// <summary>The names of the sides, in the order in which the role of a piece has them.</summary>
    private static readonly (Side Side, string Name, int Columns, int Rows)[] Sides =
    [
        (Side.Up, "up", 0, 1), (Side.Right, "right", 1, 0), (Side.Down, "down", 0, -1), (Side.Left, "left", -1, 0),
    ];

    private static readonly Matrix4x4 MirrorToLeft = Matrix4x4.CreateScale(1f, 1f, -1f);
    private static readonly Matrix4x4 MirrorToViewer = Matrix4x4.CreateScale(-1f, 1f, 1f);

    [Flags]
    private enum Side
    {
        None = 0,
        Up = 1,
        Right = 2,
        Down = 4,
        Left = 8,
        All = Up | Right | Down | Left,
    }

    /// <summary>Draws the sixteen pieces and the gates.</summary>
    /// <param name="row">What the file says about the fence.</param>
    /// <param name="parts">Its shapes.</param>
    /// <param name="colors">The colors.</param>
    /// <returns>Each piece under its role.</returns>
    /// <exception cref="CartoonFileException">Thrown when a shape is missing or has a mistake.</exception>
    public static IReadOnlyList<KeyValuePair<string, CartoonMapPicture>> Draw(
        CartoonMapRow row, IReadOnlyDictionary<string, CartoonPart> parts, CartoonColorsFile colors)
    {
        IEnumerable<(string Role, Func<CartoonMapPicture> Draw)> pieces =
        [
            .. Enumerable.Range(0, (int)Side.All + 1).Select(sides => (GetRole((Side)sides), (Func<CartoonMapPicture>)(() => DrawPiece(row, parts, colors, (Side)sides)))),
            .. (row.Gates ?? new Dictionary<string, CartoonMapGate>()).Select(gate => (gate.Key, (Func<CartoonMapPicture>)(() => DrawGate(row, parts, colors, gate.Value)))),
        ];
        return [.. pieces.AsParallel().AsOrdered().Select(piece => KeyValuePair.Create(piece.Role, piece.Draw()))];
    }

    private static string GetRole(Side sides)
    {
        return sides == Side.None ? "alone" : string.Join('-', Sides.Where(side => sides.HasFlag(side.Side)).Select(side => side.Name));
    }

    private static CartoonMapPicture DrawPiece(CartoonMapRow row, IReadOnlyDictionary<string, CartoonPart> parts, CartoonColorsFile colors, Side sides)
    {
        CartoonMapParts shapes = new(parts, colors);
        return DrawTile(row, shapes, [.. CreateTile(row, shapes, sides, 0, 0)], sides, new CartoonMapThing { Parts = [] });
    }

    private static CartoonMapPicture DrawGate(CartoonMapRow row, IReadOnlyDictionary<string, CartoonPart> parts, CartoonColorsFile colors, CartoonMapGate gate)
    {
        CartoonMapParts shapes = new(parts, colors);
        Side sides = gate.IsFromSide == true ? Side.Up | Side.Down : Side.Right | Side.Left;
        return DrawTile(row, shapes, [.. shapes.Create(gate.Parts, Matrix4x4.Identity)], sides, new CartoonMapThing { Parts = gate.Parts });
    }

    /// <summary>Draws a tile with its neighbors, and keeps what belongs to the tile.</summary>
    private static CartoonMapPicture DrawTile(CartoonMapRow row, CartoonMapParts shapes, SolidCartoonPart[] own, Side sides, CartoonMapThing thing)
    {
        int cutAbove = FindCut(row);
        int halfWidth = (int)MathF.Ceiling((row.HalfWidth * CartoonMapView.PixelsPerUnit) + CartoonMapView.Look.Lines.Outside) + 1;
        PixelWindow window = FindWindow([.. own, .. CreateNeighbors(row, shapes, Side.All)]);
        CartoonDrawing drawing = Paint([.. own, .. CreateNeighbors(row, shapes, sides)], window);
        CartoonPicture line = drawing.Line.Keep(IsOfTile);
        CartoonPicture inside = drawing.Inside.Keep(IsOfTile);

        if (sides.HasFlag(Side.Down))
        {
            // The next piece covers what is below the cut. Where it has gaps, this tile shows, and not the neighbor that is missing if a gate is there.
            CartoonDrawing withoutNext = Paint([.. own, .. CreateNeighbors(row, shapes, sides & ~Side.Down)], window);
            line = line.Keep(IsAboveCut).Cover(withoutNext.Line.Keep((x, y) => IsOfTile(x, y) && !IsAboveCut(x, y)));
            inside = inside.Keep(IsAboveCut).Cover(withoutNext.Inside.Keep((x, y) => IsOfTile(x, y) && !IsAboveCut(x, y)));
        }

        return CartoonMapThings.Finish(KeepShadow(drawing.Shadow!, sides), line, inside, thing);

        bool IsOfTile(int x, int y)
        {
            return (x < HalfTile || !sides.HasFlag(Side.Right))
                && (x >= -HalfTile || !sides.HasFlag(Side.Left))
                && (y >= -HalfTile - cutAbove || Math.Abs(x) > halfWidth || !sides.HasFlag(Side.Up));
        }

        bool IsAboveCut(int x, int y)
        {
            return y < HalfTile - cutAbove + Overlap;
        }
    }

    /// <summary>A shadow lies on the ground, so each tile has its own part of it. Two over each other would be too dark.</summary>
    private static CartoonPicture KeepShadow(CartoonPicture shadow, Side sides)
    {
        return shadow.Keep((x, y) =>
            (x < HalfTile || !sides.HasFlag(Side.Right))
            && (x >= -HalfTile || !sides.HasFlag(Side.Left))
            && (y >= -HalfTile || !sides.HasFlag(Side.Up))
            && (y < HalfTile || !sides.HasFlag(Side.Down)));
    }

    /// <summary>Finds how many pixels above the side of a tile the cut is. Everything that goes to the right or the left is below it.</summary>
    private static int FindCut(CartoonMapRow row)
    {
        float top = ((row.Height * CartoonMapView.SeenHeight) + (row.HalfWidth * CartoonMapView.SeenDepth)) * CartoonMapView.PixelsPerUnit;
        return Math.Max((int)MathF.Ceiling(top + CartoonMapView.Look.Lines.Outside) + 1 - HalfTile, 0);
    }

    private static CartoonDrawing Paint(IReadOnlyList<SolidCartoonPart> shapes, PixelWindow window)
    {
        return new CartoonPainter(CartoonMapView.Look, CartoonMapView.Sight, shapes).Draw(window);
    }

    private static PixelWindow FindWindow(IEnumerable<SolidCartoonPart> shapes)
    {
        // The lines are not complete at the edge of what is drawn, and the last pixels are cut off again.
        const int Margin = 24;
        int height = (int)MathF.Ceiling(shapes.Max(shape => shape.Shape.Bounds.Center.Y + shape.Shape.Bounds.Radius) * CartoonMapView.PixelsPerUnit);
        int left = -HalfTile - Margin;
        int top = -HalfTile - height - Margin;
        return new PixelWindow(left, top, HalfTile + (height / 2) + (2 * Margin) - left, HalfTile + (2 * Margin) - top);
    }

    /// <summary>One more tile on each side is enough, because nothing throws a shadow farther than that. Only behind a tile, two can be seen above it.</summary>
    private static IEnumerable<SolidCartoonPart> CreateNeighbors(CartoonMapRow row, CartoonMapParts shapes, Side sides)
    {
        foreach ((Side side, _, int columns, int rows) in Sides.Where(side => sides.HasFlag(side.Side)))
        {
            Side both = columns == 0 ? Side.Up | Side.Down : Side.Right | Side.Left;

            for (int tile = 1; tile <= (side == Side.Up ? 2 : 1); tile++)
            {
                foreach (SolidCartoonPart shape in CreateTile(row, shapes, both, columns * tile, rows * tile))
                {
                    yield return shape;
                }
            }
        }
    }

    private static IEnumerable<SolidCartoonPart> CreateTile(CartoonMapRow row, CartoonMapParts shapes, Side sides, int columns, int rows)
    {
        Matrix4x4 move = CartoonMapView.MoveByTiles(columns, rows);
        return
        [
            .. Create(row.Middle, Matrix4x4.Identity, "middle"),
            .. sides.HasFlag(Side.Right) ? Create(row.Right, Matrix4x4.Identity, "right") : [],
            .. sides.HasFlag(Side.Left) ? Create(row.Left ?? row.Right, row.Left is null ? MirrorToLeft : Matrix4x4.Identity, "left") : [],
            .. sides.HasFlag(Side.Up) ? Create(row.Up, Matrix4x4.Identity, "up") : [],
            .. sides.HasFlag(Side.Down) ? Create(row.Down ?? row.Up, row.Down is null ? MirrorToViewer : Matrix4x4.Identity, "down") : [],
        ];

        IEnumerable<SolidCartoonPart> Create(IReadOnlyList<string> names, Matrix4x4 mirror, string side)
        {
            return shapes.Create(names, mirror * move, $"{side} {columns} {rows}");
        }
    }
}
