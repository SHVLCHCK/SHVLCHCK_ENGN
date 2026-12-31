// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.MapViews;

namespace Shvlchck.BattleViews;

/// <summary>Draws simple signs on a map with tiles: filled tiles, edges around them, and rows of small squares above somebody's head.</summary>
/// <remarks>Dispose it to free its picture.</remarks>
public sealed class TileSigns : IDisposable
{
    private const float SpaceAroundTile = 0.05f;
    private const float EdgeWidth = 0.07f;
    private const float PipSize = 0.17f;
    private const float PipDistance = 0.21f;
    private static readonly Color PipEdge = new(0f, 0f, 0f, 0.75f);

    private readonly SpriteSheet square;

    /// <summary>Makes the picture.</summary>
    /// <param name="graphics">The graphics card.</param>
    public TileSigns(GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        Image white = new(1, 1);
        white.SetPixel(0, 0, Color.White);
        square = new SpriteSheet(graphics.CreateTexture(white), pixelsPerUnit: 1f);
    }

    /// <summary>Fills a tile, with a little space around it.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="color">The color.</param>
    public void Fill(Frame frame, GridPlace tile, Color color)
    {
        Draw(frame, FindMiddle(tile), new Vector2(1f - (2f * SpaceAroundTile)), color, MapLayers.Warnings);
    }

    /// <summary>Draws an edge around a tile.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="color">The color.</param>
    public void DrawEdge(Frame frame, GridPlace tile, Color color)
    {
        Vector2 middle = FindMiddle(tile);
        float length = 1f - (2f * SpaceAroundTile);
        float away = (length - EdgeWidth) / 2f;

        for (int side = -1; side <= 1; side += 2)
        {
            Draw(frame, middle + new Vector2(0f, side * away), new Vector2(length, EdgeWidth), color, MapLayers.Warnings);
            Draw(frame, middle + new Vector2(side * away, 0f), new Vector2(EdgeWidth, length), color, MapLayers.Warnings);
        }
    }

    /// <summary>Draws one of the small squares of a row.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="middle">The middle of the whole row.</param>
    /// <param name="index">Which one it is, from the left.</param>
    /// <param name="count">How many the row has.</param>
    /// <param name="color">Its color.</param>
    public void DrawPip(Frame frame, Vector2 middle, int index, int count, Color color)
    {
        Vector2 place = middle + new Vector2((index - ((count - 1) / 2f)) * PipDistance, 0f);
        Draw(frame, place, new Vector2(PipDistance + 0.04f), PipEdge, MapLayers.Flying);
        Draw(frame, place, new Vector2(PipSize), color, MapLayers.Flying);
    }

    /// <summary>Frees the picture.</summary>
    public void Dispose()
    {
        square.Texture.Dispose();
    }

    private void Draw(Frame frame, Vector2 middle, Vector2 size, Color color, int layer)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.Draw(new Sprite(square) { Position = new Vector3(middle, 0f), Size = size, Tint = color, Layer = layer });
    }

    private static Vector2 FindMiddle(GridPlace tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }
}
