// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Green;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The rules of a crowd on the green, with its real data.</summary>
public sealed class GreenFieldTests : IDisposable
{
    private const int StepsPerSecond = 60;
    private static readonly string DataFolder = Path.Combine(CornerRulesTests.SourceFolder, "data", "green");
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AllRatsReachTheHeroineAndNobodyStandsInAWall()
    {
        GreenField field = Create(rats: 300, health: 100000);
        Assert.Equal(300, field.RatCount);

        for (int second = 0; second < 25; second++)
        {
            Step(field, StepsPerSecond);

            foreach (Enemy enemy in field.Enemies.All)
            {
                Vector2 feet = enemy.Fighter.Feet;
                Assert.Equal(TileShape.Empty, field.Map.GetShape((int)feet.X, (int)feet.Y));
            }
        }

        Assert.All(FindAll(field, "rat"), rat => Assert.InRange(Vector2.Distance(rat.Fighter.Feet, field.Heroine.Feet), 0f, 14f));
    }

    [Fact]
    public void ASwingDrivesRatsOffAndOthersCome()
    {
        GreenField field = Create(rats: 300, health: 100000);
        Step(field, 3 * StepsPerSecond);

        for (int swing = 0; swing < 20 && !field.IsOver; swing++)
        {
            field.Step(new GreenWish(Vector2.UnitX, IsSwinging: true));
            Step(field, 24);
        }

        Assert.InRange(field.BeatenCount, 3, 300);
        Step(field, StepsPerSecond / 2);
        Assert.InRange(field.RatCount, 290, 300);
    }

    [Fact]
    public void ThePlayerChoosesHowManyRatsThereAre()
    {
        GreenField field = Create(rats: 800, health: 100000);
        Assert.Equal((800, 800), (field.WantedCount, field.RatCount));
        Change(field, presses: -20);
        Assert.Equal((5, 5), (field.WantedCount, field.RatCount));
        Assert.Equal(0, field.BeatenCount);
        Assert.NotEmpty(FindAll(field, "boar"));
        Assert.NotEmpty(FindAll(field, "toad"));
    }

    /// <summary>Whoever only stands there is driven off, and can begin again.</summary>
    [Fact]
    public void SheIsDrivenOffAndBeginsAgain()
    {
        GreenField field = Create();
        int steps = 0;

        while (!field.IsOver)
        {
            field.Step(default);
            Assert.True(++steps < 60 * StepsPerSecond, "Nobody drove her off.");
        }

        Vector2[] places = [.. field.Enemies.All.ToArray().Select(enemy => enemy.Fighter.Feet)];
        Step(field, 30);
        Assert.Equal(places, field.Enemies.All.ToArray().Select(enemy => enemy.Fighter.Feet));
        Assert.True(field.Step(new GreenWish(Vector2.Zero, IsSwinging: true)));
        Assert.Equal((false, 2, 5, 0), (field.IsOver, field.FightNumber, field.Heroine.Health, field.BeatenCount));
        Step(field, 10);
        Assert.Equal(field.WantedCount, field.RatCount);
    }

    /// <summary>The attacks can be avoided: whoever watches the warnings, rolls out of them and swings lasts much longer than one who stands.</summary>
    [Fact]
    public void WhoeverWatchesTheWarningsLastsLongerAndDrivesManyOff()
    {
        List<HitArea> areas = [];
        int lazySteps = 0;
        int carefulSteps = 0;
        int beaten = 0;

        for (int seed = 1; seed <= 5; seed++)
        {
            GreenField lazy = Create(seed);
            GreenField careful = Create(seed);

            for (; !lazy.IsOver; lazySteps++)
            {
                lazy.Step(default);
            }

            for (int step = 0; !careful.IsOver && step < 60 * StepsPerSecond; step++, carefulSteps++)
            {
                careful.Step(ChooseWish(careful, areas));
            }

            beaten += careful.BeatenCount;
        }

        Assert.True(carefulSteps > 3 * lazySteps, $"Being careful helped from {lazySteps} to only {carefulSteps} steps.");
        Assert.InRange(beaten, 50, int.MaxValue);
    }

    [Fact]
    public void AHomeIsFilledAgainSomeTimeAfterItsResidentWasDrivenOff()
    {
        GreenField field = Create();
        Enemy boar = FindAll(field, "boar")[0];
        int boars = FindAll(field, "boar").Length;
        field.Fight.Remove(boar.Fighter);
        Step(field, 2);
        Assert.Equal(boars - 1, FindAll(field, "boar").Length);
        Assert.Equal(field.WantedCount, field.RatCount);

        // Nobody drives the heroine off in this time when nobody is left who could.
        foreach (Enemy enemy in field.Enemies.All)
        {
            field.Fight.Remove(enemy.Fighter);
        }

        for (int step = 0; step < 13 * StepsPerSecond; step++)
        {
            foreach (Enemy rat in FindAll(field, "rat"))
            {
                field.Fight.Remove(rat.Fighter);
            }

            field.Step(default);
        }

        Assert.Equal(boars, FindAll(field, "boar").Length);
    }

