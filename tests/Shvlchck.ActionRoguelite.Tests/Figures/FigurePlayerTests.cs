// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Figures;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

public sealed class FigurePlayerTests
{
    private const float StepSeconds = 1f / 60f;

    private readonly FigureModel model = TestFigure.CreateModel();
    private readonly FigurePlayer player;

    public FigurePlayerTests()
    {
        player = new FigurePlayer(model.Skeleton, model.Movements, "stand");
    }

    [Fact]
    public void AMovementFlowsIntoTheNextOneWithoutAJump()
    {
        player.Play("run");
        float before = Find("right-foot").Move.X;
        float largestStep = 0f;

        for (int step = 0; step < 10; step++)
        {
            player.Step(StepSeconds, length: 0f);
            float now = Find("right-foot").Move.X;
            largestStep = MathF.Max(largestStep, MathF.Abs(now - before));
            before = now;
        }

        Assert.Equal(3f, before, 0.001f);
        Assert.InRange(largestStep, 0.1f, 1f);
    }

    [Fact]
    public void AMovementCanChangeInTheMiddleOfAChange()
    {
        player.Play("run");
        player.Step(StepSeconds, 0f);
        player.Step(StepSeconds, 0f);
        float before = Find("right-foot").Move.X;

        player.Play("stand");
        player.Step(StepSeconds, 0f);

        Assert.InRange(before, 0.1f, 2.9f);
        Assert.InRange(MathF.Abs(Find("right-foot").Move.X - before), 0f, 0.5f);
    }

    /// <summary>The feet must not slide, so running is as fast as the figure and stands still with it.</summary>
    [Fact]
    public void RunningIsAsFarAsTheFigureGoes()
    {
        player.Play("run");
        player.Step(StepSeconds, 2.5f);
        Assert.Equal(0.25f, player.Moment, 0.0001f);

        player.Step(StepSeconds, 0f);
        Assert.Equal(0.25f, player.Moment, 0.0001f);
    }

    [Fact]
    public void EachMomentIsReachedOnceInEveryRound()
    {
        player.Play("run");
        int rightFeet = 0;
        int leftFeet = 0;

        for (int step = 0; step < 100; step++)
        {
            player.Step(StepSeconds, length: 0.3f);
            rightFeet += player.HasReached("right-foot-down") ? 1 : 0;
            leftFeet += player.HasReached("left-foot-down") ? 1 : 0;
        }

        // Three rounds are over, and the first foot is down at the start of each. The third one ends a tiny bit before its last step does.
        Assert.InRange(rightFeet, 3, 4);
        Assert.Equal(3, leftFeet);
    }

    [Fact]
    public void ABlowHitsOnceAndThenEndsByItself()
    {
        player.PlayOver("blow");
        int hits = 0;

        for (int step = 0; step < 60; step++)
        {
            player.Step(StepSeconds, 0f);
            hits += player.HasReached("hits") ? 1 : 0;
        }

        Assert.Equal(1, hits);
        Assert.Null(player.PlayingOver);
        Assert.Equal(0f, Find("hand").Move.X, 0.001f);
    }

    [Fact]
    public void ABlowThatBeginsAgainHitsAgain()
    {
        player.PlayOver("blow");
        Play(steps: 20);
        player.PlayOver("blow");
        int hits = 0;

        for (int step = 0; step < 20; step++)
        {
            player.Step(StepSeconds, 0f);
            hits += player.HasReached("hits") ? 1 : 0;
        }

        Assert.Equal(1, hits);
    }

    [Fact]
    public void ABlowCanLeaveTheLegsAloneWhileTheArmsSwing()
    {
        player.UseOverFor("legs", 0f);
        player.PlayOver("blow");
        Play(steps: 12);

        Assert.Equal(6f, Find("hand").Move.X, 0.001f);
        Assert.Equal(0f, Find("body").Move.X, 0.001f);
    }

    [Fact]
    public void WhenSheStopsTheLegsJoinTheBlowSoftly()
    {
        player.UseOverFor("legs", 0f);
        player.PlayOver("blow");
        Play(steps: 10);
        player.UseOverFor("legs", 1f);

        player.Step(StepSeconds, 0f);
        Assert.InRange(Find("body").Move.X, 0.01f, 1f);
        Play(steps: 10);

        Assert.Equal(2f, Find("body").Move.X, 0.001f);
    }

    [Fact]
    public void AWrongNameSaysWhichOnesThereAre()
    {
        Assert.Contains("stand, run, blow", Assert.Throws<ArgumentException>(() => player.Play("fly")).Message);
        Assert.Contains("legs, upper", Assert.Throws<ArgumentException>(() => player.UseOverFor("wings", 1f)).Message);
    }

    private void Play(int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            player.Step(StepSeconds, 0f);
        }
    }

    private JointPose Find(string joint)
    {
        return player.Pose[model.Skeleton.FindJoint(joint, "test")];
    }
}
