// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.TurnedEarth.Grid;

/// <summary>What the player does to point at a tile in one step.</summary>
internal readonly record struct GridPointerInput
{
    /// <summary>-1 for left, 1 for right, and 0 for neither.</summary>
    public int StepsRight { get; init; }

    /// <summary>-1 for down, 1 for up, and 0 for neither.</summary>
    public int StepsUp { get; init; }

    /// <summary>Where the mouse is in the world, or null when it is not over the map, such as over a button.</summary>
    public Vector2? MousePlace { get; init; }

    /// <summary>True when the mouse moved or a button of it was pressed. Then the mouse leads until a direction is pressed.</summary>
    public bool IsMouseUsed { get; init; }
}

/// <summary>
/// The tile that the player points at, with the mouse, the keys or a gamepad. Whatever was used last leads. One tile is one unit of
/// the world, and the lower left corner of the map is at 0, 0.
/// </summary>
internal sealed class GridPointer
{
    private readonly int columns;
    private readonly int rows;
    private readonly GridPointerSettings settings;

    /// <summary>The last tile of the map that was pointed at. The keys go on from there.</summary>
    private GridPlace lastTile;
    private (int Right, int Up) heldDirection;
    private float secondsUntilRepeat;

    /// <param name="settings">How it moves while a direction is held.</param>
    /// <param name="columns">How many tiles the map is wide.</param>
    /// <param name="rows">How many tiles it is high.</param>
    /// <param name="start">The tile where it begins.</param>
    public GridPointer(GridPointerSettings settings, int columns, int rows, GridPlace start)
    {
        this.settings = settings;
        this.columns = columns;
        this.rows = rows;
        lastTile = start;
        Tile = start;
    }

    /// <summary>The tile, or null while the mouse leads and is not over the map.</summary>
    public GridPlace? Tile { get; private set; }

    /// <summary>True when the mouse was used last, and not the keys or a gamepad.</summary>
    public bool IsLedByMouse { get; private set; }

    /// <summary>Points at a tile, such as at somebody who was chosen with a key. The mouse does not lead any more.</summary>
    public void JumpTo(GridPlace tile)
    {
        IsLedByMouse = false;
        PointAt(tile);
    }

    /// <summary>Lets the player point. Call it once in every step.</summary>
    public void Step(in GridPointerInput input, float seconds)
    {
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

        StepDirection(direction, seconds);
    }

    private void FollowMouse(Vector2? mousePlace)
    {
        Tile = null;

        if (mousePlace is Vector2 place)
        {
            GridPlace tile = new((int)MathF.Floor(place.X), (int)MathF.Floor(place.Y));

            if (tile.Column >= 0 && tile.Column < columns && tile.Row >= 0 && tile.Row < rows)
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

    private void PointAt(GridPlace tile)
    {
        lastTile = tile;
        Tile = tile;
    }
}
