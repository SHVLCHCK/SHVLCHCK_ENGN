// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Enemies.Tests;

/// <summary>The file with the enemies, and the enemies and weapons on trial. See Trials/README.md.</summary>
public sealed class EnemiesFileTests : IDisposable
{
    private static readonly string TrialFolder = Path.Combine(AppContext.BaseDirectory, "Trials");
    private readonly TemporaryFolder folder = new();

    public static TheoryData<string> ReadyFiles => [.. ListFiles("ready")];

    public static TheoryData<string> WaitingFiles => [.. ListFiles("waiting")];

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((EnemiesFile.Format.CreateSchema(), "schemas/enemies.schema.json"), (WavesFile.Format.CreateSchema(), "schemas/waves.schema.json"));
    }

    [Theory]
    [MemberData(nameof(ReadyFiles))]
    public void WhatIsReadyCanBeRead(string fileName)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(TrialFolder, "ready"));
        Read(data, fileName);
    }

    /// <summary>When this fails, the format has learned something. Move the file to the folder "ready" then.</summary>
    [Theory]
    [MemberData(nameof(WaitingFiles))]
    public void WhatWaitsNeedsPartsThatComeLater(string fileName)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(TrialFolder, "waiting"));
        Assert.Throws<ShvlchckException>(() => Read(data, fileName));
    }

    [Fact]
    public void AWrongNameIsFoundWithItsPlace()
    {
        File.WriteAllText(
            folder.PathTo("enemies.json"),
            File.ReadAllText(Path.Combine(TrialFolder, "ready", "crowds.enemies.json")).Replace("\"rat\"", "\"Rat\"", StringComparison.Ordinal));
        using GameData data = GameData.OpenFolder(folder.FullPath);

        string message = Assert.Throws<ShvlchckException>(() => EnemiesFile.Load(data, "enemies.json")).Message;
        Assert.Contains("SHV20001", message, StringComparison.Ordinal);
        Assert.Contains("enemies.json, line 5, column 6: An enemy cannot have the name 'Rat'.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhatCannotWorkIsFoundWithItsPlace()
    {
        string message = Fail("""
            "before": { "kind": "stroll", "tiles": 1, "secondsOfRest": { "least": 3, "most": 1 } },
            "notices": { "withinTiles": 6, "givesUpBeyondTiles": 5 },
            "secondsBetweenAttacks": { "least": 2, "most": 1 },
            "onlyHitWhenOpen": true,
            "attacks": [
              { "move": "bite", "withinTiles": 1 },
              { "move": "sudden", "withinTiles": 1 },
              { "move": "leap", "withinTiles": 9 },
              { "move": "sudden", "withinTiles": 1, "comesWithoutWarning": true }
            ],
            """);

        Assert.All(
            [
                "line 5, column 82: 'most' is 1, but 'least' is 3.",
                "line 6, column 54: It notices somebody within 6 tiles, but would give up beyond 5",
                "line 7, column 48: 'most' is 1, but 'least' is 2.",
                "line 8, column 20: No attack of this enemy has a 'rest' with 'isOpen'",
                "line 10, column 13: There is no move 'bite'. The moves are 'leap', 'sudden', 'open'.",
                "line 11, column 13: The move 'sudden' hurts without a 'warn' before it",
                "line 12, column 36: The move 'leap' reaches only 2.75 tiles, so it would miss from 9.",
            ],
            mistake => Assert.Contains(mistake, message, StringComparison.Ordinal));
        Assert.DoesNotContain("line 13", message, StringComparison.Ordinal);

        Assert.Contains("Without 'notices' it would never leave", Fail("""
            "before": { "kind": "stand" },
            """), StringComparison.Ordinal);
    }

    [Fact]
    public void AttacksNeedTheFileWithTheMoves()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(TrialFolder, "ready"));
        string message = Assert.Throws<ShvlchckException>(() => EnemiesFile.Load(data, "deep-sett.enemies.json")).Message;
        Assert.Contains("give it to EnemiesFile.Load as the third value", message, StringComparison.Ordinal);
    }

    [Fact]
    public void MistakesOfBossesAreFoundWithTheirPlaces()
    {
        string message = Fail("""
            "onlyHitWhenOpen": true,
            "gameBegins": ["dig"],
            "stages": [
              { "health": 3, "moves": ["open"], "secondsBetween": 1 },
              { "health": 3, "moves": ["leap", "bite"], "beginsWith": "sudden", "secondsBetween": 1 },
              { "health": 3, "moves": [], "secondsBetween": 1 }
            ],
            """);

        Assert.All(
            [
                "line 12, column 15: A boss has the health of its 'stages'",
                "line 6, column 16: There is no move 'dig'.",
                "line 9, column 3: Because of 'onlyHitWhenOpen', nobody could ever hit the boss in this stage.",
                "line 9, column 36: There is no move 'bite'.",
                "line 9, column 59: The move 'sudden' hurts without a 'warn' before it",
                "line 10, column 27: This stage has no move",
            ],
            mistake => Assert.True(message.Contains(mistake, StringComparison.Ordinal), message));
    }

    [Fact]
    public void WhatTheGameOpensCountsAsOpen()
    {
        string message = Fail("""
            "onlyHitWhenOpen": true,
            "gameBegins": ["open"],
            "attacks": [{ "move": "bite", "withinTiles": 1 }],
            """);
        Assert.DoesNotContain("onlyHitWhenOpen", message, StringComparison.Ordinal);
    }

    [Fact]
    public void MistakesOfWhatIsLeftAreFoundWithTheirPlaces()
    {
        string message = Fail("""
            "leaves": { "thing": "hart", "chance": 0.5 },
            "splitsInto": { "enemy": "rat", "count": 2 },
            """);
        Assert.Contains("line 5, column 22: There is no thing 'hart'. The things are none.", message, StringComparison.Ordinal);
        Assert.Contains("line 6, column 26: 'rat' comes out of itself again, so the fight would never end.", message, StringComparison.Ordinal);
    }

    /// <summary>Reads a rat with more entries, and gives the message about its mistakes.</summary>
    private string Fail(string entries)
    {
        File.WriteAllText(folder.PathTo("moves.json"), """
            {
              "formatVersion": 1,
              "moves": {
                "leap": [{ "kind": "warn", "seconds": 0.4 }, { "kind": "dash", "seconds": 0.3, "tiles": 2.4, "damage": 1, "tilesAround": 0.05 }],
                "sudden": [{ "kind": "strike", "seconds": 0.1, "damage": 1, "area": { "shape": "circle", "tiles": 2 } }],
                "open": [{ "kind": "rest", "seconds": 1, "isOpen": true }]
              }
            }
            """);
        File.WriteAllText(folder.PathTo("enemies.json"), $$"""
            {
              "formatVersion": 1,
              "makesRoom": { "tilesApart": 0.1, "tilesPerSecond": 2.5 },
              "enemies": { "rat": {
            {{entries}}
                "health": 2,
                "box": { "tilesWide": 0.6, "tilesHigh": 0.4 },
                "goes": { "kind": "walk", "tilesPerSecond": 3.6, "secondsToFullSpeed": 0.12 },
                "whenHit": { "dazedSeconds": 0.4, "stopsMove": true },
                "beatenSeconds": 0.4
              } }
            }
            """);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        MovesFile moves = MovesFile.Load(data, "moves.json");
        return Assert.Throws<ShvlchckException>(() => EnemiesFile.Load(data, "enemies.json", moves)).Message;
    }

    private static IEnumerable<string> ListFiles(string kind)
    {
        return Directory.GetFiles(Path.Combine(TrialFolder, kind)).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal);
    }

    private static void Read(GameData data, string fileName)
    {
        if (fileName.EndsWith(".weapons.json", StringComparison.Ordinal))
        {
            MovesFile movesOfWeapons = MovesFile.Load(data, fileName.Replace(".weapons.", ".moves.", StringComparison.Ordinal));
            Assert.NotEmpty(WeaponsFile.Load(data, fileName, movesOfWeapons).Weapons);
            return;
        }

        if (fileName.EndsWith(".enemies.json", StringComparison.Ordinal))
        {
            string movesName = fileName.Replace(".enemies.", ".moves.", StringComparison.Ordinal);
            MovesFile? moves = File.Exists(Path.Combine(TrialFolder, "ready", movesName)) ? MovesFile.Load(data, movesName) : null;
            Assert.NotEmpty(EnemiesFile.Load(data, fileName, moves).Enemies);
        }
        else
        {
            Assert.NotEmpty(MovesFile.Load(data, fileName).Moves);
        }
    }
}
