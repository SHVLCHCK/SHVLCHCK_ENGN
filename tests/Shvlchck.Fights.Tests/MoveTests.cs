// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>How moves begin, go on and follow each other.</summary>
public sealed class MoveTests
{
    private static readonly MovesFile Moves = TestFight.Moves(
        ("swing", [
            new WindUpPart { Seconds = 0.2f, SpeedShare = 0.5f, StopsFor = ["roll"] },
            TestFight.Strike(0.3f),
            new RestPart { Seconds = 0.2f },
        ]),
        ("roll", [new DashPart { Seconds = 0.4f, Tiles = 2f, SafeSeconds = 0.2f }]),
        ("slowing-roll", [new DashPart { Seconds = 0.4f, Tiles = 2f, EndSpeedShare = 0.5f }]),
        ("one", [TestFight.Strike(0.1f), new RestPart { Seconds = 0.3f, Next = "two" }]),
        ("two", [TestFight.Strike(0.1f), new RestPart { Seconds = 0.3f, Next = "three" }]),
        ("three", [TestFight.Strike(0.1f), new RestPart { Seconds = 0.3f }]));

    private readonly Fight fight = TestFight.Create();

    [Fact]
    public void EveryPartLastsExactlyAsLongAsItSays()
    {
        Fighter hero = AddHero();
        hero.Wish("swing");
        List<string> parts = [];

        for (int step = 0; step < 8; step++)
        {
            fight.Step();
            parts.Add(hero.Part switch
            {
                WindUpPart => "windUp",
                StrikePart => "strike",
                RestPart => "rest",
                _ => "free",
            });
        }

        Assert.Equal(["windUp", "windUp", "strike", "strike", "strike", "rest", "rest", "free"], parts);
    }

    [Fact]
    public void AMoveSaysHowFarItIs()
    {
        Fighter hero = AddHero();
        hero.Wish("swing");
        fight.Step();

        Assert.Equal("swing", hero.Move);
        Assert.Equal(0.5f, hero.PartProgress);
        Assert.Equal(0.5f, hero.SpeedShare);
        Assert.Equal(1, fight.Count(FightEventKind.MoveBegan));
        Assert.Equal(1, fight.Count(FightEventKind.PartBegan));

        fight.Step(2);
        Assert.Equal(1, hero.PartIndex);
        Assert.Equal(1f / 3f, hero.PartProgress, 5);
        Assert.Equal(0.3f, hero.SecondsInMove, 5);
        Assert.Equal(0f, hero.SpeedShare);
        Assert.Equal(0, fight.Count(FightEventKind.MoveBegan));
        Assert.Equal(1, fight.Count(FightEventKind.PartBegan));
    }

    [Theory]
    [InlineData("roll")]
    [InlineData("slowing-roll")]
    public void ADashGoesExactlyAsFarAsItSays(string move)
    {
        Fighter hero = AddHero();
        hero.TurnTo(new Vector2(3f, 4f));
        hero.Wish(move);
        fight.Step(10);

        Assert.Equal(1.2f, hero.Feet.X, 4);
        Assert.Equal(1.6f, hero.Feet.Y, 4);
        Assert.False(hero.IsCarried);
    }

    [Fact]
    public void ADashThatGetsSlowerEndsWithItsShareOfTheSpeed()
    {
        Fighter hero = AddHero();
        hero.TurnTo(TestFight.Right);
        hero.Wish("slowing-roll");
        List<float> speeds = [];

        for (int step = 0; step < 4; step++)
        {
            fight.Step();
            speeds.Add(hero.Velocity.X);
        }

        Assert.Equal(speeds.OrderDescending(), speeds);

        // The speed changes evenly, so the middles of the first and the last step are an eighth of the way away from the ends.
        Assert.Equal((1f - (0.5f * 0.875f)) / (1f - (0.5f * 0.125f)), speeds[3] / speeds[0], 4);
    }

    [Fact]
    public void ANewAimCountsOnlyFromTheNextMoveOn()
    {
        Fighter hero = AddHero();
        hero.TurnTo(TestFight.Right);
        hero.Wish("swing");
        fight.Step();
        hero.TurnTo(TestFight.Up * 5f);
        fight.Step(6);
        Assert.Equal(TestFight.Right, hero.Aim);

        fight.Step();
        Assert.Equal(TestFight.Up, hero.Aim);
    }

