// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Platforming;
using Shvlchck.Platforming.Tests;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies.Tests;

/// <summary>Enemies in a game that is seen from the side. Spadework's tests compare the ways of beetle, frog and bee.</summary>
public sealed class SideViewTests : IDisposable
{
    private static readonly string[] Hall =
    [
        "########################",
        "#......................#",
        "#......................#",
        "#......................#",
        "#......................#",
        "#......................#",
        "########################",
    ];

    private static readonly string[] Hillside =
    [
        "..............................",
        "..............................",
        "..............................",
        "..............................",
        "..........====......##........",
        "..............................",
        "......##...........====.......",
        ".....d##b.................####",
        "....d####b....##..........####",
        "##############################".Remove(17, 3).Insert(17, "..."),
        "##############################".Remove(17, 3).Insert(17, "..."),
    ];

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void WhoeverNoticesNobodyGoesItsWayAndAWallHidesTheHero()
    {
        TileMap map = MapDrawing.Read(".......#......", ".......#......", ".......#......", "##############");
        SideArena arena = new(map, new Vector2(10.5f, 1f));
        Enemy charger = arena.Enemies.Add("charger", new Vector2(4.5f, 1f));
        float least = 9f;
        float most = 0f;
        arena.StepSeconds(12f, () => (least, most) = (MathF.Min(least, charger.Fighter.Feet.X), MathF.Max(most, charger.Fighter.Feet.X)));

        Assert.Equal((EnemyActivity.AtHome, 5), (charger.Activity, arena.Hero.Health));
        Assert.InRange(least, 0f, 0.5f);
        Assert.InRange(most, 6.5f, 6.61f);
    }

    [Theory]
    [InlineData("charger")]
    [InlineData("leaper")]
    [InlineData("diver")]
    [InlineData("shooter")]
    public void EachAttackHitsWhoeverStandsStillAfterItsFullWarning(string kind)
    {
        SideArena arena = new(MapDrawing.Read(Hall), new Vector2(6f, 1f));
        Enemy enemy = arena.Enemies.Add(kind, new Vector2(9.5f, kind == "diver" ? 2f : 1f));
        int warnedSteps = 0;
        int stepsUntilHit = 0;

        while (arena.Hero.Health == 5)
        {
            Assert.InRange(++stepsUntilHit, 0, 8 * SideArena.StepsPerSecond);
            arena.Step();
            warnedSteps += enemy.Fighter.Part is WarnPart ? 1 : 0;
        }

        Assert.True(enemy.HasJustNoticed || enemy.Activity == EnemyActivity.Following);
        Assert.True(warnedSteps >= 36);
        Assert.False(enemy.FacesRight);
    }

    [Fact]
    public void AnAttackAlongTheGroundWaitsForSomebodyAtItsHeight()
    {
        SideArena arena = new(MapDrawing.Read(Hall), new Vector2(9.5f, 4f));
        Enemy charger = arena.Enemies.Add("charger", new Vector2(9.5f, 1f));
        Enemy shooter = arena.Enemies.Add("shooter", new Vector2(12.5f, 1f));
        int warnings = 0;
        arena.StepSeconds(5f, () => warnings += charger.Fighter.Part is not null ? 1 : 0);
        Assert.Equal(0, warnings);
        Assert.Equal(EnemyActivity.Following, charger.Activity);

        // A shot also flies up.
        Assert.True(arena.Hero.Health < 5);
        Assert.True(shooter.Fighter.Aim.Y > 0.2f);
    }

    [Fact]
    public void ItGivesUpAndGoesOnAsBefore()
    {
        SideArena arena = new(MapDrawing.Read(Hall), new Vector2(3f, 1f));
        Enemy charger = arena.Enemies.Add("charger", new Vector2(8f, 1f));
        arena.Step();
        Assert.True(charger.HasJustNoticed);

        for (int step = 0; charger.Activity == EnemyActivity.Following; step++)
        {
            Assert.InRange(step, 0, 300);
            arena.Step(new Vector2(22f, 1f));
        }

        Assert.Equal(EnemyActivity.AtHome, charger.Activity);
        float place = charger.Fighter.Feet.X;
        arena.Step(new Vector2(22f, 1f));
        Assert.NotEqual(place, charger.Fighter.Feet.X);
    }

