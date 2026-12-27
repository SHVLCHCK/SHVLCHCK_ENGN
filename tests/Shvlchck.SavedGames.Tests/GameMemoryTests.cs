// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SavedGames.Tests;

public sealed class GameMemoryTests
{
    private const string Forest = "areas/forest.json";
    private static readonly SavedPlace Place = new("Forest", Forest, 12.345678f, 0.1f, "Left");

    [Fact]
    public void EverythingComesBackFromAFile()
    {
        GameMemory memory = new();
        memory.AddFact("met-the-baker");
        memory.SetNumber("hitsLeft", 3);
        memory.SetTiles(Forest, "dug", [(4, 5), (1, 9)]);
        memory.SetTiles(Forest, "opened", [(7, 7)]);
        memory.SetTiles("areas/burrow.json", "beaten", [(2, 2)]);

        SavedGame saved = WriteAndRead(memory.CreateSavedGame(Place, number: 8));
        GameMemory loaded = new(saved);

        Assert.Equal((8, "Forest", Forest, 12.345678f, 0.1f, "Left"), (saved.Number, saved.Title, saved.AreaPath, saved.X, saved.Y, saved.Direction));
        Assert.True(loaded.HasFact("met-the-baker"));
        Assert.Equal((3, null), (loaded.GetNumber("hitsLeft"), loaded.GetNumber("cakes")));
        Assert.Equal([(1, 9), (4, 5)], loaded.GetTiles(Forest, "dug").Order());
        Assert.Equal([(7, 7)], loaded.GetTiles(Forest, "opened"));
        Assert.Equal([(2, 2)], loaded.GetTiles("areas/burrow.json", "beaten"));
        Assert.Empty(loaded.GetTiles("areas/burrow.json", "dug"));
    }

    [Fact]
    public void TheOrderInWhichThingsHappenedDoesNotChangeTheFile()
    {
        GameMemory one = new();
        one.AddFact("a");
        one.AddFact("b");
        one.SetTiles(Forest, "dug", [(4, 5), (1, 9)]);
        one.SetTiles(Forest, "beaten", [(1, 1)]);
        GameMemory other = new();
        other.SetTiles(Forest, "beaten", [(1, 1)]);
        other.SetTiles(Forest, "dug", [(1, 9), (4, 5), (1, 9)]);
        other.AddFact("b");
        other.AddFact("a");

        Assert.Equal(WriteAsText(one.CreateSavedGame(Place, 1)), WriteAsText(other.CreateSavedGame(Place, 1)));
    }

    [Fact]
    public void ASavedGameDoesNotChangeWithTheMemory()
    {
        GameMemory memory = new();
        SavedGame saved = memory.CreateSavedGame(Place, 1);

        memory.AddFact("late");
        memory.SetNumber("late", 1);
        memory.SetTiles(Forest, "late", [(1, 1)]);

        Assert.Empty(saved.Facts);
        Assert.Empty(saved.Numbers);
        Assert.Empty(saved.Tiles);
    }

    /// <summary>Players keep files like this one. When this test fails, the format needs another version and has to read this one too.</summary>
    [Fact]
    public void AFileOfTheFirstVersionCanBeRead()
    {
        using TemporaryFolderOfPlayer folder = new();
        folder.Write("saves/slot-1.json", """
            {
              "formatVersion": 1,
              "number": 12,
              "title": "Forest",
              "areaPath": "areas/forest.json",
              "x": 33.5,
              "y": 9.25,
              "direction": "Up",
              "numbers": { "hitsLeft": 2 },
              "facts": ["met-the-baker"],
              "tiles": { "areas/forest.json": { "beaten": [{ "column": 16, "row": 9 }], "dug": [{ "column": 0, "row": 3 }] } }
            }
            """);

        SavedGame saved = folder.Files.Read("saves/slot-1.json", SavedGame.Format)!;
        GameMemory memory = new(saved);

        Assert.Equal((12, 33.5f, 9.25f, "Up"), (saved.Number, saved.X, saved.Y, saved.Direction));
        Assert.Equal([(16, 9)], memory.GetTiles(Forest, "beaten"));
        Assert.Equal([(0, 3)], memory.GetTiles(Forest, "dug"));
        Assert.Equal(["met-the-baker"], memory.Facts);
        Assert.Equal(2, memory.GetNumber("hitsLeft"));
    }

    /// <summary>In an area without a tile map, the middle can be at 0, 0.</summary>
    [Fact]
    public void APlaceCanBeBelowZero()
    {
        SavedGame saved = WriteAndRead(new GameMemory().CreateSavedGame(Place with { X = -7.5f, Y = -0.25f }, number: 1));

        Assert.Equal((-7.5f, -0.25f), (saved.X, saved.Y));
    }

    private static string WriteAsText(SavedGame game)
    {
        using TemporaryFolderOfPlayer folder = new();
        folder.Files.Write("saves/slot-1.json", game, SavedGame.Format);
        return File.ReadAllText(folder.PathTo("saves/slot-1.json"));
    }

    private static SavedGame WriteAndRead(SavedGame game)
    {
        PlayerFiles files = PlayerFiles.InMemory();
        files.Write("saves/slot-1.json", game, SavedGame.Format);
        return files.Read("saves/slot-1.json", SavedGame.Format)!;
    }
}
