// 261226_code
// 261226_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;

namespace Shvlchck.Travel.Tests;

/// <summary>Finds exits that lead nowhere before a player goes into them.</summary>
public sealed class ExitCheckTests : IDisposable
{
    private const string Village = "village.json";
    private const string Forest = "forest.json";

    private readonly TemporaryFolder folder = new();

    public ExitCheckTests()
    {
        File.WriteAllText(folder.PathTo(Village), """
            {
              "exits": {
                "gate": { "leadsTo": "forest.json", "place": "edge" },
                "a.well": { "leadsTo": "forest.json", "place": "bottom" }
              }
            }
            """);
        File.WriteAllText(folder.PathTo(Forest), """
            { "ways": { "exits": { "back": { "leadsTo": "village.json", "place": "gate" } } } }
            """);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ExitsThatLeadSomewhereAreRight()
    {
        Check(CreateArea(Village, ["gate"], ("gate", Forest, "edge")), CreateArea(Forest, ["edge"]));
    }

    [Fact]
    public void AMissingAreaIsFoundWithItsPlaceInTheFile()
    {
        AssertMistakes(
            [CreateArea(Village, [], ("gate", Forest, "edge"))],
            "village.json, line 3, column 26: The exit 'gate' leads to 'forest.json', which is not an area of the game. The areas are village.json.");
    }

    /// <summary>All mistakes come at once. An exit whose name cannot be in a path still gets its line.</summary>
    [Fact]
    public void EveryMissingPlaceIsListed()
    {
        AssertMistakes(
            [CreateArea(Village, [], ("gate", Forest, "edge"), ("a.well", Forest, "bottom")), CreateArea(Forest, ["lake", "cave"])],
            "village.json, line 3, column 50: The exit 'gate' leads to the place 'edge', which forest.json does not have. Its places are cave, lake.",
            "village.json, line 4, column 6: The exit 'a.well' leads to the place 'bottom', which forest.json does not have. Its places are cave, lake.");
    }

    [Fact]
    public void TheExitsCanBeInAnotherGroup()
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);

        ShvlchckException error = Assert.Throws<ShvlchckException>(
            () => ExitCheck.ThrowIfWrong(data, [CreateArea(Forest, [], ("back", Village, "gate"))], "ways.exits"));

        Assert.StartsWith("SHV10001: forest.json, line 1, column 45:", error.Message, StringComparison.Ordinal);
    }

    private static AreaLinks CreateArea(string fileName, string[] places, params (string Name, string LeadsTo, string Place)[] exits)
    {
        return new AreaLinks(
            fileName, exits.ToDictionary(exit => exit.Name, exit => new AreaExit { LeadsTo = exit.LeadsTo, Place = exit.Place }), places);
    }

    private void Check(params AreaLinks[] areas)
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);
        ExitCheck.ThrowIfWrong(data, areas);
    }

    private void AssertMistakes(AreaLinks[] areas, params string[] expected)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Check(areas));

        Assert.Equal("SHV10001", error.Code);
        Assert.Equal($"SHV10001: {string.Join(Environment.NewLine, expected)}", error.Message);
    }
}
