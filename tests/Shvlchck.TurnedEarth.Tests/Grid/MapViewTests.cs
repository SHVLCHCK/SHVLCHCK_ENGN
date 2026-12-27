// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.TurnedEarth.Tests.Grid;

/// <summary>The view is 16 by 9 tiles, on a map of 40 by 30.</summary>
public sealed class MapViewTests
{
    private const float StepSeconds = 0.05f;
    private const float Tolerance = 0.001f;

    private static readonly ScreenSize Screen = new(1600, 900);

    private readonly MapView view = Create(columns: 40, rows: 30, new Vector2(20f, 15f));

    [Fact]
    public void SteeringMovesTheViewAtItsSpeed()
    {
        Step(new MapViewInput { Steering = new Vector2(1f, 0f) }, steps: 10);

        Assert.Equal(25f, view.Center.X, Tolerance);
        Assert.Equal(15f, view.Center.Y, Tolerance);
    }

    [Fact]
    public void TwoDirectionsAtOnceAreNotFaster()
    {
        Step(new MapViewInput { Steering = new Vector2(1f, 1f) }, steps: 10);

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
        Step(new MapViewInput { Mouse = new Vector2(x, y) }, steps: 2);

        Vector2 moved = view.Center - new Vector2(20f, 15f);
        Assert.Equal(right, moved.X, Tolerance);
        Assert.Equal(up, moved.Y, Tolerance);
    }

    [Fact]
    public void TheViewStopsWhereTheSpaceAroundTheMapEnds()
    {
        Step(new MapViewInput { Steering = new Vector2(1f, 0f) }, steps: 200);
        Step(new MapViewInput { Steering = new Vector2(0f, 1f) }, steps: 200);

        // Half a view back from the edge of the map, and then the space of 1 on the right and 2 above.
        Assert.Equal(new Vector2(40f + 1f - 8f, 30f + 2f - 4.5f), view.Center);

        Step(new MapViewInput { Steering = new Vector2(-1f, 0f) }, steps: 200);
        Step(new MapViewInput { Steering = new Vector2(0f, -1f) }, steps: 200);

        Assert.Equal(new Vector2(8f - 3f, 4.5f - 4f), view.Center);
    }

    [Fact]
    public void ASmallMapStaysInTheMiddle()
    {
        MapView small = Create(columns: 6, rows: 2, Vector2.Zero);

        small.Step(new MapViewInput { Steering = new Vector2(1f, 1f), ScreenSize = Screen }, StepSeconds);

        // The space is wider by 2 on the left and below than on the other sides.
        Assert.Equal(new Vector2(2f, 0f), small.Center);
    }

    [Fact]
    public void TheViewGoesToATileThatIsNotVisible()
    {
        Step(new MapViewInput { TileToShow = new GridPlace(35, 15) }, steps: 100);

        // The tile and two more tiles beside it are visible.
        Assert.Equal(35f + 1f + 2f - 8f, view.Center.X, Tolerance);
        Assert.Equal(15f, view.Center.Y, Tolerance);
    }

    [Fact]
    public void ATileThatIsVisibleDoesNotMoveTheView()
    {
        Step(new MapViewInput { TileToShow = new GridPlace(22, 16) }, steps: 100);

        Assert.Equal(new Vector2(20f, 15f), view.Center);
    }

    [Fact]
    public void ATileCanBeShownInTheMiddle()
    {
        Step(new MapViewInput { TileToShow = new GridPlace(22, 16), IsTileInMiddle = true }, steps: 100);

        Assert.Equal(new Vector2(22.5f, 16.5f), view.Center);
    }

    [Fact]
    public void ThePlayerCanSteerAwayFromTheTile()
    {
        GridPlace tile = new(20, 15);
        Step(new MapViewInput { TileToShow = tile }, steps: 1);
        Step(new MapViewInput { TileToShow = tile, Steering = new Vector2(1f, 0f) }, steps: 24);
        Vector2 steered = view.Center;
        Step(new MapViewInput { TileToShow = tile }, steps: 20);

        Assert.Equal(32f, steered.X, Tolerance);
        Assert.Equal(steered, view.Center);

        Step(new MapViewInput { TileToShow = tile.Next(GridDirection.Left) }, steps: 100);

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
        Step(new MapViewInput { Steering = new Vector2(1f, 0f) }, steps: 1);

        Assert.Equal(20.25f, view.GetCamera(0.5f, Screen).Target.X, Tolerance);
    }

    [Fact]
    public void AViewWithTimeToSpeedUpBeginsSlowly()
    {
        MapView slow = Create(columns: 40, rows: 30, new Vector2(20f, 15f), secondsToFullSpeed: 0.1f);

        slow.Step(new MapViewInput { Steering = new Vector2(1f, 0f), ScreenSize = Screen }, StepSeconds);

        Assert.Equal(20.25f, slow.Center.X, Tolerance);
    }

    private static MapView Create(int columns, int rows, Vector2 center, float secondsToFullSpeed = 0f)
    {
        MapViewSettings settings = new()
        {
            ViewHeight = 9f,
            MinimumViewWidth = 0.1f,
            TilesPerSecond = 10f,
            SecondsToFullSpeed = secondsToFullSpeed,
            TilesPerSecondToTile = 30f,
            MouseEdge = 0.02f,
            SpaceAroundTile = 2f,
            SpaceAroundMap = new MapViewSpace { Left = 3f, Right = 1f, Top = 2f, Bottom = 4f },
        };
        return new MapView(settings, columns, rows, center);
    }

    private void Step(MapViewInput input, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            view.Step(input with { ScreenSize = Screen }, StepSeconds);
        }
    }
}
