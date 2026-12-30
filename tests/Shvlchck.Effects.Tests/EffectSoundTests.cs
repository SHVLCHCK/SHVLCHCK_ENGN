// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Reads, checks and changes effects with a sound that is made while it plays.</summary>
public sealed class EffectSoundTests
{
    [Theory]
    [InlineData("""{ "kind": "rain" }""")]
    [InlineData("""{ "kind": "rain", "ground": "leaves", "strength": 0.4, "gusts": 0.5 }""")]
    [InlineData("""{ "kind": "step", "ground": "snow" }""")]
    [InlineData("""{ "kind": "reward", "notes": [0, 4, 7] }""")]
    public void AFileCanBeOnlyHeard(string sound)
    {
        byte[] contents = Write(sound);

        Assert.Empty(EffectChecker.Check(contents, "test.json", otherFiles: null));
        Assert.True(EffectText.ReadAsWritten(contents).IsOnlyHeard);
    }

    [Theory]
    [InlineData("""{ "kind": "step" }""", "'sound' has no 'ground'")]
    [InlineData("""{ "kind": "step", "ground": "glass" }""", "'sound.ground' is \"glass\", which \"step\" does not have. Write one of \"grass\"")]
    [InlineData("""{ "kind": "thunder", "ground": "stone" }""", "'sound.ground' changes nothing for \"thunder\"")]
    [InlineData("""{ "kind": "rain", "notes": [0, 1] }""", "'sound.notes' changes nothing for \"rain\", but only for \"magic\", \"reward\"")]
    [InlineData("""{ "kind": "magic", "notes": [] }""", "'sound.notes' has 0 notes. It must have 1 to 16.")]
    [InlineData("""{ "kind": "wind", "low": 900, "high": 900 }""", "'sound.low' is not lower than 'sound.high'")]
    [InlineData("""{ "kind": "wind", "strength": 2 }""", "'sound.strength' is 2")]
    public void AMistakeInASoundIsExplained(string sound, string expected)
    {
        Assert.Contains(expected, EffectSamples.FindMistake(Encoding.UTF8.GetString(Write(sound))));
    }

    [Fact]
    public void AMultiplierThatChangesNothingIsFound()
    {
        string rain = Encoding.UTF8.GetString(Write("""{ "kind": "rain" }""", "\"speed\": 2,"));
        string blast = Encoding.UTF8.GetString(Write("""{ "kind": "blast" }""", "\"speed\": 2,"));

        Assert.Contains("'speed'", EffectSamples.FindMistake(rain));
        Assert.Empty(EffectChecker.Check(Encoding.UTF8.GetBytes(blast), "test.json", otherFiles: null));
    }

    [Fact]
    public void AControlChangesASoundWithinItsLimits()
    {
        const string Control = """
            "controls": [ { "name": "Amount", "about": "How much.", "most": 4, "changes": ["sound.strength", "sound.grains"], "value": 3 } ],
            """;
        byte[] contents = Write("""{ "kind": "rain", "strength": 0.5, "grains": 100 }""", Control);
        Assert.Empty(EffectChecker.Check(contents, "test.json", otherFiles: null));
        SoundValues sound = EffectText.Adjust(contents, ArtStyleName.Realistic).Sound!;

        Assert.Equal((1f, 300f), (sound.Strength, sound.Grains));
    }

    [Theory]
    [InlineData("""{ "kind": "blast" }""", null)]
    [InlineData("""{ "kind": "rain" }""", "goes on until a game stops it")]
    public void ANamedSoundHasToPlayOnce(string sound, string? expected)
    {
        ShelfEffect effect = CreateEffectThatNames("effects/sounds/bang.json");
        DataProblem? problem = EffectShelf.FindWrongSounds(effect, _ => Write(sound)).SingleOrDefault();

        Assert.Equal(expected is null, problem is null);
        Assert.Contains(expected ?? "", problem?.Message ?? "");
    }

    [Fact]
    public void ANamedSoundHasToBeOnlyHeard()
    {
        byte[] seen = Encoding.UTF8.GetBytes(EffectSamples.Write(EffectSamples.Sparks));
        DataProblem problem = Assert.Single(EffectShelf.FindWrongSounds(CreateEffectThatNames("effects/sounds/bang.json"), _ => seen));

        Assert.Contains("is the file of an effect that is not only heard", problem.Message);
        Assert.Empty(EffectShelf.FindWrongSounds(CreateEffectThatNames("sounds/bang.wav"), _ => throw new InvalidOperationException()));
    }

    [Fact]
    public void TheGroundOfASoundCanBeSetAndTakenAway()
    {
        string text = Encoding.UTF8.GetString(Write("""{ "kind": "rain" }"""));
        string onLeaves = EffectEdits.SetGroundOfSound(text, SoundGround.Leaves);

        Assert.Equal(SoundGround.Leaves, EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(onLeaves)).Sound!.Ground);
        Assert.Null(EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(EffectEdits.SetGroundOfSound(onLeaves, null))).Sound!.Ground);
        Assert.Equal(text, EffectEdits.SetGroundOfSound(text, null));
    }

    [Fact]
    public void ACopyIntoAGameBringsASoundThatIsMade()
    {
        using TemporaryGames games = new();
        GameEffects game = GameEffects.Open(games.AddGame("First"));
        byte[] sound = Write("""{ "kind": "blast" }""");

        Assert.Empty(game.Copy(CreateEffectThatNames("effects/sounds/bang.json"), _ => sound, canReplace: false));

        Assert.Equal("blast", EffectText.ReadAsWritten(File.ReadAllBytes(Path.Combine(game.DataFolder, "effects/sounds/bang.json"))).Sound!
            .Kind.ToString().ToLowerInvariant());
    }

    private static ShelfEffect CreateEffectThatNames(string sound)
    {
        string bang = $$""", { "id": "bang", "kind": "sound", "file": "{{sound}}" }""";
        return EffectShelf.Create("effects/hits/test.json", Encoding.UTF8.GetBytes(EffectSamples.Write(EffectSamples.Sparks + bang)));
    }

    private static byte[] Write(string sound, string more = "")
    {
        return Encoding.UTF8.GetBytes($$"""
            {
              "formatVersion": 1,
              "name": "Test",
              "about": "For tests.",
              "theme": "sounds",
              "group": "Tests",
              "tags": [],
              "views": ["2d", "3d"],
              "style": "realistic",
              "colors": {},
              {{more}}
              "sound": {{sound}}
            }
            """);
    }
}
