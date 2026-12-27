// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Samples.Tests.Guide;

namespace Shvlchck.Samples.Tests;

/// <summary>The guide's example of a body and a look along a line does what the guide says.</summary>
public sealed class HoverWorldTests
{
    private const float StepSeconds = 1f / 60f;

    [Fact]
    public void TheCrateFloatsAboveTheGround()
    {
        HoverWorld world = new(HoverWorld.CreateFlatGround());

        Step(world, 600);

        // Halfway up, four corners push as strongly as gravity pulls.
        Assert.Equal(0.75f, world.Crate.Position.Y, 0.001f);
        Assert.True(world.Crate.Velocity.Length() < 0.001f);
        Assert.Empty(world.Crate.Contacts);
    }

    [Fact]
    public void AShoveAtACornerTiltsTheCrateAndItComesBack()
    {
        HoverWorld world = new(HoverWorld.CreateFlatGround());
        Step(world, 600);

        world.Crate.Shove(new Vector3(0f, -200f, 0f), world.Crate.GetPlace(new Vector3(1f, 0f, 1f)));
        Step(world, 10);
        Assert.True(world.Crate.GetDirection(Vector3.UnitY).Y < 0.999f);

        Step(world, 600);
        Assert.True(world.Crate.GetDirection(Vector3.UnitY).Y > 0.9999f);
    }

    private static void Step(HoverWorld world, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            world.Step(StepSeconds);
        }
    }
}
