// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;

namespace Shvlchck.Spaces.Tests;

/// <summary>One button must not do two things at once in a space.</summary>
public sealed class ButtonsOfASpaceTests
{
    [Theory]
    [InlineData("painted places", "move-left", "move-right", "use", "press", "change", "next-attack", "walk-slowly", "back-to-map", "pause")]
    [InlineData("first-time tips", "move-left", "move-right", "move-up", "move-down", "use", "press", "change", "walk-slowly", "back-to-map", "pause")]
    [InlineData("what each side has seen", "move-left", "move-right", "move-up", "move-down", "use", "press", "end-turn", "next-attack", "back-to-map", "pause")]
    [InlineData("cards with powers", "move-left", "move-right", "move-up", "move-down", "use", "press", "take-back", "card-next", "card-previous", "card-main", "card-calm", "back-to-map", "pause")]
    public void EachButtonDoesOneThing(string space, params string[] actions)
    {
        JsonNode input = JsonNode.Parse(File.ReadAllText(Path.Combine(SpaceGames.Source, "data", "input.json")))!["actions"]!;

        string[] buttons = [.. actions.SelectMany(action => input[action]!.AsArray().Select(button => (string)button!))];
        string[] repeated = [.. buttons.GroupBy(button => button).Where(group => group.Count() > 1).Select(group => group.Key)];

        Assert.True(repeated.Length == 0, $"In {space}, these buttons do two things: {string.Join(", ", repeated)}.");
    }
}
