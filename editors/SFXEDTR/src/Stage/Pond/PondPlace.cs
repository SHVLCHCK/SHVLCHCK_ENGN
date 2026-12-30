// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Draws the flat pond: its tiles, trees and hills, and the pictures of the figure and of the jelly. All views share it.</summary>
/// <remarks>The pictures come from Spadework, whose tiles are 32 pixels wide.</remarks>
internal sealed class PondPlace
{
    public const int SkyLayer = -12;
    public const int WallLayer = -9;
    public const int TileLayer = -4;
    public const int ThingsLayer = -3;
    public const int FigureLayer = -2;
    public const int WaterLayer = 0;

    private const int PixelsOfTile = 32;
    private const char Earth = '#';
    private const char Wood = '=';
    private const char Cave = 'c';
    private const char Pond = '~';

    /// <summary>The wood of a ledge is only the upper part of its tile.</summary>
    private const float ThicknessOfWood = 0.3f;

    /// <summary>How much the hills move along with the camera.</summary>
    private const float ShareOfFar = 0.8f;
    private const float HeightOfHorizon = 1.2f;
    private const int RowOfHorizon = 760;

    private readonly PondEntry entry;
    private readonly SpriteSheet plain;
    private readonly SpriteSheet tiles;
    private readonly SpriteSheet far;

    public PondPlace(PondEntry entry, GameData data, GraphicsDevice graphics, SpriteSheet plain)
    {
        this.entry = entry;
        this.plain = plain;
        tiles = Load("art/pond-tiles.png");
        far = Load("art/pond-far.png");
        Jelly = new SpriteSheet(graphics.CreateTexture(PaintJelly(), TextureFilter.Pixelated), entry.PixelsPerUnit);
        Animations = AnimationSheet.Load(data, "animations/digger.json", "stand");
        Figure = new AnimationPicture(Animations, graphics);
        Ledges = FindLedges();

        SpriteSheet Load(string name)
        {
            return new SpriteSheet(graphics.CreateTexture(Image.Load(data, name), TextureFilter.Pixelated), entry.PixelsPerUnit);
        }
    }

    public PondEntry Entry => entry;

    /// <summary>The movements of the figure.</summary>
    public AnimationSheet Animations { get; }

    public AnimationPicture Figure { get; }

    /// <summary>A white block with eyes, which jelly colors.</summary>
    public SpriteSheet Jelly { get; }

    /// <summary>Everything on which rain and snow can land.</summary>
    public IReadOnlyList<Ledge> Ledges { get; }

