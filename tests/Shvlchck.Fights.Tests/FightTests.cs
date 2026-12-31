// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Fights.Tests;

/// <summary>The whole fight: standing still for a moment, finding everybody quickly, and always the same result.</summary>
public sealed class FightTests
{
    private static readonly MovesFile Moves = TestFight.Moves(
        ("swing", [
            new WindUpPart { Seconds = 0.1f },
            TestFight.Strike(0.3f, new SliceArea { Tiles = 1.5f, Degrees = 120f }) with
            {
                Push = new FightPush { Tiles = 1f, Seconds = 0.3f }, FreezeSeconds = 0.3f, HitsOwnSide = true,
            },
            new RestPart { Seconds = 0.2f },
        ]),
        ("roll", [new DashPart { Seconds = 0.3f, Tiles = 2f, SafeSeconds = 0.2f }]));

    /// <summary>A hero can come from another room with fewer hearts, and somebody new who takes a used place has all of them again.</summary>
    [Fact]
    public void AFighterCanBeginWithLessHealth()
    {
        Fight fight = TestFight.Create();
        Fighter hurt = fight.Add(FightSide.Players, TestFight.Settings, Moves, TestFight.Body, Vector2.Zero, "hero", health: 2);
        Fighter well = Add(fight, FightSide.Players, 3f);

        Assert.Equal((2, TestFight.Settings.Health), (hurt.Health, hurt.MostHealth));
        Assert.Equal(TestFight.Settings.Health, well.Health);
        hurt.Heal(1);
        Assert.Equal(3, hurt.Health);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public void AFighterCannotBeginWithHealthThatDoesNotExist(int health)
    {
        Fight fight = TestFight.Create();
        Assert.Throws<ArgumentOutOfRangeException>(
            () => fight.Add(FightSide.Players, TestFight.Settings, Moves, TestFight.Body, Vector2.Zero, "hero", health));
        Assert.Equal(0, fight.Fighters.Length);
    }

    [Fact]
    public void AHeavyHitStopsEverybodyForAMoment()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Fighter rat = Add(fight, FightSide.Enemies, 1f);
        hero.TurnTo(TestFight.Right);
        hero.Wish("swing");
        fight.Step(2);
        Assert.True(fight.IsFrozen);
        Assert.Equal(9, rat.Health);

        for (int step = 0; step < 3; step++)
        {
            Assert.False(fight.Step());
            Assert.Equal(0, fight.Events.Length);
            Assert.Equal(0f, rat.SecondsSinceHit);
            Assert.Equal(rat.PreviousFeet, rat.Feet);
            Assert.Equal(1f / 3f, hero.PartProgress, 5);
        }

        Assert.True(fight.Step());
        Assert.True(rat.IsCarried);
        Assert.False(fight.IsFrozen);
    }

    [Fact]
    public void APressDuringTheStopIsNotForgotten()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Fighter rat = Add(fight, FightSide.Enemies, 1f);
        hero.TurnTo(TestFight.Right);
        hero.Wish("swing");
        fight.Step(2);
        Assert.True(fight.IsFrozen);
        rat.Wish("roll");
        fight.Step(3);

