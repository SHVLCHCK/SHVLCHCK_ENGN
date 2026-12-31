// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies;

/// <summary>Enemies who have a home and are not many, for data files.</summary>
public sealed record EnemyHomesSettings
{
    /// <summary>Gets which kinds they are.</summary>
    [DataValue("Which kinds they are. Each needs an enemy and at least one mark on the map with this name.")]
    public required IReadOnlyList<string> Kinds { get; init; }

    /// <summary>Gets how long a home is empty after somebody was driven off, in seconds.</summary>
    [DataValue("How long a home is empty after somebody was driven off, in seconds.", Minimum = 0, Maximum = 600)]
    public required float SecondsUntilNew { get; init; }

    /// <summary>Gets how far away the hero has to be then, in tiles.</summary>
    [DataValue("How far away the hero has to be then, in tiles.", Minimum = 0, Maximum = 100)]
    public required float TilesFromHero { get; init; }
}

/// <summary>The homes on a map. Somebody new comes to a home some time after its resident was driven off.</summary>
public sealed class EnemyHomes
{
    private readonly EnemyHomesSettings settings;
    private readonly int stepsUntilNew;
    private readonly Home[] homes;

    /// <summary>Finds the homes, which are the marks with the names of the kinds.</summary>
    /// <param name="settings">What the file says.</param>
    /// <param name="map">The map.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    public EnemyHomes(EnemyHomesSettings settings, TileMap map, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(map);

        this.settings = settings;
        stepsUntilNew = (int)(settings.SecondsUntilNew * stepsPerSecond);
        homes = [.. map.Marks.Where(mark => settings.Kinds.Contains(mark.Name)).Select(mark => new Home(mark.Name, mark.BottomCenter))];
    }

    /// <summary>Gets whether each kind has a home on the map.</summary>
    public bool AreComplete => settings.Kinds.All(kind => homes.Any(home => home.Kind == kind));

    /// <summary>Gets how many homes have a resident now.</summary>
    public int ResidentCount { get; private set; }

    /// <summary>Fills all homes, at the beginning of a fight.</summary>
    /// <param name="enemies">All enemies.</param>
    public void FillAll(EnemyGroup enemies)
    {
        ArgumentNullException.ThrowIfNull(enemies);

        ResidentCount = 0;

        foreach (Home home in homes)
        {
            Fill(home, enemies);
        }
    }

    /// <summary>Lets new residents come. Call it in each step, after the fight has begun it.</summary>
    /// <param name="enemies">All enemies.</param>
    /// <param name="hero">Where the hero is.</param>
    public void Step(EnemyGroup enemies, Vector2 hero)
    {
        ArgumentNullException.ThrowIfNull(enemies);

        foreach (Home home in homes)
        {
            if (home.Resident is { IsGone: true })
            {
                home.Resident = null;
                home.StepsUntilNew = stepsUntilNew;
                ResidentCount--;
            }
            else if (home.Resident is null && --home.StepsUntilNew <= 0 && Vector2.Distance(home.Place, hero) >= settings.TilesFromHero)
            {
                Fill(home, enemies);
            }
        }
    }

    private void Fill(Home home, EnemyGroup enemies)
    {
        home.Resident = enemies.Add(home.Kind, home.Place).Fighter;
        ResidentCount++;
    }

    private sealed class Home(string kind, Vector2 place)
    {
        public string Kind { get; } = kind;

        public Vector2 Place { get; } = place;

        /// <summary>Who lives there now, or null when the home is empty.</summary>
        public Fighter? Resident { get; set; }

        public int StepsUntilNew { get; set; }
    }
}
