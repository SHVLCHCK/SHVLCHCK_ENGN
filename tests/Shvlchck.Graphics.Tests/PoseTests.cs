// 270102_code
// 270102_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Tests;

/// <summary>Turns poses.</summary>
public sealed class PoseTests
{
    private const float Tolerance = 0.0001f;

    [Fact]
    public void ALyingTableStandsUpWithTheSideOfThePlayerDown()
    {
        Assert.Equal(new Vector3(1f, -2f, 3f), Pose.StandUp(new Vector3(1f, 3f, 2f)));
    }

    /// <summary>A place on a thing must be the same, whether the thing or the place is turned.</summary>
    [Fact]
    public void AThingStandsUpWithAllOfItsPlaces()
    {
        Pose lying = new(new Vector3(1f, 0.5f, 2f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.4f), Scale: 2f);
        Vector3 offset = new(0.3f, 0.1f, -0.7f);

        Vector3 expected = Pose.StandUp(lying.FindPlace(offset));
        Vector3 actual = lying.StandUp().FindPlace(offset);

        Assert.True(Vector3.Distance(expected, actual) < Tolerance, $"It is at {actual} and not at {expected}.");
    }

    [Fact]
    public void ACameraThatLooksDownOnTheTableLooksStraightAheadAfterwards()
    {
        Pose camera = new(Vector3.Zero, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f), Scale: 1f);

        Assert.True(MathF.Abs(Quaternion.Dot(camera.StandUp().Rotation, Quaternion.Identity)) > 1f - Tolerance);
    }
}
