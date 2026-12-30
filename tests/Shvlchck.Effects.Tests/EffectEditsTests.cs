// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Effects.Tests;

public sealed class EffectEditsTests
{
    private const string Controls = """
        "controls": [ { "name": "Amount", "about": "How many.", "changes": ["sparks.count"] } ],
        """;

    private static readonly string Text = EffectSamples.Write(EffectSamples.Sparks, Controls);

    [Fact]
    public void AChangeTouchesNothingElse()
    {
        string changed = EffectEdits.SetColor(Text, "hot", new Color(0f, 1f, 0f));

        Assert.Equal(Text.Replace("#ffaa00", "#00ff00"), changed);
    }

    [Fact]
    public void ChangingBackGivesTheSameText()
    {
        string changed = EffectEdits.SetColor(Text, "hot", new Color(0f, 1f, 0f));
        Color old = Read(Text).Colors["hot"];

        Assert.Equal(Text, EffectEdits.SetColor(changed, "hot", old));
    }

    [Theory]
    [InlineData("size")]
    [InlineData("speed")]
    [InlineData("strength")]
    public void AMultiplierIsAddedOnceAndThenChanged(string name)
    {
        string changed = EffectEdits.SetMultiplier(Text, name, 1.5f);
        EffectFile file = Read(changed);

        Assert.Equal(1.5f, name switch { "size" => file.Size, "speed" => file.Speed, _ => file.Strength });
        Assert.Equal(changed.Replace("1.5", "2"), EffectEdits.SetMultiplier(changed, name, 2f));
    }

    [Fact]
    public void AControlKeepsItsValue()
    {
        string changed = EffectEdits.SetControl(Text, 0, 0.5f);

        Assert.Equal(0.5f, Read(changed).Controls![0].Value);
        Assert.Equal(changed.Replace("0.5", "2"), EffectEdits.SetControl(changed, 0, 2f));
    }

    [Fact]
    public void AnAmountCanBeANumberARangeOrACurve()
    {
        foreach (Amount amount in new[] { new Amount(3f, 3f, null), new Amount(1f, 2f, null), new Amount(1f, 2f, "fade") })
        {
            string changed = EffectEdits.SetAmount(Text, ["parts", "[0]"], "size", amount);

            Assert.Equal(amount, ((ParticlesPart)Read(changed).Parts![0]).Size);
        }
    }

    [Fact]
    public void ANumberForOneStyleLeavesTheOthersAlone()
    {
        string changed = EffectEdits.SetForStyle(Text, ArtStyleName.Cartoon, "sparks.size", new Amount(0.5f, 0.5f, null));

        Assert.Equal(0.5f, FindSize(ArtStyleName.Cartoon));
        Assert.Equal(0.2f, FindSize(ArtStyleName.Realistic));
        Assert.Null(EffectShelf.FindMistake("effects/a.json", Encoding.UTF8.GetBytes(changed), []));

        float FindSize(ArtStyleName style)
        {
            EffectFile file = EffectText.Adjust(Encoding.UTF8.GetBytes(changed), style);
            return ((ParticlesPart)file.Parts![0]).Size.From;
        }
    }

    [Theory]
    [InlineData("Blue torch", "blue-torch.json")]
    [InlineData("  Big   Boom! ", "big-boom.json")]
    [InlineData("../../evil", "evil.json")]
    [InlineData("...", "")]
    public void AFileNameIsPlain(string name, string expected)
    {
        Assert.Equal(expected, EffectEdits.CreateFileName(name));
    }

    [Fact]
    public void EveryNumberIsListedWithItsLimits()
    {
        IReadOnlyList<EffectNumber> numbers = EffectNumber.List(Text, ArtStyleName.Realistic);

        Assert.Equal(["sparks.count", "sparks.life", "sparks.size"], numbers.Select(number => number.Place));
        Assert.All(numbers, number => Assert.InRange(number.Amount.From, number.Least, number.Most));
        Assert.All(numbers, number => Assert.NotEmpty(number.About));
    }

    private static EffectFile Read(string text)
    {
        return EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(text));
    }
}