    [Fact]
    public void ADashThroughTheAirEndsWithAFallAndAFlyerReturnsToItsWay()
    {
        SideArena arena = new(MapDrawing.Read(Hillside), new Vector2(1f, 2f));
        Enemy walker = arena.Enemies.Add("walker", new Vector2(11.5f, 7f));
        Enemy flyer = arena.Enemies.Add("flyer", new Vector2(24.5f, 7f));

        // A shot from the left pushes both, the walker over the edge of its ledge.
        Fighter thrower = arena.Fight.Add(FightSide.Players, WithoutHits, SideArena.Moves, SideArena.HeroBody, new Vector2(8f, 6.4f));
        thrower.TurnTo(new Vector2(1f, 0f));

        for (int step = 0; step < 6 * SideArena.StepsPerSecond; step++)
        {
            if (step % 30 == 0)
            {
                thrower.Wish("throw");
            }

            arena.Step();
            Assert.False(arena.IsInWall(walker.Fighter));
        }

        Assert.True(walker.Fighter.IsGone || walker.Fighter.IsBeaten || walker.Fighter.Feet.Y < 7f);

        Fighter other = arena.Fight.Add(FightSide.Players, WithoutHits, SideArena.Moves, SideArena.HeroBody, new Vector2(20f, 8f));
        other.TurnTo(new Vector2(1f, -0.3f));
        other.Wish("throw");
        arena.StepSeconds(5f);
        Vector2 way = flyer.Fighter.Feet - flyer.Home;
        Assert.InRange(MathF.Abs(way.X), 0f, 2.01f);
        Assert.InRange(MathF.Abs(way.Y), 0f, 0.31f);
    }

    [Fact]
    public void WhoeverFallsOutOfTheLevelIsGone()
    {
        SideArena arena = new(MapDrawing.Read("....", "....", "....", "#..."), new Vector2(0.5f, 1f));
        Enemy walker = arena.Enemies.Add("walker", new Vector2(2.5f, 1f));
        arena.StepSeconds(2f);
        Assert.True(walker.Fighter.IsGone);
        Assert.Equal(0, arena.Enemies.All.Length);
    }

