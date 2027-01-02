// 270101_code
// 261231_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TileMaps.Tests;

public sealed class TileMapTests
{
    [Fact]
    public void AMirroredMapHasItsSlopesAndMarksOnTheOtherSide()
    {
        TileShape[,] shapes = new TileShape[3, 2];
        shapes[0, 0] = TileShape.SteepUpRight;
        shapes[1, 0] = TileShape.Solid;
        shapes[2, 1] = TileShape.GentleUpLeftHigh;
        TileMap map = new(shapes, [new TileMark("door", 0, 1)]) { IsSolidAboveAndBelow = true };

        TileMap mirrored = map.Mirror();

        Assert.Equal(TileShape.SteepUpLeft, mirrored.GetShape(2, 0));
        Assert.Equal(TileShape.Solid, mirrored.GetShape(1, 0));
        Assert.Equal(TileShape.GentleUpRightHigh, mirrored.GetShape(0, 1));
        Assert.Equal((2, 1), (mirrored.Marks[0].Column, mirrored.Marks[0].Row));
        Assert.True(mirrored.IsSolidAboveAndBelow);
        Assert.Equal(new Vector2(2.75f, 1f), map.MirrorPlace(new Vector2(0.25f, 1f)));
    }

    [Fact]
    public void AMapThatIsMirroredTwiceIsTheSameAgain()
    {
        TileShape[] all = Enum.GetValues<TileShape>();
        TileShape[,] shapes = new TileShape[all.Length, 1];

        for (int column = 0; column < all.Length; column++)
        {
            shapes[column, 0] = all[column];
        }

        TileMap twice = new TileMap(shapes).Mirror().Mirror();

        Assert.Equal(all, Enumerable.Range(0, all.Length).Select(column => twice.GetShape(column, 0)));
    }

    [Fact]
    public void AChangedCopyLeavesTheMapAsItWas()
    {
        TileMark mark = new("loose-earth", 1, 0);
        TileMap map = new(MapDrawing.ReadShapes(["##"]), [mark]) { IsSolidAboveAndBelow = true };

        TileMap copy = map.Copy();
        copy.SetShape(1, 0, TileShape.Empty);

        Assert.Equal(TileShape.Solid, copy.GetShape(0, 0));
        Assert.Equal(TileShape.Empty, copy.GetShape(1, 0));
        Assert.Equal(TileShape.Solid, map.GetShape(1, 0));
        Assert.Equal([mark], copy.Marks);
        Assert.True(copy.IsSolidAboveAndBelow);
    }

    [Fact]
    public void ChangingTheTilesThatAMapWasMadeOfDoesNotChangeTheMap()
    {
        TileShape[,] shapes = MapDrawing.ReadShapes(["#"]);
        TileMap map = new(shapes);

        shapes[0, 0] = TileShape.Empty;

        Assert.Equal(TileShape.Solid, map.GetShape(0, 0));
    }

    [Fact]
    public void BesideTheMapIsAWallAndAboveAndBelowIsNothing()
    {
        TileMap map = MapDrawing.Read(".#", "#.");

        Assert.Equal((TileShape.Solid, TileShape.Solid), (map.GetShape(-1, 0), map.GetShape(2, 5)));
        Assert.Equal((TileShape.Empty, TileShape.Empty), (map.GetShape(0, -1), map.GetShape(1, 2)));
    }

    [Fact]
    public void AMapForAViewFromAboveIsClosedOnAllSides()
    {
        TileMap map = MapDrawing.Read("..", "..");

        map.IsSolidAboveAndBelow = true;

        Assert.All([(-1, 0), (2, 0), (0, -1), (1, 2)], place => Assert.Equal(TileShape.Solid, map.GetShape(place.Item1, place.Item2)));
        Assert.Equal(TileShape.Empty, map.GetShape(1, 1));
    }

    [Theory]
    [InlineData(-1, 0, "column -1 and row 0")]
    [InlineData(3, 0, "column 3 and row 0")]
    [InlineData(0, -1, "column 0 and row -1")]
    [InlineData(0, 2, "column 0 and row 2")]
    public void ATileOutsideTheMapCannotChange(int column, int row, string expected)
    {
        TileMap map = MapDrawing.Read("...", "...");

        string message = Assert.Throws<ArgumentOutOfRangeException>(() => map.SetShape(column, row, TileShape.Solid)).Message;

        Assert.Contains(expected, message);
        Assert.Contains("the map has the columns 0 to 2 and the rows 0 to 1.", message);
        Assert.False(map.Contains(column, row));
    }

