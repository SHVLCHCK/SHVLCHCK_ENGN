// 270101_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Grids.Tests;

public sealed class GridPointerTests
{
    private const float StepSeconds = 0.1f;

    private static readonly GridPointerSettings Settings = new() { SecondsBeforeRepeat = 0.35f, SecondsBetweenRepeats = 0.15f };

    private readonly GridPointer pointer = new(Settings, columns: 10, rows: 6, new GridPlace(4, 2));

    [Fact]
    public void APressMovesByOneTile()
    {
        Hold(right: 1, up: 0, steps: 1);

        Assert.Equal(new GridPlace(5, 2), pointer.Tile);
        Assert.False(pointer.IsLedByMouse);
    }

    [Fact]
    public void AHeldDirectionWaitsAndThenRepeats()
    {
        Hold(right: 1, up: 0, steps: 4);
        Assert.Equal(new GridPlace(5, 2), pointer.Tile);

        Hold(right: 1, up: 0, steps: 1);
        Assert.Equal(new GridPlace(6, 2), pointer.Tile);

        Hold(right: 1, up: 0, steps: 3);
        Assert.Equal(new GridPlace(8, 2), pointer.Tile);
    }

    [Fact]
    public void ASecondDirectionMovesOnlyInThatDirection()
    {
        Hold(right: 1, up: 0, steps: 1);
        Hold(right: 1, up: 1, steps: 1);

        Assert.Equal(new GridPlace(5, 3), pointer.Tile);
    }

    [Fact]
    public void TheKeysStopAtTheEdgeOfTheMap()
    {
        Hold(right: -1, up: -1, steps: 60);

        Assert.Equal(new GridPlace(0, 0), pointer.Tile);
    }

    [Fact]
    public void TheMouseLeadsOnlyAfterItWasUsed()
    {
        Point(new Vector2(7.9f, 1.1f), isUsed: false);
        Assert.Equal(new GridPlace(4, 2), pointer.Tile);

        Point(new Vector2(7.9f, 1.1f), isUsed: true);
        Assert.Equal(new GridPlace(7, 1), pointer.Tile);

        // The view can move below a mouse that rests.
        Point(new Vector2(8.1f, 1.1f), isUsed: false);
        Assert.Equal(new GridPlace(8, 1), pointer.Tile);
    }

    [Theory]
    [InlineData(-0.1f, 1f)]
    [InlineData(10f, 1f)]
    [InlineData(1f, 6f)]
    [InlineData(1f, -0.1f)]
    public void AMouseBesideTheMapPointsAtNothing(float x, float y)
    {
        Point(new Vector2(x, y), isUsed: true);

        Assert.Null(pointer.Tile);
    }

    [Fact]
    public void TheKeysGoOnFromTheLastTileOfTheMouse()
    {
        Point(new Vector2(7.5f, 1.5f), isUsed: true);
        Point(null, isUsed: true);
        Assert.Null(pointer.Tile);

        Hold(right: 0, up: 1, steps: 1);

        Assert.Equal(new GridPlace(7, 2), pointer.Tile);
        Assert.False(pointer.IsLedByMouse);
    }

    [Fact]
    public void AJumpTakesTheLeadFromTheMouse()
    {
        Point(new Vector2(7.5f, 1.5f), isUsed: true);

        pointer.JumpTo(new GridPlace(2, 3));
        Point(new Vector2(7.5f, 1.5f), isUsed: false);

        Assert.Equal(new GridPlace(2, 3), pointer.Tile);
    }

    [Fact]
    public void ATileOutsideTheMapIsRefused()
    {
        Assert.Throws<ArgumentException>(() => pointer.JumpTo(new GridPlace(10, 0)));
        Assert.Throws<ArgumentException>(() => new GridPointer(Settings, columns: 3, rows: 3, new GridPlace(3, 0)));
        Assert.Throws<ArgumentException>(() => new GridPointer(Settings with { SecondsBetweenRepeats = 0f }, columns: 3, rows: 3, default));
        Assert.Throws<ArgumentOutOfRangeException>(() => pointer.Step(default, float.NaN));
    }

    [Fact]
    public void SettingsInCodeHaveTheSameLimitsAsInAFile()
    {
        SettingsLimits.AssertSameAsInAFile(Settings, settings => settings.ThrowIfWrong());
    }

    private void Hold(int right, int up, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            pointer.Step(new GridPointerInput { StepsRight = right, StepsUp = up }, StepSeconds);
        }
    }

    private void Point(Vector2? place, bool isUsed)
    {
        pointer.Step(new GridPointerInput { MousePlace = place, IsMouseUsed = isUsed }, StepSeconds);
    }

    [Fact]
    public void TheMouseFindsATileAlsoBesideTheMap()
    {
        Camera camera = Camera.CreateForMap(columns: 4f, rows: 4f, tilesAround: 1f);
        ScreenSize screen = new(600, 600);
        InputState input = new([]);

        input.Advance([], new Vector2(300f + 50f, 300f - 50f), screen);
        Assert.Equal(new GridPlace(2, 2), GridPlace.FindBelowMouse(camera, input));

        input.Advance([], new Vector2(10f, 590f), screen);
        Assert.Equal(new GridPlace(-1, -1), GridPlace.FindBelowMouse(camera, input));

        input.Advance([], mousePosition: null, screen);
        Assert.Null(GridPlace.FindBelowMouse(camera, input));
    }
}
