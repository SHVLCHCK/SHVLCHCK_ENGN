// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.MapViews.Tests;

/// <summary>Somebody with two movements. Only standing has the sides between the four main ones.</summary>
public sealed class MapFigureTests
{
    private const int StepsPerSecond = 60;
    private static readonly Vector2 Down = new(0f, -1f);
    private static readonly Vector2 Up = new(0f, 1f);

    [Theory]
    [InlineData(0f, -1f, 0f)]
    [InlineData(1f, 0f, 4f)]
    [InlineData(0f, 1f, 8f)]
    [InlineData(-1f, 0f, 12f)]
    [InlineData(1f, -1f, 2f)]
    public void AWayHasItsSide(float x, float y, float side)
    {
        Assert.Equal(side, MapFigureAnimations.FindSide(new Vector2(x, y)), tolerance: 0.001f);
    }

    [Fact]
    public void ASideWithoutPicturesLooksLikeTheNearestMainSide()
    {
        MapFigureAnimations animations = Load("stand", "hit");

        Assert.Equal("stand-down-1", animations.Find("stand", 1).Name);
        Assert.Equal("hit-down", animations.Find("hit", 1).Name);
        Assert.Equal("hit-right", animations.Find("hit", 3).Name);
        Assert.Equal("hit-down", animations.Find("hit", 15).Name);
    }

    [Fact]
    public void AMovementThatIsMissingIsNamed()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load("stand", "jump"));
        Assert.Contains("There is no animation 'jump-down'", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TurningAroundTakesAFewSteps()
    {
        MapFigureMotion motion = new(Load("stand", "hit"), "stand", StepsPerSecond);
        motion.Restart("stand", Down);
        int facingDown = motion.GetCell(blend: 1f);
        motion.Step("stand", Up, way: 0f);
        int afterOneStep = motion.GetCell(blend: 1f);

        for (int step = 0; step < 10; step++)
        {
            motion.Step("stand", Up, way: 0f);
        }

        Assert.NotEqual(facingDown, motion.GetCell(blend: 1f));
        Assert.NotEqual(afterOneStep, motion.GetCell(blend: 1f));
    }

    [Fact]
    public void AMovementThatPlaysOnceFollowsItsProgress()
    {
        MapFigureMotion motion = new(Load("stand", "hit"), "stand", StepsPerSecond);
        motion.Restart("stand", Down);
        motion.Step("hit", Down, way: 0f, progress: 0f);
        int first = motion.GetCell(blend: 1f);
        motion.Step("hit", Down, way: 0f, progress: 1f);

        Assert.Equal("hit", motion.Movement);
        Assert.Equal(first + 3, motion.GetCell(blend: 1f));
    }

    private static MapFigureAnimations Load(params string[] movements)
    {
        using TemporaryFolder folder = new();
        SmallFigure.Write(folder.FullPath, "hit");
        return MapFigureAnimations.Load(GameData.OpenFolder(folder.FullPath), ["figure.json"], movements);
    }
}
