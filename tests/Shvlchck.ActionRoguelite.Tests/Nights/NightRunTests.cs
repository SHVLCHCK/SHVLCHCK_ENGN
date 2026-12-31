// 261231_code
// 261231_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.TileMaps;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>Going from room to room, and going on with a saved night.</summary>
public sealed class NightRunTests
{
    private static readonly IReadOnlyDictionary<string, int> None = new Dictionary<string, int>();

    [Fact]
    public void TheWaysCloseWhenTheFightBeginsAndOpenWhenItIsWon()
    {
        NightRun run = TestNight.Create(health: TestNight.ManyHearts);
        run.Begin(1);
        RoomVisit visit = run.Visit;
        RoomExit exit = visit.Ways.Exits[0];
        Assert.Equal((true, TileShape.Empty), (visit.Ways.AreOpen, visit.Map.GetShape(exit.Left, exit.Row)));

        visit.WaitUntil(() => !visit.Ways.AreOpen, TestRoom.StepsPerSecond);
        Assert.Equal((0, TileShape.Solid), (visit.Enemies.All.Length, visit.Map.GetShape(exit.Left, exit.Row)));

        run.PlayUntil(new NightPlayer(1), () => visit.IsWon);
        Assert.False(visit.Ways.AreOpen);
        visit.WaitUntil(() => visit.Ways.AreOpen, TestRoom.StepsPerSecond);
        Assert.Equal(TileShape.Empty, visit.Map.GetShape(exit.Left, exit.Row));
    }

    /// <summary>The way that she takes leads where its sign says, and the hearts and the tool come with her.</summary>
    [Fact]
    public void SheTakesHerHeartsAndHerToolIntoTheNextRoom()
    {
        NightRun run = TestNight.Create(health: TestNight.ManyHearts);
        run.Begin(3);
        PlanPlace first = run.Place;
        run.Step(new RoomWish(default, IsChangingTool: true));
        run.Visit.WaitUntil(() => run.Visit.Heroine.Health < TestNight.ManyHearts, 3600);
        RoomVisit before = run.Visit;

        run.PlayIntoNextRoom(new NightPlayer(1));

        Assert.Equal(first.LeadsTo[before.ChosenWay], run.Place.Number);
        Assert.Equal(run.Place.Room, run.Visit.Room.Name);
        Assert.Equal((before.Heroine.Health, 1), (run.Visit.Heroine.Health, run.Visit.ToolNumber));
        Assert.Equal(before.BeatenCount, run.Tally.Beaten);
        Assert.Equal(Arrival.WentOn, run.Arrival);
    }

