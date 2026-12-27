// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Grids.Tests;

/// <summary>The view is 16 by 9 tiles, on a map of 40 by 30.</summary>
public sealed class MapCameraTests
{
    private const float StepSeconds = 0.05f;
    private const float Tolerance = 0.001f;

    private static readonly ScreenSize Screen = new(1600, 900);

    private static readonly MapCameraSettings Settings = new()
    {
        ViewHeight = 9f,
        MinimumViewWidth = 3f,
        TilesPerSecond = 10f,
        SecondsToFullSpeed = 0f,
        TilesPerSecondToTile = 30f,
        MouseEdge = 0.02f,
        SpaceAroundTile = 2f,
        SpaceAroundMap = new MapCameraSpace { Left = 3f, Right = 1f, Top = 2f, Bottom = 4f },
    };

    private readonly MapCamera view = Create(columns: 40, rows: 30, new Vector2(20f, 15f));

    [Fact]
    public void SteeringMovesTheViewAtItsSpeed()
    {
        Step(new MapCameraInput { Steering = new Vector2(1f, 0f), ScreenSize = Screen }, steps: 10);

        Assert.Equal(25f, view.Center.X, Tolerance);
        Assert.Equal(15f, view.Center.Y, Tolerance);
    }

    [Fact]
    public void TwoDirectionsAtOnceAreNotFaster()
    {
        Step(new MapCameraInput { Steering = new Vector2(1f, 1f), ScreenSize = Screen }, steps: 10);

        Assert.Equal(5f, Vector2.Distance(view.Center, new Vector2(20f, 15f)), Tolerance);
    }

    [Theory]
    [InlineData(1599f, 450f, 1f, 0f)]
    [InlineData(0f, 450f, -1f, 0f)]
    [InlineData(800f, 0f, 0f, 1f)]
    [InlineData(800f, 899f, 0f, -1f)]
    [InlineData(800f, 450f, 0f, 0f)]
    public void TheMouseAtTheEdgeOfTheWindowMovesTheView(float x, float y, float right, float up)
    {
        Step(new MapCameraInput { Mouse = new Vector2(x, y), ScreenSize = Screen }, steps: 2);

        Vector2 moved = view.Center - new Vector2(20f, 15f);
        Assert.Equal(right, moved.X, Tolerance);
        Assert.Equal(up, moved.Y, Tolerance);
    }

    [Fact]
    public void TheViewStopsWhereTheSpaceAroundTheMapEnds()
    {
        Step(new MapCameraInput { Steering = new Vector2(1f, 0f), ScreenSize = Screen }, steps: 200);
        Step(new MapCameraInput { Steering = new Vector2(0f, 1f), ScreenSize = Screen }, steps: 200);

        // Half a view back from the edge of the map, and then the space of 1 on the right and 2 above.
        Assert.Equal(new Vector2(40f + 1f - 8f, 30f + 2f - 4.5f), view.Center);

        Step(new MapCameraInput { Steering = new Vector2(-1f, 0f), ScreenSize = Screen }, steps: 200);
        Step(new MapCameraInput { Steering = new Vector2(0f, -1f), ScreenSize = Screen }, steps: 200);

        Assert.Equal(new Vector2(8f - 3f, 4.5f - 4f), view.Center);
    }

    [Fact]
    public void ASmallMapStaysInTheMiddle()
    {
        MapCamera small = Create(columns: 6, rows: 2, Vector2.Zero);

        small.Step(new MapCameraInput { Steering = new Vector2(1f, 1f), ScreenSize = Screen }, StepSeconds);

        // The space is wider by 2 on the left and below than on the other sides.
        Assert.Equal(new Vector2(2f, 0f), small.Center);
    }

    [Fact]
    public void TheViewGoesToATileThatIsNotVisible()
    {
        Step(new MapCameraInput { TileToShow = new GridPlace(35, 15), ScreenSize = Screen }, steps: 100);

        // The tile and two more tiles beside it are visible.
        Assert.Equal(35f + 1f + 2f - 8f, view.Center.X, Tolerance);
        Assert.Equal(15f, view.Center.Y, Tolerance);
    }

