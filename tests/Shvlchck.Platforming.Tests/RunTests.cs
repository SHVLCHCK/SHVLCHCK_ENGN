// 261230_code
// 261230_documentation
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Platforming.Tests;

public sealed class RunTests
{
    private const float FullSpeed = 6f;

    private static readonly TileMap Field = MapDrawing.Read(new string('.', 60), new string('.', 60), new string('#', 60));

    [Fact]
    public void TheSpeedChangesInTheTimesInTheData()
    {
        TestRunner runner = new(Field, TestFeel.Normal, 5f, 1f);

        // 0.2 seconds to full speed, 0.1 to stop and 0.05 to turn.
        Assert.Equal(FullSpeed * 11f / 12f, runner.Hold(11, direction: 1f).Speed.X, precision: 4);
        Assert.Equal(FullSpeed, runner.Hold(1, direction: 1f).Speed.X, precision: 4);
        Assert.Equal(FullSpeed / 6f, runner.Hold(5).Speed.X, precision: 4);
        Assert.Equal(0f, runner.Hold(1).Speed.X);

        runner.Hold(30, direction: 1f);
        Assert.Equal(FullSpeed / 3f, runner.Hold(2, direction: -1f).Speed.X, precision: 4);
        Assert.InRange(runner.Hold(1, direction: -1f).Speed.X, -0.001f, 0.001f);
        Assert.Equal(-FullSpeed, runner.Hold(13, direction: -1f).Speed.X, precision: 4);
    }

    [Fact]
    public void TheSpeedChangesMoreSlowlyInTheAir()
    {
        TestRunner runner = new(Field, TestFeel.Normal, 5f, 1f);

        runner.Hold(1, jump: true).Hold(12, direction: 1f, jump: true);

        // 0.4 seconds to full speed.
        Assert.False(runner.IsOnGround);
        Assert.Equal(FullSpeed / 2f, runner.Speed.X, precision: 4);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    [InlineData(0.5f)]
    public void TheCharacterCoversTheDistanceOfItsSpeed(float direction)
    {
        TestRunner runner = new(Field, TestFeel.WithSpeed(FullSpeed), 30f, 1f);

        runner.Hold(1, direction);
        float start = runner.Feet.X;
        runner.Hold(TestFeel.StepsPerSecond, direction);

        Assert.Equal(direction * FullSpeed, runner.Feet.X - start, 2f * TileBox.SmallestMove);
        Assert.Equal(direction > 0f, runner.FacesRight);
    }

    [Fact]
    public void AStoppedCharacterStillLooksTheSameWay()
    {
        TestRunner runner = new(Field, TestFeel.Normal, 5f, 1f);
        Assert.True(runner.FacesRight);

        Assert.False(runner.Hold(10, direction: -1f).Hold(30).FacesRight);
        Assert.True(runner.Hold(1, direction: 1f).Hold(30).FacesRight);
    }

    /// <summary>Two hills with every kind of slope, and ledges between them.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(7f)]
    [InlineData(40f)]
    public void HillsNeitherSlowTheCharacterNorMakeItHop(float speed)
    {
        TileMap hills = MapDrawing.Read(
            "........................",
            "........................",
            "........................",
            "....rR=Ll......db.......",
            "..rR###==Ll...d##Ll.....",
            "########################");

        foreach (float direction in new[] { 1f, -1f })
        {
            TestRunner runner = new(hills, TestFeel.WithSpeed(speed), direction > 0f ? 1f : 23f, 1f);
            runner.Hold(1, direction);
            float previous = runner.Feet.X;
            float distance = speed / TestFeel.StepsPerSecond;

            while (runner.Feet.X is > 0.5f and < 23.5f && Math.Abs(runner.Feet.X - (direction > 0f ? 24f : 0f)) > 1f)
            {
                runner.Hold(1, direction);

                Assert.True(runner.IsOnGround, $"It hops at {runner.Feet}.");
                Assert.Equal(direction * speed, runner.Speed.X);
                Assert.Equal(direction * distance, runner.Feet.X - previous, 1.01f * TileBox.SmallestMove);
                previous = runner.Feet.X;
            }
        }
    }

    [Theory]
    [InlineData(6f)]
    [InlineData(100f)]
    public void AWallStopsTheCharacterAtAnySpeed(float speed)
    {
        TileMap map = MapDrawing.Read(
            "..............................",
            "#............................#",
            "#............................#",
            "##############################");
        TestRunner runner = new(map, TestFeel.WithSpeed(speed), 15f, 1f);

        runner.Hold(300, direction: 1f);
        Assert.Equal((29f - 0.3125f, 0f, true), (runner.Feet.X, runner.Speed.X, runner.IsOnGround));

        runner.Hold(300, direction: -1f);
        Assert.Equal((1f + 0.3125f, 0f, true), (runner.Feet.X, runner.Speed.X, runner.IsOnGround));
    }
}
