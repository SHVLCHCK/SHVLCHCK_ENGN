// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>Finds places where enemies of a wave can appear: not in a wall, not beside the hero, and with a way to her.</summary>
/// <param name="group">The enemies.</param>
/// <param name="random">The random numbers of the game.</param>
/// <param name="tilesFromHero">How far away from the hero a place has to be at least.</param>
internal sealed class WavePlaces(EnemyGroup group, RandomNumbers random, float tilesFromHero)
{
    /// <summary>How far outside of the view somebody appears, in tiles, so that also a picture that is larger than its box is not seen.</summary>
    private const int TilesOutside = 2;

    /// <summary>How far above the lower side of a tile somebody small stands, as a share of the room above its box.</summary>
    private const float MiddleOfRoom = 0.5f;

    private static readonly Vector2 UsualView = new(20f, 12f);

    private readonly Dictionary<string, Vector2[]> marks = (group.Map?.Marks ?? [])
        .GroupBy(mark => mark.Name)
        .ToDictionary(same => same.Key, same => same.Select(mark => mark.BottomCenter).ToArray());

    /// <summary>Gets or sets what the camera shows, or null for the usual view around the hero.</summary>
    public (Vector2 Middle, Vector2 Tiles)? View { get; set; }

    /// <summary>Brings somebody, or gives null when there is no place now.</summary>
    /// <param name="arrival">Who comes, and from where.</param>
    /// <param name="hero">Whom they are after.</param>
    /// <param name="isAnyPlaceFine">Whether to look everywhere when there is no place where they should come from.</param>
    public Enemy? Bring(WaveArrival arrival, Fighter hero, bool isAnyPlaceFine)
    {
        Enemy? enemy = arrival.From is FromMarks from ? BringToMark(arrival.Enemy, marks[from.Mark], hero) : BringToEdge(arrival.Enemy, hero);
        return enemy ?? (isAnyPlaceFine || arrival.From is FromEdges ? BringAnywhere(arrival.Enemy, hero) : null);
    }

    private Enemy? BringToMark(string name, Vector2[] places, Fighter hero)
    {
        int first = random.NextInteger(0, places.Length - 1);

        for (int index = 0; index < places.Length; index++)
        {
            if (TryBring(name, places[(first + index) % places.Length], hero) is Enemy enemy)
            {
                return enemy;
            }
        }

        return null;
    }

    /// <summary>Goes once around the view, from a place that chance picks.</summary>
    private Enemy? BringToEdge(string name, Fighter hero)
    {
        (Vector2 middle, Vector2 tiles) = View ?? (hero.Center, UsualView);
        int left = (int)MathF.Floor(middle.X - (tiles.X / 2f)) - TilesOutside;
        int bottom = (int)MathF.Floor(middle.Y - (tiles.Y / 2f)) - TilesOutside;
        int right = (int)MathF.Floor(middle.X + (tiles.X / 2f)) + TilesOutside;
        int top = (int)MathF.Floor(middle.Y + (tiles.Y / 2f)) + TilesOutside;
        (int columns, int rows) = (right - left, top - bottom);
        int count = 2 * (columns + rows);
        int first = random.NextInteger(0, count - 1);

        for (int index = 0; index < count; index++)
        {
            int place = (first + index) % count;
            (int column, int row) = place < columns
                ? (left + place, bottom)
                : place < columns + rows
                    ? (right, bottom + place - columns)
                    : place < (2 * columns) + rows
                        ? (right - (place - columns - rows), top)
                        : (left, top - (place - (2 * columns) - rows));

            if (TryBringToTile(name, column, row, hero) is Enemy enemy)
            {
                return enemy;
            }
        }

        return null;
    }

    private Enemy? BringAnywhere(string name, Fighter hero)
    {
        if (group.Map is not TileMap map)
        {
            return null;
        }

        int count = map.Columns * map.Rows;
        int first = random.NextInteger(0, count - 1);

        for (int index = 0; index < count; index++)
        {
            int tile = (first + index) % count;

            if (TryBringToTile(name, tile % map.Columns, tile / map.Columns, hero) is Enemy enemy)
            {
                return enemy;
            }
        }

        return null;
    }

    private Enemy? TryBringToTile(string name, int column, int row, Fighter hero)
    {
        if (group.Map is not TileMap map)
        {
            return TryBring(name, new Vector2(column + 0.5f, row), hero);
        }

        if (!map.Contains(column, row) || map.GetShape(column, row) != TileShape.Empty)
        {
            return null;
        }

        EnemySettings settings = group.File.GetEnemy(name);

        if (!group.Fight.IsSeenFromTheSide)
        {
            float room = MathF.Max(1f - settings.Box.TilesHigh, 0f) * MiddleOfRoom;
            return TryBring(name, new Vector2(column + 0.5f, row + room), hero);
        }

        // Whoever does not fly needs ground, or it would fall into a pit.
        bool hasGround = settings.Goes is EnemyFly || (map.Contains(column, row - 1) && map.GetShape(column, row - 1) == TileShape.Solid);
        return hasGround ? TryBring(name, new Vector2(column + 0.5f, row), hero) : null;
    }

    private Enemy? TryBring(string name, Vector2 feet, Fighter hero)
    {
        return !Lengths.IsWithin(feet - hero.Feet, tilesFromHero) && group.IsWayFree(group.File.GetEnemy(name), feet, hero)
            ? group.TryAdd(name, feet, out _)
            : null;
    }
}