    [Fact]
    public void ThereMustBeRoomForAllOfItsWay()
    {
        SideArena arena = new(MapDrawing.Read(Hall), new Vector2(1.5f, 1f));
        string message = Assert.Throws<ArgumentException>(() => arena.Enemies.Add("flyer", new Vector2(2f, 3f))).Message;
        Assert.Contains("There is no room for 'flyer'", message, StringComparison.Ordinal);
        Assert.Contains("a wall is in its way", message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWrongViewIsRefused()
    {
        Fight fromAbove = new(SideArena.StepsPerSecond);
        Fight fromTheSide = new(SideArena.StepsPerSecond, isSeenFromTheSide: true);
        TileMap map = MapDrawing.Read(Hall);
        RandomNumbers random = new(1);

        Assert.Contains("isSeenFromTheSide: true", Refuse(() => new EnemyGroup(fromAbove, SideArena.File, map, random, 60)), StringComparison.Ordinal);
        Assert.Contains("which is for a game that is seen from above", Refuse(() => new EnemyGroup(fromTheSide, TestCrowd.File, map, random, 60)), StringComparison.Ordinal);
        Assert.Contains("need a map", Refuse(() => new EnemyGroup(fromTheSide, SideArena.File, null, random, 60)), StringComparison.Ordinal);
    }

    [Fact]
    public void AFileForBothViewsIsAMistakeWithItsPlace()
    {
        const string Patrol = """{ "kind": "patrol", "tilesPerSecond": 1, "secondsToTurn": 0.3 }""";
        const string Walk = """{ "kind": "walk", "tilesPerSecond": 3, "secondsToFullSpeed": 0.1 }""";
        const string MakesRoom = """ "makesRoom": { "tilesApart": 0.1, "tilesPerSecond": 2 }, """;

        Assert.Contains(
            "enemies.json, line 6, column 11: 'two' goes with 'walk', which is for a game seen from above, but 'one' goes with 'patrol'",
            Fail("", Patrol, "", Walk, ""), StringComparison.Ordinal);
        Assert.Contains("line 6, column 11: 'two' goes with 'patrol'", Fail(MakesRoom, Walk, "", Patrol, ""), StringComparison.Ordinal);
        Assert.Contains("Add 'makesRoom' to the file", Fail("", Walk, "", Walk, ""), StringComparison.Ordinal);
        Assert.Contains("'makesRoom' does nothing", Fail(MakesRoom, Patrol, "", Patrol, ""), StringComparison.Ordinal);
        Assert.Contains("line 7, column 24: Nobody can jump on an enemy", Fail(MakesRoom, Walk, "", Walk, "\"canBeJumpedOn\": true,"), StringComparison.Ordinal);
        Assert.Contains("'waitsAtTiles' does nothing", Fail("", Patrol, "\"waitsAtTiles\": 2,", Patrol, ""), StringComparison.Ordinal);
        Assert.Contains(
            "'before' does nothing",
            Fail("", Patrol, "\"notices\": { \"withinTiles\": 3 }, \"before\": { \"kind\": \"stand\" },", Patrol, ""), StringComparison.Ordinal);
        Assert.Contains(
            "The move 'leap' has the part 'jump'",
            Fail(MakesRoom, Walk, "", Walk, "\"attacks\": [{ \"move\": \"leap\", \"withinTiles\": 1 }],"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void InMinutesOfRandomPlayNobodyIsInAWallAndNothingHurtsWithoutItsWarning(int seed)
    {
        TileMap map = MapDrawing.Read(Hillside);
        SideArena arena = new(map, new Vector2(1.5f, 2f), seed, heroHealth: 100000, safeSeconds: 0f);
        PlatformerCharacter hero = new(map, TestFeel.Normal, arena.Hero.Feet, SideArena.StepsPerSecond);
        RandomNumbers random = new(seed);
        string[] kinds = [.. SideArena.File.Enemies.Keys];
        Dictionary<int, bool> warnedAll = [];
        HashSet<(int Attacker, string Move, int Began)> hitsOfMoves = [];
        Dictionary<int, int> begins = [];
        float direction = 0f;
        int hits = 0;

        for (int step = 0; step < 200 * SideArena.StepsPerSecond; step++)
        {
            if (step % 120 == 0 && arena.Enemies.All.Length < 14)
            {
                string kind = random.Pick(kinds);
                arena.Enemies.Add(kind, kind is "flyer" or "diver" ? new Vector2(15.5f, 8f) : new Vector2(random.NextBool(0.5f) ? 12.5f : 23.5f, 2f));
            }

            direction = random.NextBool(0.03f) ? random.NextInteger(-1, 1) : direction;

            if (random.NextBool(0.02f))
            {
                arena.Hero.TurnTo(new Vector2(direction == 0f ? 1f : direction, 0f));
                arena.Hero.Wish("throw");
            }

            if (!arena.Fight.BeginStep())
            {
                continue;
            }

            // Now, because two can hit each other in the same step, which ends the move.
            foreach (Fighter fighter in arena.Fight.Fighters)
            {
                warnedAll[fighter.Number] = fighter.Part switch
                {
                    WarnPart => fighter.PartProgress >= 1f,
                    null => false,
                    _ => warnedAll.GetValueOrDefault(fighter.Number),
                };
            }

            arena.Enemies.Step(arena.Hero);
            hero = MoveHero(arena, hero, direction, random.NextBool(0.04f));
            arena.Fight.EndStep();

            foreach (Enemy enemy in arena.Enemies.All)
            {
                Fighter fighter = enemy.Fighter;
                Assert.False(arena.IsInWall(fighter), $"{enemy.Name} is in a wall at {fighter.Feet} in step {step}.");
            }

            foreach (FightEvent happened in arena.Fight.Events)
            {
                if (happened is { Kind: FightEventKind.MoveBegan, Fighter: { } beginner })
                {
                    begins[beginner.Number] = step;
                }

                if (happened is { Kind: FightEventKind.Hit, Move: string move, Attacker: { } attacker } && happened.Fighter == arena.Hero)
                {
                    // A shot can hit when the one who sent it off does something else already.
                    Assert.True(happened.Thing is not null || warnedAll.GetValueOrDefault(attacker.Number), $"{move} came without its warning.");
                    Assert.True(happened.Thing is not null || hitsOfMoves.Add((attacker.Number, move, begins[attacker.Number])), $"{move} hit twice.");
                }

                hits += happened.Kind == FightEventKind.Hit ? 1 : 0;
            }
        }

        Assert.True(hits > 20, $"There were only {hits} hits.");
    }

    [Fact]
    public void TheSameNumberAndKeysGiveTheSameFight()
    {
        Assert.Equal(Play(), Play());

        static string Play()
        {
            SideArena arena = new(MapDrawing.Read(Hall), new Vector2(8f, 1f), seed: 7);
            arena.Enemies.Add("charger", new Vector2(5f, 1f));
            arena.Enemies.Add("leaper", new Vector2(12f, 1f));
            arena.Enemies.Add("diver", new Vector2(9f, 3f));
            arena.StepSeconds(20f);
            GameState state = new();
            arena.Fight.ReportState(state);
            return state.ToJson();
        }
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        SideArena arena = new(MapDrawing.Read(Hall), new Vector2(8f, 1f), heroHealth: 1000000);

        foreach ((string kind, float x) in new[] { "walker", "hopper", "charger", "leaper", "shooter" }.Select((kind, index) => (kind, 10f + (2f * index))))
        {
            arena.Enemies.Add(kind, new Vector2(x, 1f));
        }

        arena.Enemies.Add("diver", new Vector2(8f, 3f));
        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 1200; step++)
            {
                arena.Step(new Vector2(8f, step % 100 < 50 ? 1f : 2.5f - (step % 50 * 0.03f)), isOnGround: step % 100 < 50);
            }
        });
    }

    private static FighterSettings WithoutHits { get; } = new()
    {
        Health = 100000, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 1f,
    };

    private static PlatformerCharacter MoveHero(SideArena arena, PlatformerCharacter hero, float direction, bool jumps)
    {
        if (arena.Hero.IsCarried)
        {
            hero.Glide(arena.Hero.Velocity);
        }
        else
        {
            hero.Step(new PlatformerInput(direction, jumps, IsJumpHeld: true, 0f), arena.Hero.SpeedShare);
        }

        if (hero.Feet.Y < -2f)
        {
            hero = new PlatformerCharacter(arena.Map, TestFeel.Normal, new Vector2(1.5f, 2f), SideArena.StepsPerSecond);
        }

        arena.Hero.MoveTo(hero.Feet, hero.IsOnGround);
        Assert.False(arena.IsInWall(arena.Hero), $"The hero is in a wall at {hero.Feet}.");
        return hero;
    }

    private static string Refuse(Action create)
    {
        return Assert.ThrowsAny<ArgumentException>(create).Message;
    }

    private string Fail(string first, string goesOne, string moreOne, string goesTwo, string moreTwo)
    {
        File.WriteAllText(folder.PathTo("moves.json"), """
            { "formatVersion": 1, "moves": { "leap": [
              { "kind": "warn", "seconds": 0.4 }, { "kind": "jump", "seconds": 0.5, "tilesHigh": 1, "tiles": 3, "damage": 1 }
            ] } }
            """);
        const string Rest = """
            "health": 1, "box": { "tilesWide": 0.6, "tilesHigh": 0.4 }, "whenHit": { "dazedSeconds": 0.4, "stopsMove": true }, "beatenSeconds": 0.4
            """;
        File.WriteAllText(folder.PathTo("enemies.json"), $$"""
            {
              "formatVersion": 1,{{first}}
              "enemies": {
                "one": { "goes": {{goesOne}}, {{moreOne}} {{Rest}} },
                "two": {
                  "goes": {{goesTwo}},
                  {{moreTwo}}
                  {{Rest}}
                }
              }
            }
            """.Replace("    \"goes\"", "\"goes\"", StringComparison.Ordinal));
        using GameData data = GameData.OpenFolder(folder.FullPath);
        MovesFile moves = MovesFile.Load(data, "moves.json");
        return Assert.Throws<ShvlchckException>(() => EnemiesFile.Load(data, "enemies.json", moves)).Message;
    }
}
