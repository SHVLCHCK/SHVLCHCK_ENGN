// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Drawing;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.DeepSett.Tests.Drawing;

public sealed class BurstMakerTests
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
        BurstMaker bursts = new(mostAtOnce: 15, pixelsPerTile: 32);

        bursts.Add(Burst, Vector2.Zero);
        Assert.Equal(10, bursts.Cloud.Count);

        bursts.Add(Burst, Vector2.Zero);
        Assert.Equal(15, bursts.Cloud.Count);
    }

    [Fact]
    public void TheSquaresGoAwayWhenTheirTimeIsOver()
    {
        BurstMaker bursts = new(mostAtOnce: 40, pixelsPerTile: 32);
        bursts.Add(Burst, Vector2.Zero);

        for (int step = 0; step < 31; step++)
        {
            bursts.Cloud.Step(1f / 60f);
        }

        Assert.Equal(0, bursts.Cloud.Count);
    }

    [Fact]
    public void TheSquaresStayNearWhereTheyBegan()
    {
        BurstMaker bursts = new(mostAtOnce: 40, pixelsPerTile: 32);
        bursts.Add(Burst, new Vector2(5f, 5f));

        for (int step = 0; step < 12; step++)
        {
            bursts.Cloud.Step(1f / 60f);
        }

        Assert.All(
            bursts.Cloud.Particles.ToArray(),
            square => Assert.True(Vector2.Distance(ParticleCloud.GetGround(square.Position), new(5f, 5f)) < 1f));
    }

    /// <summary>Garbage in every step would make the game stutter when it is collected.</summary>
    [Fact]
    public void MovingThemMakesNoGarbage()
    {
        BurstMaker bursts = new(mostAtOnce: 40, pixelsPerTile: 32);
        PlayRound();
        long before = GC.GetAllocatedBytesForCurrentThread();

        PlayRound();

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        void PlayRound()
        {
            bursts.Add(Burst, Vector2.Zero);

            for (int step = 0; step < 60; step++)
            {
                bursts.Cloud.Step(1f / 60f);
            }
        }
    }
}
