// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.JointedFigures.Tests;

public sealed class JointedActorTests
{
    private const float StepSeconds = 1f / 60f;
    private const float Height = 2f;

    /// <summary>The figure is 20 of its own units high, so each is this long in the world.</summary>
    private const float Unit = Height / 20f;

    private static readonly JointedFigure Model = TestFigure.CreateModel();

    [Fact]
    public void TheTailStaysBehindWhenTheFigureStartsAndHangsStillAgainLater()
    {
        JointedActor actor = Create();
        Step(actor, Vector3.Zero, steps: 5);
        Assert.Equal(0f, FindTailTurn(actor), 0.01f);

        for (int step = 1; step <= 6; step++)
        {
            actor.Step(Vector3.UnitX * (step * 0.1f), Vector2.UnitX, StepSeconds);
        }

        // The loose end is below the joint, and drags to the back.
        Assert.True(FindTailEnd(actor).X < -0.5f, $"The end of the tail is at {FindTailEnd(actor)}.");

        Step(actor, Vector3.UnitX * 0.6f, steps: 240);
        Assert.Equal(0f, FindTailTurn(actor), 0.01f);
    }

    [Fact]
    public void TheTailNeverTurnsFurtherThanTheFileAllows()
    {
        JointedActor actor = Create();

        for (int step = 1; step <= 60; step++)
        {
            actor.Step(Vector3.UnitX * (step % 2 * 3f), Vector2.UnitX, StepSeconds);
            Assert.InRange(FindTailTurn(actor), 0f, 60.1f);
        }
    }

    [Fact]
    public void AJumpToAnotherPlaceDoesNotDragTheTailAlong()
    {
        JointedActor actor = Create();
        Step(actor, Vector3.Zero, steps: 5);

        actor.Step(new Vector3(50f, 0f, 0f), Vector2.UnitX, StepSeconds);

        Assert.Equal(0f, FindTailTurn(actor), 0.01f);
    }

    [Fact]
    public void AFigureTurnsSoftlyAndTheShortWay()
    {
        // From looking to the right to looking away and a little to the left.
        JointedActor actor = Create();
        Camera camera = new();
        Vector2 heading = Vector2.Normalize(new Vector2(-0.2f, -1f));
        float first = actor.FindJoint("hand", camera).X;

        actor.Step(Vector3.Zero, heading, StepSeconds);
        float second = actor.FindJoint("hand", camera).X;

        for (int step = 0; step < 30; step++)
        {
            actor.Step(Vector3.Zero, heading, StepSeconds);
        }

        Assert.Equal(5f * Unit, first, 0.01f);
        Assert.InRange(second, 0.2f * first, 0.99f * first);
        Assert.InRange(actor.FindJoint("hand", camera).X, -2f * Unit, 0f);
    }

    /// <summary>The sparks begin here, and the ground would cut off what is below it.</summary>
    [Fact]
    public void AJointIsNeverSeenBelowTheGround()
    {
        JointedActor actor = Create();
        Camera camera = new() { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(-50f)) };

        Assert.True(actor.FindJoint("right-foot", camera).Y > 0.1f);
    }

    /// <summary>There will be 300 of them, 60 times a second.</summary>
    [Fact]
    public void MovingAndLayingOutAFigureMakesNoGarbage()
    {
        JointedActor actor = Create();
        FigureLayout layout = new(TestFigure.File, Model.Skeleton, TestFigure.Source);
        HashSet<string> chosen = ["stick"];
        actor.Player.UseOverFor("legs", 0f);

        GarbageCheck.AssertMakesNone(() =>
        {
            actor.Player.Play(actor.Player.Playing == "run" ? "stand" : "run");
            actor.Player.PlayOver("blow");

            for (int step = 0; step < 60; step++)
            {
                actor.Step(Vector3.UnitX * (step * 0.05f), Vector2.UnitX, StepSeconds);
                layout.Lay(actor.Frames, degrees: step * 6f, groundSlant: 0.7f, chosen);
            }
        });
    }

    private static JointedActor Create()
    {
        return new JointedActor(Model, "stand", Vector3.Zero, Vector2.UnitX, Height);
    }

    private static void Step(JointedActor actor, Vector3 feet, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            actor.Step(feet, Vector2.UnitX, StepSeconds);
        }
    }

    private static PlaceInSpace FindTail(JointedActor actor)
    {
        return actor.Frames.Joints[Model.Skeleton.FindJoint("tail")];
    }

    /// <summary>The loose end, seen from the joint.</summary>
    private static Vector3 FindTailEnd(JointedActor actor)
    {
        return Vector3.Transform(new Vector3(0f, -6f, 0f), FindTail(actor).Turn);
    }

    private static float FindTailTurn(JointedActor actor)
    {
        return float.RadiansToDegrees(MathF.Acos(Math.Clamp(-FindTailEnd(actor).Y / 6f, -1f, 1f)));
    }
}
