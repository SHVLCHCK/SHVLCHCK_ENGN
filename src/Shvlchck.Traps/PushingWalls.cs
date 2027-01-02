// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.Traps;

/// <summary>How walls move that push everybody along. Use it as the type of a property in a data file.</summary>
public sealed record PushingWallSettings
{
    /// <summary>Gets how long a wall trembles before it comes, in seconds.</summary>
    [DataValue("How long a wall trembles before it comes, in seconds.", Minimum = 0.4, Maximum = 10)]
    public required float WarnSeconds { get; init; }

    /// <summary>Gets how far it comes into the room, in tiles.</summary>
    [DataValue("How far it comes into the room, in tiles.", Minimum = 1, Maximum = 20)]
    public required int Tiles { get; init; }

    /// <summary>Gets how fast it comes.</summary>
    [DataValue("How fast it comes, in tiles per second. Whoever walks has to be faster.", Minimum = 0.1, Maximum = 10)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets how long it stays there, in seconds.</summary>
    [DataValue("How long it stays there, in seconds.", Minimum = 0, Maximum = 60)]
    public required float StaysSeconds { get; init; }

    /// <summary>Gets how fast it goes back.</summary>
    [DataValue("How fast it goes back, in tiles per second.", Minimum = 0.1, Maximum = 10)]
    public required float TilesPerSecondBack { get; init; }
}

/// <summary>What a pushing wall does.</summary>
public enum PushingWallPhase
{
    /// <summary>It is a part of the wall behind it.</summary>
    Rests,

    /// <summary>It trembles, and does not move yet.</summary>
    Warns,
    /// <summary>It comes into the room and pushes everybody along.</summary>
    Comes,
    /// <summary>It stays where it is.</summary>
    Stays,
    /// <summary>It goes back into the wall behind it.</summary>
    GoesBack,
}

/// <summary>One wall of <see cref="PushingWalls"/>, which comes out of a side of the room.</summary>
public sealed class PushingWall
{
    internal PushingWall(bool isLeft)
    {
        IsLeft = isLeft;
    }

    /// <summary>Gets whether it comes from the left.</summary>
    public bool IsLeft { get; }

    /// <summary>Gets what it does now.</summary>
    public PushingWallPhase Phase { get; internal set; }

    /// <summary>Gets how far it is in the room, in tiles.</summary>
    public float Front { get; internal set; }

    /// <summary>Gets how far it was in the room before the last step, for smooth drawing.</summary>
    public float PreviousFront { get; internal set; }

    /// <summary>Gets how long it has done what it does now, in seconds.</summary>
    public float Seconds { get; internal set; }

    /// <summary>How many columns of the map it closes now.</summary>
    internal int ClosedColumns { get; set; }

    internal void Begin(PushingWallPhase phase)
    {
        Phase = phase;
        Seconds = 0f;
    }
}

/// <summary>
/// Two walls that come out of the left and the right side of a room and go back again. They reach from the front to the back of the room. A wall
/// moves smoothly, but the map has only whole tiles, so a column is closed only when the wall covers all of it. Until then the wall pushes everybody
/// out of it, so nobody is ever inside a wall.
/// </summary>
/// <example>
/// <code>
/// // In each step, after everybody walked:
/// walls.Step();
/// float push = walls.FindPush(hero.Middle.X, halfWidth: 0.3f);
/// bool hasRoom = MoveToTheSide(hero, push);
/// walls.Settle(hasRoom);
/// </code>
/// </example>
public sealed class PushingWalls
{
    /// <summary>In tiles: so far in front of a wall somebody stands after a push, because the map rounds all places a little.</summary>
    private const float Gap = 0.02f;

    private readonly PushingWallSettings settings;
    private readonly TileMap map;
    private readonly float secondsPerStep;

    /// <summary>Prepares the walls. Both are still at rest.</summary>
    /// <param name="settings">How they move.</param>
    /// <param name="map">The room. Its first and last column are walls, and <see cref="FindMistake"/> says whether the rest is right.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    public PushingWalls(PushingWallSettings settings, TileMap map, int stepsPerSecond)
    {
        this.settings = settings;
        this.map = map;
        secondsPerStep = 1f / stepsPerSecond;
    }

    /// <summary>Gets the wall at the left.</summary>
    public PushingWall Left { get; } = new(isLeft: true);

    /// <summary>Gets the wall at the right.</summary>
    public PushingWall Right { get; } = new(isLeft: false);

    /// <summary>Gets where the left wall ends, counted from the left side of the map in tiles.</summary>
    public float LeftEdge => 1f + Left.Front;

    /// <summary>Gets where the right wall begins.</summary>
    public float RightEdge => map.Columns - 1f - Right.Front;

