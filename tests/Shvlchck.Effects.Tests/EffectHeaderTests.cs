// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects.Tests;

/// <summary>What the library says about an effect, for a new one and for a copy.</summary>
public sealed class EffectHeaderTests
{
    private static readonly EffectHeader Header = new(
        "Tiny \"spark\"", "A spark.", EffectTheme.RewardsAndSigns, "Sparks", ["glow", "small"], [EffectWorld.Flat, EffectWorld.Space]);

    [Fact]
    public void AnEmptyEffectSaysEverythingAndIsRightWithItsFirstPart()
    {
        string empty = Header.CreateEmpty(ArtStyleName.Cartoon, "../schemas/effect.schema.json");

        EffectFile file = Read(empty);
        Assert.Equal(ArtStyleName.Cartoon, file.Style);
        AssertSame(Header, EffectHeader.Of(file));
        Assert.Empty(file.Parts!);
        Assert.False(EffectShelf.IsRight(empty));

        const string Other = """
            {
              "formatVersion": 1, "name": "Other", "about": "Other.", "theme": "hits", "group": "Other", "tags": [], "views": ["2d"],
              "style": "cartoon", "colors": { "red": "#ff0000" },
              "parts": [{ "id": "light", "kind": "lamp", "color": "red", "strength": 1, "reach": 4, "seconds": 1 }]
            }
            """;
        string full = PartEdits.Add(empty, PartSet.Take(Other, ArtStyleName.Cartoon), out string id);
        Assert.Equal("light", id);
        Assert.True(EffectShelf.IsRight(full));
        AssertSame(Header, EffectHeader.Of(Read(full)));
    }

    [Fact]
    public void ACopyKeepsEverythingElse()
    {
        string original = EffectHeader.Of(Read(Header.CreateEmpty(ArtStyleName.Realistic, "x"))).CreateEmpty(ArtStyleName.Realistic, "x");
        EffectHeader other = Header with { Name = "Other", Theme = EffectTheme.Hits, Tags = [], Views = [EffectWorld.Space] };

        string copy = other.PutInto(original);

        AssertSame(other, EffectHeader.Of(Read(copy)));
        Assert.Equal(original.Split('\n').Length, copy.Split('\n').Length);
        Assert.Equal(original, Header.PutInto(copy));
    }

    [Fact]
    public void ThePlaceAndTheHeightAreWrittenAndTakenAway()
    {
        string text = Header.CreateEmpty(ArtStyleName.Realistic, "x");

        string changed = EffectEdits.SetSpot(EffectEdits.SetHeight(text, 2.5f), EffectSpot.Ground);

        Assert.Equal((EffectSpot.Ground, 2.5f), (Read(changed).Spot, Read(changed).Height));
        Assert.True(changed.IndexOf("\"spot\"", StringComparison.Ordinal) < changed.IndexOf("\"height\"", StringComparison.Ordinal));
        Assert.Equal(text, EffectEdits.SetHeight(EffectEdits.SetSpot(changed, EffectSpot.Air), null));
        Assert.Equal(text, EffectEdits.SetHeight(EffectEdits.SetSpot(text, EffectSpot.Air), null));
    }

    [Fact]
    public void ManyNumbersAreSetAtOnceAsOneAfterTheOther()
    {
        const string Text = """
            {
              "formatVersion": 1, "name": "A", "about": "A.", "theme": "hits", "group": "A", "tags": [], "views": ["2d"],
              "style": "cartoon", "colors": { "red": "#ff0000" },
              "parts": [{ "id": "light", "kind": "lamp", "color": "red", "strength": 1, "reach": 4, "seconds": 1 }]
            }
            """;
        IReadOnlyList<EffectNumber> numbers = EffectNumber.List(Text, ArtStyleName.Cartoon);
        (EffectNumber Number, Amount Amount)[] changes = [.. numbers.Select(number => (number, new Amount(2f, 3f)))];

        string together = EffectEdits.SetAmounts(Text, changes);

        Assert.Equal(changes.Aggregate(Text, (text, change) => EffectEdits.SetAmount(text, change.Number.Group, change.Number.Name, change.Amount)), together);
    }

    private static EffectFile Read(string text)
    {
        return EffectText.ReadAsWritten(EffectEdits.ToContents(text));
    }

    private static void AssertSame(EffectHeader expected, EffectHeader actual)
    {
        Assert.Equal(expected with { Tags = [], Views = [] }, actual with { Tags = [], Views = [] });
        Assert.Equal(expected.Tags, actual.Tags);
        Assert.Equal(expected.Views, actual.Views);
    }
}
