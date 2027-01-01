// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews;

/// <summary>Draws the ground, the walls and the things of a map that is seen from above. Dispose it to free its pictures.</summary>
/// <remarks>
/// A solid tile without a mark is a wall. The patterns are several tiles large, so that the eye does not find the tiles, and where one of
/// them ends, each quarter of a tile gets the pattern for its edges. It looks at the map anew each time, so a wall can go away while the game
/// runs. Marks that the file does not have are not drawn, so a game can draw those things itself. A fence gets the piece that fits its neighbors.
/// </remarks>
public sealed class MapGround : IDisposable
{
    /// <summary>Smooth pictures have two smaller copies, so that they do not flicker where a tile is small. More would mix pieces that are beside each other.</summary>
    private const int SmallerCopies = 2;

    /// <summary>What lies flat is above the ground of all tiles, or the next tiles would cover what reaches over the edge of its own.</summary>
    private const int FlatLayer = MapLayers.Ground + 1;

    private readonly string fileName;
    private readonly MapGroundParts parts;
    private readonly TileMap map;
    private readonly GroundLayout layout;
    private readonly string?[,] marks;
    private readonly SpriteSheet grounds;
    private readonly Dictionary<string, SpriteSheet> things = [];
    private readonly MapFences fences;

    private MapGround(GameData data, string fileName, TileMap map, GraphicsDevice graphics, Func<string, Image> readPicture)
    {
        parts = MapGroundParts.Read(data, fileName);
        this.fileName = fileName;
        this.map = map;
        marks = new string?[map.Columns, map.Rows];

        foreach (TileMark mark in map.Marks)
        {
            marks[mark.Column, mark.Row] = mark.Name;
        }

        fences = new MapFences(parts.Things, parts.Fences, fileName, marks, IsWall);
        layout = new GroundLayout(new MapGrounds(this));
        grounds = CreateSheet(readPicture(parts.Picture), graphics);

        foreach (string picture in parts.Things.Values.Select(thing => thing.Picture!).Distinct())
        {
            things.Add(picture, CreateSheet(readPicture(picture), graphics));
        }

        int largest = parts.Things.Values.Select(FindReach).DefaultIfEmpty(0).Max();
        MostTilesAround = (int)MathF.Ceiling((float)largest / parts.PixelsPerTile);
    }

    /// <summary>Loads the pictures for a map.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file that says where the pictures are, such as <c>ground/ground.json</c>.</param>
    /// <param name="map">The map.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <returns>The ground.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file or one of its pictures is missing or has a mistake.</exception>
    public static MapGround Load(GameData data, string fileName, TileMap map, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(graphics);
        return new MapGround(data, fileName, map, graphics, picture => Image.Load(data, picture));
    }

    /// <summary>Does the same with pictures that are read already. A program can read them beside its loop, so that it never stops for a moment.</summary>
    /// <param name="data">The data with the file.</param>
    /// <param name="fileName">The file that says where the pictures are.</param>
    /// <param name="map">The map.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="pictures">Every picture that the file names, by its path.</param>
    internal static MapGround Load(
        GameData data, string fileName, TileMap map, GraphicsDevice graphics, IReadOnlyDictionary<string, Image> pictures)
    {
        return new MapGround(data, fileName, map, graphics, picture => pictures[picture]);
    }

    /// <summary>Gets how many tiles around its own tile a thing can reach.</summary>
    public int MostTilesAround { get; }

    /// <summary>Draws the ground, and puts the walls and things that stand there into the order.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="visible">The tiles that the picture shows, from <see cref="TilesInView"/>. It draws as many more as the things need.</param>
    /// <param name="order">The order. Clear it before, and sort it after everybody else was added.</param>
    public void Draw(Frame frame, TileRange visible, MapOrder order)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(order);

        TileRange all = visible.Grow(MostTilesAround);

