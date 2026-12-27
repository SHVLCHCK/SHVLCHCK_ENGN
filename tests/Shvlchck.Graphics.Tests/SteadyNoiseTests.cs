// 261227_code
// 261227_documentation
namespace Shvlchck.Graphics.Tests;

public sealed class SteadyNoiseTests
{
    [Fact]
    public void ASoftWayBeginsAndEndsSlowly()
    {
        Assert.Equal(0f, SteadyNoise.Soften(0f));
        Assert.Equal(0.5f, SteadyNoise.Soften(0.5f));
        Assert.Equal(1f, SteadyNoise.Soften(1f));
        Assert.InRange(SteadyNoise.Soften(0.1f), 0.01f, 0.05f);
        Assert.InRange(SteadyNoise.Soften(0.9f), 0.95f, 0.99f);
    }
}
