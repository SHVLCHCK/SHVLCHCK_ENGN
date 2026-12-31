// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews;

/// <summary>Draws the ground and the things of a map that is seen from the side. Dispose it to free its picture.</summary>
public sealed class SideGround : IDisposable
{
    /// <summary>No piece reaches farther than this from its own tile.</summary>
    private const int MostTilesAround = 4;

    private readonly SideGroundFile file;
    private readonly TileMap map;
    private readonly SpriteSheet sheet;
    private readonly Dictionary<TileShape, SideShape> shapes;
    private readonly (TileMark Mark, SidePiece Piece)[] things;

    /// <summary>Loads the picture for a map.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file that says where the pieces are, such as <c>side/ground.json</c>.</param>
    /// <param name="map">The map.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake, or a shape of the map has no pieces.</exception>
    public SideGround(GameData data, string fileName, TileMap map, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(graphics);

        this.map = map;
        file = data.Read(fileName, SideGroundFile.Format);
        shapes = file.Shapes.ToDictionary(shape => ReadShape(fileName, shape.Key), shape => shape.Value);
        CheckThatAllShapesAreThere(fileName);
        sheet = new SpriteSheet(graphics.CreateTexture(Image.Load(data, file.Picture), TextureFilter.Pixelated), file.PixelsPerTile);
        things = [.. map.Marks.Where(mark => file.Things.ContainsKey(mark.Name)).Select(mark => (mark, file.Things[mark.Name]))];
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

        foreach ((TileMark mark, SidePiece piece) in things)
        {
            if (all.Contains(mark.BottomCenter))
            {
                DrawPiece(frame, piece, mark.Column, mark.Row, MapLayers.SideThings);
            }
        }
    }

    /// <summary>Frees the picture.</summary>
    public void Dispose()
    {
        sheet.Texture.Dispose();
    }

    private static TileShape ReadShape(string fileName, string name)
    {
        return Enum.TryParse(name, ignoreCase: true, out TileShape shape) && Enum.IsDefined(shape)
            ? shape
            : throw MapViewErrorCodes.CreateError(fileName, $"'shapes' has '{name}', which is not the shape of a tile.");
    }

    private void CheckThatAllShapesAreThere(string fileName)
    {
        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                TileShape shape = map.GetShape(column, row);

                if (shape != TileShape.Empty && !shapes.ContainsKey(shape))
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

        SideShape pieces = shapes[shape];
        DrawPiece(frame, pieces.Body, column, row, MapLayers.SideGround);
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

        void DrawIf(bool isVisible, SidePiece? piece)
        {
            if (isVisible)
            {
                DrawPiece(frame, piece!, column, row, MapLayers.SideEdges);
            }
        }
    }

    private void DrawPiece(Frame frame, SidePiece piece, int column, int row, int layer)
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