        Assert.Equal("roll", rat.WishedMove);
    }

    [Fact]
    public void ASwingIntoACrowdStopsTheFightOnlyOnce()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Fighter near = Add(fight, FightSide.Enemies, 1f);
        Fighter runsIn = Add(fight, FightSide.Enemies, 3f);
        hero.TurnTo(TestFight.Right);
        hero.Wish("swing");
        fight.Step(2);
        Assert.True(fight.IsFrozen);
        fight.Step(3);

        Assert.True(fight.BeginStep());
        runsIn.MoveTo(new Vector2(1.2f, 0f));
        fight.EndStep();

        Assert.Equal((9, 9), (near.Health, runsIn.Health));
        Assert.False(fight.IsFrozen);
    }

    [Fact]
    public void FindingEverybodyWithinACircleIsTheSameAsLookingAtAll()
    {
        Random random = new(8);
        Fight fight = TestFight.Create();

        for (int index = 0; index < 400; index++)
        {
            Vector2 body = new(0.2f + random.NextSingle(), 0.2f + random.NextSingle());
            Vector2 feet = new((random.NextSingle() * 60f) - 30f, (random.NextSingle() * 60f) - 30f);
            fight.Add(index % 3 == 0 ? FightSide.Players : FightSide.Enemies, TestFight.Settings, null, body, feet);
        }

        fight.Step();
        List<Fighter> found = [];
        Fighter[] all = fight.Fighters.ToArray();

        foreach (float tiles in new[] { 0f, 0.5f, 3f, 12f, 500f })
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector2 middle = new((random.NextSingle() * 70f) - 35f, (random.NextSingle() * 70f) - 35f);
                fight.FindWithin(middle, tiles, found, FightSide.Enemies);
                IEnumerable<int> expected = all
                    .Where(fighter => fighter.Side == FightSide.Enemies
                        && Vector2.Distance(fighter.Rectangle.FindNearest(middle), middle) <= tiles)
                    .Select(fighter => fighter.Number);

                Assert.Equal(expected, found.Select(fighter => fighter.Number).Order());
            }
        }
    }

    [Fact]
    public void DuringAStepEverybodyIsFoundWhereTheyWereAtItsBeginning()
    {
        Fight fight = TestFight.Create();
        Fighter rat = Add(fight, FightSide.Enemies, 0f);
        List<Fighter> found = [];
        fight.BeginStep();
        rat.MoveTo(new Vector2(20f, 0f));
        fight.FindWithin(Vector2.Zero, 1f, found);
        Assert.Equal([rat], found);

        fight.EndStep();
        fight.FindWithin(Vector2.Zero, 1f, found);
        Assert.Empty(found);
        fight.FindWithin(new Vector2(20f, 0f), 1f, found);
        Assert.Equal([rat], found);
    }

    [Fact]
    public void TheSameStepsGiveTheSameFight()
    {
        Assert.Equal(PlayRandomFight(seed: 3), PlayRandomFight(seed: 3));
        Assert.NotEqual(PlayRandomFight(seed: 3), PlayRandomFight(seed: 4));
    }

    [Fact]
    public void AFightMakesNoGarbage()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int round = 0; round < 20; round++)
            {
                fight.Add(FightSide.Enemies, Weak, null, TestFight.Body, new Vector2(1f, 0f));
                hero.TurnTo(TestFight.Right);
                hero.Wish("swing");

                for (int step = 0; step < 20; step++)
                {
                    fight.Step();
                }
            }
        });

        Assert.Equal(1, fight.Fighters.Length);
    }

    [Fact]
    public void NumbersAreNeverUsedAgain()
    {
        Fight fight = TestFight.Create();
        HashSet<int> numbers = [];

        for (int index = 0; index < 5; index++)
        {
            Fighter fighter = Add(fight, FightSide.Enemies, 0f);
            Assert.True(numbers.Add(fighter.Number));
            Assert.Equal((10, false, false), (fighter.Health, fighter.IsGone, fighter.IsBeaten));
            fight.Remove(fighter);
            fight.Step(2);
            Assert.Equal(0, fight.Fighters.Length);
        }
    }

    [Fact]
    public void WhoeverIsRemovedIsNotHitAnymoreAndSaysGoodbye()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Fighter rat = Add(fight, FightSide.Enemies, 1f);
        hero.TurnTo(TestFight.Right);
        hero.Wish("swing");
        fight.Step();
        fight.Remove(rat);
        fight.Step();

        Assert.Equal(10, rat.Health);
        Assert.Equal(1, fight.Count(FightEventKind.Gone));
        Assert.Throws<ArgumentException>(() => fight.Remove(rat));
    }

    [Fact]
    public void StepsInTheWrongOrderSayWhatToDo()
    {
        Fight fight = TestFight.Create();
        Assert.Contains("BeginStep first", Assert.Throws<InvalidOperationException>(fight.EndStep).Message, StringComparison.Ordinal);

        fight.BeginStep();
        Assert.Contains("Call EndStep", Assert.Throws<InvalidOperationException>(() => fight.BeginStep()).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WrongSettingsAreFoundAtOnce()
    {
        Fight fight = TestFight.Create();

        Assert.Throws<ArgumentOutOfRangeException>(() => new Fight(0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => fight.Add(FightSide.Enemies, TestFight.Settings with { Health = 0 }, null, TestFight.Body, Vector2.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => fight.Add(FightSide.Enemies, TestFight.Settings, null, Vector2.Zero, Vector2.Zero));
        Assert.Throws<ArgumentException>(
            () => fight.Add(FightSide.Enemies, TestFight.Settings, null, TestFight.Body, new Vector2(float.NaN, 0f)));
    }

    private static FighterSettings Weak { get; } = TestFight.Settings with { Health = 1 };

    private static Fighter Add(Fight fight, FightSide side, float x)
    {
        return fight.Add(side, TestFight.Settings, Moves, TestFight.Body, new Vector2(x, 0f));
    }

    /// <summary>Everybody strikes and rolls at random, also at their own side.</summary>
    private static string PlayRandomFight(int seed)
    {
        Random random = new(seed);
        Fight fight = TestFight.Create();
        List<string> happened = [];

        for (int index = 0; index < 30; index++)
        {
            Vector2 feet = new(random.NextSingle() * 6f, random.NextSingle() * 6f);
            fight.Add(index % 2 == 0 ? FightSide.Players : FightSide.Enemies, TestFight.Settings, Moves, TestFight.Body, feet);
        }

        for (int step = 0; step < 300; step++)
        {
            foreach (Fighter fighter in fight.Fighters)
            {
                fighter.TurnTo(new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f));
                fighter.Wish(random.Next(3) == 0 ? "roll" : "swing");
            }

            fight.Step();

            foreach (FightEvent one in fight.Events)
            {
                happened.Add($"{step} {one.Kind} {one.Fighter.Number} {one.Attacker?.Number} {one.Place.X:R} {one.Place.Y:R}");
            }
        }

        Assert.Contains(happened, one => one.Contains("Beaten", StringComparison.Ordinal));
        return string.Join('\n', happened);
    }
}
