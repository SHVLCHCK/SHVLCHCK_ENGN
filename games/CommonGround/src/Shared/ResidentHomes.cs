// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>Enemies who have a home and are not many.</summary>
internal sealed record Residents
{
    [DataValue("Which kinds they are. Each needs an enemy and at least one mark on the map with this name.")]
    public required IReadOnlyList<string> Kinds { get; init; }

    [DataValue("How long a home is empty after somebody was driven off, in seconds.", Minimum = 0, Maximum = 600)]
    public required float SecondsUntilNew { get; init; }

    [DataValue("How far away the heroine has to be then, in tiles.", Minimum = 0, Maximum = 100)]
    public required float TilesFromHeroine { get; init; }
}

/// <summary>The homes on a map. Somebody new comes to a home some time after its resident was driven off.</summary>
internal sealed class ResidentHomes
{
    private readonly Residents file;
    private readonly int stepsUntilNew;
    private readonly Home[] homes;

    public ResidentHomes(Residents file, TileMap map, int stepsPerSecond)
    {
        this.file = file;
        stepsUntilNew = (int)(file.SecondsUntilNew * stepsPerSecond);
        homes = [.. map.Marks.Where(mark => file.Kinds.Contains(mark.Name)).Select(mark => new Home(mark.Name, mark.BottomCenter))];
    }

    /// <summary>Whether each kind has a home on the map.</summary>
    public bool AreComplete => file.Kinds.All(kind => homes.Any(home => home.Kind == kind));

    /// <summary>How many homes have a resident now.</summary>
    public int ResidentCount { get; private set; }

    /// <summary>Fills all homes, at the beginning of a fight.</summary>
    public void FillAll(EnemyGroup enemies)
    {
        ResidentCount = 0;

        foreach (Home home in homes)
        {
            Fill(home, enemies);
        }
    }

    /// <summary>Lets new residents come. Call it in each step, after the fight has begun it.</summary>
    public void Step(EnemyGroup enemies, Vector2 heroine)
    {
        foreach (Home home in homes)
        {
            if (home.Resident is { IsGone: true })
            {
                home.Resident = null;
                home.StepsUntilNew = stepsUntilNew;
                ResidentCount--;
            }
            else if (home.Resident is null && --home.StepsUntilNew <= 0 && Vector2.Distance(home.Place, heroine) >= file.TilesFromHeroine)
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
