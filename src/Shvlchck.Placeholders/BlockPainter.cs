// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Placeholders;

/// <summary>
/// Draws everything on a flat map as blocks and lines, for a game that has no pictures yet. One tile of a map is one unit of the world. A game
/// that gets pictures draws them in the same places, and its rules stay as they are.
/// </summary>
public sealed class BlockPainter
{
    /// <summary>Where areas on the ground are drawn, such as warnings.</summary>
    public const int GroundLayer = 2;

    /// <summary>Where people are drawn.</summary>
    public const int BlockLayer = 4;

    /// <summary>Where lines are drawn, above all blocks.</summary>
    public const int LineLayer = 6;

    private const int WallLayer = 1;
    private const int ThingLayer = 3;
    private const int MarkLayer = 5;

    /// <summary>How many pieces show the slope of one tile.</summary>
    private const int SlopePieces = 32;

    private readonly SpriteSheet white;

    /// <summary>Reads how the blocks look, and puts what they need on the graphics card.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public BlockPainter(GameData data, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);
        Look = data.Read(BlocksLook.FileName, BlocksLook.Format);
        white = new SpriteSheet(graphics.White, pixelsPerUnit: 1f);
    }

    /// <summary>Gets the colors and sizes.</summary>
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
    /// <param name="glow">How it shines by itself at night. Left out, it does not.</param>
    public void DrawThing(Frame frame, TileMark tile, Color color, float share = 1f, Glow glow = default)
    {
        DrawRectangle(frame, tile.Center, new Vector2(share), color, ThingLayer, glow);
    }

    /// <summary>Colors a part of the ground, such as water or a tile to which somebody can go.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="corner">The lower left corner.</param>
    /// <param name="size">The width and height.</param>
    /// <param name="color">The color.</param>
    public void DrawGround(Frame frame, Vector2 corner, Vector2 size, Color color)
    {
        DrawRectangle(frame, corner + (size / 2f), size, color, GroundLayer);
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

    /// <summary>Draws a thin line below everything that stands on the ground, such as between the tiles of a board.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="from">Where it begins, in tiles.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="color">The color, or null for that of walls.</param>
    public void DrawGridLine(Frame frame, Vector2 from, Vector2 to, Color? color = null)
    {
        DrawStrip(frame, from, to, Look.LineTiles / 3f, color ?? Look.Wall, WallLayer);
    }

    /// <summary>Draws the lines between all tiles, for a game in which every tile counts.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="columns">How many tiles are side by side.</param>
    /// <param name="rows">How many are above each other.</param>
    public void DrawGridLines(Frame frame, int columns, int rows)
    {
        for (int column = 1; column < columns; column++)
        {
            DrawGridLine(frame, new Vector2(column, 0f), new Vector2(column, rows));
        }

        for (int row = 1; row < rows; row++)
        {
            DrawGridLine(frame, new Vector2(0f, row), new Vector2(columns, row));
        }
    }

    /// <summary>Draws the edge of an area, such as the tile that the player points at.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="corner">The lower left corner.</param>
    /// <param name="size">The width and height.</param>
    /// <param name="color">The color.</param>
    public void DrawFrame(Frame frame, Vector2 corner, Vector2 size, Color color)
    {
        Vector2 right = new(size.X, 0f);
        Vector2 up = new(0f, size.Y);
        DrawLine(frame, corner, corner + right, color);
        DrawLine(frame, corner + up, corner + up + right, color);
        DrawLine(frame, corner, corner + up, color);
        DrawLine(frame, corner + right, corner + right + up, color);
    }

    /// <summary>Draws a block that can be turned, such as a part of a card.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">The middle of the block.</param>
    /// <param name="size">The width and height, before it is turned.</param>
    /// <param name="turn">How far it is turned, in radians against the clock.</param>
    /// <param name="color">The color.</param>
    /// <param name="layer">What is above what. A higher layer covers a lower one.</param>
    public void DrawTurned(Frame frame, Vector2 middle, Vector2 size, float turn, Color color, int layer)
    {
        frame.Draw(new Sprite(white) { Position = new Vector3(middle, 0f), Size = size, Rotation = turn, Tint = color, Layer = layer });
    }

    /// <summary>Draws a circle of lines, such as how far somebody reaches.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">The middle of the circle.</param>
    /// <param name="tiles">How far the line is from the middle.</param>
    /// <param name="color">The color.</param>
    /// <param name="timesAsThick">How much thicker the line is than others.</param>
    public void DrawRing(Frame frame, Vector2 middle, float tiles, Color color, float timesAsThick = 0.5f)
    {
        const int Lines = 24;
        Vector2 before = middle + new Vector2(tiles, 0f);

        for (int line = 1; line <= Lines; line++)
        {
            (float sine, float cosine) = MathF.SinCos(MathF.Tau * line / Lines);
            Vector2 next = middle + (new Vector2(cosine, sine) * tiles);
            DrawLine(frame, before, next, color, timesAsThick);
            before = next;
        }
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

    private void DrawRectangle(Frame frame, Vector2 middle, Vector2 size, Color color, int layer, Glow glow = default)
    {
        frame.Draw(new Sprite(white) { Position = new Vector3(middle, 0f), Size = size, Tint = color, Layer = layer, Glow = glow });
    }
}
