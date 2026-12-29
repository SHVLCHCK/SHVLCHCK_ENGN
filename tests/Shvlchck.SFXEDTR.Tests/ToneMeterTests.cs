// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Audio;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Looks at the picture of the tones without a window.</summary>
public sealed class ToneMeterTests
{
    public static TheoryData<string> OneOfEachKind => ["steady-rain", "howling-wind", "step-on-gravel", "near-thunder", "great-victory"];

    [Theory]
    [InlineData(100f)]
    [InlineData(440f)]
    [InlineData(1000f)]
    [InlineData(9000f)]
    public void APureToneIsStrongestWhereItBelongs(float tone)
    {
        float[] samples = new float[ToneMeter.PieceLength];
        float[] bands = new float[ToneMeter.BandCount];

        for (int index = 0; index < samples.Length; index++)
        {
            samples[index] = 0.5f * MathF.Sin(MathF.Tau * tone * index / SoundMixer.SamplesPerSecond);
        }

        new ToneMeter().Measure(samples, bands);
        int strongest = Array.IndexOf(bands, bands.Max());

        Assert.InRange(ToneMeter.FindShare(tone) * ToneMeter.BandCount, strongest - 0.6f, strongest + 1.6f);
        Assert.True(bands[strongest] > 0.8f);
        Assert.All(bands.Where((_, band) => Math.Abs(band - strongest) > 6), strength => Assert.InRange(strength, 0f, bands[strongest] / 2f));
    }

    [Fact]
    public void SilenceHasNoTones()
    {
        float[] bands = new float[ToneMeter.BandCount];
        new ToneMeter().Measure(new float[ToneMeter.PieceLength], bands);

        Assert.All(bands, strength => Assert.Equal(0f, strength));
    }

    [Theory]
    [MemberData(nameof(OneOfEachKind))]
    public void TheWholePictureOfASoundIsFull(string name)
    {
        EffectFile file = Read(name);
        TonesScene tones = new();
        tones.SetUp(file, newChance: 1);
        tones.GoToStill();

        Assert.InRange(tones.ColumnsMade, TonesScene.ColumnCount - 1, TonesScene.ColumnCount + 1);
        Assert.Contains(ReadTones(tones), strength => strength > 0.4f);
        Assert.Equal(!SoundRules.GoesOn(file.Sound!.Kind), tones.IsOver);
    }

    [Fact]
    public void TheSameNumberForChanceGivesTheSamePicture()
    {
        TonesScene one = Make(chance: 3);
        TonesScene same = Make(chance: 3);
        TonesScene other = Make(chance: 4);

        Assert.Equal(ReadTones(one), ReadTones(same));
        Assert.NotEqual(ReadTones(one), ReadTones(other));

        static TonesScene Make(int chance)
        {
            TonesScene tones = new();
            tones.SetUp(Read("step-on-gravel"), chance);
            tones.GoToStill();
            return tones;
        }
    }

    [Fact]
    public void NumbersForChanceInARowSoundDifferent()
    {
        for (int chance = 1; chance < 200; chance++)
        {
            Assert.InRange(TonesScene.FindVariation(chance), -1f, 1f);
            Assert.True(MathF.Abs(TonesScene.FindVariation(chance) - TonesScene.FindVariation(chance + 1)) > 0.3f);
        }
    }

    private static float[] ReadTones(TonesScene tones)
    {
        return [.. Enumerable.Range(0, 40).SelectMany(index => Enumerable.Range(0, ToneMeter.BandCount).Select(band => tones.GetTone(index, band)))];
    }

    private static EffectFile Read(string name)
    {
        string path = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data/effects/sounds", $"{name}.json");
        return EffectText.Adjust(Encoding.UTF8.GetBytes(File.ReadAllText(path)), ArtStyleName.Realistic);
    }
}
