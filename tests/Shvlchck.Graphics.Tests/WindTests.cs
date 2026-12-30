// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Tests;

/// <summary>Checks how the wind blows and how its gusts travel. That the graphics card finds the same is in <see cref="FoliageDrawingTests"/>.</summary>
public sealed class WindTests
{
    private const float StepSeconds = 1f / 60f;

    [Theory]
    [InlineData(0f, 1f, 0f)]
    [InlineData(90f, 0f, -1f)]
    [InlineData(180f, -1f, 0f)]
    public void ItBlowsWhereTheDegreesSay(float degrees, float x, float z)
    {
        Wind wind = new() { Speed = 5f, Degrees = degrees, Gusts = 0f };

        Vector3 velocity = wind.FindVelocity(new Vector3(17f, 3f, -4f));

        Assert.Equal(5f * x, velocity.X, 4);
        Assert.Equal(0f, velocity.Y);
        Assert.Equal(5f * z, velocity.Z, 4);
    }

    [Fact]
    public void AGustTravelsAtTheSpeedAndInTheDirectionOfTheWind()
    {
        Wind wind = new() { Speed = 6f, Degrees = 30f, Gusts = 1f, GustSize = 10f };
        Vector3 start = new(4f, 0f, -7f);
        float before = wind.FindSpeed(start);
        Vector3 way = wind.AverageVelocity * 2.5f;

        for (int step = 0; step < 150; step++)
        {
            wind.Step(StepSeconds);
        }

        Assert.Equal(before, wind.FindSpeed(start + way), 2);
        Assert.NotEqual(before, wind.FindSpeed(start), 1);
    }

    [Fact]
    public void ItKnowsWhatTheWindWillBe()
    {
        Wind wind = new() { Speed = 6f, Gusts = 1f };
        Vector3 place = new(4f, 0f, -7f);
        float expected = wind.FindSpeed(place, secondsFromNow: 1f);

        for (int step = 0; step < 60; step++)
        {
            wind.Step(StepSeconds);
        }

        Assert.Equal(expected, wind.FindSpeed(place), 3);
    }

    [Fact]
    public void GustsStayBetweenATenthAndAlmostTwiceTheSpeed()
    {
        Wind wind = new() { Speed = 10f, Gusts = 1f, GustSize = 5f };
        float sum = 0f;
        float least = float.MaxValue;
        float most = 0f;

        for (int index = 0; index < 10000; index++)
        {
            float speed = wind.FindSpeed(new Vector3(index % 100 * 1.7f, 0f, index / 100 * 1.3f));
            sum += speed;
            least = MathF.Min(least, speed);
            most = MathF.Max(most, speed);
        }

        Assert.InRange(least, 0.99f, 3f);
        Assert.InRange(most, 17f, 19.01f);
        Assert.InRange(sum / 10000f, 9f, 11f);
    }

    /// <summary>A wind that begins to blow another way must not throw the gusts somewhere else.</summary>
    [Fact]
    public void NothingJumpsWhenTheWindChanges()
    {
        Wind wind = new() { Speed = 6f, Gusts = 1f };

        for (int step = 0; step < 60 * 600; step++)
        {
            wind.Step(StepSeconds);
        }

        float before = wind.GetPose(1f).FindSpeed(new Vector2(3f, 5f)) / 6f;
        wind.Speed = 9f;
        wind.Degrees = 140f;
        wind.Step(StepSeconds);

        Assert.Equal(before, wind.GetPose(1f).FindSpeed(new Vector2(3f, 5f)) / 9f, 1);
    }

    [Fact]
    public void APictureBetweenTwoStepsIsBetweenThem()
    {
        Wind wind = new() { Speed = 6f };
        wind.Step(1f);
        wind.Step(1f);

        Assert.Equal(6f, wind.GetPose(0f).Carried.X, 4);
        Assert.Equal(9f, wind.GetPose(0.5f).Carried.X, 4);
        Assert.Equal(12f, wind.GetPose(1f).Carried.X, 4);
    }

    [Fact]
    public void ItStaysExactAfterDays()
    {
        Wind wind = new() { Speed = 10f, Gusts = 1f };
        wind.Step(1_000_000f);
        float before = wind.FindSpeed(new Vector3(5f, 0f, 5f));
        wind.Step(StepSeconds);

        float after = wind.FindSpeed(new Vector3(5f + (10f * StepSeconds), 0f, 5f));

        Assert.Equal(before, after, 2);
    }

    [Fact]
    public void NoWindMovesNothing()
    {
        Wind wind = new() { Speed = 0f };
        wind.Step(1f);

        Assert.Equal(Vector3.Zero, wind.FindVelocity(new Vector3(3f, 0f, 1f)));
    }

    [Fact]
    public void AskingMakesNoGarbage()
    {
        Wind wind = new();
        wind.Step(StepSeconds);
        wind.FindVelocity(Vector3.One);
        long before = GC.GetAllocatedBytesForCurrentThread();
        wind.Step(StepSeconds);
        wind.FindVelocity(Vector3.One);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void ImpossibleNumbersAreRefused()
    {
        Wind wind = new();

        Assert.ThrowsAny<ArgumentException>(() => wind.Speed = -1f);
        Assert.ThrowsAny<ArgumentException>(() => wind.Gusts = 1.1f);
        Assert.ThrowsAny<ArgumentException>(() => wind.GustSize = 0f);
        Assert.ThrowsAny<ArgumentException>(() => wind.Degrees = float.NaN);
        Assert.ThrowsAny<ArgumentException>(() => wind.Step(-1f));
        Assert.ThrowsAny<ArgumentException>(() => wind.FindSpeed(new Vector3(float.NaN)));
    }
}
