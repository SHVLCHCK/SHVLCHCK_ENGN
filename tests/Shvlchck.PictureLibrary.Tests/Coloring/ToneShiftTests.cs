// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.PictureLibrary.Tests.Coloring;

public sealed class ToneShiftTests
{
    /// <summary>So much can get lost on the way to a color of a screen and back.</summary>
    private const float Rounding = 0.004f;

    private static readonly string[] RedRoof = ["#4c1f1e", "#803730", "#a64f3f", "#c87358"];
    private static readonly string[] Honey = ["#7a4a0c", "#cf8a18", "#f8bb2c", "#ffe17a"];
    private static readonly string[] Stone = ["#38373f", "#5f6069", "#83858c", "#aeb0b2"];
    private static readonly string[] WhiteCloth = ["#77788a", "#bfc1cd", "#eceaee", "#ffffff"];
    private static readonly string[][] AllTones = [RedRoof, Honey, Stone, WhiteCloth];
    private static readonly string[] NewColors = ["#2f5fb0", "#3f8f3a", "#f2e23a", "#101014", "#f6f6f6", "#808080", "#ff0000", "#0000ff", "#000000", "#ffffff"];

    [Theory]
    [InlineData("#000000", 0f)]
    [InlineData("#ffffff", 1f)]
    [InlineData("#808080", 0.6f)]
    public void LightnessGoesFromBlackToWhite(string color, float lightness)
    {
        OkColor seen = OkColor.From(Read(color));

        Assert.Equal(lightness, seen.Lightness, 0.01f);
        Assert.Equal(0f, seen.Strength, 0.001f);
    }

    [Fact]
    public void AColorComesBackTheSame()
    {
        Assert.All(AllTones.SelectMany(tones => tones).Concat(NewColors), text => Assert.Equal(text, Write(OkColor.From(Read(text)).ToColor(1f))));
    }

    [Fact]
    public void ColorsThatNoScreenHasGetWeakerAndKeepTheirLightness()
    {
        OkColor impossible = new(0.8f, 0f, -0.4f);

        OkColor shown = OkColor.From(impossible.ToColor(1f));

        Assert.Equal(impossible.Lightness, shown.Lightness, 0.01f);
        Assert.InRange(shown.Strength, 0.02f, 0.39f);
    }

    /// <summary>Whatever somebody chooses, what was darker is never lighter than the color itself afterwards, and the other way around.</summary>
    [Fact]
    public void TheTonesKeepTheirOrderInEveryColor()
    {
        foreach (string[] tones in AllTones)
        {
            foreach (string color in NewColors)
            {
                float[] lightness = [.. Shift(tones, color).Select(tone => OkColor.From(tone).Lightness)];
                Assert.All(lightness.Zip(lightness.Skip(1)), pair => Assert.InRange(pair.Second, pair.First - Rounding, 1.001f));
            }
        }
    }

    [Fact]
    public void ABlueRoofIsBlueInTheShadeAndInTheLightToo()
    {
        Assert.All(Shift(RedRoof, "#2f5fb0"), tone => Assert.True(tone.Blue > tone.Red && tone.Blue > tone.Green));
    }

    /// <summary>The light of a yellow thing is more yellow and its shade more orange, so that turning only the hue is not enough for gray.</summary>
    [Fact]
    public void GrayStoneGetsColorInEveryTone()
    {
        Assert.All(Shift(Stone, "#3f8f3a"), tone => Assert.True(tone.Green > tone.Red && tone.Green > tone.Blue));
    }

    [Fact]
    public void AClearColorCanBecomeGray()
    {
        Assert.All(Shift(RedRoof, "#808080"), tone => Assert.InRange(OkColor.From(tone).Strength, 0f, 0.02f));
    }

    [Fact]
    public void AToneStaysAsSeeThroughAsItWas()
    {
        Color shifted = ToneShift.Shift(Read("#0f0c1455"), Read("#203040"), Read("#806020"));

        Assert.Equal(0x55 / 255f, shifted.Alpha);
    }

    /// <summary>Gives the tones as a file would have them.</summary>
    private static Color[] Shift(string[] tones, string color)
    {
        return [.. tones.Select(tone => Read(Write(ToneShift.Shift(Read(tone), Read(tones[2]), Read(color)))))];
    }

    private static Color Read(string text)
    {
        return Core.DataColorConverter.Read(text)!.Value;
    }

    private static string Write(Color color)
    {
        return Core.DataColorConverter.Write(color);
    }
}
