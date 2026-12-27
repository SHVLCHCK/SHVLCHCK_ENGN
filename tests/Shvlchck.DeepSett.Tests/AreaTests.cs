// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.TileMaps;
using Shvlchck.Travel;

namespace Shvlchck.DeepSett.Tests;

public sealed class AreaTests
{
    [Fact]
    public void AnAreaKnowsItsWallsAndMarks()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea(
            "#~.T",
            "#S,.");

        Area area = Load(folder);

        Assert.Equal(new Vector2(1.5f, 0f), area.Start);
        Assert.Equal((true, false, false), (area.IsWall(0, 0), area.IsWall(1, 1), area.IsWall(3, 1)));
        Assert.Equal(
            (null, "water", null, "tree", "soft-ground"),
            (area.GetMark(0, 1), area.GetMark(1, 1), area.GetMark(2, 1), area.GetMark(3, 1), area.GetMark(2, 0)));
        Assert.Equal((null, false), (area.GetMark(-1, 0), area.IsWall(-1, 0)));

        // She cannot walk through a tree or water, nor out of the area.
        Assert.Equal((TileShape.Solid, TileShape.Solid), (area.Map.GetShape(3, 1), area.Map.GetShape(1, 1)));
        Assert.Equal((TileShape.Solid, TileShape.Solid), (area.Map.GetShape(1, 2), area.Map.GetShape(1, -1)));
    }

    [Theory]
    [InlineData("...", "has 0 tiles with the mark 'start'")]
    [InlineData("S.S", "has 2 tiles with the mark 'start'")]
    public void AnAreaNeedsExactlyOneStart(string row, string expected)
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea(row);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));

        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMarkWithoutAPictureIsAMistakeWithItsPlace()
    {
        using TemporaryDataFolder folder = new();
        folder.Change("areas/test-area.json", "\"mark\": \"tree\"", "\"mark\": \"trea\"");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));

        Assert.Contains("line ", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("'trea'", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("world/things.json", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SlopesAreOnlyForTheViewFromTheSide()
    {
        using TemporaryDataFolder folder = new();
        folder.Change("areas/test-area.json", "\"#\": { \"shape\": \"solid\" }", "\"#\": { \"shape\": \"steepUpRight\" }");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));

        Assert.Contains("'#'", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAreaKnowsWhereItsEnemiesLive()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea("r..b", "S~#t");

        Area area = Load(folder);

        Assert.Equal(
            [new EnemyHome(EnemyKind.Boar, (3, 1)), new EnemyHome(EnemyKind.Rat, (0, 1)), new EnemyHome(EnemyKind.Toad, (3, 0))],
            area.Enemies.OrderBy(enemy => enemy.Kind.ToString()));
        Assert.True(area.IsHigh(2, 0));
        Assert.False(area.IsHigh(1, 0));
        Assert.True(area.IsHigh(-1, 0));
        Assert.True(area.IsHighAnywhere(GroundBox.Around(new Vector2(1.9f, 0.5f), 0.4f)));
        Assert.False(area.IsHighAnywhere(GroundBox.Around(new Vector2(1.7f, 0.5f), 0.4f)));
    }

    [Fact]
    public void AnEnemyInAWallIsAMistake()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea("S.r");
        folder.Change("areas/test-area.json", "{ \"shape\": \"empty\", \"mark\": \"rat\" }", "{ \"shape\": \"solid\", \"mark\": \"rat\" }");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));

        Assert.Contains("'rat' is where an enemy lives", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownPlaceIsAMistakeThatListsAllPlaces()
    {
        using TemporaryDataFolder folder = new();
        folder.Change("areas/test-area.json", "\"place\": \"forest\"", "\"place\": \"desert\"");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));

        Assert.Contains("'desert'", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("burrow, forest, village", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>Whoever looks at the picture must be able to say where she can walk.</summary>
    [Theory]
    [InlineData("tree", "empty", "a thing that stands there")]
    [InlineData("water", "empty", "water")]
    [InlineData("flowers", "solid", "a thing that lies flat")]
    [InlineData("soft-ground", "solid", "ground to walk on")]
    [InlineData("baker", "empty", "a villager")]
    [InlineData("honeyguide", "solid", "where a bird sits")]
    public void ATileMustBeAsItLooks(string mark, string shape, string meaning)
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea("S.T");
        folder.Change("areas/test-area.json", "{ \"shape\": \"solid\", \"mark\": \"tree\" }", $"{{ \"shape\": \"{shape}\", \"mark\": \"{mark}\" }}");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));

        Assert.Contains($"The mark '{mark}' is {meaning}", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void HintsOfTheHoneyguideNeedABird()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea("S.T");
        folder.Change("areas/test-area.json", "\"map\":", "\"honeyguideSays\": \"conversations/short.json\", \"map\":");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));

        Assert.Contains("the map has no honeyguide", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>The house is 5 tiles wide and 3 deep, and its mark is on the lower left one.</summary>
    [Theory]
    [InlineData(null, "ooooo", "ooooo", "Toooo", "S....")]
    [InlineData("Put its mark on the lower left one", "ooooo", "oo.oo", "Toooo", "S....")]
    [InlineData("Put its mark on the lower left one", "ooooo", "ooooo", "ooooT", "S....")]
    [InlineData("no thing covers it", "oooooo", "ooooo.", "Toooo.", "S.....")]
    public void AHouseCoversAllItsTiles(string? expected, params string[] rows)
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea(rows);
        folder.Change("areas/test-area.json", "\"mark\": \"tree\"", "\"mark\": \"house\"");
        folder.Change("areas/test-area.json", "\"mark\": \"stone\"", "\"mark\": \"covered\"");

        if (expected is null)
        {
            Assert.False(Load(folder).IsWall(1, 2));
            return;
        }

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));
        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>The game reads only the area that she is in, so a mistake in another one would show up late.</summary>
    [Fact]
    public void EveryAreaOfTheGameCanBeUsed()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        IReadOnlyList<string> names = AreasFile.Read(data).Areas;
        IEnumerable<string> files = data.FileNames.Where(name => name.StartsWith("areas/", StringComparison.Ordinal));
        Assert.Equal(files.Order(StringComparer.Ordinal), names.Order(StringComparer.Ordinal));

        Area[] areas = [.. names.Select(name => GameFiles.Read(data, stepsPerSecond: 60, name).Area)];

        Assert.Superset(new HashSet<string> { "village", "forest", "burrow" }, areas.Select(area => area.Place).ToHashSet());
    }

    /// <summary>
    /// She can get to every exit from wherever she is, and where she comes through an exit, no enemy notices her before she has looked around.
    /// </summary>
    [Fact]
    public void NobodyIsStuckOrSurprisedWhereSheArrives()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);

        Assert.All(AreasFile.Read(data).Areas, fileName =>
        {
            GameFiles files = GameFiles.Read(data, stepsPerSecond: 60, fileName);
            Area area = files.Area;

            // Some exits are behind a door or a heap of earth, so look at the area with everything opened and dug away.
            (int Column, int Row)[] everyTile = [.. Enumerable.Range(0, area.Map.Columns)
                .SelectMany(column => Enumerable.Range(0, area.Map.Rows).Select(row => (column, row)))];
            Area opened = area.Copy(everyTile, everyTile);

            Assert.All(area.Places, place =>
            {
                HashSet<string?> reached = [.. ListReachedTiles(opened, place.Value.Feet).Select(tile => area.GetMark(tile.Column, tile.Row))];
                Assert.Superset(area.Exits.Keys.ToHashSet<string?>(), reached);
                Assert.All(place.Key == AreaMark.Start ? [] : area.Enemies, enemy =>
                {
                    float distance = Vector2.Distance(place.Value.Feet, new Vector2(enemy.Tile.Column + 0.5f, enemy.Tile.Row + 0.5f));
                    CommonEnemyRules rules = files.Rules.Enemies.GetCommon(enemy.Kind);
                    Assert.True(
                        distance > rules.NoticesWithinTiles + rules.Stroll.Tiles,
                        $"In {fileName}, a {enemy.Kind} is only {distance:0.0} tiles away from '{place.Key}'.");
                });
            });
        });
    }

    [Fact]
    public void TheAreasOfTheAdventureAreConnected()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        IEnumerable<(string From, string To)> ways = AreasFile.Read(data).Areas.SelectMany(
            from => (data.Read(from, AreaFile.Format).Exits ?? new Dictionary<string, AreaExit>()).Values.Select(exit => (from, exit.LeadsTo)));

        Assert.Equal(
            [
                ("areas/badger-den.json", "areas/burrow.json"),
                ("areas/burrow.json", "areas/badger-den.json"),
                ("areas/burrow.json", "areas/old-grove.json"),
                ("areas/forest-path.json", "areas/hollow.json"),
                ("areas/forest-path.json", "areas/old-grove.json"),
                ("areas/forest-path.json", "areas/village.json"),
                ("areas/hollow.json", "areas/forest-path.json"),
                ("areas/old-grove.json", "areas/burrow.json"),
                ("areas/old-grove.json", "areas/forest-path.json"),
                ("areas/village.json", "areas/forest-path.json"),
            ],
            ways.Order());
    }

    [Theory]
    [InlineData("\"leadsTo\": \"areas/second.json\"", "\"leadsTo\": \"areas/test-area.json\"", "line 6, column 29", "'areas/test-area.json', which is not an area of the game")]
    [InlineData("\"place\": \"arrival\"", "\"place\": \"cellar\"", "line 6, column 59", "'cellar', which areas/second.json does not have. Its places are arrival, start")]
    public void AWayThatLeadsNowhereIsAMistakeWithItsPlace(string right, string wrong, string place, string expected)
    {
        using TemporaryDataFolder folder = new();
        folder.DrawTwoAreas(["S.A.E"], ["S.A.E"]);
        folder.Change("areas/first.json", right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.StartsWith($"SHV10001: areas/first.json, {place}", mistake.Message, StringComparison.Ordinal);
        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"way-out\": {", "\"path\": {", "line 6, column 6", "The exit 'path' has the name of something else")]
    [InlineData("\"way-out\": {", "\"secret\": {", "line 6, column 6", "No tile of the map has the mark 'secret'")]
    [InlineData("\"arrival\": {", "\"tree\": { \"facing\": \"up\" }, \"arrival\": {", "line 9, column 6", "The place 'tree' has the name of something else")]
    [InlineData("\"arrival\": {", "\"way-out\": { \"facing\": \"up\" }, \"arrival\": {", "line 6, column 6", "The exit 'way-out' has the name of something else")]
    [InlineData("\"S.A.E\"", "\"SAA.E\"", "line 9, column 6", "The map has 2 tiles with the mark 'arrival'")]
    [InlineData("{ \"shape\": \"empty\", \"mark\": \"way-out\" }", "{ \"shape\": \"solid\", \"mark\": \"way-out\" }", "line ", "'way-out' is a way to another area")]
    public void ANameOnTheMapThatCannotBeRightIsAMistakeWithItsPlace(string right, string wrong, string place, string expected)
    {
        using TemporaryDataFolder folder = new();
        folder.DrawTwoAreas(["S.A.E"], ["S.A.E"]);
        folder.Change("areas/first.json", right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.Contains($"areas/first.json: {place}", mistake.Message, StringComparison.Ordinal);
        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>The game begins in the first area, so a mistake in the second one would otherwise wait for the player.</summary>
    [Fact]
    public void AMistakeInAnotherAreaIsFoundAtOnce()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawTwoAreas(["S.A.E"], ["S.A.E"]);
        folder.Change("areas/second.json", "\"place\": \"arrival\"", "\"place\": \"cellar\"");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.Contains("areas/second.json, line 6, column 58", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>The check command reads each file on its own, and finds this without any code of the game.</summary>
    [Fact]
    public void AnAreaWithoutAFileIsFoundWhileReading()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawTwoAreas(["S.A.E"], ["S.A.E"]);
        folder.Change("areas/first.json", "areas/second.json", "areas/third.json");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.Contains("areas/third.json", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("line 6", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceWithoutRoomForHerIsAMistake()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawTwoAreas(["S.A.E", "....."], ["S...E", "...#A"]);
        folder.Change("walk.json", "\"tilesWide\": 0.625", "\"tilesWide\": 1.5");

        // The start is in a corner too, so the box is too large for both.
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60, "areas/second.json"));

        Assert.Contains("areas/second.json", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AListWithoutAreasIsAMistake()
    {
        using TemporaryDataFolder folder = new();
        folder.Change("areas.json", "\"areas/test-area.json\"", "");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.Contains("areas.json: 'areas' is empty", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ABoxThatHasNoRoomAtTheStartIsAMistake()
    {
        using TemporaryDataFolder folder = new();
        folder.DrawArea("#.#", "#S#");
        folder.Change("walk.json", "\"tilesWide\": 0.625", "\"tilesWide\": 1.5");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.Contains("too large", mistake.Message, StringComparison.Ordinal);
    }

    private static HashSet<(int Column, int Row)> ListReachedTiles(Area area, Vector2 feet)
    {
        Queue<(int Column, int Row)> next = new([((int)feet.X, (int)feet.Y)]);
        HashSet<(int Column, int Row)> reached = [.. next];

        while (next.TryDequeue(out (int Column, int Row) tile))
        {
            foreach ((int right, int up) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                (int Column, int Row) neighbor = (tile.Column + right, tile.Row + up);

                if (area.Map.GetShape(neighbor.Column, neighbor.Row) == TileShape.Empty && reached.Add(neighbor))
                {
                    next.Enqueue(neighbor);
                }
            }
        }

        return reached;
    }

    private static Area Load(TemporaryDataFolder folder)
    {
        LookFile look = folder.Data.Read(LookFile.FileName, LookFile.Format);
        return Area.Load(folder.Data, "areas/test-area.json", AreaPictures.Read(folder.Data, look));
    }
}
