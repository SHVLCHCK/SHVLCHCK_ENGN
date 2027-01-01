// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews;

/// <summary>Draws the ground and the things of a map that is seen from the side. Dispose it to free its pictures.</summary>
public sealed class SideGround : IDisposable
{
    /// <summary>No piece reaches farther than this from its own tile.</summary>
    private const int MostTilesAround = 4;

    private readonly SideGroundParts parts;
    private readonly TileMap map;
    private readonly Dictionary<string, SpriteSheet> sheets = [];
    private readonly (TileMark Mark, SidePart Piece, SpriteSheet Sheet)[] things;

    private SideGround(GameData data, string fileName, TileMap map, GraphicsDevice graphics)
    {
        this.map = map;
        parts = SideGroundParts.Read(data, fileName);
        CheckThatAllShapesAreThere(fileName);

        foreach (string picture in parts.Things.Values.Select(thing => thing.Picture).Append(parts.Picture).Distinct())
        {
            sheets.Add(picture, new SpriteSheet(graphics.CreateTexture(Image.Load(data, picture), TextureFilter.Pixelated), parts.PixelsPerTile));
        }

        things =
        [
            .. map.Marks
                .Where(mark => parts.Things.ContainsKey(mark.Name))
                .Select(mark => (mark, parts.Things[mark.Name].Piece, sheets[parts.Things[mark.Name].Picture])),
        ];
    }

    /// <summary>Loads the pictures for a map.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file that says where the pieces are, such as <c>side/ground.json</c>.</param>
    /// <param name="map">The map.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <returns>The ground.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake, or a shape of the map has no pieces.</exception>
    public static SideGround Load(GameData data, string fileName, TileMap map, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(graphics);
        return new SideGround(data, fileName, map, graphics);
    }

    /// <summary>Draws the ground and the things.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="visible">The tiles that the picture shows, from <see cref="TilesInView"/>. It draws a few more around them.</param>
    public void Draw(Frame frame, TileRange visible)
    {
        ArgumentNullException.ThrowIfNull(frame);

        TileRange all = visible.Grow(MostTilesAround);

        for (int row = Math.Max(all.FirstRow, 0); row <= Math.Min(all.LastRow, map.Rows - 1); row++)
        {
            for (int column = Math.Max(all.FirstColumn, 0); column <= Math.Min(all.LastColumn, map.Columns - 1); column++)
            {
                DrawTile(frame, column, row);
            }
        }

        foreach ((TileMark mark, SidePart piece, SpriteSheet sheet) in things)
        {
            if (all.Contains(mark.BottomCenter))
            {
                DrawPiece(frame, sheet, piece, mark.Column, mark.Row, MapLayers.SideThings);
            }
        }
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        foreach (SpriteSheet sheet in sheets.Values)
        {
            sheet.Texture.Dispose();
        }
    }

    private void CheckThatAllShapesAreThere(string fileName)
    {
        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                TileShape shape = map.GetShape(column, row);

                if (shape != TileShape.Empty && !parts.Shapes.ContainsKey(shape))
                {
                    throw MapViewErrorCodes.CreateError(
                        fileName, $"'shapes' has no pieces for '{shape}', which the map has at column {column} and row {row}. Add them.");
                }
            }
        }
    }

    private void DrawTile(Frame frame, int column, int row)
    {
        TileShape shape = map.GetShape(column, row);

        if (shape == TileShape.Empty)
        {
            return;
        }

        SpriteSheet ground = sheets[parts.Picture];
        SideShape pieces = parts.Shapes[shape];
        DrawPiece(frame, ground, pieces.Body, column, row, MapLayers.SideGround);
        bool hasTop = pieces.Top is not null && map.GetShape(column, row + 1) is TileShape.Empty or TileShape.Ledge;

        if (shape == TileShape.Solid)
        {
            bool endsLeft = map.GetShape(column - 1, row) is TileShape.Empty or TileShape.Ledge;
            bool endsRight = map.GetShape(column + 1, row) is TileShape.Empty or TileShape.Ledge;
            DrawIf(endsLeft, parts.Left);
            DrawIf(endsRight, parts.Right);
            DrawIf(hasTop, pieces.Top);
            DrawIf(hasTop && endsLeft, parts.TopLeftEnd);
            DrawIf(hasTop && endsRight, parts.TopRightEnd);
        }
        else
        {
            DrawIf(hasTop, pieces.Top);
        }

        void DrawIf(bool isVisible, SidePart? piece)
        {
            if (isVisible)
            {
                DrawPiece(frame, ground, piece!, column, row, MapLayers.SideEdges);
            }
        }
    }

    private void DrawPiece(Frame frame, SpriteSheet sheet, SidePart piece, int column, int row, int layer)
    {
        // The versions stand in the picture as on the map, so the lowest one belongs to row 0.
        int x = piece.X + (column % piece.Columns * piece.Width);
        int y = piece.Y + ((piece.Rows - 1 - (row % piece.Rows)) * piece.Height);
        Vector2 size = new Vector2(piece.Width, piece.Height) / parts.PixelsPerTile;
        Vector2 upperLeft = new Vector2(column, row) + (new Vector2(piece.Left, piece.Top) / parts.PixelsPerTile);

        frame.Draw(new Sprite(sheet)
        {
            Region = new PixelRegion(x, y, piece.Width, piece.Height),
            Position = new Vector3(upperLeft.X + (size.X / 2f), upperLeft.Y - (size.Y / 2f), 0f),
            Size = size,
            Layer = layer,
        });
    }
}
