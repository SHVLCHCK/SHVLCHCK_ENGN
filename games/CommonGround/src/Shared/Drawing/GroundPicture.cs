// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>The contents of <c>ground/ground.json</c>: where the pictures of the ground, the walls and the things are.</summary>
internal sealed record GroundFile
{
    public const string FileName = "ground/ground.json";

    public static DataFormat<GroundFile> Format { get; } = new(
        "ground", version: 1, "Where the pictures of the ground, the walls and the things are.", FrameJson.Default.GroundFile);

    [DataValue("The picture with the grounds and the walls.", FileExtension = ".png")]
    public required string GroundPicture { get; init; }

    [DataValue("The picture with the things.", FileExtension = ".png")]
    public required string ThingPicture { get; init; }

    [DataValue("How many pixels of the pictures a tile is wide and high.", Minimum = 2, Maximum = 256)]
    public required int PixelsPerTile { get; init; }

    [DataValue("After how many tiles the pattern of the usual ground repeats.", Minimum = 1, Maximum = 64)]
    public required int GroundTiles { get; init; }

    [DataValue("After how many tiles the other patterns repeat.", Minimum = 1, Maximum = 64)]
    public required int PatternTiles { get; init; }

    [DataValue("Where the usual ground is.")]
    public required PicturePlace Ground { get; init; }

    [DataValue("Where the upper side of the walls is: five patterns beside each other, for the inside, the edges and the corners.")]
    public required PicturePlace WallTop { get; init; }

    [DataValue("Where the front of the walls is: two patterns beside each other, for the inside and the ends.")]
    public required PicturePlace WallFront { get; init; }

    [DataValue("The other grounds, with their marks of the map. Each has five patterns like the walls.")]
    public required IReadOnlyDictionary<string, PicturePlace> LaidGrounds { get; init; }

    [DataValue("Trees and other things, with their marks of the map.")]
    public required IReadOnlyDictionary<string, ThingEntry> Things { get; init; }
}

/// <summary>The upper left corner of something in a picture.</summary>
internal sealed record PicturePlace
{
    [DataValue("The pixels from the left edge.", Minimum = 0)]
    public required int X { get; init; }

    [DataValue("The pixels from the upper edge.", Minimum = 0)]
    public required int Y { get; init; }
}

/// <summary>A thing that stands or lies on the ground.</summary>
internal sealed record ThingEntry
{
    [DataValue("Where it is in the picture.")]
    public required PicturePart Part { get; init; }

    [DataValue("How many pixels of it are below its tile.", Minimum = 0)]
    public required int Below { get; init; }

    [DataValue("Whether it lies flat on the ground, so that nobody is behind it.")]
    public required bool IsFlat { get; init; }
}

/// <summary>Draws the ground, the walls and the things of a map that is seen from above.</summary>
/// <remarks>
/// A solid tile without a mark is a wall. The patterns are several tiles large, so that the eye does not find the tiles, and where one of
/// them ends, each quarter of a tile gets the pattern for its edges.
/// </remarks>
internal sealed class GroundPicture : IDisposable
{
    private readonly GroundFile file;
    private readonly TileMap map;
    private readonly GroundLayout layout;
    private readonly string?[,] marks;
    private readonly SpriteSheet grounds;
    private readonly SpriteSheet things;

    public GroundPicture(GameData data, TileMap map, GraphicsDevice graphics)
    {
        file = data.Read(GroundFile.FileName, GroundFile.Format);
        this.map = map;
        marks = new string?[map.Columns, map.Rows];

        foreach (TileMark mark in map.Marks)
        {
            marks[mark.Column, mark.Row] = mark.Name;
        }

        layout = new GroundLayout(new MapGrounds(this));
        grounds = CreateSheet(data, file.GroundPicture, graphics);
        things = CreateSheet(data, file.ThingPicture, graphics);
        MostTilesAround = (int)MathF.Ceiling((float)file.Things.Values.Max(thing => Math.Max(thing.Part.Width, thing.Part.Height)) / file.PixelsPerTile);
    }

    /// <summary>How many tiles around its own tile a thing can reach.</summary>
    public int MostTilesAround { get; }

    /// <summary>Draws the ground, and puts the walls and things that stand there into the order.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="visible">The tiles that the picture shows.</param>
    /// <param name="order">The order.</param>
    public void Draw(Frame frame, TileRange visible, DrawOrder order)
    {
        TileRange all = visible.Grow(MostTilesAround);

        for (int row = Math.Max(all.FirstRow, 0); row <= Math.Min(all.LastRow, map.Rows - 1); row++)
        {
            for (int column = Math.Max(all.FirstColumn, 0); column <= Math.Min(all.LastColumn, map.Columns - 1); column++)
            {
                DrawTile(frame, column, row, order);
            }
        }
    }

    /// <summary>Draws one of the things of the file at a tile, such as a chest that the corner keeps itself.</summary>
    public void DrawThing(Frame frame, string thing, int column, int row)
    {
        ThingEntry entry = file.Things.TryGetValue(thing, out ThingEntry? found)
            ? found
            : throw DataMistake.In(GroundFile.FileName, $"'things' has no '{thing}'. Add it.");
        DrawThing(frame, entry, column, row, entry.IsFlat ? DrawLayer.Ground : DrawLayer.Standing);
    }

