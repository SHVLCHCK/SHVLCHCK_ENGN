// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.Games.ActionRoguelite.Village;

/// <summary>What is saved of the village: which lost things are home, and how large each building is.</summary>
internal sealed class VillageState
{
    private readonly Dictionary<string, int> levels = [];
    private readonly HashSet<string> home = [];

    /// <summary>The lost things that are home, by the names of village.json.</summary>
    public IReadOnlyCollection<string> Home => home;

    /// <summary>How large each building is. One that is not here is not built.</summary>
    public IReadOnlyDictionary<string, int> Levels => levels;

    public int GetLevel(string name)
    {
        return levels.GetValueOrDefault(name);
    }

    public bool IsHome(string name)
    {
        return home.Contains(name);
    }

    public void BringHome(string name)
    {
        home.Add(name);
    }

    /// <summary>A building that stands has its lost thing at home.</summary>
    public void SetLevel(string name, int level)
    {
        if (level <= 0)
        {
            levels.Remove(name);
            return;
        }

        levels[name] = level;
        home.Add(name);
    }

    /// <summary>
    /// Says whether a fact is so, for what villagers say: <c>oven-home</c> when the oven is home, <c>oven-built</c> when the bakery stands, and
    /// <c>oven-large</c> when it is as large as the second time.
    /// </summary>
    /// <summary>Whether what ends the story stands.</summary>
    public bool IsTheEnd(VillageRules rules)
    {
        foreach (VillageBuilding building in rules.Buildings)
        {
            for (int level = 0; level < GetLevel(building.Name); level++)
            {
                if (building.Levels[level].IsTheEnd == true)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public bool HasFact(string fact)
    {
        int split = fact.LastIndexOf('-');

        if (split < 0)
        {
            return false;
        }

        string name = fact[..split];
        return fact[(split + 1)..] switch
        {
            "home" => IsHome(name),
            "built" => GetLevel(name) >= 1,
            "large" => GetLevel(name) >= 2,
            _ => false,
        };
    }
}
