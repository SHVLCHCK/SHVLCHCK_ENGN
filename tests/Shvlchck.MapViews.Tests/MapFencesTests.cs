// 270101_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews.Tests;

/// <summary>Which piece of a fence is drawn where, on small maps. Each piece has the name of its sides.</summary>
public sealed class MapFencesTests
{
    private static readonly IReadOnlyDictionary<char, string> Marks = new Dictionary<char, string>
    {
        ['f'] = "fence", ['G'] = "gate", ['t'] = "tree",
    };

    [Fact]
    public void AClosedYardHasItsCornersAndUprightSides()
    {
        string[] pieces = Describe(
            ".......",
            ".fffff.",
            ".f.f.f.",
            ".f...f.",
            ".fffff.",
            ".......");

        Assert.Equal(
            [
                "right-down", "fence", "right-down-left", "fence", "down-left",
                "up-down", "up", "up-down",
                "up-down", "up-down",
                "up-right", "fence", "fence", "fence", "up-left",
            ],
            pieces);
    }

    [Fact]
    public void AFenceJoinsAGateAndTheGateTurnsWithIt()
    {
        Assert.Equal(["right", "gate", "left"], Describe(".....", ".fGf.", "....."));
        Assert.Equal(["down", "gate-side", "up"], Describe("...", ".f.", ".G.", ".f.", "..."));

        // A gate in a corner stays as it is, because there is a fence beside it too.
        Assert.Equal(["down", "gate", "left"], Describe("....", ".f..", ".Gf.", "...."));
    }

    [Fact]
    public void AFenceDoesNotJoinOtherThings()
    {
        Assert.Equal(["tree", "alone", "tree"], Describe(".....", ".tft.", "....."));
    }

    /// <summary>A row that comes to a wall shall not end in front of it.</summary>
    [Fact]
    public void ARowGoesOnUpToAWallAndToTheEdgeOfTheMap()
    {
        Assert.Equal(["fence", "left"], Describe("#ff.", "...."));
        Assert.Equal(["right", "fence"], Describe("....", ".ff#"));
        Assert.Equal(["fence", "left"], Describe("....", "ff..", "...."));
        Assert.Equal(["up-down", "up"], Describe(".#.", ".f.", ".f.", "..."));
    }

    [Fact]
    public void ASetWithoutAPieceLooksLikeTheUsualFence()
    {
        MapGroundFile file = CreateFile(new Dictionary<string, string> { ["up"] = "up" });
        Assert.Equal(["fence", "up"], Describe(file, "...", ".f.", ".f.", "..."));
    }

    [Theory]
    [InlineData("right-up", "up", "'fences.fence.pieces' has 'right-up', which is no set of sides")]
    [InlineData("up", "post", "'fences.fence.pieces.up' is 'post', but 'things' has no 'post'")]
    public void AMistakeInThePiecesIsExplained(string sides, string thing, string message)
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => Describe(CreateFile(new Dictionary<string, string> { [sides] = thing }), "..."));
        Assert.Contains(message, mistake.Message, StringComparison.Ordinal);
        Assert.Contains("SHV26001", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFenceOrASideWithoutAThingIsExplained()
    {
        MapGroundFile file = CreateFile(new Dictionary<string, string>());
        MapGroundFile noFence = file with { Things = file.Things!.Where(thing => thing.Key != "fence").ToDictionary() };
        MapGroundFile noSide = file with { Things = file.Things!.Where(thing => thing.Key != "gate-side").ToDictionary() };

        Assert.Contains("'things' has no 'fence'", Assert.Throws<ShvlchckException>(() => Describe(noFence, "...")).Message, StringComparison.Ordinal);
        Assert.Contains("'things.gate.fromSide'", Assert.Throws<ShvlchckException>(() => Describe(noSide, "...")).Message, StringComparison.Ordinal);
    }

    /// <summary>Gives the pieces of all marks, from the top row to the bottom row and from left to right.</summary>
    private static string[] Describe(params string[] rows)
    {
        FenceSides[] all = [.. Enumerable.Range(0, 16).Select(sides => (FenceSides)sides)];

        // The usual fence goes from left to right, as in most files.
        return Describe(CreateFile(all.Select(MapFences.GetName).Where(name => name != "right-left").ToDictionary(name => name)), rows);
    }

    private static string[] Describe(MapGroundFile file, params string[] rows)
    {
        TileMap map = MarkedMaps.Read(Marks, rows);
        string?[,] marks = new string?[map.Columns, map.Rows];

        foreach (TileMark mark in map.Marks)
        {
            marks[mark.Column, mark.Row] = mark.Name;
        }

        IReadOnlyDictionary<string, MapThing> things = file.Things!;
        MapFences fences = new(
            things, file.Fences!, "ground.json", marks, (column, row) => !map.Contains(column, row) || map.GetShape(column, row) == TileShape.Solid);
        return
        [
            .. map.Marks.OrderByDescending(mark => mark.Row).ThenBy(mark => mark.Column)
                .Select(mark => things.Single(thing => ReferenceEquals(thing.Value, fences.FindThing(mark.Name, mark.Column, mark.Row))).Key),
        ];
    }

    private static MapGroundFile CreateFile(IReadOnlyDictionary<string, string> pieces)
    {
        PatternPlace place = new() { X = 0, Y = 0 };
        IEnumerable<string> names = ["fence", "gate-side", "tree", .. pieces.Values.Where(name => name != "post")];
        Dictionary<string, MapThing> things = names.Distinct().ToDictionary(name => name, _ => CreateThing());
        things["gate"] = CreateThing() with { FromSide = "gate-side" };
        return new MapGroundFile
        {
            GroundPicture = "ground.png",
            ThingPicture = "things.png",
            PixelsPerTile = 2,
            GroundTiles = 1,
            PatternTiles = 1,
            Ground = place,
            WallTop = place,
            WallFront = place,
            LaidGrounds = new Dictionary<string, PatternPlace>(),
            Things = things,
            Fences = new Dictionary<string, MapFence> { ["fence"] = new() { Joins = ["gate"], Pieces = pieces } },
        };
    }

    private static MapThing CreateThing()
    {
        return new MapThing { Part = new PicturePart { X = 0, Y = 0, Width = 2, Height = 2 }, Below = 0, IsFlat = false };
    }
}
