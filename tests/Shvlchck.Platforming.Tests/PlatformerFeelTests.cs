// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Platforming.Tests;

/// <summary>The file that says how running and jumping feel.</summary>
public sealed class PlatformerFeelTests : IDisposable
{
    private const string Contents = """
        {
          "formatVersion": 1,
          "size": { "tilesWide": 0.6, "tilesHigh": 1.8 },
          "run": {
            "tilesPerSecond": 7,
            "onGround": { "secondsToFullSpeed": 0.12, "secondsToStop": 0.08, "secondsToTurn": 0.06 },
            "inAir": { "secondsToFullSpeed": 0.18, "secondsToStop": 0.2, "secondsToTurn": 0.1 }
          },
          "jump": {
            "tilesHigh": 3.25, "shortestTilesHigh": 1, "secondsToTop": 0.38, "secondsToFall": 0.32, "fastestFallTilesPerSecond": 20,
            "downToDrop": 0.6
          },
          "helps": { "secondsToJumpAfterEdge": 0.1, "secondsToJumpBeforeLanding": 0.12, "cornerNudgeTiles": 0.2 }
        }
        """;

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((PlatformerFeel.Format.CreateSchema(), "schemas/platformer.schema.json"));
    }

    [Fact]
    public void TheFileCanBeRead()
    {
        PlatformerFeel feel = Load(Contents);

        Assert.Equal((7f, 3.25f, 0.2f), (feel.Run.TilesPerSecond, feel.Jump.TilesHigh, feel.Helps.CornerNudgeTiles));
    }

    [Fact]
    public void ValuesThatDoNotFitTogetherNameTheirFile()
    {
        string message = Assert.Throws<ShvlchckException>(() => Load(Contents.Replace("\"shortestTilesHigh\": 1", "\"shortestTilesHigh\": 4"))).Message;

        Assert.StartsWith("SHV21001: feel.json: 'shortestTilesHigh' is 4, which is more than 'tilesHigh'", message);
    }

    [Fact]
    public void ValuesFromCodeAreCheckedToo()
    {
        PlatformerFeel feel = TestFeel.Normal with { Jump = TestFeel.Normal.Jump with { ShortestTilesHigh = 9f } };

        Assert.Throws<ArgumentException>(() => new PlatformerCharacter(MapDrawing.Read("..", "##"), feel, new Vector2(1f, 1f), stepsPerSecond: 60));
    }

    private PlatformerFeel Load(string contents)
    {
        File.WriteAllText(folder.PathTo("feel.json"), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return PlatformerFeel.Load(data, "feel.json", stepsPerSecond: 60);
    }
}
