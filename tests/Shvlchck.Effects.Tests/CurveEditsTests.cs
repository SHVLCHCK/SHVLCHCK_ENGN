// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Effects.Tests;

/// <summary>Curves that somebody draws, in the text of an effect.</summary>
public sealed class CurveEditsTests
{
    private const string TwoParts = """
        { "id": "smoke", "kind": "puffs", "color": "hot", "count": 5, "life": 1, "size": ["comeAndGo", 1, 2], "opacity": 0.5 },
        { "id": "dust", "kind": "puffs", "color": "hot", "count": 5, "life": 1, "size": 1, "opacity": ["own", 0.2, 0.4] }
        """;

    private const string OwnCurve = """
        "curves": { "own": [ { "at": 0, "value": 1 }, { "at": 1, "value": 0 } ] },
        """;

    private static readonly CurvePoint[] Drawn = [Point(0f, 0.85f), Point(0.4f, 2f), Point(1f, 0f)];

    private static readonly string Text = EffectSamples.Write(TwoParts, OwnCurve);

    [Fact]
    public void AUsualCurveStaysAsItIsAndTheNumberGetsItsOwn()
    {
        EffectFile file = Draw(Text, "smoke.size");

        Amount size = Assert.IsType<PuffsPart>(file.Parts![0]).Size;
        Assert.Equal(new Amount(1f, 2f, "smokeSize"), size);
        Assert.Equal(Drawn, file.Curves!["smokeSize"]);
        Assert.Equal(2, file.Curves.Count);
    }

    [Fact]
    public void AnOwnCurveThatNobodyElseUsesChanges()
    {
        EffectFile file = Draw(Text, "dust.opacity");

        Assert.Equal(Drawn, Assert.Single(file.Curves!).Value);
        Assert.Equal("own", Assert.IsType<PuffsPart>(file.Parts![1]).Opacity!.Value.Curve);
    }

    [Theory]
    [InlineData("\"opacity\": 0.5", "\"opacity\": [\"own\", 0.5]")]
    [InlineData("\"parts\":", "\"styles\": { \"cartoon\": { \"smoke.opacity\": [\"own\", 0.5] } }, \"parts\":")]
    public void AnOwnCurveThatAnotherNumberUsesIsCopied(string part, string changed)
    {
        EffectFile file = Draw(Text.Replace(part, changed), "dust.opacity");

        Assert.Equal([Point(0f, 1f), Point(1f, 0f)], file.Curves!["own"]);
        Assert.Equal(Drawn, file.Curves["dustOpacity"]);
        Assert.Equal("dustOpacity", Assert.IsType<PuffsPart>(file.Parts![1]).Opacity!.Value.Curve);
    }

    [Fact]
    public void ACurveForAnotherStyleCountsOnlyThere()
    {
        EffectFile file = Draw(Text, "smoke.size", ArtStyleName.Cartoon);

        Assert.Equal("comeAndGo", Assert.IsType<PuffsPart>(file.Parts![0]).Size.Curve);
        Assert.Equal("smokeSize", file.Styles!["cartoon"]["smoke.size"].Curve);
    }

    [Fact]
    public void ANumberThatStaysTheSameGetsACurveInAFileWithoutCurves()
    {
        string text = EffectSamples.Write(TwoParts.Replace("\"own\"", "\"comeAndGo\""));

        EffectFile file = Draw(text, "smoke.opacity");

        Assert.Equal("smokeOpacity", Assert.IsType<PuffsPart>(file.Parts![0]).Opacity!.Value.Curve);
        Assert.Equal(Drawn, Assert.Single(file.Curves!).Value);
    }

    private static CurvePoint Point(float at, float value)
    {
        return new CurvePoint { At = at, Value = value };
    }

    private static EffectFile Draw(string text, string place, ArtStyleName style = ArtStyleName.Realistic)
    {
        EffectNumber number = EffectNumber.List(text, style).First(number => number.Place == place);
        string changed = CurveEdits.Draw(text, style, number, Drawn);
        PartEditsTests.AssertIsRight(changed);
        return EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(changed));
    }
}