    [Fact]
    public void ATileThatIsVisibleDoesNotMoveTheView()
    {
        Step(new MapCameraInput { TileToShow = new GridPlace(22, 16), ScreenSize = Screen }, steps: 100);

        Assert.Equal(new Vector2(20f, 15f), view.Center);
    }

    [Fact]
    public void ATileCanBeShownInTheMiddle()
    {
        Step(new MapCameraInput { TileToShow = new GridPlace(22, 16), IsTileInMiddle = true, ScreenSize = Screen }, steps: 100);

        Assert.Equal(new Vector2(22.5f, 16.5f), view.Center);
    }

    [Fact]
    public void ThePlayerCanSteerAwayFromTheTile()
    {
        GridPlace tile = new(20, 15);
        Step(new MapCameraInput { TileToShow = tile, ScreenSize = Screen }, steps: 1);
        Step(new MapCameraInput { TileToShow = tile, Steering = new Vector2(1f, 0f), ScreenSize = Screen }, steps: 24);
        Vector2 steered = view.Center;
        Step(new MapCameraInput { TileToShow = tile, ScreenSize = Screen }, steps: 20);

        Assert.Equal(32f, steered.X, Tolerance);
        Assert.Equal(steered, view.Center);

        Step(new MapCameraInput { TileToShow = tile.Next(GridDirection.Left), ScreenSize = Screen }, steps: 100);

        Assert.True(view.Center.X < 28f);
    }

    [Fact]
    public void ItFindsWhatIsBelowTheMouse()
    {
        Assert.Equal(20f, view.FindPlace(new Vector2(800f, 450f), Screen).X, Tolerance);

        Vector2 upperRight = view.FindPlace(new Vector2(1600f, 0f), Screen);

        Assert.Equal(28f, upperRight.X, Tolerance);
        Assert.Equal(19.5f, upperRight.Y, Tolerance);
    }

    [Fact]
    public void ThePictureIsBetweenTheLastTwoSteps()
    {
        Step(new MapCameraInput { Steering = new Vector2(1f, 0f), ScreenSize = Screen }, steps: 1);

        Assert.Equal(20.25f, view.GetCamera(0.5f, Screen).Target.X, Tolerance);
    }

    [Fact]
    public void AViewWithTimeToSpeedUpBeginsSlowly()
    {
        MapCamera slow = Create(columns: 40, rows: 30, new Vector2(20f, 15f), secondsToFullSpeed: 0.1f);

        slow.Step(new MapCameraInput { Steering = new Vector2(1f, 0f), ScreenSize = Screen }, StepSeconds);

        Assert.Equal(20.25f, slow.Center.X, Tolerance);
    }

    [Fact]
    public void NumbersThatMakeNoSenseAreRefused()
    {
        SettingsLimits.AssertSameAsInAFile(Settings, settings => settings.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(Settings.SpaceAroundMap, space => space.ThrowIfWrong());
        Assert.Throws<ArgumentException>(() => new MapCamera(Settings with { ViewHeight = 0f }, columns: 10, rows: 10, Vector2.Zero));
        Assert.Throws<ArgumentException>(() => new MapCamera(Settings, columns: 10, rows: 10, new Vector2(float.NaN, 0f)));
        Assert.Throws<ArgumentException>(
            () => view.Step(new MapCameraInput { Steering = new Vector2(float.NaN, 0f), ScreenSize = Screen }, StepSeconds));
    }

    private static MapCamera Create(int columns, int rows, Vector2 center, float secondsToFullSpeed = 0f)
    {
        return new MapCamera(Settings with { SecondsToFullSpeed = secondsToFullSpeed }, columns, rows, center);
    }

    private void Step(MapCameraInput input, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            view.Step(input, StepSeconds);
        }
    }
}