        for (int row = Math.Max(all.FirstRow, 0); row <= Math.Min(all.LastRow, map.Rows - 1); row++)
        {
            for (int column = Math.Max(all.FirstColumn, 0); column <= Math.Min(all.LastColumn, map.Columns - 1); column++)
            {
                DrawTile(frame, column, row, order);
            }
        }
    }

    /// <summary>
    /// Changes the mark of a tile, such as for a fence that somebody builds while the game runs. The next picture shows it, and the neighbors of a fence
    /// get the pieces that fit then.
    /// </summary>
    /// <remarks>
    /// Only the picture changes, and the marks of the map stay as they were read. A solid tile without a mark is a wall, so a game that builds something
    /// solid also uses <see cref="TileMap.SetShape"/>.
    /// </remarks>
    /// <param name="column">The column of the tile.</param>
    /// <param name="row">The row of the tile.</param>
    /// <param name="mark">The new mark, such as <c>fence</c>, or null for none.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the tile is outside of the map.</exception>
    public void SetMark(int column, int row, string? mark)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, map.Columns);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, map.Rows);
        marks[column, row] = mark;
    }

    /// <summary>Finds the thing that a tile shows, such as the piece of a fence, or null when it shows none. Tests use it too.</summary>
    internal MapThing? FindThing(int column, int row)
    {
        return marks[column, row] is string mark && parts.Things.ContainsKey(mark) ? fences.FindThing(mark, column, row) : null;
    }

    /// <summary>Draws one of the things of the file at a tile, such as a chest that the game keeps itself and that can be open or closed.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="thing">Its name in the file.</param>
    /// <param name="column">The column of the tile.</param>
    /// <param name="row">The row of the tile.</param>
    /// <exception cref="ShvlchckException">Thrown when the file does not have it.</exception>
    public void DrawThing(Frame frame, string thing, int column, int row)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(thing);

        if (!parts.Things.ContainsKey(thing))
        {
            throw MapViewErrorCodes.CreateError(fileName, $"'things' has no '{thing}', which the game wants to draw. Add it.");
        }

        MapThing entry = fences.FindThing(thing, column, row);
        DrawThing(frame, entry, column, row, entry.IsFlat ? FlatLayer : MapLayers.Standing);
    }

    /// <summary>Draws a wall or a thing from the order.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="standing">What stands at a place of the order.</param>
    /// <returns>False for a figure, which the game has to draw itself.</returns>
    public bool DrawStanding(Frame frame, Standing standing)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (standing.Kind == StandingKind.Figure)
        {
            return false;
        }

        (int row, int column) = Math.DivRem(standing.Number, map.Columns);

        if (standing.Kind == StandingKind.Wall)
        {
            DrawWall(frame, column, row);
        }
        else
        {
            DrawThing(frame, fences.FindThing(marks[column, row]!, column, row), column, row, MapLayers.Standing);
        }

        return true;
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        grounds.Texture.Dispose();

        foreach (SpriteSheet sheet in things.Values)
        {
            sheet.Texture.Dispose();
        }
    }

    /// <summary>Gives how many pixels a thing reaches from its tile, at most.</summary>
    private int FindReach(MapThing thing)
    {
        int coveredBesideTile = ((thing.TilesWide ?? 1) - 1) * parts.PixelsPerTile;
        return Math.Max(thing.Part.Width, Math.Max(thing.Part.Height, coveredBesideTile));
    }

    private SpriteSheet CreateSheet(Image image, GraphicsDevice graphics)
    {
        Texture texture = parts.IsSmooth
            ? graphics.CreateTexture(image, TextureFilter.Smooth, SmallerCopies)
            : graphics.CreateTexture(image, TextureFilter.Pixelated);
        return new SpriteSheet(texture, parts.PixelsPerTile);
    }

    private void DrawTile(Frame frame, int column, int row, MapOrder order)
    {
        int number = (row * map.Columns) + column;

        if (layout.IsWall(column, row))
        {
            order.Add(new Standing(StandingKind.Wall, number), row);
            return;
        }

        DrawPart(frame, FindTile(parts.Ground, 0, column, row, parts.GroundTiles), new Vector2(column, row), MapLayers.Ground);

        if (layout.GetGround(column, row) is string ground)
        {
            // Going through the list itself would make garbage in every picture.
            for (int index = 0; index < TileQuarter.All.Count; index++)
            {
                TileQuarter quarter = TileQuarter.All[index];
                DrawQuarter(frame, parts.LaidGrounds[ground], layout.FindCaseOfGround(ground, column, row, quarter), column, row, quarter, row, MapLayers.Ground);
            }
        }

        if (FindThing(column, row) is not MapThing thing)
        {
            return;
        }

        if (thing.IsFlat)
        {
            DrawThing(frame, thing, column, row, FlatLayer);
        }
        else
        {
            order.Add(new Standing(StandingKind.Thing, number), row);
        }
    }

    /// <summary>Draws the front of a wall, and its upper side one tile higher.</summary>
    private void DrawWall(Frame frame, int column, int row)
    {
        int half = parts.PixelsPerTile / 2;

        for (int side = 0; side < 2 && !layout.IsWall(column, row - 1); side++)
        {
            int pattern = layout.IsWall(column + (side * 2) - 1, row) ? 0 : 1;
            PixelRegion tile = FindTile(parts.WallFront, pattern, column, 0, parts.PatternTiles);
            DrawPart(
                frame,
                new PixelRegion(tile.X + (side * half), parts.WallFront.Y, half, parts.PixelsPerTile),
                new Vector2(column + (side * 0.5f), row),
                MapLayers.Standing);
        }

        for (int index = 0; index < TileQuarter.All.Count; index++)
        {
            TileQuarter quarter = TileQuarter.All[index];
            DrawQuarter(frame, parts.WallTop, layout.FindCaseOfWall(column, row, quarter), column, row, quarter, row + 1, MapLayers.Standing);
        }
    }

    private void DrawThing(Frame frame, MapThing thing, int column, int row, int layer)
    {
        float tilesWide = (float)thing.Part.Width / parts.PixelsPerTile;
        Vector2 lowerLeft = new(column + (((thing.TilesWide ?? 1) - tilesWide) / 2f), row - ((float)thing.Below / parts.PixelsPerTile));
        DrawPart(frame, thing.Part.Pixels, lowerLeft, layer, things[thing.Picture!]);
    }

    /// <summary>Outside of the map everything is wall.</summary>
    private bool IsWall(int column, int row)
    {
        return !map.Contains(column, row) || (map.GetShape(column, row) == TileShape.Solid && marks[column, row] is null);
    }

    private void DrawQuarter(
        Frame frame, PatternPlace place, QuarterCase edges, int column, int row, TileQuarter quarter, int drawnRow, int layer)
    {
        int half = parts.PixelsPerTile / 2;
        PixelRegion tile = FindTile(place, (int)edges, column, row, parts.PatternTiles);
        PixelRegion region = new(tile.X + (quarter.IsRight ? half : 0), tile.Y + (quarter.IsUpper ? 0 : half), half, half);
        DrawPart(frame, region, new Vector2(column + (quarter.IsRight ? 0.5f : 0f), drawnRow + (quarter.IsUpper ? 0.5f : 0f)), layer);
    }

    private void DrawPart(Frame frame, PixelRegion region, Vector2 lowerLeft, int layer, SpriteSheet? sheet = null)
    {
        Vector2 size = new Vector2(region.Width, region.Height) / parts.PixelsPerTile;
        frame.Draw(new Sprite(sheet ?? grounds)
        {
            Region = region,
            Position = new Vector3(lowerLeft + (size / 2f), 0f),
            Size = size,
            Layer = layer,
        });
    }

    /// <summary>Finds the part of a pattern that a tile shows. Rows count up, and pixels down.</summary>
    private PixelRegion FindTile(PatternPlace place, int pattern, int column, int row, int tilesOfPattern)
    {
        int size = parts.PixelsPerTile;
        int x = place.X + (pattern * ((tilesOfPattern * size) + (place.Gap ?? 0))) + (column % tilesOfPattern * size);
        int y = place.Y + ((tilesOfPattern - 1 - (row % tilesOfPattern)) * size);
        return new PixelRegion(x, y, size, size);
    }

    /// <summary>Tells the engine where the grounds and walls are, so that it finds their edges.</summary>
    private sealed class MapGrounds(MapGround picture) : IGroundTiles
    {
        public int Columns => picture.map.Columns;

        public int Rows => picture.map.Rows;

        public string? GetGround(int column, int row)
        {
            return picture.marks[column, row] is string mark && picture.parts.LaidGrounds.ContainsKey(mark) ? mark : null;
        }

        public bool IsWall(int column, int row)
        {
            return picture.IsWall(column, row);
        }
    }
}
