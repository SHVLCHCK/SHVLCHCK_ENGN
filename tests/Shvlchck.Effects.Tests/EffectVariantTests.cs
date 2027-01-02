// 270102_code
// 270102_documentation
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Effects.Tests;

/// <summary>Changes single values of an effect, as a game does it for each of its elements.</summary>
public sealed class EffectVariantTests
{
    private const string Name = "test.json";
    private const string Ring = """{ "id": "ring", "kind": "shape", "form": "painted", "pattern": "flames", "color": "hot", "size": 1, "seconds": 1 }""";

    private static readonly string File = EffectSamples.Write($"{EffectSamples.Sparks}, {Ring}");

    [Fact]
    public void AVariantChangesColorsNumbersNamesAndSwitches()
    {
        EffectVariant variant = new()
        {
            Colors = new Dictionary<string, Color> { ["hot"] = new(0f, 0f, 1f) },
            Numbers = new Dictionary<string, Amount> { ["sparks.count"] = new(3f), ["sparks.size"] = new(0.1f, 0.3f, "fade") },
            Choices = new Dictionary<string, string> { ["ring.pattern"] = "frost" },
            Switches = new Dictionary<string, bool> { ["ring.isOff"] = true },
        };

        EffectFile changed = EffectReader.Read(Use(variant), Name, ArtStyleName.Realistic);

        ParticlesPart sparks = Assert.IsType<ParticlesPart>(changed.Parts![0]);
        ShapePart ring = Assert.IsType<ShapePart>(changed.Parts[1]);
        Assert.Equal(new Color(0f, 0f, 1f), changed.Colors["hot"]);
        Assert.Equal(new Amount(3f), sparks.Count);
        Assert.Equal(new Amount(0.1f, 0.3f, "fade"), sparks.Size);
        Assert.Equal(EffectPattern.Frost, ring.Pattern);
        Assert.True(ring.IsOff);
    }

    [Theory]
    [InlineData("sparks.wrong")]
    [InlineData("smoke.count")]
    [InlineData("sparks")]
    public void APlaceThatTheEffectDoesNotHaveIsAMistake(string place)
    {
        EffectVariant variant = new() { Numbers = new Dictionary<string, Amount> { [place] = new(1f) } };

        string message = Assert.Throws<ShvlchckException>(() => Use(variant)).Message;

        Assert.Contains($"no value \"{place}\"", message);
        Assert.Contains(Name, message);
    }

    [Fact]
    public void AColorThatTheEffectDoesNotHaveIsAMistake()
    {
        EffectVariant variant = new() { Colors = new Dictionary<string, Color> { ["cold"] = Color.White } };

        string message = Assert.Throws<ShvlchckException>(() => Use(variant)).Message;

        Assert.Contains("no color \"cold\"", message);
        Assert.Contains("\"hot\"", message);
    }

    [Theory]
    [InlineData("ring.pattern", "plaid")]
    [InlineData("ring.color", "cold")]
    public void ANameThatIsNotAllowedThereIsAMistake(string place, string name)
    {
        EffectVariant variant = new() { Choices = new Dictionary<string, string> { [place] = name } };

        Assert.Contains("variant", Assert.Throws<ShvlchckException>(() => Use(variant)).Message);
    }

    private static byte[] Use(EffectVariant variant)
    {
        return variant.Use(Encoding.UTF8.GetBytes(File), Name, index: null);
    }
}
