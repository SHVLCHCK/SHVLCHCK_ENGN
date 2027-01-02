// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.Grids;

/// <summary>
/// The tile that the player points at, with the mouse, the keys or a gamepad. Whatever was used last leads. One tile is one unit of
/// the world, and the lower left corner of the map is at 0, 0.
/// </summary>
public sealed class GridPointer
{
    private readonly int columns;
    private readonly int rows;
    private readonly GridPointerSettings settings;

    /// <summary>The last tile of the map that was pointed at. The keys go on from there.</summary>
    private GridPlace lastTile;
    private (int Right, int Up) heldDirection;
    private float secondsUntilRepeat;

    /// <summary>Creates a pointer that is on a tile already.</summary>
    /// <param name="settings">How it moves while a direction is held.</param>
    /// <param name="columns">How many tiles the map is wide.</param>
    /// <param name="rows">How many tiles it is high.</param>
    /// <param name="start">The tile where it begins.</param>
    /// <exception cref="ArgumentException">Thrown when a value makes no sense. The message says what to do.</exception>
    public GridPointer(GridPointerSettings settings, int columns, int rows, GridPlace start)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        settings.ThrowIfWrong();
        this.settings = settings;
        this.columns = columns;
        this.rows = rows;
        ThrowIfOutside(start, nameof(start));
        lastTile = start;
        Tile = start;
    }

    /// <summary>Gets the tile, or null while the mouse leads and is not over the map.</summary>
    public GridPlace? Tile { get; private set; }

    /// <summary>Gets whether the mouse was used last, and not the keys or a gamepad.</summary>
    public bool IsLedByMouse { get; private set; }

    /// <summary>Points at a tile, such as at somebody who was chosen with a key. The mouse does not lead any more.</summary>
    /// <param name="tile">A tile of the map.</param>
    /// <exception cref="ArgumentException">Thrown when the tile is outside the map.</exception>
    public void JumpTo(GridPlace tile)
    {
        ThrowIfOutside(tile, nameof(tile));
        IsLedByMouse = false;
        PointAt(tile);
    }

    /// <summary>Lets the player point. Call it once in every step.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="stepSeconds">How long the step is, such as <c>time.StepSeconds</c>.</param>
    public void Step(in GridPointerInput input, float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        (int Right, int Up) direction = (Math.Sign(input.StepsRight), Math.Sign(input.StepsUp));

        if (direction != (0, 0))
        {
            IsLedByMouse = false;
        }
        else if (input.IsMouseUsed)
        {
            IsLedByMouse = true;
        }

        if (IsLedByMouse)
        {
            FollowMouse(input.MousePlace);
        }

        StepDirection(direction, stepSeconds);
    }

    private void FollowMouse(Vector2? mousePlace)
    {
        Tile = null;

        if (mousePlace is Vector2 place)
        {
            GridPlace tile = new((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));

            if (IsInMap(tile))
            {
                PointAt(tile);
            }
        }
    }

    private void StepDirection((int Right, int Up) direction, float seconds)
    {
        if (direction != heldDirection)
        {
            // Going from one direction to two at once must not jump by an extra tile in the first one.
            (int Right, int Up) added = (
                direction.Right != heldDirection.Right ? direction.Right : 0,
                direction.Up != heldDirection.Up ? direction.Up : 0);
            heldDirection = direction;
            secondsUntilRepeat = settings.SecondsBeforeRepeat;
            MoveBy(added);
            return;
        }

        if (direction == (0, 0))
        {
            return;
        }

        secondsUntilRepeat -= seconds;

        if (secondsUntilRepeat <= 0f)
        {
            secondsUntilRepeat += settings.SecondsBetweenRepeats;
            MoveBy(direction);
        }
    }

    private void MoveBy((int Right, int Up) direction)
    {
        if (direction == (0, 0))
        {
            return;
        }

        PointAt(new GridPlace(
            Math.Clamp(lastTile.Column + direction.Right, 0, columns - 1), Math.Clamp(lastTile.Row + direction.Up, 0, rows - 1)));
    }

    private bool IsInMap(GridPlace tile)
    {
        return tile.Column >= 0 && tile.Column < columns && tile.Row >= 0 && tile.Row < rows;
    }

    private void ThrowIfOutside(GridPlace tile, string name)
    {
        if (!IsInMap(tile))
        {
            throw new ArgumentException($"{tile} is not in the map of {columns} by {rows} tiles.", name);
        }
    }

    private void PointAt(GridPlace tile)
    {
        lastTile = tile;
        Tile = tile;
    }
}
