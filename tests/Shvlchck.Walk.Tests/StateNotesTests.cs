// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Walk.Results;

namespace Shvlchck.Walk.Tests;

public sealed class StateNotesTests
{
    [Fact]
    public void GroupsAndListsBecomePlainLinesWithoutTheSettings()
    {
        StateNotes notes = Read("""{ "screen": "map", "player": { "x": 1.23456 }, "cards": [7, "ace"], "space": null, "settings": { "volume": 3 } }""");

        Assert.Equal(
            ["screen: map", "player.x: 1.23", "cards[0]: 7", "cards[1]: ace", "space: nothing"],
            notes.Values.Select(value => $"{value.Key}: {value.Value}"));
    }

    [Fact]
    public void TinyDifferencesOfNumbersDoNotCount()
    {
        Assert.Empty(Read("""{ "x": 1.01, "name": "a" }""").FindDifferences(Read("""{ "x": 1.0, "name": "a" }""")));
    }

    [Fact]
    public void DifferencesNameTheValueBeforeAndNow()
    {
        IReadOnlyList<string> differences = Read("""{ "mana": 5, "new": true }""").FindDifferences(Read("""{ "mana": 3, "old": "x" }"""));

        Assert.Equal(["mana is 5 instead of 3", "old is missing instead of x", "new is true instead of missing"], differences);
    }

    private static StateNotes Read(string json)
    {
        return StateNotes.From(JsonNode.Parse(json)!);
    }
}
