// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>A crowd that always stays as large as the player wants.</summary>
internal sealed record CrowdSettings
{
    [DataValue("The kind of enemy.")]
    public required string Enemy { get; init; }

    [DataValue("The numbers that the player can choose, from the smallest to the largest.")]
    public required IReadOnlyList<int> Sizes { get; init; }

    [DataValue("The mark of the map where new ones come.")]
    public required string ArrivesAt { get; init; }

    [DataValue("How far from the heroine they appear at least, in tiles.", Minimum = 0, Maximum = 100)]
    public required float TilesFromHeroine { get; init; }

    [DataValue("How many new ones come in a second at most, while there are too few.", Minimum = 1, Maximum = 1000)]
    public required float ArriveInSecond { get; init; }
}

/// <summary>Lets new enemies come while there are too few of a kind, and takes some away while there are too many.</summary>
internal sealed class EnemyCrowd
{
    private readonly CrowdSettings settings;
    private readonly TileMap map;
    private readonly RandomNumbers random;
    private readonly int stepsPerSecond;
    private readonly Vector2[] arrivals;
    private float arriving;

    /// <param name="settings">What the file says.</param>
    /// <param name="map">The map.</param>
    /// <param name="random">Decides where they appear.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public EnemyCrowd(CrowdSettings settings, TileMap map, RandomNumbers random, int stepsPerSecond)
    {
        this.settings = settings;
        this.map = map;
        this.random = random;
        this.stepsPerSecond = stepsPerSecond;
        arrivals = [.. map.Marks.Where(mark => mark.Name == settings.ArrivesAt).Select(mark => mark.BottomCenter)];
    }

    /// <summary>Whether the map has a place where they can come.</summary>
    public bool CanArrive => arrivals.Length > 0;

    /// <summary>How many there are.</summary>
    public int Count(EnemyGroup enemies)
    {
        int count = 0;

        foreach (Enemy enemy in enemies.All)
        {
            count += enemy.Name == settings.Enemy ? 1 : 0;
        }

        return count;
    }

    /// <summary>Puts them everywhere on the map at once, at the beginning of a fight, so that nobody has to wait for them.</summary>
    public void FillAtOnce(EnemyGroup enemies, Vector2 heroine, int wanted)
    {
        const float InsideTile = 0.3f;
        arriving = 0f;
        List<Vector2> places =
        [
            .. from row in Enumerable.Range(0, map.Rows)
               from column in Enumerable.Range(0, map.Columns)
               let place = new Vector2(column + 0.5f, row + InsideTile)
               where map.GetShape(column, row) == TileShape.Empty && Vector2.Distance(place, heroine) >= settings.TilesFromHeroine
               select place,
        ];
        random.Shuffle(places);

        for (int index = 0; index < wanted; index++)
        {
            enemies.Add(settings.Enemy, places[index % places.Count]);
        }
    }

    /// <summary>Keeps the number. Call it in each step, after the fight has begun it.</summary>
    public void Step(Fight fight, EnemyGroup enemies, Vector2 heroine, int wanted)
    {
        int count = Count(enemies);

        if (count > wanted)
        {
            RemoveLast(fight, enemies);
        }

        arriving = count < wanted ? arriving + (settings.ArriveInSecond / stepsPerSecond) : 0f;

        for (; arriving >= 1f; arriving--)
        {
            Vector2 place = random.Pick(arrivals);

            if (Vector2.Distance(place, heroine) >= settings.TilesFromHeroine)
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