    [Fact]
    public void ARollCarriesHerAsFarAsItsFileSays()
    {
        GreenField field = Create();
        float before = field.Heroine.Feet.X;
        float tiles = Assert.IsType<DashPart>(field.Moves.GetMove(GreenField.Roll)[0]).Tiles;
        field.Step(new GreenWish(Vector2.UnitX, IsRolling: true));
        Step(field, StepsPerSecond);

        // At the end of the roll she still slides a little before she stands.
        Assert.InRange(field.Heroine.Feet.X, before + tiles, before + tiles + 0.3f);
    }

    [Fact]
    public void TheSameSeedGivesTheSameGreen()
    {
        Assert.Equal(Play(3), Play(3));
        Assert.NotEqual(Play(3), Play(4));

        string Play(int seed)
        {
            GreenField field = Create(seed);

            for (int swing = 0; swing < 10; swing++)
            {
                field.Step(new GreenWish(Vector2.UnitY, IsSwinging: true, IsRolling: swing % 3 == 0));
                Step(field, 40);
            }

            return string.Join(' ', field.Enemies.All.ToArray().Select(enemy => enemy.Fighter.Feet));
        }
    }

    [Fact]
    public void TheGreenMakesNoGarbage()
    {
        GreenField field = Create(rats: 300, health: 100000);

        // Lists grow until the largest number of hits in one step was there once.
        for (int swing = 0; swing < 40; swing++)
        {
            Swing();
        }

        GarbageCheck.AssertMakesNone(Swing);

        void Swing()
        {
            field.Step(new GreenWish(Vector2.UnitX, IsSwinging: true));
            Step(field, 45);
        }
    }

    /// <summary>Makes the green with its real files, in which only these numbers are other ones.</summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="rats">How many rats there are at the beginning.</param>
    /// <param name="health">How many hits the heroine can take.</param>
    private GreenField Create(int seed = 1, int rats = 10, int health = 5)
    {
        Directory.CreateDirectory(folder.PathTo("green"));

        foreach (string file in Directory.GetFiles(DataFolder))
        {
            string text = File.ReadAllText(file)
                .Replace("\"health\": 5,", $"\"health\": {health},", StringComparison.Ordinal);
            File.WriteAllText(folder.PathTo(Path.Combine("green", Path.GetFileName(file))), text);
        }

        using GameData data = GameData.OpenFolder(folder.FullPath);
        GreenField field = new(data, new RandomNumbers(seed), StepsPerSecond);

        while (field.WantedCount != rats)
        {
            field.Step(new GreenWish(Vector2.Zero, Change: 1));
        }

        field.Step(new GreenWish(Vector2.Zero, IsSwinging: true));
        Assert.Equal((rats, health), (field.RatCount, field.Heroine.Health));
        return field;
    }

    private static void Change(GreenField field, int presses)
    {
        for (int press = 0; press < Math.Abs(presses); press++)
        {
            field.Step(new GreenWish(Vector2.Zero, Change: Math.Sign(presses)));
        }

        while (field.RatCount > field.WantedCount)
        {
            field.Step(default);
        }
    }

    private static Enemy[] FindAll(GreenField field, string kind)
    {
        return [.. field.Enemies.All.ToArray().Where(enemy => enemy.Name == kind)];
    }

    /// <summary>Rolls to the side out of an attack that begins in a moment, and otherwise goes to the nearest enemy and swings.</summary>
    private static GreenWish ChooseWish(GreenField field, List<HitArea> areas)
    {
        const float SecondsToRoll = 0.1f;
        const float SwingTiles = 1.6f;
        Vector2 here = field.Heroine.Middle;

        foreach (Fighter fighter in field.Fight.Fighters)
        {
            field.Fight.FindWarnedAreas(fighter, areas);

            if (fighter.Part is WarnPart warn && (1f - fighter.PartProgress) * warn.Seconds < SecondsToRoll && areas.Exists(area => Touches(area, here)))
            {
                Vector2 side = new(-fighter.Aim.Y, fighter.Aim.X);
                return new GreenWish(field.Map.IsLineFree(here, here + (2f * side)) ? side : -side, IsRolling: true);
            }
        }

        Vector2 way = field.Enemies.All.ToArray().Where(enemy => !enemy.Fighter.IsBeaten).Select(enemy => enemy.Fighter.Middle - here).MinBy(to => to.Length());
        return new GreenWish(Vector2.Normalize(way), IsSwinging: way.Length() < SwingTiles && field.Heroine.Move is null);
    }

    private static bool Touches(HitArea strip, Vector2 middle)
    {
        const float HalfBody = 0.35f;
        Vector2 way = middle - strip.Place;
        float along = Vector2.Dot(way, strip.Direction);
        float across = MathF.Abs(Vector2.Dot(way, new Vector2(-strip.Direction.Y, strip.Direction.X)));
        return along > -HalfBody && along < strip.Tiles + HalfBody && across < (strip.TilesWide / 2f) + HalfBody;
    }

    private static void Step(GreenField field, int count)
    {
        for (int step = 0; step < count; step++)
        {
            field.Step(default);
        }
    }
}
