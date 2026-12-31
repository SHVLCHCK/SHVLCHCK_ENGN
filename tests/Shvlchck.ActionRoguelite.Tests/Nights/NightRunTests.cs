// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Plans;
using Shvlchck.TileMaps;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>Going from room to room, and going on with a saved night.</summary>
public sealed class NightRunTests
{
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
    [InlineData("\"tool\": 0", "\"tool\": 7", 5, 1)]
    [InlineData("\"tool\": 0", "\"tool\": 0, \"health\": 99", 5, 0)]
    [InlineData("\"tool\": 0", "\"tool\": 0, \"health\": -4", 1, 0)]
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
    public void WhenSheIsBeatenANewNightBeginsWithAllHearts()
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
        Assert.Equal((Arrival.AfterBeaten, 0), (run.Arrival, run.Night.Place));
        Assert.Equal(run.Visit.Heroine.MostHealth, run.Visit.Heroine.Health);
        Assert.NotEqual(7, run.Night.Number);
        Assert.Equal(run.Night.Number, TestNight.Create(files).FindSaved()?.Number);
    }

    [Theory]
    [InlineData("rope-chamber")]
    [InlineData("landlords-hall")]
    public void TheRopeEndsTheNight(string room)
    {
        PlayerFiles files = PlayerFiles.InMemory();
        NightRun run = TestNight.Create(files);
        run.Begin(5);
        run.TryRoom(room);
        Vector2 rope = run.Visit.Room.FindPlace(RoomKinds.RopeMark)!.Value;
        AutomaticPlayer player = new();
        run.Step(new RoomWish(default, IsSwinging: true));
        Assert.False(run.IsOver);

        for (int step = 0; step < 600 && !run.Visit.IsAtRope; step++)
        {
            run.Step(new RoomWish(player.FindWay(run.Visit, rope - Vector2.UnitY)));
        }

        run.Step(new RoomWish(default, IsSwinging: true));

        Assert.True(run.IsOver);
        Assert.Null(TestNight.Create(files).FindSaved());
    }

    [Fact]
    public void AChestOpensAfterTheFightAndGivesAHeart()
    {
        NightRun run = TestNight.Create(health: TestNight.ManyHearts);
        run.TryRoom("treasure-vault");
        RoomVisit visit = run.Visit;
        Vector2 chest = visit.ThingPlace!.Value;
        bool wasBesideIt = false;

        run.PlayUntil(new NightPlayer(1), () =>
        {
            wasBesideIt |= !visit.IsWon && Vector2.Distance(visit.Heroine.Middle, chest) < 1f;
            Assert.True(visit.IsWon || !visit.HasFoundThing, "The chest opened during the fight.");
            return visit.HasFoundThing;
        });

        Assert.True(wasBesideIt, "She never came near the chest during the fight, so this test shows nothing.");
        Assert.Contains(visit.Enemies.Things.ToArray(), thing => Vector2.Distance(thing.Place, chest) < 1f);
        Assert.Equal(1, run.Tally.Treasures);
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

    private static NightRun SaveAndChange(string old, string changed)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

        try
        {
            PlayerFiles files = PlayerFiles.InFolder(folder.FullName);
            TestNight.Create(files).Begin(4711);
            string path = Assert.Single(Directory.GetFiles(folder.FullName, "*.json", SearchOption.AllDirectories));
            string text = File.ReadAllText(path);
            Assert.Contains(old, text);
            File.WriteAllText(path, text.Replace(old, changed, StringComparison.Ordinal));
            return TestNight.Create(files);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }


    private static void AssertSame(SavedNight expected, SavedNight actual)
    {
        Assert.Equal(expected with { Visited = [], Found = [] }, actual with { Visited = [], Found = [] });
        Assert.Equal(expected.Visited, actual.Visited);
        Assert.Equal(expected.Found, actual.Found);
    }
}
