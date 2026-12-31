// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

public sealed class FigureSkeletonTests
{
    private const float SmallMistake = 0.001f;

    private readonly FigureSkeleton skeleton = TestFigure.CreateSkeleton();

    [Fact]
    public void WithoutAPoseEverythingIsWhereTheFileSays()
    {
        FigureFrames frames = Solve();

        AssertNear(new Vector3(5f, 15f, 0f), FindJoint(frames, "hand"));
        AssertNear(new Vector3(1f, 5f, 2f), FindBone(frames, "right-leg", FigureBone.Upper).End);
        AssertNear(new Vector3(0f, 0f, -2f), FindBone(frames, "left-leg", FigureBone.Lower).End);
    }

    [Fact]
    public void AJointCarriesWhatHangsOnIt()
    {
        // The front goes up by a quarter turn, so what was in front of the body is now above it.
        FigureFrames frames = Solve(("body", new JointPose { Move = new Vector3(1f, 0f, 0f), Turn = new Vector3(90f, 0f, 0f) }));

        AssertNear(new Vector3(1f - 5f, 10f + 5f, 0f), FindJoint(frames, "hand"));
    }

    [Theory]
    [InlineData(90f, 0f, 0f, 0f, 1f, 0f)]
    [InlineData(0f, 0f, 90f, 0f, 0f, 1f)]
    public void ATurnGoesWhereTheFileSays(float frontUp, float rightUp, float around, float x, float y, float z)
    {
        AssertNear(new Vector3(x, y, z), Vector3.Transform(Vector3.UnitX, FigureSpace.Turn(new Vector3(frontUp, rightUp, around))));
    }

    [Fact]
    public void ATurnToTheSideLiftsTheRightSide()
    {
        AssertNear(Vector3.UnitY, Vector3.Transform(Vector3.UnitZ, FigureSpace.Turn(new Vector3(0f, 90f, 0f))));
    }

    [Fact]
    public void FeetStayOnTheGroundWhileTheBodyMovesAndTheKneesFollow()
    {
        FigureFrames frames = Solve(("body", new JointPose { Move = new Vector3(0f, -4f, 0f) }));

        AssertNear(new Vector3(0f, 0f, 2f), FindBone(frames, "right-leg", FigureBone.Lower).End);
        BoneInSpace thigh = FindBone(frames, "right-leg", FigureBone.Upper);
        AssertNear(new Vector3(0f, 6f, 2f), thigh.Start);
        Assert.Equal(MathF.Sqrt(26f), Vector3.Distance(thigh.Start, thigh.End), SmallMistake);
        Assert.True(thigh.End.X > 3f, $"The knee is at {thigh.End} and should bend to the front.");
    }

    [Fact]
    public void ALegThatIsTooShortGetsLongerAndNeverComesOff()
    {
        FigureFrames frames = Solve(("right-foot", new JointPose { Move = new Vector3(30f, 0f, 0f) }));

        BoneInSpace thigh = FindBone(frames, "right-leg", FigureBone.Upper);
        BoneInSpace shin = FindBone(frames, "right-leg", FigureBone.Lower);
        AssertNear(new Vector3(0f, 10f, 2f), thigh.Start);
        AssertNear(new Vector3(30f, 0f, 2f), shin.End);
        AssertNear(thigh.End, shin.Start);
    }

    [Fact]
    public void AHandThatHoldsAStickStaysOnItWhileTheOtherHandTurnsIt()
    {
        JointPose turned = new() { Turn = new Vector3(0f, 0f, 70f), Move = new Vector3(1f, 2f, 3f) };

        FigureFrames frames = Solve(("hand", turned), ("other-hand", new JointPose { Hold = 1f }));

        AssertNear(frames.Joints[skeleton.FindJoint("stick", "test")].Find(new Vector3(0f, -3f, 0f)), FindJoint(frames, "other-hand"));
    }

    [Fact]
    public void WhatGetsHigherGetsThinner()
    {
        FigureFrames frames = Solve(("body", new JointPose { ExtraHeight = 3f }));

        // Four times as high is half as wide, so that it stays as much as it was.
        AssertNear(new Vector3(2.5f, 10f + 20f, 0f), FindJoint(frames, "hand"));
    }

    [Fact]
    public void NoPoseMakesNumbersThatAreNone()
    {
        // The foot is exactly on the hip, so the leg has no direction.
        FigureFrames frames = Solve(("right-foot", new JointPose { Move = new Vector3(0f, 10f, 0f) }));

        Assert.All(frames.Bones, bone => Assert.True(float.IsFinite(bone.End.X + bone.Turn.X + bone.Turn.W)));
    }

    [Fact]
    public void AJointMustComeAfterTheOneThatCarriesIt()
    {
        FigureBuild build = TestFigure.Build with
        {
            Joints = new Dictionary<string, FigureJoint> { ["hand"] = new() { At = [0, 0, 0], On = "body" }, ["body"] = new() { At = [0, 0, 0] } },
        };

        AssertMistake("'hand' names the joint 'body', which does not come before it", () => TestFigure.CreateSkeleton(build));
    }

    [Theory]
    [InlineData(new float[] { 0, 5, 2 }, "lies on the straight line")]
    [InlineData(new float[] { 0, 5 }, "has 2 numbers, but it needs 3")]
    public void ALimbMustSayWhereItBends(float[] middle, string message)
    {
        FigureLimb limb = new() { On = "body", Points = [[0, 10, 2], middle, [0, 0, 2]], To = "right-foot" };
        FigureBuild build = TestFigure.Build with { Limbs = new Dictionary<string, FigureLimb> { ["right-leg"] = limb } };

        AssertMistake(message, () => TestFigure.CreateSkeleton(build));
    }

    [Fact]
    public void ALimbNeedsThreePoints()
    {
        FigureLimb limb = new() { On = "body", Points = [[0, 10, 2], [0, 0, 2]], To = "right-foot" };
        FigureBuild build = TestFigure.Build with { Limbs = new Dictionary<string, FigureLimb> { ["right-leg"] = limb } };

        AssertMistake("needs three points", () => TestFigure.CreateSkeleton(build));
    }

    /// <summary>Checks that a mistake in a file names the file and what is wrong.</summary>
    internal static void AssertMistake(string message, Func<object> read)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(read);
        Assert.Equal(FigureMistake.ErrorCode, exception.Code);
        Assert.Contains("figures/test", exception.Message);
        Assert.Contains(message, exception.Message);
    }

    private FigureFrames Solve(params (string Joint, JointPose Pose)[] changes)
    {
        JointPose[] pose = new JointPose[skeleton.JointNames.Count];

        foreach ((string joint, JointPose change) in changes)
        {
            pose[skeleton.FindJoint(joint, "test")] = change;
        }

        FigureFrames frames = new(skeleton);
        skeleton.Solve(pose, new Vector3[skeleton.SwingCount], frames);
        return frames;
    }

    private Vector3 FindJoint(FigureFrames frames, string joint)
    {
        return frames.Joints[skeleton.FindJoint(joint, "test")].Place;
    }

    private BoneInSpace FindBone(FigureFrames frames, string limb, FigureBone bone)
    {
        return frames.Bones[skeleton.FindBone(limb, bone, "test")];
    }

    private static void AssertNear(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < SmallMistake, $"Expected {expected}, but it is {actual}.");
    }
}
