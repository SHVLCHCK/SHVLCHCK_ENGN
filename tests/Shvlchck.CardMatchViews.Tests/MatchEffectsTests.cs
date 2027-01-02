// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardMatchViews.Tests;

/// <summary>Reading the file with the effects of a match.</summary>
public sealed class MatchEffectsTests : IDisposable
{
    private readonly TestEffects files = new();

    public void Dispose()
    {
        files.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((MatchEffectsFile.Format.CreateSchema(), $"schemas/{MatchEffectsFile.Format.SchemaFileName}"));
    }

    [Fact]
    public void AGroupHasItsColorsItsValuesAndItsFiles()
    {
        MatchEffects effects = files.Load();
        IReadOnlyDictionary<(string Name, string Group), EffectFile> read = files.Read();

        Assert.Equal(CreateColor(0x80, 0x80, 0x80), read[("ring", "none")].Colors["main"]);
        Assert.Equal(CreateColor(0x20, 0x80, 0x20), read[("ring", "oak")].Colors["main"]);
        Assert.Equal(CreateColor(0xd0, 0x40, 0x10), read[("ring", "ash")].Colors["main"]);
        Assert.True(effects.Find("ring", "ash").Seconds < effects.Find("ring", "oak").Seconds);
        Assert.Same(effects.Find("ring", "none"), effects.Find("ring", "nobody knows it"));
        Assert.Equal("Burn", effects.Find("burn", "oak").Name);
        Assert.Equal("Fast", effects.Find("burn", "ash").Name);

        static Color CreateColor(int red, int green, int blue)
        {
            return new Color(red / 255f, green / 255f, blue / 255f);
        }
    }

    [Theory]
    [InlineData("\"cardEntered\"", "\"cardArrived\"", "There is no event 'cardArrived' in a match.")]
    [InlineData("\"Wings\"", "\"Wheels\"", "There is no keyword 'Wheels' in the rules.")]
    [InlineData("\"shows\": [{ \"effect\": \"word\", \"at\": \"player\"", "\"shows\": [{ \"effect\": \"wrod\", \"at\": \"player\"", "There is no effect 'wrod' in 'effects'. It has these: ring, burn, word, tail.")]
    [InlineData("\"at\": \"player\"", "\"at\": \"player\", \"kinds\": [\"fish\"]", "There is no kind 'fish' in the rules.")]
    [InlineData("\"at\": \"player\"", "\"at\": \"player\", \"grades\": [\"golden\"]", "There is no grade 'golden' in card-faces.json.")]
    [InlineData("\"at\": \"player\"", "\"at\": \"player\", \"flySeconds\": 1", "An effect with 'flySeconds' needs 'to'")]
    [InlineData("\"at\": \"player\"", "\"at\": \"player\", \"grows\": 2", "needs 'actsOnCard' and 'flySeconds'")]
    [InlineData("\"at\": \"player\"", "\"at\": \"player\", \"actsOnCard\": true", "The effect 'word' has no part of the kind 'look'")]
    [InlineData("\"at\": \"shard\"", "\"at\": \"shard\", \"says\": \"amount\"", "The effect 'ring' has no part of the kind 'word'")]
    [InlineData("\"effect\": \"word\", \"at\": \"player\", \"says\": \"loss\"", "\"effect\": \"tail\", \"at\": \"player\"", "The effect 'tail' goes on until something ends it")]
    [InlineData("\"usualGroup\": \"none\"", "\"usualGroup\": \"elm\"", "There is no group 'elm' in card-faces.json. It has these: oak, ash, none.")]
    [InlineData("\"groups\": { \"ash\": { \"file\"", "\"groups\": { \"elm\": { \"file\"", "There is no group 'elm' in card-faces.json.")]
    [InlineData("\"main\": \"plain\"", "\"main\": \"bright\"", "There is no color 'bright' in card-faces.json for 'oak', 'ash', 'none'.")]
    [InlineData("\"ring.seconds\"", "\"rong.seconds\"", "The effect ring.json cannot be used for 'ash'.")]
    public void AMistakeIsNamedWithItsPlace(string right, string wrong, string message)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => files.Load(right, wrong));

        Assert.Equal(CardMatchViewErrorCodes.WrongEffects, exception.Code);
        Assert.Contains(message, exception.Message, StringComparison.Ordinal);
        Assert.Matches(@"match-effects\.json, line \d+, column \d+: ", exception.Message);
    }

    [Theory]
    [InlineData("""[{ "sound": "bell" }]""", "", "", "There is no sound 'bell' in 'sounds.named'. It has these: knock, horn.")]
    [InlineData("""[{ "sound": "horn", "kinds": ["fish"] }]""", "", "", "There is no kind 'fish' in the rules.")]
    [InlineData("""[{ "sound": "horn", "grades": ["golden"] }]""", "", "", "There is no grade 'golden' in card-faces.json.")]
    [InlineData("[]", "\"ash\": [", "\"elm\": [", "There is no group 'elm' in card-faces.json.")]
    [InlineData("[]", "[\"crackle.wav\"]", "[]", "The sound 'knock' needs at least one file for 'ash'.")]
    [InlineData("[]", "[\"horn.wav\"]", "[]", "The sound 'horn' needs at least one file.")]
    public void AMistakeInTheSoundsIsNamedWithItsPlace(string plays, string right, string wrong, string message)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => files.LoadWithSounds($$"""{ "plays": {{plays}} }""", right, wrong));

        Assert.Equal(CardMatchViewErrorCodes.WrongEffects, exception.Code);
        Assert.Contains(message, exception.Message, StringComparison.Ordinal);
        Assert.Matches(@"match-effects\.json, line \d+, column \d+: ", exception.Message);
    }

    [Fact]
    public void WithoutSoundsNothingCanBePlayed()
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(
            () => files.Load("\"attacked\": {", "\"attacked\": { \"plays\": [{ \"sound\": \"horn\" }],"));
        Assert.Contains("the file has no 'sounds'", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>The words of the format for data say best what is wrong with a file that is not there.</summary>
    [Fact]
    public void AFileThatIsNotThereIsNamed()
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => files.Load("\"word.json\"", "\"words.json\""));
        Assert.Contains("words.json", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEffectThatIsOnlyForSpaceIsRefused()
    {
        files.Write(
            "word.json",
            """
            {
              "formatVersion": 1, "name": "Word", "about": "For a test.", "theme": "hits", "group": "Tests", "tags": ["test"], "views": ["3d"],
              "style": "realistic", "colors": { "main": "#ffffff" },
              "parts": [{ "id": "word", "kind": "word", "text": "?", "color": "main", "size": 0.5, "seconds": 0.5 }]
            }
            """);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => files.Load());
        Assert.Contains("a table with cards is a flat picture", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFileWithoutGroupsIsNoFileWithFaces()
    {
        files.Write("card-faces.json", """{ "formatVersion": 1 }""");

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => files.Load());
        Assert.Contains("card-faces.json has no groups", exception.Message, StringComparison.Ordinal);
    }
}
