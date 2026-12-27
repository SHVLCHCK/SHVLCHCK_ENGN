// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Samples.Tests.Guide;

namespace Shvlchck.Samples.Tests;

/// <summary>The guide's example of two bodies that push each other does what the guide says.</summary>
public sealed class BumpWorldTests
{
    [Fact]
    public void ASledPushesTheOtherOneAndBothKnowHowHard()
    {
        BumpWorld world = new(HoverWorld.CreateFlatGround());
        world.First.Velocity = new Vector3(0f, 0f, -10f);
        float hardest = 0f;

        for (int step = 0; step < 60; step++)
        {
            world.Step(1f / 60f);
            hardest = MathF.Max(hardest, BumpWorld.GetHardestHit(world.Second));
        }

        Assert.True(world.Second.Velocity.Z < world.First.Velocity.Z - 1f);
        Assert.InRange(hardest, 3f, 10f);
        Assert.Equal(0f, BumpWorld.GetHardestHit(world.Second));
    }
}
