// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.JointedFigures.Tests;

public sealed class JointedMovementTests
{
    private readonly FigureSkeleton skeleton = TestFigure.CreateSkeleton();

    [Fact]
    public void ACurveGoesThroughItsPlacesAndNeverBeyondThem()
    {
        PoseCurve curve = new([(0f, Vector3.Zero), (0.2f, Vector3.One), (0.3f, Vector3.One * 5f), (1f, Vector3.One * 5f)], repeats: false);

        Assert.Equal(Vector3.One, curve.Get(0.2f));
        float before = 0f;

        for (int step = 0; step <= 100; step++)
        {
            float value = curve.Get(step / 100f).X;
            Assert.InRange(value, before - 0.0001f, 5.0001f);
            before = value;
        }
    }

    [Fact]
    public void ACurveThatRepeatsHasNoJumpBetweenTheEndAndTheBeginning()
    {
        PoseCurve curve = new([(0.1f, Vector3.Zero), (0.6f, Vector3.One)], repeats: true);

        Assert.Equal(curve.Get(0f).X, curve.Get(1f).X, 0.0001f);
        Assert.InRange(MathF.Abs(curve.Get(0.01f).X - curve.Get(0.99f).X), 0f, 0.05f);
    }

    [Fact]
    public void AMovementLeavesJointsAloneThatItDoesNotName()
    {
        JointPose[] pose = CreatePose(new JointPose { Bend = 7f });

        Create(new() { Seconds = 1f, FlowSeconds = 0f, Poses = [TestFigure.CreatePose(0f, "hand", 2f)] }).Apply(0.5f, pose);

        Assert.Equal(new JointPose { Bend = 7f }, pose[Find("body")]);
        Assert.Equal(new JointPose { Bend = 7f, Move = new Vector3(2f, 0f, 0f) }, pose[Find("hand")]);
    }

    [Fact]
    public void TheLeftFootDoesTheSameHalfARoundLaterAndAsInAMirror()
    {
        JointedMovementPose first = new()
        {
            At = 0f, Joints = new Dictionary<string, JointPoseEntry> { ["right-foot"] = new() { Move = [3, 1, 2], Turn = [10, 20, 30] } },
        };
        JointedMovement run = Create(new()
        {
            RoundLength = 1f, Repeats = true, FlowSeconds = 0f, LeftFollows = ["right-foot"], Poses = [first, TestFigure.CreatePose(0.5f, "right-foot", 0f)],
        });
        JointPose[] atStart = CreatePose(default);
        JointPose[] halfARoundLater = CreatePose(default);

        run.Apply(0f, atStart);
        run.Apply(0.5f, halfARoundLater);

        Assert.Equal(new Vector3(3f, 1f, 2f), atStart[Find("right-foot")].Move);
        Assert.Equal(new Vector3(3f, 1f, -2f), halfARoundLater[Find("left-foot")].Move);
        Assert.Equal(new Vector3(10f, -20f, -30f), halfARoundLater[Find("left-foot")].Turn);
    }

    /// <summary>A move of a fight decides how far the movement is. It has the parts of a double blow here.</summary>
    [Theory]
    [InlineData(0, 0.5f, 0.1f)]
    [InlineData(1, 0f, 0.2f)]
    [InlineData(1, 1f, 0.6f)]
    [InlineData(2, 0.5f, 0.7f)]
    [InlineData(2, 1f, 0.8f)]
    [InlineData(3, 1f, 1f)]
    public void TheMomentFollowsThePartsOfAMove(int part, float progress, float expected)
    {
        JointedMovement doubleBlow = CreateWithMoments(("strike", 0.2f), ("strike-2", 0.6f), ("rest", 0.8f));

        Assert.Equal(expected, doubleBlow.FindMoment(["warn", "strike", "strike", "rest"], name => name, part, progress), 0.0001f);
    }

    [Fact]
    public void AMissingMomentOfAPartIsNamed()
    {
        JointedMovement blow = CreateWithMoments(("strike", 0.2f), ("striking-10", 0.4f));

        ArgumentException exception = Assert.Throws<ArgumentException>(() => blow.FindMoment(["warn", "strike", "strike"], name => name, 2, 0f));

        Assert.Contains("'test' needs a moment 'strike-2'", exception.Message);
    }

    [Fact]
    public void MistakesInAMovementAreNamed()
    {
        JointedMovementPose pose = TestFigure.CreatePose(0f, "hand", 1f);

        AssertMistake("needs either 'seconds' or 'roundLength'", new() { FlowSeconds = 0f, Poses = [pose] });
        AssertMistake("needs either 'seconds' or 'roundLength'", new() { Seconds = 1f, RoundLength = 1f, FlowSeconds = 0f, Poses = [pose] });
        AssertMistake("has no poses", new() { Seconds = 1f, FlowSeconds = 0f, Poses = [] });
        AssertMistake("in the order of their moments", new() { Seconds = 1f, FlowSeconds = 0f, Poses = [pose with { At = 0.5f }, pose] });
        AssertMistake("There is no joint 'wing'. There are: body", new() { Seconds = 1f, FlowSeconds = 0f, Poses = [TestFigure.CreatePose(0f, "wing", 1f)] });
        AssertMistake("begins with 'right-'", new() { Seconds = 1f, FlowSeconds = 0f, LeftFollows = ["hand"], Poses = [pose] });
    }

    private JointedMovement CreateWithMoments(params (string Name, float At)[] moments)
    {
        return Create(new()
        {
            Seconds = 1f,
            FlowSeconds = 0f,
            Moments = moments.ToDictionary(moment => moment.Name, moment => moment.At),
            Poses = [TestFigure.CreatePose(0f, "hand", 1f)],
        });
    }

    private void AssertMistake(string message, JointedMovementEntry entry)
    {
        FigureSkeletonTests.AssertMistake(message, () => Create(entry));
    }

    private JointedMovement Create(JointedMovementEntry entry)
    {
        return new JointedMovement("test", entry, skeleton, TestFigure.MovementsSource);
    }

    private JointPose[] CreatePose(JointPose everywhere)
    {
        return [.. Enumerable.Repeat(everywhere, skeleton.JointNames.Count)];
    }

    private int Find(string joint)
    {
        return skeleton.FindJoint(joint);
    }
}
