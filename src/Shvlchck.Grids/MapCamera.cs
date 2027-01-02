// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Grids;

/// <summary>
/// A view that the player moves over a map that is larger than the window, with keys, a stick, or the mouse at the edge of the window.
/// One tile is one unit of the world, and the lower left corner of the map is at 0, 0.
/// </summary>
/// <remarks>
/// Call <see cref="Step"/> in each step, and <see cref="GetCamera"/> when drawing. To follow a character instead, use
/// <see cref="LevelCamera"/>.
/// </remarks>
public sealed class MapCamera
{
    private readonly Vector2 mapSize;
    private readonly Camera camera;
    private readonly MapCameraSettings settings;
    private Vector2 center;
    private Vector2 previousCenter;
    private Vector2 speed;
    private GridPlace? lastTileToShow;
    private bool isGoingToTile;

    /// <summary>Creates a view.</summary>
    /// <param name="settings">How it moves.</param>
    /// <param name="columns">How many tiles the map is wide.</param>
    /// <param name="rows">How many tiles it is high.</param>
    /// <param name="center">What is in the middle of the picture at first, in the world.</param>
    /// <exception cref="ArgumentException">Thrown when a value makes no sense. The message says what to do.</exception>
    public MapCamera(MapCameraSettings settings, int columns, int rows, Vector2 center)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        settings.ThrowIfWrong();
        NumberCheck.ThrowIfNotFinite(center, nameof(center));
        this.settings = settings;
        mapSize = new Vector2(columns, rows);
        this.center = center;
        previousCenter = center;
        camera = new Camera { ViewHeight = settings.ViewHeight, MinimumViewWidth = settings.MinimumViewWidth };
    }

    /// <summary>Gets what is in the middle of the picture after the last step, in the world.</summary>
    public Vector2 Center => center;

    /// <summary>Moves the view. Call it once in every step.</summary>
    /// <param name="input">What moves it.</param>
    /// <param name="stepSeconds">How long the step is, such as <c>time.StepSeconds</c>.</param>
    public void Step(in MapCameraInput input, float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        NumberCheck.ThrowIfNotFinite(input.Steering, nameof(input.Steering));
        previousCenter = center;
        Vector2 steering = Vector2.Clamp(input.Steering + FindPushOfMouse(input), -Vector2.One, Vector2.One);

        // Two directions at once must not be faster than one.
        Vector2 wantedSpeed = (steering.Length() > 1f ? Vector2.Normalize(steering) : steering) * settings.TilesPerSecond;
        speed = settings.SecondsToFullSpeed > 0f
            ? MoveTowards(speed, wantedSpeed, settings.TilesPerSecond / settings.SecondsToFullSpeed * stepSeconds)
            : wantedSpeed;
        center += speed * stepSeconds;

        isGoingToTile = steering == Vector2.Zero && (isGoingToTile || input.TileToShow != lastTileToShow);
        lastTileToShow = input.TileToShow;

        if (isGoingToTile && input.TileToShow is GridPlace tile)
        {
            Vector2 goal = input.IsTileInMiddle ? GetMiddle(tile) : FindCenterThatShows(tile, input.ScreenSize);
            center = MoveTowards(center, goal, settings.TilesPerSecondToTile * stepSeconds);
        }

        center = KeepOnMap(center, camera.GetViewSize(input.ScreenSize));
    }

    /// <summary>Finds what is below a place on the screen after the last step, such as below the mouse.</summary>
    /// <param name="screenPlace">The place in pixels from the top left, such as <c>input.MousePosition</c>.</param>
    /// <param name="screen">The size of the picture, such as <c>input.ScreenSize</c>.</param>
    /// <returns>The place in the world.</returns>
    public Vector2 FindPlace(Vector2 screenPlace, ScreenSize screen)
    {
        camera.Target = new Vector3(KeepOnMap(center, camera.GetViewSize(screen)), 0f);
        Vector3 place = camera.ScreenToWorld(screenPlace, screen) ?? camera.Target;
        return new Vector2(place.X, place.Y);
    }

    /// <summary>Gets the camera for drawing.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps, from <see cref="Frame.Blend"/>.</param>
    /// <param name="screen">The size of the picture, from <see cref="Frame.ScreenSize"/>.</param>
    /// <returns>The camera. It is the same one each time, so do not keep it for later.</returns>
    public Camera GetCamera(float blend, ScreenSize screen)
    {
        // The window can have another size than in the last step.
        camera.Target = new Vector3(KeepOnMap(Vector2.Lerp(previousCenter, center, blend), camera.GetViewSize(screen)), 0f);
        return camera;
    }

    private static Vector2 GetMiddle(GridPlace tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }

    private static Vector2 MoveTowards(Vector2 from, Vector2 goal, float most)
    {
        Vector2 way = goal - from;
        float distance = way.Length();
        return distance <= most ? goal : from + (way / distance * most);
    }

    private static float KeepBetween(float value, float lowest, float highest)
    {
        // A view that is larger than the map shows the map in its middle.
        return lowest > highest ? (lowest + highest) / 2f : Math.Clamp(value, lowest, highest);
    }

    private Vector2 FindPushOfMouse(in MapCameraInput input)
    {
        if (input.Mouse is not Vector2 mouse || settings.MouseEdge == 0f)
        {
            return Vector2.Zero;
        }

        float edge = settings.MouseEdge * input.ScreenSize.Height;
        float right = mouse.X >= input.ScreenSize.Width - edge ? 1f : mouse.X <= edge ? -1f : 0f;
        float up = mouse.Y <= edge ? 1f : mouse.Y >= input.ScreenSize.Height - edge ? -1f : 0f;
        return new Vector2(right, up);
    }

    private Vector2 FindCenterThatShows(GridPlace tile, ScreenSize screen)
    {
        Vector2 middle = GetMiddle(tile);
        Vector2 room = camera.GetViewSize(screen) / 2f;
        Vector2 farthest = Vector2.Max(room - new Vector2(settings.SpaceAroundTile + 0.5f), Vector2.Zero);
        return Vector2.Clamp(center, middle - farthest, middle + farthest);
    }

    private Vector2 KeepOnMap(Vector2 place, Vector2 viewSize)
    {
        MapCameraSpace space = settings.SpaceAroundMap;
        return new Vector2(
            KeepBetween(place.X, (viewSize.X / 2f) - space.Left, mapSize.X + space.Right - (viewSize.X / 2f)),
            KeepBetween(place.Y, (viewSize.Y / 2f) - space.Bottom, mapSize.Y + space.Top - (viewSize.Y / 2f)));
    }
}
