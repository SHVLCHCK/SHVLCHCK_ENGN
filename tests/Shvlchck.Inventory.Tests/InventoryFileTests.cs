// 270101_code
// 261231_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Inventory.Tests;

/// <summary>A file with things and grids, and the mistakes that its schema cannot find.</summary>
public sealed class InventoryFileTests
{
    private const string FileName = "inventory.json";

    private const string Right = """
        {
          "formatVersion": 2,
          "things": {
            "spade": { "name": "Spade", "about": "It digs.", "kind": "tool" },
            "apple": { "name": "Apple", "kind": "food", "mostInSquare": 10 }
          },
          "grids": [
            { "name": "bag", "squares": 2, "begins": { "apple": 12 } },
            { "name": "hands", "places": [ { "word": "Hand", "accepts": [ "tool" ], "isNeeded": true } ], "begins": { "spade": 1 } }
          ]
        }
        """;

    [Fact]
    public void TheSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((InventoryFile.Format.CreateSchema(), "schemas/inventory.schema.json"));
    }

    [Fact]
    public void TheGridsBeginAsTheFileSays()
    {
        InventoryFile file = Load(Right);
        ThingGrids grids = file.CreateGrids();
        int bag = file.GetGridNumber("bag");
        int hands = file.GetGridNumber("hands");

        Assert.Equal(("It digs.", null), (file.Things["spade"].About, file.Things["apple"].About));
        Assert.Equal((10, 2), (grids[new SquarePlace(bag, 0)].Count, grids[new SquarePlace(bag, 1)].Count));
        Assert.Equal(new ThingStack("spade"), grids[new SquarePlace(hands, 0)]);
        Assert.Equal(MoveAnswer.IsNeeded, grids.Take(new SquarePlace(hands, 0), out _));
        Assert.Empty(file.CreateGrids(isEmpty: true).List());
        Assert.Contains("'bag', 'hands'", Assert.Throws<ArgumentException>(() => file.GetGridNumber("chest")).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"accepts\": [ \"tool\" ]", "\"accepts\": [ \"tools\" ]", 9, "No thing is of the kind 'tools'. The kinds are 'tool', 'food'.")]
    [InlineData("\"squares\": 2,", "", 8, "The grid 'bag' needs either 'squares' or 'places', and not both.")]
    [InlineData("\"name\": \"hands\"", "\"name\": \"bag\"", 9, "There are two grids with the name 'bag'")]
    [InlineData("\"apple\": 12", "\"pear\": 12", 8, "There is no thing 'pear'. The things are 'spade', 'apple'.")]
    [InlineData("\"apple\": 12", "\"apple\": 21", 8, "There is no room for 21 of 'apple' in the grid 'bag'.")]
    [InlineData(", \"begins\": { \"spade\": 1 }", "", 9, "'Hand' must never be empty, so 'begins' needs something for it.")]
    [InlineData("\"spade\": {", "\"Big spade\": {", 4, "The name 'Big spade' is not possible.")]
    [InlineData("\"places\": [ { \"word\": \"Hand\", \"accepts\": [ \"tool\" ], \"isNeeded\": true } ]", "\"places\": [ ]", 9, "The grid 'hands' has no place.")]
    public void AMistakeIsFoundInItsLine(string right, string wrong, int line, string expected)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Load(Right.Replace(right, wrong, StringComparison.Ordinal)));
        Assert.Equal("SHV33001", error.Code);
        Assert.Contains($"inventory.json, line {line}, column", error.Message, StringComparison.Ordinal);
        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOlderFileSaysWhichNameChanged()
    {
        string older = Right.Replace("\"formatVersion\": 2", "\"formatVersion\": 1", StringComparison.Ordinal).Replace("\"about\"", "\"sentence\"", StringComparison.Ordinal);
        string message = Assert.Throws<ShvlchckException>(() => Load(older)).Message;

        Assert.Contains("'formatVersion' is 1. It must be 2. Since version 2, the 'sentence' of a thing is called 'about'.", message, StringComparison.Ordinal);
    }

    private static InventoryFile Load(string contents)
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo(FileName), contents);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return InventoryFile.Load(data, FileName);
    }
}
