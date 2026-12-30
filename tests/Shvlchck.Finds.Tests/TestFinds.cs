// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.SavedGames;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Finds.Tests;

/// <summary>The finds file that most tests use, and a room for it.</summary>
internal static class TestFinds
{
    public const string Usual = """
        {
          "formatVersion": 1,
          "things": {
            "gate-key": { "name": "Gate key", "about": "It fits the gate." },
            "small-key": { "name": "Small key", "about": "It breaks in the lock.", "canBeSeveral": true },
            "cake": { "name": "Cake", "about": "Sweet.", "canBeSeveral": true }
          },
          "chests": {
            "key-chest": { "holds": { "gate-key": 1 }, "needsFacts": ["asked"] },
            "cake-chest": { "holds": { "cake": 2, "small-key": 1 }, "sets": ["opened-the-pantry"] }
          },
          "doors": {
            "gate": { "needsThing": "gate-key", "lockedSays": "Locked." },
            "small-door": { "needsThing": "small-key", "usesItUp": true }
          },
          "gifts": { "was-kind": "cake" },
          "takes": { "was-asked-for-cake": "cake" }
        }
        """;

    public static readonly IReadOnlyDictionary<char, string> Marks = new Dictionary<char, string>
    {
        ['S'] = "start",
        ['K'] = "key-chest",
        ['C'] = "cake-chest",
        ['G'] = "gate",
        ['D'] = "small-door",
        ['B'] = "baker",
        ['E'] = "end",
    };

    public static TileMap CreateRoom()
    {
        return MarkedMaps.Read(
            Marks,
            "#########",
            "#S..K.G.#",
            "#.C...#E#",
            "#D......#",
            "#########");
    }

    public static FindsRules Load(string contents = Usual)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo("finds.json"), contents);
        return FindsRules.Load(GameData.OpenFolder(folder.FullPath), "finds.json");
    }

    public static CarriedThings CreateCarried(GameMemory? memory = null)
    {
        return new CarriedThings(Load(), memory ?? new GameMemory());
    }
}