    /// <summary>Finds what in a room would be in the way of the walls, or somebody's way between a wall and something else.</summary>
    /// <param name="map">The room.</param>
    /// <param name="tiles">How far the walls come.</param>
    /// <returns>The mistake, or null.</returns>
    public static string? FindMistake(TileMap map, int tiles)
    {
        ArgumentNullException.ThrowIfNull(map);

        // Between a wall and anything solid, one column stays free, so that everybody gets through.
        int free = tiles + 1;

        if (map.Columns < 2 * (free + 1))
        {
            return $"It has {map.Columns} columns, but walls that come {tiles} tiles from both sides need at least {2 * (free + 1)}.";
        }

        for (int row = 1; row < map.Rows - 1; row++)
        {
            for (int column = 1; column <= free; column++)
            {
                foreach (int swept in new[] { column, map.Columns - 1 - column })
                {
                    if (map.GetShape(swept, row) != TileShape.Empty)
                    {
                        return $"The tile in column {swept} and row {row}, counted from the lower left corner, has to be empty, because a wall comes there.";
                    }
                }
            }
        }

        TileMark? inTheWay = map.Marks
            .Where(mark => mark.Column <= tiles || mark.Column >= map.Columns - 1 - tiles)
            .Select(mark => (TileMark?)mark)
            .FirstOrDefault();
        return inTheWay is TileMark found
            ? $"The mark '{found.Name}' in column {found.Column} and row {found.Row}, counted from the lower left corner, is where a wall comes."
            : null;
    }

    /// <summary>Lets a wall come, unless it is not back yet.</summary>
    /// <param name="wall">One of the two.</param>
    /// <returns>Whether it comes.</returns>
    public bool Begin(PushingWall wall)
    {
        ArgumentNullException.ThrowIfNull(wall);

        if (wall.Phase != PushingWallPhase.Rests)
        {
            return false;
        }

        wall.Begin(PushingWallPhase.Warns);
        return true;
    }

    /// <summary>Lets both walls go back for good.</summary>
    public void GoBack()
    {
        GoBack(Left);
        GoBack(Right);
    }

    /// <summary>Moves the walls by one step. Then push everybody with <see cref="FindPush"/>, and call <see cref="Settle"/>.</summary>
    public void Step()
    {
        Step(Left);
        Step(Right);
    }

    /// <summary>Says how far a wall pushes somebody to the side, or 0 when no wall reaches them.</summary>
    /// <param name="place">The middle of the body, from left to right.</param>
    /// <param name="halfWidth">Half as wide as the body.</param>
    /// <returns>The way to the right, in tiles. It is negative for a way to the left.</returns>
    public float FindPush(float place, float halfWidth)
    {
        float inLeft = LeftEdge - (place - halfWidth);
        float inRight = place + halfWidth - RightEdge;
        return Left.Front > 0f && inLeft > 0f ? inLeft + Gap
            : Right.Front > 0f && inRight > 0f ? -inRight - Gap
            : 0f;
    }

    /// <summary>Closes the columns that the walls cover, and opens those that they left.</summary>
    /// <param name="hasRoom">Whether everybody could be pushed away. If not, the walls wait.</param>
    /// <returns>Whether the map is another one now.</returns>
    public bool Settle(bool hasRoom)
    {
        if (!hasRoom)
        {
            Wait(Left);
            Wait(Right);
        }

        bool hasLeftChanged = CloseColumns(Left);
        return CloseColumns(Right) || hasLeftChanged;
    }

    /// <summary>Says whether nothing is between two places: no tile of the map, and none of the walls.</summary>
    /// <param name="from">The first place, in tiles.</param>
    /// <param name="to">The second place.</param>
    /// <returns>Whether it is free.</returns>
    public bool IsLineFree(Vector2 from, Vector2 to)
    {
        return MathF.Min(from.X, to.X) >= LeftEdge && MathF.Max(from.X, to.X) <= RightEdge && map.IsLineFree(from, to);
    }

    private static void GoBack(PushingWall wall)
    {
        if (wall.Phase is not (PushingWallPhase.Rests or PushingWallPhase.GoesBack))
        {
            wall.Begin(PushingWallPhase.GoesBack);
        }
    }

    private static void Wait(PushingWall wall)
    {
        wall.Front = MathF.Min(wall.Front, wall.PreviousFront);
    }

    private void Step(PushingWall wall)
    {
        wall.PreviousFront = wall.Front;
        wall.Seconds += secondsPerStep;

        switch (wall.Phase)
        {
            case PushingWallPhase.Warns when wall.Seconds >= settings.WarnSeconds:
                wall.Begin(PushingWallPhase.Comes);
                break;

            case PushingWallPhase.Comes:
                wall.Front = MathF.Min(wall.Front + (settings.TilesPerSecond * secondsPerStep), settings.Tiles);

                if (wall.Front >= settings.Tiles)
                {
                    wall.Begin(PushingWallPhase.Stays);
                }

                break;

            case PushingWallPhase.Stays when wall.Seconds >= settings.StaysSeconds:
                wall.Begin(PushingWallPhase.GoesBack);
                break;

            case PushingWallPhase.GoesBack:
                wall.Front = MathF.Max(wall.Front - (settings.TilesPerSecondBack * secondsPerStep), 0f);

                if (wall.Front <= 0f)
                {
                    wall.Begin(PushingWallPhase.Rests);
                }

                break;
        }
    }

    private bool CloseColumns(PushingWall wall)
    {
        int covered = (int)MathF.Floor(wall.Front);

        if (covered == wall.ClosedColumns)
        {
            return false;
        }

        for (int column = Math.Min(covered, wall.ClosedColumns); column < Math.Max(covered, wall.ClosedColumns); column++)
        {
            SetColumn(wall.IsLeft ? 1 + column : map.Columns - 2 - column, column < covered ? TileShape.Solid : TileShape.Empty);
        }

        wall.ClosedColumns = covered;
        return true;
    }

    private void SetColumn(int column, TileShape shape)
    {
        for (int row = 1; row < map.Rows - 1; row++)
        {
            map.SetShape(column, row, shape);
        }
    }
}