    [Fact]
    public void ASavedNightGoesOnAtTheBeginningOfTheRoom()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files, health: TestNight.ManyHearts);
        run.Begin(4711);
        NightPlayer player = new(1);

        for (int room = 0; room < 3; room++)
        {
            run.PlayIntoNextRoom(player);
        }

        SavedNight saved = run.Night with { Health = Math.Min(run.Night.Health!.Value, 5) };
        run.Step(default);

        NightRun later = TestNight.Create(files, seed: 9);
        later.GoOn();

        Assert.Equal(Arrival.GoesOn, later.Arrival);
        AssertSame(saved, later.Night);
        Assert.Equal(run.Plan.Describe(), later.Plan.Describe());
        Assert.Equal((later.Visit.Room.Start, saved.Health), (later.Visit.Feet, later.Visit.Heroine.Health));
        Assert.Equal(4, saved.Visited.Count);
    }

    [Theory]
    [InlineData("\"night\": 4711", "\"night\": 99999")]
    [InlineData("\"night\": 4711", "\"night\": -3")]
    [InlineData("\"place\": 0", "\"place\": 500")]
    [InlineData("\"place\": 0", "\"place\": -1")]
    public void ANightThatCannotBeIsNoSavedNight(string old, string changed)
    {
        Assert.Null(SaveAndChange(old, changed).FindSaved());
    }

    [Theory]
    [InlineData("\"place\": 0", "\"place\": 0, \"health\": 99", 5, 0)]
    [InlineData("\"place\": 0", "\"place\": 0, \"health\": -4", 1, 0)]
    [InlineData("\"thing\": \"shovel\"", "\"thing\": \"spade\"", 5, 1)]
    public void WhatDoesNotFitAnymoreBecomesTheNearestThatDoes(string old, string changed, int health, int tool)
    {
        NightRun run = SaveAndChange(old, changed);
        run.GoOn();
        Assert.Equal((health, tool, 4711), (run.Visit.Heroine.Health, run.Visit.ToolNumber, run.Night.Number));
    }

    /// <summary>In a later version of the game, a room can look different or be gone. The plan is then made anew, and the place still counts.</summary>
    [Fact]
    public void ANightWithRoomsOfAnOlderVersionGoesOn()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        TestNight.Create(files).Begin(4711);
        using TestGameFolder folder = new();
        folder.Remove("rooms/two-pits.json");
        folder.Remove("rooms/first.json");
        using GameData data = folder.Open();

        NightRun later = TestNight.Create(data, files);
        later.GoOn();

        Assert.Equal((4711, 0, Arrival.GoesOn), (later.Night.Number, later.Night.Place, later.Arrival));
        later.Step(default);
    }

    [Fact]
    public void WhenSheIsBeatenTheNightIsOver()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files);
        run.Begin(7);
        RoomVisit visit = run.Visit;

        for (int step = 0; step < 36000 && run.Visit == visit; step++)
        {
            run.Step(default);
        }

        Assert.Equal(VisitEnd.Beaten, visit.End);
        Assert.True(run.IsOver && run.WasBeaten);
        Assert.Null(TestNight.Create(files).FindSaved());
    }

    [Fact]
    public void TheRopeEndsTheNight()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files);
        run.Begin(5);
        run.TryRoom("rope-chamber");
        run.Step(new RoomWish(default, IsSwinging: true));
        Assert.False(run.IsOver);

        ClimbUp(run);

        Assert.True(run.IsOver);
        Assert.Null(TestNight.Create(files).FindSaved());
    }

    /// <summary>In the hall, the rope counts only when the Landlord is beaten, and then the night is won.</summary>
    [Fact]
    public void TheRopeInTheHallCountsOnlyAfterTheFight()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files, health: TestNight.ManyHearts);
        run.Begin(5);
        run.TryRoom("landlords-hall");
        ClimbUp(run);
        Assert.False(run.IsOver);

        run.PlayUntil(new NightPlayer(1), () => run.IsOver);

        Assert.Equal((true, false, true), (run.IsOver, run.WasBeaten, run.Visit.Hall!.IsOver));
        Assert.Null(TestNight.Create(files).FindSaved());
    }

    /// <summary>
    /// Version 26.12.9.19 saved nights in the same way, also when the hall was still empty. Such a night goes on in the hall, and now the Landlord is there.
    /// </summary>
    [Fact]
    public void ANightThatWasSavedInTheEmptyHallGoesOnWithTheLandlord()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun first = TestNight.Create(files, health: TestNight.ManyHearts);
        first.Begin(4711);
        first.PlayUntil(new NightPlayer(4), () => first.Place.Kind == RoomKinds.Hall && first.Cover == 0f, mostMinutes: 40);

        NightRun later = TestNight.Create(files, health: TestNight.ManyHearts);
        Assert.NotNull(later.FindSaved());
        later.GoOn();

        Assert.Equal((RoomKinds.Hall, 4711, Arrival.GoesOn), (later.Place.Kind, later.Night.Number, later.Arrival));
        Assert.Equal((0, false), (later.Visit.Hall!.Landlord!.Stage, later.Visit.IsWon));
        later.PlayUntil(new NightPlayer(4), () => later.IsOver);
        Assert.False(later.WasBeaten);
    }

    [Fact]
    public void AChestOpensAfterTheFightAndGivesAnUpgrade()
    {
        NightRun run = TestNight.Create(health: TestNight.ManyHearts);
        run.TryRoom("treasure-corner");
        RoomVisit visit = run.Visit;
        Vector2 chest = visit.ThingPlace!.Value;
        AutomaticPlayer guide = new();

        for (int step = 0; step < 240; step++)
        {
            run.Step(new RoomWish(guide.FindWay(visit, chest - Vector2.UnitY)));
        }

        Assert.InRange(Vector2.Distance(visit.Heroine.Middle, chest), 0f, 1.2f);
        Assert.Equal((false, false), (visit.IsWon, visit.HasFoundThing));

        run.PlayUntil(new NightPlayer(1), () => visit.HasFoundThing);

        Assert.Equal((true, 1), (run.Choice?.IsFromChest, run.Tally.Treasures));
        Assert.Single(run.Upgrades);
    }

    /// <summary>Every room with enemies can be won in both directions and on each level, and nobody ever stands in a wall or a pit.</summary>
    [Fact]
    public void EveryFightCanBeWonAndNobodyStandsInAWall()
    {
        using GameData data = TestRoom.OpenGame();
        FightFiles files = FightFiles.Load(data);
        files = files with { Fight = files.Fight with { Heroine = files.Fight.Heroine with { Health = TestNight.ManyHearts } } };
        Tunnels tunnels = TestRoom.LoadTunnels(data);
        var fights =
            from room in tunnels.Rooms
            where room.File.Waves is not null
            from isMirrored in new[] { false, true }
            from level in room.File.Levels ?? [1, 2, 3]
            select (Room: isMirrored ? room.Mirror() : room, Level: level - 1);

        Parallel.ForEach(fights.ToArray(), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount / 2, 1) }, fight =>
        {
            RoomVisit visit = TestRoom.BeginIn(tunnels, files, fight.Room, fight.Level, beginning: new VisitBeginning(Math.Min(fight.Room.Exits.Count, 2)));
            AutomaticPlayer player = new();
            string name = $"{fight.Room.FileName}{(fight.Room.IsMirrored ? " mirrored" : "")} on level {fight.Level + 1}";

            for (int step = 0; step < 5 * 3600 && !visit.IsWon; step++)
            {
                visit.Step(player.Decide(visit));
                AssertAllAreFree(visit, name);
            }

            Assert.True(visit.IsWon, $"{name} was not won in five minutes. {visit.Enemies.All.Length} enemies are left.");
        });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4711)]
    [InlineData(10000)]
    public void AWholeNightCanBePlayedToTheEnd(int number)
    {
        NightRun run = TestNight.Create(health: TestNight.ManyHearts);
        run.Begin(number);
        NightPlayer player = new(number);

        run.PlayUntil(player, () => run.IsOver, mostMinutes: 40);

        Assert.Equal((RoomKinds.Hall, number), (run.Place.Kind, run.Night.Number));
        Assert.Equal(16, run.Night.Visited.Count);
        Assert.Equal(run.Night.Visited.Count(place => run.Plan.Places[place].Kind == RoomKinds.Treasure), run.Tally.Treasures);
        Assert.Equal(run.Night.Visited.Count(place => run.Plan.Places[place].Kind == RoomKinds.Lost), run.Tally.Lost);
        Assert.Equal(run.Night.Visited.Count(place => run.Plan.Places[place].Kind == RoomKinds.Visitor), run.Tally.Visitors);
    }

    /// <summary>A long fight in one room must not change who comes in the next one.</summary>
    [Fact]
    public void WhatHappensInOneRoomDoesNotChangeTheNext()
    {
        NightRun quick = TestNight.Create(health: TestNight.ManyHearts);
        NightRun slow = TestNight.Create(health: TestNight.ManyHearts, seed: 5);
        quick.Begin(12);
        slow.Begin(12);

        for (int step = 0; step < 900; step++)
        {
            slow.Step(default);
        }

        quick.PlayIntoNextRoom(new NightPlayer(1));
        slow.PlayIntoNextRoom(new NightPlayer(1));

        Assert.Equal((quick.Place.Number, quick.Place.Room), (slow.Place.Number, slow.Place.Room));
        Assert.Equal(RecordEnemies(quick.Visit), RecordEnemies(slow.Visit));
    }

    /// <summary>A new enemy and a dug hole are objects of their own. Whatever happens in every step makes none.</summary>
    [Fact]
    public void PlayingInARoomWithWaysMakesNoGarbage()
    {
        NightRun run = TestNight.Create(health: 100_000);
        run.TryRoom("wide-hall", isMirrored: true, level: 2);
        int step = 0;
        Action play = () =>
        {
            for (int count = 0; count < 120; count++)
            {
                step++;
                run.Step(new RoomWish(step % 240 < 120 ? Vector2.UnitX : -Vector2.UnitX, IsRolling: step % 90 == 0));
            }
        };

        for (int time = 0; time < 30; time++)
        {
            play();
        }

        GarbageCheck.AssertMakesNone(play);
    }

    [Fact]
    public void AfterEveryWonFightSheChoosesOnceAndNothingGoesOnMeanwhile()
    {
        NightRun run = TestNight.Create(health: TestNight.ManyHearts);
        run.Begin(8);
        NightPlayer player = new(1);
        run.PlayUntil(player, () => run.Choice is not null);
        float seconds = run.Visit.Seconds;
        run.Step(new RoomWish(Vector2.UnitX));
        Assert.Equal((seconds, false), (run.Visit.Seconds, run.Choice!.IsFromChest));
        string name = run.Choice.Names[2];

        run.Choose(2);

        Assert.Equal([(name, 1)], run.Upgrades.Select(upgrade => (upgrade.Key, upgrade.Value)));
        run.Visit.Wait(120);
        run.Step(default);
        Assert.Null(run.Choice);
        Assert.Throws<InvalidOperationException>(() => run.Choose(0));
        run.PlayIntoNextRoom(player);
        Assert.Equal(1, run.Night.Upgrades[name]);
    }

    /// <summary>The game says so on the first screen that shows the bricks: up the rope she keeps all, and being beaten costs half.</summary>
    [Fact]
    public void BricksComeHomeUpTheRopeAndHalfOfThemWhenSheIsBeaten()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files);
        IReadOnlyList<PlacedThing> with21Bricks = run.Belongings.Rules.ListEverything(bricks: 21);
        run.TryRoom("rope-chamber", like: SavedNight.Begin(1, with21Bricks));
        ClimbUp(run);
        Assert.Equal((true, 21), (run.IsOver, run.KeptBricks));

        run.TryRoom("first", like: SavedNight.Begin(1, with21Bricks));
        RoomVisit visit = run.Visit;
        int bricks = 0;

        for (int step = 0; step < 36000 && !run.IsOver; step++)
        {
            bricks = run.Bricks;
            run.Step(default);
        }

        Assert.Equal((21 + ((bricks + 1) / 2), 0), (run.KeptBricks, run.Bricks));
        Assert.Equal(run.KeptBricks, TestNight.Create(files).KeptBricks);
    }

    [Fact]
    public void UpgradesJarsAndBricksAreSaved()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files, health: TestNight.ManyHearts);
        run.Begin(4711);
        NightPlayer player = new(3, usesEverything: true);

        for (int room = 0; room < 6; room++)
        {
            run.PlayIntoNextRoom(player);
        }

        SavedNight night = run.Night;
        Assert.NotEmpty(night.Upgrades);
        Assert.Contains(night.Things!, placed => placed.Stack.Thing == CarryingRules.Brick);

        NightRun later = TestNight.Create(files, seed: 9, health: TestNight.ManyHearts);
        later.GoOn();

        AssertSame(night, later.Night);
        Assert.Equal((run.Visit.Jar, run.Visit.JarsLeft, run.Visit.Tool), (later.Visit.Jar, later.Visit.JarsLeft, later.Visit.Tool));
    }

    /// <summary>Version 26.12.9.16 saved only a tool, and 26.12.9.17 also a jar and bricks. The bricks lie in the bag now.</summary>
    [Theory]
    [InlineData("\"tool\": 2", 2, 0, 0, 0)]
    [InlineData("\"tool\": 1, \"jar\": 2, \"bricks\": 33, \"upgrade-longer-handle\": 2", 1, 2, 33, 1)]
    [InlineData("\"tool\": 9, \"jar\": -1, \"bricks\": 500", 2, 0, 80, 0)]
    public void ANightOfAnEarlierVersionGoesOn(string numbers, int tool, int jar, int bricks, int upgrades)
    {
        NightRun run = SaveAndChange("\"night\": 4711", $"\"night\": 4711, {numbers}", isFirstVersion: true);
        run.GoOn();
        Assert.Equal((Arrival.GoesOn, 4711, tool, jar, upgrades), (run.Arrival, run.Night.Number, run.Visit.ToolNumber, run.Visit.JarNumber, run.Upgrades.Count));
        Assert.Equal((bricks, bricks == 80 ? 420 : 0), (run.Bricks, run.Belongings.Grids.Count(Belongings.Chest, CarryingRules.Brick)));
        Assert.All(run.Belongings.Rules.Tools.Concat(run.Belongings.Rules.Jars), thing => Assert.True(run.Belongings.Has(thing)));
        run.Step(default);
    }

    private static void ClimbUp(NightRun run)
    {
        Vector2 rope = run.Visit.Room.FindPlace(RoomKinds.RopeMark)!.Value;
        AutomaticPlayer player = new();

        for (int step = 0; step < 600 && !run.Visit.IsAtRope; step++)
        {
            run.Step(new RoomWish(player.FindWay(run.Visit, rope - Vector2.UnitY)));
        }

        run.Step(new RoomWish(default, IsSwinging: true));
    }

    private static List<(string Name, Vector2 Feet)> RecordEnemies(RoomVisit visit)
    {
        List<(string, Vector2)> enemies = [];
        visit.Wait(240);

        foreach (Enemy enemy in visit.Enemies.All)
        {
            enemies.Add((enemy.Name, enemy.Fighter.Feet));
        }

        return enemies;
    }

    private static void AssertAllAreFree(RoomVisit visit, string name)
    {
        foreach (Enemy enemy in visit.Enemies.All)
        {
            Vector2 middle = enemy.Fighter.Middle;
            Assert.True(
                visit.Map.GetShape((int)MathF.Floor(middle.X), (int)MathF.Floor(middle.Y)) == TileShape.Empty,
                $"'{enemy.Name}' stands in a wall or a pit of {name}, at {middle}.");
        }
    }

    private static NightRun SaveAndChange(string old, string changed, bool isFirstVersion = false)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

        try
        {
            PlayerFiles files = PlayerFiles.InFolder(folder.FullName);
            TestNight.Create(files).Begin(4711);
            string path = Assert.Single(Directory.GetFiles(folder.FullName, "*.json", SearchOption.AllDirectories));
            string text = File.ReadAllText(path);
            Assert.Contains(old, text);
            text = text.Replace(old, changed, StringComparison.Ordinal);

            if (isFirstVersion)
            {
                JsonObject save = JsonNode.Parse(text)!.AsObject();
                Assert.True(save.Remove("things"));
                save["formatVersion"] = 1;
                text = save.ToJsonString();
            }

            File.WriteAllText(path, text);
            return TestNight.Create(files);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }


    private static void AssertSame(SavedNight expected, SavedNight actual)
    {
        Assert.Equal(
            expected with { Visited = [], Found = [], Upgrades = None, Things = null }, actual with { Visited = [], Found = [], Upgrades = None, Things = null });
        Assert.Equal(expected.Things!, actual.Things!);
        Assert.Equal(expected.Upgrades.OrderBy(upgrade => upgrade.Key), actual.Upgrades.OrderBy(upgrade => upgrade.Key));
        Assert.Equal(expected.Visited, actual.Visited);
        Assert.Equal(expected.Found, actual.Found);
    }
}
