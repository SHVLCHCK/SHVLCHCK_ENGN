// 261228_code
// 261228_documentation
using System.Text;

namespace Shvlchck.Effects.Tests;

/// <summary>Values that do not go together, and what the message says about them.</summary>
public sealed class PartCheckerTests
{
    private const string Rocket =
        """{ "id": "rocket", "kind": "particles", "picture": "disk", "color": "hot", "count": 1, "life": 0.5, "size": 0.2, "burstInto": ["ball"] }""";

    private const string Puff = """{ "id": "a", "kind": "puffs", "color": "hot", "count": 3, "life": 1, "size": 1, MORE }""";

    private const string Shape = """{ "id": "a", "kind": "shape", "color": "hot", "size": 1, "seconds": 1, MORE }""";

    [Theory]
    [InlineData(Puff, "\"heat\": 1", "'parts[0].heat' needs a color for the fire.")]
    [InlineData(Puff, "\"glowColor\": \"hot\"", "'parts[0].glowColor' is only for fire")]
    [InlineData(Puff, "\"bounce\": 0.5", "'parts[0].bounce' needs a ground.")]
    [InlineData(Puff, "\"burstAfter\": 0.5", "'parts[0].burstAfter' needs 'burstInto'")]
    [InlineData(Shape, "\"form\": \"star\", \"ringWidth\": 0.2", "'parts[0].ringWidth' is only for a ring.")]
    [InlineData(Shape, "\"form\": \"glow\", \"rays\": 5", "'parts[0].rays' is only for a star or lines.")]
    public void AValueThatNeedsAnotherIsFound(string part, string more, string message)
    {
        Assert.StartsWith(message, EffectSamples.FindMistake(EffectSamples.Write(part.Replace("MORE", more))));
    }

    [Theory]
    [InlineData("\"perSecond\": 5, \"life\": 1", "so all of them must begin at once.")]
    [InlineData("\"count\": 5, \"life\": 1, \"startWith\": \"rocket\"", "so that is when it begins.")]
    public void WhatOthersBurstIntoBeginsOnlyThen(string values, string message)
    {
        string ball = $$"""{ "id": "ball", "kind": "particles", "picture": "disk", "color": "hot", "size": 0.2, {{values}} }""";

        Assert.Contains(message, EffectSamples.FindMistake(EffectSamples.Write($"{Rocket}, {ball}")));
    }

    [Theory]
    [InlineData("""{ "id": "ball", "kind": "lamp", "color": "hot", "strength": 1, "reach": 3 }""", "Give it 'seconds'.")]
    [InlineData("""{ "id": "ball", "kind": "sound", "file": "a.wav", "repeatAfter": 1 }""", "Remove 'repeatAfter'.")]
    public void WhatOthersBurstIntoMustEnd(string target, string message)
    {
        Assert.EndsWith(message, EffectSamples.FindMistake(EffectSamples.Write($"{Rocket}, {target}")));
    }

    [Fact]
    public void ThingsCannotBurstInACircle()
    {
        string ball = Rocket.Replace("\"rocket\"", "\"ball\"").Replace("[\"ball\"]", "[\"rocket\"]");

        Assert.NotEmpty(EffectChecker.Check(Encoding.UTF8.GetBytes(EffectSamples.Write($"{Rocket}, {ball}")), "test.json", otherFiles: null));
    }

    [Theory]
    [InlineData("rocket", "ball")]
    [InlineData("behind", "nobody")]
    public void ANameThatIsNotThereIsFound(string value, string name)
    {
        string json = value == "behind"
            ? $"{EffectSamples.Sparks}, {{ \"id\": \"tail\", \"kind\": \"ribbon\", \"behind\": \"{name}\", \"color\": \"hot\", \"width\": 1, \"life\": 1 }}"
            : Rocket;

        Assert.Contains($"\"{name}\"", EffectSamples.FindMistake(EffectSamples.Write(json)));
    }

    [Fact]
    public void OnlyOneRibbonIsBehindSomething()
    {
        const string Tail = """{ "id": "tail", "kind": "ribbon", "behind": "sparks", "color": "hot", "width": 1, "life": 1 }""";
        string json = EffectSamples.Write($"{EffectSamples.Sparks}, {Tail}, {Tail.Replace("\"tail\"", "\"other\"")}");

        Assert.StartsWith("\"sparks\" has a ribbon behind it already.", EffectSamples.FindMistake(json));
    }
}
