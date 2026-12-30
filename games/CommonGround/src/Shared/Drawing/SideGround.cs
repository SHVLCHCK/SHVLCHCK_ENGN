// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>The contents of <c>side/ground.json</c>: where the pictures of the ground and the things are.</summary>
internal sealed record SideGroundFile
{
    public const string FileName = "side/ground.json";

    public static DataFormat<SideGroundFile> Format { get; } = new(
        "side-ground", version: 1, "Where the pictures of the ground and the things are.", FrameJson.Default.SideGroundFile);

    [DataValue("The picture with all pieces.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How many pixels a tile is wide and high.", Minimum = 4, Maximum = 256)]
    public required int PixelsPerTile { get; init; }

    [DataValue("The pieces for each shape of a tile.")]
    public required IReadOnlyDictionary<string, ShapePieces> Shapes { get; init; }

    [DataValue("The wall at the left side of the ground.")]
    public required GroundPiece Left { get; init; }

    [DataValue("The wall at the right side.")]
    public required GroundPiece Right { get; init; }

    [DataValue("The grass that hangs over the edge at the left side.")]
    public required GroundPiece TopLeftEnd { get; init; }

    [DataValue("The grass that hangs over the edge at the right side.")]
    public required GroundPiece TopRightEnd { get; init; }

    [DataValue("Plants and other things that only look nice, by their marks of the map.")]
    public required IReadOnlyDictionary<string, GroundPiece> Things { get; init; }
}

/// <summary>The pieces for one shape of a tile.</summary>
internal sealed record ShapePieces
{
    [DataValue("The whole tile.")]
    public required GroundPiece Body { get; init; }

    [DataValue("The grass on top, where nothing is above it. Leave it out for none.")]
    public GroundPiece? Top { get; init; }
}

/// <summary>A part of the picture, and where it belongs on a tile. All numbers are pixels.</summary>
internal sealed record GroundPiece
{
    [DataValue("How far it is from the left side of the picture.", Minimum = 0)]
    public required int X { get; init; }

    [DataValue("How far it is from the top of the picture.", Minimum = 0)]
    public required int Y { get; init; }

    [DataValue("The width of one version.", Minimum = 1)]
    public required int Width { get; init; }

    [DataValue("The height of one version.", Minimum = 1)]
    public required int Height { get; init; }

    [DataValue("How far its left side is to the right of the left side of the tile.")]
    public required int Left { get; init; }

    [DataValue("How far its upper side is above the lower side of the tile.")]
    public required int Top { get; init; }

    [DataValue("How many versions stand side by side in the picture. Tiles beside each other show one after the other.", Minimum = 1)]
    public required int Columns { get; init; }

    [DataValue("How many versions stand above each other in the picture.", Minimum = 1)]
    public required int Rows { get; init; }
}

/// <summary>Draws the ground and the things of a map that is seen from the side.</summary>
internal sealed class SideGround : IDisposable
{
    /// <summary>No piece reaches farther than this from its own tile.</summary>
    private const int MostTilesAround = 4;

    private readonly SideGroundFile file;
    private readonly TileMap map;
    private readonly SpriteSheet sheet;
    private readonly Dictionary<TileShape, ShapePieces> shapes;
    private readonly (TileMark Mark, GroundPiece Piece)[] things;

    /// <exception cref="ShvlchckException">Thrown when a shape of the map has no pieces.</exception>
    public SideGround(GameData data, TileMap map, GraphicsDevice graphics)
    {
        this.map = map;
        file = data.Read(SideGroundFile.FileName, SideGroundFile.Format);
        sheet = new SpriteSheet(graphics.CreateTexture(Image.Load(data, file.Picture), TextureFilter.Pixelated), file.PixelsPerTile);
        shapes = file.Shapes.ToDictionary(shape => Enum.Parse<TileShape>(shape.Key, ignoreCase: true), shape => shape.Value);
        things = [.. map.Marks.Where(mark => file.Things.ContainsKey(mark.Name)).Select(mark => (mark, file.Things[mark.Name]))];
    }

    public void Draw(Frame frame, TileRange visible)
    {
        TileRange all = visible.Grow(MostTilesAround);

        for (int row = Math.Max(all.FirstRow, 0); row <= Math.Min(all.LastRow, map.Rows - 1); row++)
        {
            for (int column = Math.Max(all.FirstColumn, 0); column <= Math.Min(all.LastColumn, map.Columns - 1); column++)
            {
                DrawTile(frame, column, row);
            }
        }

        foreach ((TileMark mark, GroundPiece piece) in things)
        {
            if (all.Contains(mark.BottomCenter))
            {
                DrawPiece(frame, piece, mark.Column, mark.Row, SideLayer.Things);
            }
        }
    }

    public void Dispose()
    {
        sheet.Texture.Dispose();
    }

    private void DrawTile(Frame frame, int column, int row)
    {
        TileShape shape = map.GetShape(column, row);

        if (shape == TileShape.Empty)
        {
            return;
        }

        ShapePieces pieces = shapes[shape];
        DrawPiece(frame, pieces.Body, column, row, SideLayer.Ground);
        bool hasTop = pieces.Top is not null && map.GetShape(column, row + 1) is TileShape.Empty or TileShape.Ledge;

        if (shape == TileShape.Solid)
        {
            bool endsLeft = map.GetShape(column - 1, row) is TileShape.Empty or TileShape.Ledge;
            bool endsRight = map.GetShape(column + 1, row) is TileShape.Empty or TileShape.Ledge;
            DrawIf(endsLeft, file.Left);
            DrawIf(endsRight, file.Right);
            DrawIf(hasTop, pieces.Top);
            DrawIf(hasTop && endsLeft, file.TopLeftEnd);
            DrawIf(hasTop && endsRight, file.TopRightEnd);
        }
        else
        {
            DrawIf(hasTop, pieces.Top);
        }

        void DrawIf(bool isVisible, GroundPiece? piece)
        {
            if (isVisible)
            {
                DrawPiece(frame, piece!, column, row, SideLayer.Edges);
            }
        }
    }

    private void DrawPiece(Frame frame, GroundPiece piece, int column, int row, int layer)
    {
        // The versions stand in the picture as on the map, so the lowest one belongs to row 0.
        int x = piece.X + (column % piece.Columns * piece.Width);
        int y = piece.Y + ((piece.Rows - 1 - (row % piece.Rows)) * piece.Height);
        Vector2 size = new Vector2(piece.Width, piece.Height) / file.PixelsPerTile;
        Vector2 upperLeft = new Vector2(column, row) + (new Vector2(piece.Left, piece.Top) / file.PixelsPerTile);

        frame.Draw(new Sprite(sheet)
        {
            Region = new PixelRegion(x, y, piece.Width, piece.Height),
            Position = new Vector3(upperLeft.X + (size.X / 2f), upperLeft.Y - (size.Y / 2f), 0f),
            Size = size,
            Layer = layer,
        });
    }
}
