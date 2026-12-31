// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>
/// Draws everything in the spaces as blocks and lines. One tile of a map is one unit of the world. A game of its own replaces this class by
/// pictures, and the rules of the spaces stay as they are.
/// </summary>
internal sealed class BlockPainter
{
    /// <summary>Where areas on the ground are drawn, such as warnings.</summary>
    public const int GroundLayer = 2;

    /// <summary>Where lines are drawn, above all blocks.</summary>
    public const int LineLayer = 6;

    private const int WallLayer = 1;
    private const int ThingLayer = 3;
    private const int BlockLayer = 4;
    private const int MarkLayer = 5;

    /// <summary>How many pieces show the slope of one tile.</summary>
    private const int SlopePieces = 32;

    private readonly SpriteSheet white;

    public BlockPainter(GameData data, GraphicsDevice graphics)
    {
        Look = data.Read(BlocksLook.FileName, BlocksLook.Format);
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
    }

    public BlocksLook Look { get; }

    /// <summary>Draws the ground, the walls, the slopes and the ledges of a map.</summary>
    public void DrawMap(Frame frame, TileMap map)
    {
        frame.Clear(Look.Outside);
        Vector2 size = new(map.Columns, map.Rows);
        DrawRectangle(frame, size / 2f, size, Look.Floor, layer: 0);

        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                DrawTile(frame, map.GetShape(column, row), new Vector2(column, row));
            }
        }
    }

    /// <summary>Draws somebody as a block, with a mark on the side to which they face.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="feet">The middle of the lower side, which is where the engine says that somebody is.</param>
    /// <param name="size">The width and height, in tiles.</param>
    /// <param name="color">The color.</param>
    /// <param name="direction">Where they face. Y points up.</param>
    public void DrawBlock(Frame frame, Vector2 feet, Vector2 size, Color color, Vector2 direction)
    {
        Vector2 middle = feet + new Vector2(0f, size.Y / 2f);
        DrawRectangle(frame, middle, size, color, BlockLayer);

        if (direction != Vector2.Zero)
        {
            float length = Look.MarkShare * MathF.Min(size.X, size.Y);
            Vector2 way = Vector2.Normalize(direction);
            Vector2 edge = middle + (way * size / 2f);
            DrawStrip(frame, edge - (way * length), edge, Look.LineTiles, Look.Mark, MarkLayer);
        }
    }

    /// <summary>Fills a tile with something that lies or stands there, such as a chest, a door or a way out.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="color">The color.</param>
    /// <param name="share">How much of the tile it fills, from 0 to 1.</param>
    public void DrawThing(Frame frame, TileMark tile, Color color, float share = 1f)
    {
        DrawRectangle(frame, tile.Middle, new Vector2(share), color, ThingLayer);
    }

    /// <summary>Draws a line from one place to another, such as a sword, an arrow or lightning.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="from">Where it begins, in tiles.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="color">The color.</param>
    /// <param name="timesAsThick">How many times as thick as usual it is.</param>
    public void DrawLine(Frame frame, Vector2 from, Vector2 to, Color color, float timesAsThick = 1f)
    {
        DrawStrip(frame, from, to, Look.LineTiles * timesAsThick, color, LineLayer);
    }

    /// <summary>Draws the health of somebody as a line above their block.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="feet">Their feet.</param>
    /// <param name="size">The width and height of their block.</param>
    /// <param name="share">How much is left, from 0 to 1.</param>
    public void DrawHealth(Frame frame, Vector2 feet, Vector2 size, float share)
    {
        Vector2 left = feet + new Vector2(-size.X / 2f, size.Y + (2f * Look.LineTiles));
        Vector2 end = left + new Vector2(size.X * share, 0f);
        DrawLine(frame, end, left + new Vector2(size.X, 0f), Look.LostHealth);
        DrawLine(frame, left, end, Look.Health);
    }

    /// <summary>Covers the whole picture with a color, such as on the way from one area to another.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="color">The color.</param>
    /// <param name="share">How much it covers, from 0 to 1.</param>
    public void CoverPicture(Frame frame, Color color, float share)
    {
        Vector2 screen = new(frame.ScreenSize.Width, frame.ScreenSize.Height);
        frame.DrawOnScreen(new Sprite(white)
        {
            Position = new Vector3(screen / 2f, 0f),
            Size = screen,
            Tint = color with { Alpha = share },

            // The texts stay readable above it.
            Layer = -10,
        });
    }

    private void DrawTile(Frame frame, TileShape shape, Vector2 corner)
    {
        switch (shape)
        {
            case TileShape.Empty:
                break;

            case TileShape.Solid:
                DrawRectangle(frame, corner + new Vector2(0.5f), Vector2.One, Look.Wall, WallLayer);
                break;

            case TileShape.Ledge:
                DrawStrip(
                    frame,
                    corner + new Vector2(0f, 1f - (Look.LineTiles / 2f)),
                    corner + new Vector2(1f, 1f - (Look.LineTiles / 2f)),
                    Look.LineTiles,
                    Look.Ledge,
                    WallLayer);
                break;

            default:
                DrawSlope(frame, shape, corner);
                break;
        }
    }

    /// <summary>A slope is a row of thin blocks, each as high as the engine says that the ground is there.</summary>
    private void DrawSlope(Frame frame, TileShape shape, Vector2 corner)
    {
        const float Width = 1f / SlopePieces;

        for (int piece = 0; piece < SlopePieces; piece++)
        {
            float middle = (piece + 0.5f) * Width;
            float height = shape.GetGroundHeight(middle);
            DrawRectangle(frame, corner + new Vector2(middle, height / 2f), new Vector2(Width, height), Look.Wall, WallLayer);
        }
    }

    private void DrawStrip(Frame frame, Vector2 from, Vector2 to, float thickness, Color color, int layer)
    {
        Vector2 way = to - from;
        frame.Draw(new Sprite(white)
        {
            Position = new Vector3((from + to) / 2f, 0f),
            Size = new Vector2(way.Length(), thickness),
            Rotation = MathF.Atan2(way.Y, way.X),
            Tint = color,
            Layer = layer,
        });
    }

    private void DrawRectangle(Frame frame, Vector2 middle, Vector2 size, Color color, int layer)
    {
        frame.Draw(new Sprite(white) { Position = new Vector3(middle, 0f), Size = size, Tint = color, Layer = layer });
    }
}