    /// <summary>Draws a wall or a thing from the order.</summary>
    public void DrawStanding(Frame frame, StandingKind kind, int number)
    {
        (int row, int column) = Math.DivRem(number, map.Columns);

        if (kind == StandingKind.Wall)
        {
            DrawWall(frame, column, row);
        }
        else
        {
            DrawThing(frame, file.Things[marks[column, row]!], column, row, DrawLayer.Standing);
        }
    }

    public void Dispose()
    {
        grounds.Texture.Dispose();
        things.Texture.Dispose();
    }

    private SpriteSheet CreateSheet(GameData data, string picture, GraphicsDevice graphics)
    {
        return new SpriteSheet(graphics.CreateTexture(Image.Load(data, picture), TextureFilter.Pixelated), file.PixelsPerTile);
    }

    private void DrawTile(Frame frame, int column, int row, DrawOrder order)
    {
        int number = (row * map.Columns) + column;

        if (layout.IsWall(column, row))
        {
            order.Add(StandingKind.Wall, number, row);
            return;
        }

        DrawPart(frame, FindTile(file.Ground, 0, column, row, file.GroundTiles), new Vector2(column, row), DrawLayer.Ground);

        if (layout.GetGround(column, row) is string ground)
        {
            // Going through the list itself would make garbage in every picture.
            for (int index = 0; index < TileQuarter.All.Count; index++)
            {
                TileQuarter quarter = TileQuarter.All[index];
                DrawQuarter(frame, file.LaidGrounds[ground], layout.FindCaseOfGround(ground, column, row, quarter), column, row, quarter, row, DrawLayer.Ground);
            }
        }

        if (marks[column, row] is not string mark || !file.Things.TryGetValue(mark, out ThingEntry? thing))
        {
            return;
        }

        if (thing.IsFlat)
        {
            DrawThing(frame, thing, column, row, DrawLayer.Ground);
        }
        else
        {
            order.Add(StandingKind.Thing, number, row);
        }
    }

    /// <summary>Draws the front of a wall, and its upper side one tile higher.</summary>
    private void DrawWall(Frame frame, int column, int row)
    {
        int half = file.PixelsPerTile / 2;

        for (int side = 0; side < 2 && !layout.IsWall(column, row - 1); side++)
        {
            int pattern = layout.IsWall(column + (side * 2) - 1, row) ? 0 : 1;
            PixelRegion tile = FindTile(file.WallFront, pattern, column, 0, file.PatternTiles);
            DrawPart(
                frame,
                new PixelRegion(tile.X + (side * half), file.WallFront.Y, half, file.PixelsPerTile),
                new Vector2(column + (side * 0.5f), row),
                DrawLayer.Standing);
        }

        for (int index = 0; index < TileQuarter.All.Count; index++)
        {
            TileQuarter quarter = TileQuarter.All[index];
            DrawQuarter(frame, file.WallTop, layout.FindCaseOfWall(column, row, quarter), column, row, quarter, row + 1, DrawLayer.Standing);
        }
    }

    private void DrawThing(Frame frame, ThingEntry thing, int column, int row, int layer)
    {
        float tilesWide = (float)thing.Part.Width / file.PixelsPerTile;
        Vector2 lowerLeft = new(column + ((1f - tilesWide) / 2f), row - ((float)thing.Below / file.PixelsPerTile));
        DrawPart(frame, thing.Part.Pixels, lowerLeft, layer, things);
    }

    private void DrawQuarter(
        Frame frame, PicturePlace place, QuarterCase edges, int column, int row, TileQuarter quarter, int drawnRow, int layer)
    {
        int half = file.PixelsPerTile / 2;
        PixelRegion tile = FindTile(place, (int)edges, column, row, file.PatternTiles);
        PixelRegion region = new(tile.X + (quarter.IsRight ? half : 0), tile.Y + (quarter.IsUpper ? 0 : half), half, half);
        DrawPart(frame, region, new Vector2(column + (quarter.IsRight ? 0.5f : 0f), drawnRow + (quarter.IsUpper ? 0.5f : 0f)), layer);
    }

    private void DrawPart(Frame frame, PixelRegion region, Vector2 lowerLeft, int layer, SpriteSheet? sheet = null)
    {
        Vector2 size = new Vector2(region.Width, region.Height) / file.PixelsPerTile;
        frame.Draw(new Sprite(sheet ?? grounds)
        {
            Region = region,
            Position = new Vector3(lowerLeft + (size / 2f), 0f),
            Size = size,
            Layer = layer,
        });
    }

    /// <summary>Finds the part of a pattern that a tile shows. Rows count up, and pixels down.</summary>
    private PixelRegion FindTile(PicturePlace place, int pattern, int column, int row, int tilesOfPattern)
    {
        int size = file.PixelsPerTile;
        int x = place.X + (pattern * tilesOfPattern * size) + (column % tilesOfPattern * size);
        int y = place.Y + ((tilesOfPattern - 1 - (row % tilesOfPattern)) * size);
        return new PixelRegion(x, y, size, size);
    }

    /// <summary>Tells the engine where the grounds and walls are, so that it finds their edges. Outside of the map everything is wall.</summary>
    private sealed class MapGrounds(GroundPicture picture) : IGroundTiles
    {
        public int Columns => picture.map.Columns;

        public int Rows => picture.map.Rows;

        public string? GetGround(int column, int row)
        {
            return picture.marks[column, row] is string mark && picture.file.LaidGrounds.ContainsKey(mark) ? mark : null;
        }

        public bool IsWall(int column, int row)
        {
            return !picture.map.Contains(column, row)
                || (picture.map.GetShape(column, row) == TileShape.Solid && picture.marks[column, row] is null);
        }
    }
}
