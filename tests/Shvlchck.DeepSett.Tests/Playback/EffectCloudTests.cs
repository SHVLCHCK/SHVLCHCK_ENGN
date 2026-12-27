// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Drawing;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Graphics;

namespace Shvlchck.DeepSett.Tests.Playback;

public sealed class EffectCloudTests
{
    private static readonly Burst Burst = new()
    {
        Color = Color.White,
        Count = 10,
        Pixels = 3,
        Seconds = 0.5f,
        Spread = 0.2f,
        Speed = 2f,
        UpwardSpeed = 3f,
        Gravity = 10f,
    };

    [Fact]
    public void ABurstAddsItsSquaresAsFarAsThereIsRoom()
    {
        EffectCloud cloud = new(mostAtOnce: 15, stepsPerSecond: 60, pixelsPerTile: 32);

        cloud.Add(Burst, Vector2.Zero);
        Assert.Equal(10, cloud.Count);

        cloud.Add(Burst, Vector2.Zero);
        Assert.Equal(15, cloud.Count);
    }

    [Fact]
    public void TheSquaresGoAwayWhenTheirTimeIsOver()
    {
        EffectCloud cloud = new(mostAtOnce: 40, stepsPerSecond: 60, pixelsPerTile: 32);
        cloud.Add(Burst, Vector2.Zero);

        for (int step = 0; step < 31; step++)
        {
            cloud.Step();
        }

        Assert.Equal(0, cloud.Count);
    }

    [Fact]
    public void TheSquaresStayNearWhereTheyBegan()
    {
        EffectCloud cloud = new(mostAtOnce: 40, stepsPerSecond: 60, pixelsPerTile: 32);
        cloud.Add(Burst, new Vector2(5f, 5f));

        for (int step = 0; step < 12; step++)
        {
            cloud.Step();
        }

        Assert.All(Enumerable.Range(0, cloud.Count), index => Assert.True(Vector2.Distance(cloud.GetGround(index), new(5f, 5f)) < 1f));
    }

    /// <summary>Garbage in every step would make the game stutter when it is collected.</summary>
    [Fact]
    public void MovingThemMakesNoGarbage()
    {
        EffectCloud cloud = new(mostAtOnce: 40, stepsPerSecond: 60, pixelsPerTile: 32);
        PlayRound();
        long before = GC.GetAllocatedBytesForCurrentThread();

        PlayRound();

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        void PlayRound()
        {
            cloud.Add(Burst, Vector2.Zero);

            for (int step = 0; step < 60; step++)
            {
                cloud.Step();
            }
        }
    }
}
