// 261231_code
// 261231_documentation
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

    [Fact]
    public void ThingsInSquaresComeBackFromAFile()
    {
        GameMemory memory = new();
        memory.SetThings("chest", []);
        memory.SetThings("bag", [new SavedThing { Square = 4, Thing = "brick", Count = 20 }, new SavedThing { Square = 1, Thing = "sword", Count = 1, Variant = "plus-3" }]);

        SavedGame saved = WriteAndRead(memory.CreateSavedGame(Place, 1));
        GameMemory loaded = new(saved);

        Assert.Equal([(1, "sword", 1, "plus-3"), (4, "brick", 20, null)], loaded.GetThings("bag")!.Select(thing => (thing.Square, thing.Thing, thing.Count, thing.Variant)));
        Assert.Empty(loaded.GetThings("chest")!);
        Assert.Null(loaded.GetThings("worn"));
        Assert.Contains("\"formatVersion\": 2", WriteAsText(saved));
    }

    /// <summary>Games without a bag write the same files as before, so an older version of such a game can still read them.</summary>
    [Fact]
    public void WithoutThingsTheFileStaysInTheFirstVersion()
    {
        string text = WriteAsText(new GameMemory().CreateSavedGame(Place, 1));

        Assert.Contains("\"formatVersion\": 1", text);
        Assert.DoesNotContain("things", text);
        Assert.Null(new GameMemory().GetThings("bag"));
    }

    [Fact]
    public void ThingsThatCannotBeAreRefused()
    {
        SavedThing cake = new() { Square = 2, Thing = "cake", Count = 1 };

        Assert.Contains("square 2 of 'bag'", Assert.Throws<ArgumentException>(() => new GameMemory().SetThings("bag", [cake, cake])).Message);
        Assert.Contains("0 of 'cake'", Assert.Throws<ArgumentException>(() => new GameMemory().SetThings("bag", [cake with { Count = 0 }])).Message);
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
