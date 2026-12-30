// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>Stages of a boss, moves that the game begins, and parts that only the game knows.</summary>
public sealed class StageTests
{
    private static readonly FighterSettings TwoStages = TestFight.Settings with { Health = 2, HealthOfStages = [2, 3] };

    private static readonly MovesFile BossMoves = TestFight.Moves(
        ("charge", [new WarnPart { Seconds = 1f }, new DashPart { Seconds = 1f, Tiles = 5f }]),
        ("hide", [new OwnPart { Seconds = 0.5f, Name = "below-ground", IsHidden = true, SpeedShare = 1.6f }, new RestPart { Seconds = 0.5f }]),
        ("stuck", [new RestPart { Seconds = 1f, IsOpen = true }]));

    private static readonly MovesFile HeroMoves = TestFight.Moves(("swing", [TestFight.Strike(0.1f, damage: 5)]));

    private readonly Fight fight = TestFight.Create();

    [Fact]
    public void AStageEndsWhateverGoesOnAndNoBlowTakesHealthFromTwoStages()
    {
        (Fighter hero, Fighter boss) = AddBoth(TwoStages);
        boss.Wish("charge");
        fight.Step(2);
        hero.Wish("swing");
        fight.Step();

        Assert.Equal(1, fight.Count(FightEventKind.StageBegan));
        Assert.Equal(0, fight.Count(FightEventKind.Beaten));
        Assert.Equal((1, 2), (boss.Stage, boss.StageCount));
        Assert.Equal((3, 3), (boss.Health, boss.MostHealth));
        Assert.Null(boss.Move);
        Assert.False(boss.IsBeaten);

        fight.Step(2);
        hero.Wish("swing");
        fight.Step();
        Assert.Equal(1, fight.Count(FightEventKind.Beaten));
        Assert.True(boss.IsBeaten);
    }

    [Fact]
    public void HealthThatIsGivenBackNeverGetsMoreThanTheStageHasAndNeverBringsAnybodyBack()
    {
        (Fighter hero, Fighter boss) = AddBoth(TwoStages);
        hero.Wish("swing");
        fight.Step();
        Assert.Equal((3, 3), (boss.Health, boss.MostHealth));
        boss.Heal(int.MaxValue);
        Assert.Equal(3, boss.Health);

        fight.Step(2);
        hero.Wish("swing");
        fight.Step();
        boss.Heal(1);
        Assert.True(boss.IsBeaten);
        Assert.Equal(0, boss.Health);
        Assert.Throws<ArgumentOutOfRangeException>(() => hero.Heal(-1));
    }

    [Fact]
    public void TheGameCanBeginAMoveInTheMiddleOfAnother()
    {
        (_, Fighter boss) = AddBoth(TwoStages);
        boss.Wish("charge");
        fight.Step(12);
        Assert.IsType<DashPart>(boss.Part);

        boss.Interrupt("stuck");
        fight.Step();
        Assert.Equal("stuck", boss.Move);
        Assert.Equal(Vector2.Zero, boss.Velocity);

        string message = Assert.Throws<ArgumentException>(() => boss.Interrupt("sing")).Message;
        Assert.Contains("There is no move 'sing'. The moves are 'charge', 'hide', 'stuck'.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWallDoesNotForgetWhatTheGameBegan()
    {
        MovesFile moves = TestFight.Moves(
            ("charge", [new DashPart { Seconds = 1f, Tiles = 5f, AtWall = "stunned" }]),
            ("stunned", [new RestPart { Seconds = 1f }]),
            ("stuck", [new RestPart { Seconds = 1f }]));
        Fighter boar = fight.Add(FightSide.Enemies, TestFight.Settings, moves, TestFight.Body, default);
        boar.Wish("charge");
        fight.Step(2);
        boar.Interrupt("stuck");
        fight.BeginStep();
        fight.EndStep();

        Assert.Equal("stuck", boar.Move);
    }

    [Fact]
    public void NobodyMeetsSomebodyWhoIsHidden()
    {
        (Fighter hero, Fighter boss) = AddBoth(TestFight.Settings);
        boss.Wish("hide");
        fight.Step();
        Assert.True(boss.IsHidden);
        Assert.Equal(1.6f, boss.SpeedShare);
        Assert.Null(fight.FindNearestOpponent(hero, 10f));

        hero.Wish("swing");
        fight.Step();
        Assert.Equal(0, fight.Count(FightEventKind.Hit) + fight.Count(FightEventKind.Avoided) + fight.Count(FightEventKind.Blocked));
        Assert.Equal(TestFight.Settings.Health, boss.Health);

        fight.Step(4);
        Assert.False(boss.IsHidden);
        hero.Wish("swing");
        fight.Step();
        Assert.Equal(1, fight.Count(FightEventKind.Hit));
    }

    [Theory]
    [InlineData(3f, null, 3f)]
    [InlineData(-4f, null, -4f)]
    [InlineData(8f, 5f, 5f)]
    public void AJumpLandsWhereTheTargetStoodWhenAimingEnded(float heroX, float? mostTiles, float expected)
    {
        Fight side = new(TestFight.StepsPerSecond, isSeenFromTheSide: true);
        MovesFile moves = TestFight.Moves(("leap", [
            new WarnPart { Seconds = 0.5f, StopsAimingBefore = 0.2f },
            new JumpPart { Seconds = 1f, TilesHigh = 2f, Tiles = mostTiles, LandsAtTarget = true },
        ]));
        Fighter robot = side.Add(FightSide.Enemies, TestFight.Settings, moves, TestFight.Body, default);
        robot.AimAt(new Vector2(heroX, 0.5f));
        robot.Wish("leap");
        StepFromTheSide(side, robot, count: 4);

        // She runs away, but it does not aim anymore.
        robot.AimAt(new Vector2(20f, 0.5f));
        StepFromTheSide(side, robot, count: 11);
        Assert.Equal(expected, robot.Feet.X, 4);
        Assert.Equal(0f, robot.Feet.Y, 4);
    }

    [Fact]
    public void TheReportNamesTheStageAndWhatTheGameDoes()
    {
        (_, Fighter boss) = AddBoth(TwoStages);
        boss.Wish("hide");
        fight.Step();
        Core.GameState state = new();
        fight.ReportState(state);
        string report = state.ToJson();

        Assert.Contains("below-ground", report, StringComparison.Ordinal);
        Assert.Contains("\"stageCount\"", report, StringComparison.Ordinal);
    }

    private static void StepFromTheSide(Fight side, Fighter fighter, int count)
    {
        for (int step = 0; step < count; step++)
        {
            side.BeginStep();
            Vector2 feet = fighter.Feet + (fighter.Velocity / TestFight.StepsPerSecond);
            fighter.MoveTo(feet, isOnGround: feet.Y <= 0.0001f);
            side.EndStep();
        }
    }

    private (Fighter Hero, Fighter Boss) AddBoth(FighterSettings boss)
    {
        return (
            fight.Add(FightSide.Players, TestFight.Settings, HeroMoves, TestFight.Body, default),
            fight.Add(FightSide.Enemies, boss, BossMoves, TestFight.Body, new Vector2(1.5f, 0f)));
    }
}