    [Fact]
    public void AMapThatCannotBeIsRefused()
    {
        Assert.Contains("at least one column", Assert.Throws<ArgumentException>(() => new TileMap(new TileShape[0, 5])).Message);

        string message = Assert.Throws<ArgumentException>(() => new TileMap(new TileShape[2, 2], [new TileMark("start", 2, 0)])).Message;
        Assert.Contains("The mark 'start' is at column 2 and row 0", message);
    }

    [Fact]
    public void AllMarksWithANameAreFoundInTheirOrder()
    {
        TileMap map = new(new TileShape[4, 1], [new TileMark("rat", 2, 0), new TileMark("door", 1, 0), new TileMark("rat", 0, 0)]);

        Assert.Equal([2, 0], map.FindMarks("rat").Select(mark => mark.Column));
        Assert.Empty(map.FindMarks("bat"));
        Assert.Equal(new Vector2(1.5f, 0.5f), map.FindMarks("door").Single().Center);
    }

    [Fact]
    public void AMarkKnowsWhereFeetStandInIt()
    {
        Assert.Equal(new System.Numerics.Vector2(4.5f, 7f), new TileMark("start", 4, 7).BottomCenter);
    }

    [Fact]
    public void AMapInAFileIsLoaded()
    {
        TileMap map = Load("""{ "formatVersion": 1, "cave": { "map": { "legend": { ".": { "shape": "empty" }, "#": { "shape": "solid" } }, "rows": [".#"] } } }""");

        Assert.Equal((TileShape.Empty, TileShape.Solid), (map.GetShape(0, 0), map.GetShape(1, 0)));
    }

    [Fact]
    public void AllMistakesOfAFileAreListedWithTheirPlaces()
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Load("""
            {
              "formatVersion": 1,
              "cave": {
                "map": {
                  "legend": { ".": { "shape": "empty" } },
                  "rows": [
                    "..",
                    "x.",
                    "."
                  ]
                }
              }
            }
            """));

        Assert.StartsWith("SHV8001: level.json, line 8, column 10: The legend does not explain 'x'.", error.Message);
        Assert.Contains($"{Environment.NewLine}level.json, line 9, column 11: This row has 1 tiles", error.Message);
    }

    private static TileMap Load(string json)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo("level.json"), json);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        TestLevel level = data.Read("level.json", TestLevel.Format);
        return TileMap.Load(data, "level.json", level.Cave.Map, "cave.map");
    }

    [Fact]
    public void ATileIsFoundByItsNameAndByItsPlace()
    {
        TileMap map = new(MapDrawing.ReadShapes(["...", "###"]), [new TileMark("chest", 2, 1), new TileMark("chest", 0, 1)]);

        Assert.Equal(new Vector2(2.5f, 1f), map.FindTile("chest", "levels/meadow.json").BottomCenter);
        Assert.Equal("chest", map.FindMark(new Vector2(0.9f, 1.1f)));
        Assert.Null(map.FindMark(new Vector2(1.5f, 1.5f)));
        Assert.Null(map.FindMark(new Vector2(-0.1f, 1.5f)));
        Assert.Equal(new Vector2(3f, 2f), map.Size);
    }

    [Fact]
    public void AMapThatIsTooLargeIsAMistakeInTheFile()
    {
        TileMap map = new(MapDrawing.ReadShapes(["...", "..."]));

        map.ThrowIfLargerThan(6, "board.json");

        Assert.Contains("6 tiles", Assert.Throws<ShvlchckException>(() => map.ThrowIfLargerThan(5, "board.json")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingTileIsAMistakeInTheFile()
    {
        TileMap map = new(MapDrawing.ReadShapes(["..."]));

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => map.FindTile("player", "levels/meadow.json"));

        Assert.Contains("levels/meadow.json", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("'player'", mistake.Message, StringComparison.Ordinal);
    }
}

/// <summary>A level file as a game could have it, with its map in a group.</summary>
internal sealed record TestLevel
{
    public static DataFormat<TestLevel> Format { get; } = new("level", version: 1, "A level.", TestJson.Default.TestLevel);

    [DataValue("The cave.")]
    public required TestCave Cave { get; init; }
}

internal sealed record TestCave
{
    [DataValue("The map.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TestLevel))]
internal sealed partial class TestJson : JsonSerializerContext;
