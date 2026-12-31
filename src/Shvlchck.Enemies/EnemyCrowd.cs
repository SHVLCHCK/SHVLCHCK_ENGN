// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies;

/// <summary>A crowd that always stays as large as the player wants, for data files.</summary>
public sealed record EnemyCrowdSettings
{
    /// <summary>Gets the kind of enemy.</summary>
    [DataValue("The kind of enemy.")]
    public required string Enemy { get; init; }

    /// <summary>Gets the numbers that the player can choose, from the smallest to the largest.</summary>
    [DataValue("The numbers that the player can choose, from the smallest to the largest.")]
    public required IReadOnlyList<int> Sizes { get; init; }

    /// <summary>Gets the mark of the map where new ones come.</summary>
    [DataValue("The mark of the map where new ones come.")]
    public required string ArrivesAt { get; init; }

    /// <summary>Gets how far from the hero they appear at least, in tiles.</summary>
    [DataValue("How far from the hero they appear at least, in tiles.", Minimum = 0, Maximum = 100)]
    public required float TilesFromHero { get; init; }

    /// <summary>Gets how many new ones come in a second at most, while there are too few.</summary>
    [DataValue("How many new ones come in a second at most, while there are too few.", Minimum = 1, Maximum = 1000)]
    public required float ArriveInSecond { get; init; }
}

/// <summary>Lets new enemies come while there are too few of a kind, and takes some away while there are too many.</summary>
public sealed class EnemyCrowd
{
    private readonly EnemyCrowdSettings settings;
    private readonly TileMap map;
    private readonly RandomNumbers random;
    private readonly int stepsPerSecond;
    private readonly Vector2[] arrivals;
    private float arriving;

    /// <summary>Finds the places where new ones come.</summary>
    /// <param name="settings">What the file says.</param>
    /// <param name="map">The map.</param>
    /// <param name="random">Decides where they appear.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public EnemyCrowd(EnemyCrowdSettings settings, TileMap map, RandomNumbers random, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(random);

        this.settings = settings;
        this.map = map;
        this.random = random;
        this.stepsPerSecond = stepsPerSecond;
        arrivals = [.. map.Marks.Where(mark => mark.Name == settings.ArrivesAt).Select(mark => mark.BottomCenter)];
    }

    /// <summary>Gets whether the map has a place where they can come.</summary>
    public bool CanArrive => arrivals.Length > 0;

    /// <summary>Counts how many of the crowd there are.</summary>
    /// <param name="enemies">All enemies.</param>
    public int Count(EnemyGroup enemies)
    {
        ArgumentNullException.ThrowIfNull(enemies);

        int count = 0;

        foreach (Enemy enemy in enemies.All)
        {
            count += enemy.Name == settings.Enemy ? 1 : 0;
        }

        return count;
    }

    /// <summary>Puts them everywhere on the map at once, at the beginning of a fight, so that nobody has to wait for them.</summary>
    /// <remarks>Nobody comes when no tile is free that is far enough from the hero.</remarks>
    /// <param name="enemies">All enemies.</param>
    /// <param name="hero">Where the hero is.</param>
    /// <param name="wanted">How many there shall be.</param>
    public void FillAtOnce(EnemyGroup enemies, Vector2 hero, int wanted)
    {
        ArgumentNullException.ThrowIfNull(enemies);

        const float InsideTile = 0.3f;
        arriving = 0f;
        List<Vector2> places =
        [
            .. from row in Enumerable.Range(0, map.Rows)
               from column in Enumerable.Range(0, map.Columns)
               let place = new Vector2(column + 0.5f, row + InsideTile)
               where map.GetShape(column, row) == TileShape.Empty && Vector2.Distance(place, hero) >= settings.TilesFromHero
               select place,
        ];
        random.Shuffle(places);

        if (places.Count == 0)
        {
            return;
        }

        for (int index = 0; index < wanted; index++)
        {
            enemies.Add(settings.Enemy, places[index % places.Count]);
        }
    }

    /// <summary>Keeps the number. Call it in each step, after the fight has begun it.</summary>
    /// <param name="fight">The fight.</param>
    /// <param name="enemies">All enemies.</param>
    /// <param name="hero">Where the hero is.</param>
    /// <param name="wanted">How many there shall be.</param>
    public void Step(Fight fight, EnemyGroup enemies, Vector2 hero, int wanted)
    {
        ArgumentNullException.ThrowIfNull(fight);

        int count = Count(enemies);

        if (count > wanted)
        {
            RemoveLast(fight, enemies);
        }

        arriving = count < wanted && CanArrive ? arriving + (settings.ArriveInSecond / stepsPerSecond) : 0f;

        for (; arriving >= 1f; arriving--)
        {
            Vector2 place = random.Pick(arrivals);

            if (Vector2.Distance(place, hero) >= settings.TilesFromHero)
            {
                enemies.Add(settings.Enemy, place);
            }
        }
    }

    private void RemoveLast(Fight fight, EnemyGroup enemies)
    {
        for (int index = enemies.All.Length - 1; index >= 0; index--)
        {
            if (enemies.All[index].Name == settings.Enemy)
            {
                fight.Remove(enemies.All[index].Fighter);
                return;
            }
        }
    }
}
