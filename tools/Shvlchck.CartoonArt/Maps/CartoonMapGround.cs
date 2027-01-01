// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.CartoonArt.Textures;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>Draws the grounds and walls of a <see cref="CartoonMapGroundFile"/>.</summary>
internal static class CartoonMapGround
{
    /// <summary>After how many tiles the pattern of the usual ground repeats.</summary>
    public const int GroundTiles = 8;

    /// <summary>After how many tiles the other patterns repeat.</summary>
    public const int PatternTiles = 4;

    /// <summary>A front of a wall is there twice: with a wall on both sides, and with an end.</summary>
    public const int FrontPatterns = 2;

    private const int Tile = CartoonMapView.PixelsPerTile;
    private const int PatternSize = PatternTiles * Tile;

    /// <summary>Each pixel is the average of this many points in each direction, for smooth edges.</summary>
    private const int PointsPerPixel = 4;

    /// <summary>Draws everything in a recipe.</summary>
    /// <param name="recipe">The folder with the file and with <c>colors.json</c>.</param>
    /// <returns>The patterns by their roles, such as <c>ground</c>, <c>path</c> and <c>wall-top</c>. All but the first have several beside each other.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static IReadOnlyDictionary<string, Image> Draw(GameData recipe)
    {
        CartoonColorsFile colors = recipe.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        CartoonMapGroundFile file = recipe.Read(CartoonMapGroundFile.FileName, CartoonMapGroundFile.Format);

        try
        {
            CartoonSurface ground = new(file.Ground, colors, GroundTiles);
            Dictionary<string, Image> patterns = new() { ["ground"] = Paint(GroundTiles * Tile, GroundTiles * Tile, ground.FindColor) };

            foreach ((string mark, CartoonGroundArt art) in file.Marks)
            {
                patterns.Add(mark, DrawWithEdges(new CartoonSurface(art, colors, PatternTiles), mark));
            }

            patterns.Add("wall-top", DrawWithEdges(new CartoonSurface(file.WallTop, colors, PatternTiles), "wallTop"));
            patterns.Add("wall-front", DrawFront(file.WallFront, colors));
            return patterns;
        }
        catch (CartoonFileException exception)
        {
            throw new ShvlchckException(CartoonFigure.ErrorCode, $"{CartoonMapGroundFile.FileName}: {exception.Message}");
        }
    }

    private static Image DrawWithEdges(CartoonSurface surface, string name)
    {
        if (surface.EdgeColor is not Color edgeColor)
        {
            throw new CartoonFileException($"'{name}' needs an 'edge', because it ends somewhere.");
        }

        Color? FindColor(Vector2 place)
        {
            (int pattern, Vector2 inPattern) = FindInPattern(place);
            return surface.FindColor((QuarterCase)pattern, inPattern);
        }

        return Paint(Enum.GetValues<QuarterCase>().Length * PatternSize, PatternSize, FindColor, edgeColor);
    }

    private static Image DrawFront(CartoonWallFrontArt art, CartoonColorsFile colors)
    {
        const float LineWidth = 3f;
        CartoonColor stone = CartoonSurface.FindColor(colors, art.Color);
        Color line = CartoonSurface.FindColor(colors, art.LineColor).Dark;
        WallSurface wall = new()
        {
            Seed = art.Seed,
            Rows = art.Rows * PatternTiles,
            StonesInARow = art.StonesInARow,
            Gap = LineWidth * art.Rows / Tile,
            GapColor = line,
            Stones = [stone.Middle, Color.Blend(stone.Middle, stone.Dark, 0.3f), Color.Blend(stone.Middle, stone.Light, 0.35f)],
            Edges = 0.34f,
            Unevenness = 0.6f,
        };
        Image stones = SurfacePainter.Draw(wall, PatternSize);

        return Paint(FrontPatterns * PatternSize, Tile, place =>
        {
            (int pattern, Vector2 inPattern) = FindInPattern(place);
            float fromSide = MathF.Min(inPattern.X % Tile, Tile - (inPattern.X % Tile));
            bool isAtEnd = pattern > 0 && fromSide < LineWidth;
            return isAtEnd || inPattern.Y > Tile - LineWidth ? line : stones.GetPixel((int)inPattern.X, (int)inPattern.Y);
        });
    }

    private static (int Pattern, Vector2 Place) FindInPattern(Vector2 place)
    {
        int pattern = (int)(place.X / PatternSize);
        return (pattern, place with { X = place.X - (pattern * PatternSize) });
    }

    private static Image Paint(int width, int height, Func<Vector2, Color?> findColor, Color hidden = default)
    {
        Color[] colors = new Color[width * height];

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                colors[(y * width) + x] = FindAverage(new Vector2(x, y), findColor, hidden with { Alpha = 0f });
            }
        });

        Image image = new(width, height);

        for (int index = 0; index < colors.Length; index++)
        {
            image.SetPixel(index % width, index / width, colors[index]);
        }

        return image;
    }

    private static Color FindAverage(Vector2 pixel, Func<Vector2, Color?> findColor, Color hidden)
    {
        const int Points = PointsPerPixel * PointsPerPixel;
        Vector3 sum = Vector3.Zero;
        int seen = 0;

        for (int index = 0; index < Points; index++)
        {
            Vector2 inside = new Vector2((index % PointsPerPixel) + 0.5f, (index / PointsPerPixel) + 0.5f) / PointsPerPixel;

            if (findColor(pixel + inside) is Color color)
            {
                sum += new Vector3(color.Red, color.Green, color.Blue);
                seen++;
            }
        }

        // What is empty keeps a hidden color, because it shows a little at the edges of what is drawn smooth.
        return seen == 0 ? hidden : new Color(sum.X / seen, sum.Y / seen, sum.Z / seen, (float)seen / Points);
    }
}
