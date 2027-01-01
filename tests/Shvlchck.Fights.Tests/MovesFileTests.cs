// 270101_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Fights.Tests;

/// <summary>The file with the moves, and what it says about mistakes.</summary>
public sealed class MovesFileTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((MovesFile.Format.CreateSchema(), "schemas/moves.schema.json"));
    }

    [Fact]
    public void EveryKindOfPartAndAreaCanBeRead()
    {
        MovesFile file = Load("""
            {
              "formatVersion": 1,
              "moves": {
                "all": [
                  { "kind": "windUp", "seconds": 0.1, "speedShare": 0.5, "stopsFor": ["all"] },
                  { "kind": "strike", "seconds": 0.1, "damage": 1, "area": { "shape": "circle", "tiles": 1 } },
                  { "kind": "strike", "seconds": 0.1, "damage": 1, "area": { "shape": "slice", "tiles": 1, "degrees": 90 } },
                  { "kind": "strike", "seconds": 0.1, "damage": 1, "area": { "shape": "strip", "tiles": 1, "tilesWide": 0.5 } },
                  { "kind": "strike", "seconds": 0.1, "damage": 1, "area": { "shape": "box", "tiles": 1, "tilesHigh": 0.5 } },
                  { "kind": "strike", "seconds": 0.1, "damage": 1, "area": { "shape": "body" } },
                  { "kind": "dash", "seconds": 0.1, "tiles": 2, "damage": 1, "push": { "tiles": 1, "seconds": 0.1 } },
                  { "kind": "rest", "seconds": 0.1, "next": "all" }
                ]
              }
            }
            """);

        Assert.Equal(8, file.GetMove("all").Count);
        Assert.Equal(["windUp", "strike", "strike", "strike", "strike", "strike", "dash", "rest"], file.GetMove("all").Select(part => part.KindName));
        Assert.Equal(file.GetMove("all").Sum(part => part.Seconds), file.GetSeconds("all"));
        Assert.Throws<ArgumentException>(() => file.GetSeconds("none"));
        Assert.Equal("push-walls", new OwnPart { Seconds = 1f, Name = "push-walls" }.KindName);
        Assert.Equal(90f, Assert.IsType<SliceArea>(Assert.IsType<StrikePart>(file.Moves["all"][2]).Area).Degrees);
    }

    [Fact]
    public void AllMistakesAreNamedWithTheirPlaces()
    {
        string message = Assert.Throws<ShvlchckException>(() => Load("""
            {
              "formatVersion": 1,
              "moves": {
                "empty": [],
                "swing": [
                  { "kind": "windUp", "seconds": 0.1, "stopsFor": ["swing", "role"] },
                  { "kind": "dash", "seconds": 0.1, "tiles": 1, "freezeSeconds": 0.1 },
                  { "kind": "rest", "seconds": 0.1, "next": "swing-2" }
                ]
              }
            }
            """)).Message;

        Assert.Contains("SHV19001", message, StringComparison.Ordinal);
        Assert.Contains("moves.json, line 4, column 14: The move 'empty' has no part.", message, StringComparison.Ordinal);
        Assert.Contains("line 6, column 65: There is no move 'role'. The moves are 'empty', 'swing'.", message, StringComparison.Ordinal);
        Assert.Contains("line 7,", message, StringComparison.Ordinal);
        Assert.Contains("'freezeSeconds' does nothing", message, StringComparison.Ordinal);
        Assert.Contains("There is no move 'swing-2'", message, StringComparison.Ordinal);
    }

    [Fact]
    public void MistakesOfWarningsShotsAndCloudsAreNamedWithTheirPlaces()
    {
        string message = Assert.Throws<ShvlchckException>(() => Load("""
            {
              "formatVersion": 1,
              "shots": {
                "jar": { "tilesPerSecond": 6, "tiles": 9, "size": 0.5, "damage": 1, "leaves": "puddle" },
                "spit": { "tilesPerSecond": 6, "tiles": 9, "size": 0.5, "damage": 1 }
              },
              "moves": {
                "throw": [
                  { "kind": "warn", "seconds": 0.2, "stopsAimingBefore": 0.5 },
                  { "kind": "shoot", "seconds": 0.1, "shot": "stone" },
                  { "kind": "shoot", "seconds": 0.1, "shot": "spit", "count": 3 },
                  { "kind": "shoot", "seconds": 0.1, "shot": "spit", "degrees": 30 },
                  { "kind": "leave", "seconds": 0.1, "cloud": "stink" },
                  { "kind": "dash", "seconds": 0.1, "tiles": 1, "atWall": "stunned" }
                ]
              }
            }
            """)).Message;

        Assert.All(
            [
                "line 4, column 83: There is no cloud 'puddle'. The clouds are none.",
                "line 9, column 62: The warning takes only 0.2 seconds",
                "line 10, column 50: There is no shot 'stone'. The shots are 'jar', 'spit'.",
                "line 11, column 67: Without 'degrees'",
                "line 12, column 69: One shot flies where the fighter aims",
                "line 13, column 51: There is no cloud 'stink'.",
                "line 14, column 63: There is no move 'stunned'.",
            ],
            mistake => Assert.Contains(mistake, message, StringComparison.Ordinal));
    }

    [Fact]
    public void AWrongNameIsFoundFirst()
    {
        string message = Assert.Throws<ShvlchckException>(() => Load("""
            { "formatVersion": 1, "moves": { "Heavy Swing": [] } }
            """)).Message;

        Assert.Contains("A move cannot have the name 'Heavy Swing'", message, StringComparison.Ordinal);
    }

    private MovesFile Load(string json)
    {
        File.WriteAllText(folder.PathTo("moves.json"), json);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return MovesFile.Load(data, "moves.json");
    }
}