    /// <summary>Draws everything that stands still.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="center">Where the camera looks.</param>
    /// <param name="size">How much it shows.</param>
    /// <param name="water">The pond. The earth behind it ends where the water does, also in the valley of a wave.</param>
    public void Draw(Frame frame, Vector2 center, Vector2 size, WaterLine water)
    {
        DrawFar(frame, center, size);
        int left = (int)MathF.Floor(center.X - (size.X / 2f)) - 1;
        int right = (int)MathF.Ceiling(center.X + (size.X / 2f)) + 1;
        int bottom = (int)MathF.Floor(center.Y - (size.Y / 2f)) - 1;
        int top = (int)MathF.Ceiling(center.Y + (size.Y / 2f)) + 1;

        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                DrawCell(frame, x, y, water);
            }
        }

        foreach (ThingEntry thing in entry.Things)
        {
            Vector2 pictureSize = new Vector2(thing.Area[2], thing.Area[3]) / entry.PixelsPerUnit;
            DrawTile(
                frame, thing.Area[0], thing.Area[1], thing.Area[2], thing.Area[3], SnapToPixels(new Vector2(thing.X, thing.Y)) + new Vector2(0f, pictureSize.Y), ThingsLayer);
        }
    }

    private static int Wrap(int value, int count)
    {
        return ((value % count) + count) % count;
    }

    /// <summary>Paints a block of 48 by 40 pixels: white, so that any color can be multiplied with it.</summary>
    private static Image PaintJelly()
    {
        const int Width = 48;
        const int Height = 40;
        const int Round = 7;
        Color edge = new(0.32f, 0.36f, 0.42f);
        Color body = new(0.86f, 0.88f, 0.9f, 0.9f);
        Color low = new(0.68f, 0.71f, 0.76f, 0.92f);
        Image image = new(Width, Height);

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                int side = Math.Min(x, Width - 1 - x);
                int cut = y < Round ? (Round - y) * (Round - y) / Round : y > Height - 4 ? y - (Height - 4) : 0;

                if (side < cut)
                {
                    continue;
                }

                bool isEdge = side < cut + 2 || y < 2 || y >= Height - 2;
                bool isShine = !isEdge && (y is >= 5 and < 8 && x is >= 9 and < 24 || x is >= 6 and < 9 && y is >= 8 and < 17 || y is >= 5 and < 8 && x is >= 27 and < 31);
                bool isEye = y is >= 17 and < 24 && x is (>= 16 and < 20) or (>= 30 and < 34);
                bool isMouth = y == 28 && x is >= 22 and < 28 || y == 27 && x is 21 or 28;
                Color color = isEdge || isEye || isMouth ? edge : isShine ? Color.White : y > Height - 13 ? low : body;
                image.SetPixel(x, y, color);
            }
        }

        return image;
    }

    private IReadOnlyList<Ledge> FindLedges()
    {
        int columns = entry.Rows[0].Length;
        List<Ledge> found = [.. Ledge.FindInTiles(columns, entry.Rows.Count, (column, row) => GetTile(column + entry.Left, row + entry.Bottom) == Earth, entry.Left, entry.Bottom, 1f)];

        for (int y = entry.Bottom; y < entry.Bottom + entry.Rows.Count; y++)
        {
            for (int x = entry.Left; x < entry.Left + columns; x++)
            {
                if (GetTile(x, y) == Wood && GetTile(x - 1, y) != Wood)
                {
                    int end = x;

                    while (GetTile(end, y) == Wood)
                    {
                        end++;
                    }

                    found.Add(new Ledge(x, end, y + 1f) { Thickness = ThicknessOfWood });
                }
            }
        }

        // Beyond the outermost tiles, the ground goes on.
        return [.. found.Select(ledge => ledge with
        {
            Left = ledge.Left <= entry.Left ? ledge.Left - columns : ledge.Left,
            Right = ledge.Right >= entry.Left + columns ? ledge.Right + columns : ledge.Right,
        })];
    }

    private char GetTile(int x, int y)
    {
        int row = Math.Clamp(entry.Rows.Count - 1 - (y - entry.Bottom), 0, entry.Rows.Count - 1);
        string tilesOfRow = entry.Rows[row];
        return tilesOfRow[Math.Clamp(x - entry.Left, 0, tilesOfRow.Length - 1)];
    }

    /// <summary>Draws the sky with its hills. They repeat, and move a little slower than the ground.</summary>
    private void DrawFar(Frame frame, Vector2 center, Vector2 size)
    {
        frame.Draw(new Sprite(plain)
        {
            Position = new Vector3(center, 0f),
            Size = size * 2f,
            Tint = new Color(0.482f, 0.678f, 0.769f),
            Layer = SkyLayer,
        });
        Vector2 pictureSize = new Vector2(far.Texture.Width, far.Texture.Height) / entry.PixelsPerUnit;
        float shift = center.X * ShareOfFar;
        float middle = (HeightOfHorizon * (1f - (ShareOfFar * 0.5f))) + (center.Y * ShareOfFar * 0.5f);
        float top = middle + (RowOfHorizon / entry.PixelsPerUnit);
        int first = (int)MathF.Floor((center.X - (size.X / 2f) - shift) / pictureSize.X);
        int last = (int)MathF.Floor((center.X + (size.X / 2f) - shift) / pictureSize.X);

        for (int index = first; index <= last; index++)
        {
            Vector2 corner = SnapToPixels(new Vector2((index * pictureSize.X) + shift, top));
            frame.Draw(new Sprite(far) { Position = new Vector3(corner.X + (pictureSize.X / 2f), corner.Y - (pictureSize.Y / 2f), 0f), Layer = SkyLayer + 1 });
        }
    }

    private void DrawCell(Frame frame, int x, int y, WaterLine water)
    {
        char tile = GetTile(x, y);

        if (tile == Pond && GetTile(x, y + 1) != Pond)
        {
            DrawWallToSurface(frame, x, y, water);
        }
        else if (tile is Cave or Pond)
        {
            DrawTile(
                frame, FindColumnOfWall(x), FindRowOfWall(y), PixelsOfTile, PixelsOfTile, new Vector2(x, y + 1), WallLayer, tile == Cave ? entry.CaveColor : entry.PondColor);
        }
        else if (tile == Wood)
        {
            DrawTile(frame, Wrap(x, 4) * 32, 1064, 32, 10, new Vector2(x, y + 1), TileLayer);
        }
        else if (tile == Earth)
        {
            DrawEarth(frame, x, y);
        }
    }

    /// <summary>The wall behind the cave and the pond does not repeat in the same places as the earth in front of it.</summary>
    private static int FindColumnOfWall(int x)
    {
        return Wrap(x + 1, 4) * PixelsOfTile;
    }

    private static int FindRowOfWall(int y)
    {
        return Wrap(2 - y, 4) * PixelsOfTile;
    }

    /// <summary>Draws the uppermost wall behind the pond in narrow strips, each as high as the water there. Above it, one sees the hills.</summary>
    private void DrawWallToSurface(Frame frame, int x, int y, WaterLine water)
    {
        const int PixelsOfStrip = 4;

        // Drawn waves only move in every few pictures, so the wall stays a little lower than the water.
        const int PixelsBelowSurface = 4;

        for (int left = 0; left < PixelsOfTile; left += PixelsOfStrip)
        {
            float place = x + ((left + (PixelsOfStrip / 2f)) / PixelsOfTile);
            int pixels = Math.Clamp((int)MathF.Round((water.FindHeight(place) - y) * PixelsOfTile) - PixelsBelowSurface, 0, PixelsOfTile);

            if (pixels > 0)
            {
                DrawTile(
                    frame, FindColumnOfWall(x) + left, FindRowOfWall(y) + PixelsOfTile - pixels, PixelsOfStrip, pixels,
                    new Vector2(x + ((float)left / PixelsOfTile), y + ((float)pixels / PixelsOfTile)), WallLayer, entry.PondColor);
            }
        }
    }

    /// <summary>Draws a tile of earth, with grass and edges where it ends.</summary>
    private void DrawEarth(Frame frame, int x, int y)
    {
        Vector2 corner = new(x, y + 1);
        DrawTile(frame, Wrap(x, 4) * 32, Wrap(-y, 4) * 32, 32, 32, corner, TileLayer);
        float pixel = 1f / entry.PixelsPerUnit;

        if (GetTile(x - 1, y) != Earth)
        {
            DrawTile(frame, 0, 620 + (Wrap(-y, 4) * 32), 8, 32, corner, TileLayer);
        }

        if (GetTile(x + 1, y) != Earth)
        {
            DrawTile(frame, 12, 620 + (Wrap(-y, 4) * 32), 8, 32, corner + new Vector2(24f * pixel, 0f), TileLayer);
        }

        if (GetTile(x, y - 1) != Earth)
        {
            DrawTile(frame, Wrap(x, 4) * 32, 584, 32, 8, corner - new Vector2(0f, 24f * pixel), TileLayer);
        }

        // Grass grows neither in the pond nor in the cave.
        if (GetTile(x, y + 1) == '.')
        {
            DrawTile(frame, Wrap(x, 4) * 32, 396, 32, 32, corner + new Vector2(0f, 8f * pixel), ThingsLayer);
        }
    }

    /// <summary>Draws a part of the picture with the tiles.</summary>
    /// <param name="corner">Where its upper left corner is in the world.</param>
    private void DrawTile(Frame frame, int left, int top, int width, int height, Vector2 corner, int layer, Color? tint = null)
    {
        Vector2 size = new Vector2(width, height) / entry.PixelsPerUnit;
        frame.Draw(new Sprite(tiles)
        {
            Region = new PixelRegion(left, top, width, height),
            Position = new Vector3(corner.X + (size.X / 2f), corner.Y - (size.Y / 2f), 0f),
            Tint = tint ?? Color.White,
            Layer = layer,
        });
    }

    private Vector2 SnapToPixels(Vector2 place)
    {
        return new Vector2(MathF.Round(place.X * entry.PixelsPerUnit), MathF.Round(place.Y * entry.PixelsPerUnit)) / entry.PixelsPerUnit;
    }
}