    [Fact]
    public void OnlyANamedMoveCutsAPartShort()
    {
        Fighter hero = AddHero();
        hero.Wish("swing");
        fight.Step();
        hero.Wish("roll");
        fight.Step();
        Assert.Equal("roll", hero.Move);

        hero.Wish("swing");
        fight.Step();
        Assert.Equal("roll", hero.Move);
    }

    [Fact]
    public void APressThatComesALittleTooEarlyCounts()
    {
        Fighter hero = AddHero(rememberSeconds: 0.2f);
        hero.Wish("roll");
        fight.Step(2);

        // Two steps of the roll are left, and then it has to be remembered in the step after them.
        hero.Wish("swing");
        fight.Step(3);
        Assert.Equal("swing", hero.Move);
    }

    [Fact]
    public void APressThatComesMuchTooEarlyIsForgotten()
    {
        Fighter hero = AddHero(rememberSeconds: 0.2f);
        hero.Wish("roll");
        fight.Step();
        hero.Wish("swing");
        fight.Step(5);

        Assert.Null(hero.Move);
        Assert.Null(hero.WishedMove);
    }

    [Fact]
    public void WithoutRememberingAPressCountsOnlyInTheNextStep()
    {
        Fighter hero = AddHero();
        hero.Wish("roll");
        fight.Step(3);
        hero.Wish("swing");
        fight.Step(2);

        Assert.Null(hero.Move);
    }

    [Fact]
    public void BlowsFollowEachOtherWhenTheSameKeyIsPressedAgain()
    {
        Fighter hero = AddHero();
        List<string?> begun = [];

        for (int blow = 0; blow < 4; blow++)
        {
            hero.Wish("one");
            fight.Step();
            begun.Add(hero.Move);
            fight.Step(blow == 2 ? 4 : 2);
        }

        Assert.Equal(["one", "two", "three", "one"], begun);
    }

    [Fact]
    public void WithoutASecondPressNoSecondBlowComes()
    {
        Fighter hero = AddHero();
        hero.Wish("one");
        fight.Step(5);
        Assert.Null(hero.Move);

        hero.Wish("one");
        fight.Step();
        Assert.Equal("one", hero.Move);
    }

    [Fact]
    public void TheNextBlowCanGoToAnotherSide()
    {
        Fighter hero = AddHero();
        hero.TurnTo(TestFight.Right);
        hero.Wish("one");
        fight.Step(2);
        hero.TurnTo(TestFight.Up);
        hero.Wish("one");
        fight.Step();

        Assert.Equal("two", hero.Move);
        Assert.Equal(TestFight.Up, hero.Aim);
    }

    [Fact]
    public void AnUnknownMoveNamesThoseThatThereAre()
    {
        Fighter hero = AddHero();
        Assert.Contains("'swing'", Assert.Throws<ArgumentException>(() => hero.Wish("jump")).Message, StringComparison.Ordinal);

        Fighter jar = fight.Add(FightSide.Things, TestFight.Settings, null, TestFight.Body, Vector2.Zero);
        Assert.Contains("without moves", Assert.Throws<ArgumentException>(() => jar.Wish("jump")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AChangedCopyOfAPartHitsWithItsOwnValues()
    {
        StrikePart weak = TestFight.Strike(0.1f);
        _ = weak.Blow;
        Fighter hero = fight.Add(
            FightSide.Players, TestFight.Settings, TestFight.Moves(("swing", [weak with { Damage = 4 }])), TestFight.Body, Vector2.Zero);
        Fighter rat = fight.Add(FightSide.Enemies, TestFight.Settings, null, TestFight.Body, new Vector2(1f, 0f));
        hero.Wish("swing");
        fight.Step();

        Assert.Equal(6, rat.Health);
    }

    private Fighter AddHero(float? rememberSeconds = null)
    {
        return fight.Add(
            FightSide.Players, TestFight.Settings with { RememberSeconds = rememberSeconds }, Moves, TestFight.Body, Vector2.Zero);
    }
}
