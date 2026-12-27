// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Scenery;

namespace Shvlchck.Roadworks.Tests.Scenery;

public sealed class ValueNoiseTests
{
    [Fact]
    public void ItChangesSoftlyFromZeroToOne()
    {
        const float Step = 0.01f;
        List<float> values = [];

        for (float x = -5f; x < 5f; x += Step)
        {
            values.Add(ValueNoise.GetRough(new Vector2(x, 0.3f), 4));
        }

        Assert.All(values, value => Assert.InRange(value, 0f, 1f));
        Assert.All(values.Zip(values.Skip(1)), pair => Assert.InRange(MathF.Abs(pair.First - pair.Second), 0f, 0.04f));
        Assert.True(values.Max() - values.Min() > 0.4f);
    }

    [Fact]
    public void AnotherSeedGivesOtherNumbers()
    {
        Vector2 place = new(3.2f, 1.7f);

        Assert.Equal(ValueNoise.Get(place, 1), ValueNoise.Get(place, 1));
        Assert.NotEqual(ValueNoise.Get(place, 1), ValueNoise.Get(place, 2));
    }
}
