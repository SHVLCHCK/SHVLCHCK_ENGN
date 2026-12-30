// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking.Tests;

/// <summary>Listens to every kind of sound by itself.</summary>
public sealed class GeneratorTests
{
    /// <summary>No sound may be louder than this, so that the mixer has room for others.</summary>
    private const float LoudestSample = 0.9f;

    /// <summary>Changes one value to something clearly different, under its name in a file.</summary>
    private static readonly Dictionary<string, Func<SoundSettings, SoundSettings>> Changes = new()
    {
        ["volume"] = settings => settings with { Volume = 0.3f },
        ["strength"] = settings => settings with { Strength = 0.95f },
        ["size"] = settings => settings with { Size = 2.5f },
        ["seconds"] = settings => settings with { Seconds = 3.3f },
        ["distance"] = settings => settings with { Distance = settings.Distance * 4f },
        ["grains"] = settings => settings with { Grains = (settings.Grains * 3f) + 40f },
        ["rush"] = settings => settings with { Rush = 1f },
        ["low"] = settings => settings with { Low = 900f },
        ["high"] = settings => settings with { High = 700f },
        ["tone"] = settings => settings with { Tone = 1f },
        ["pitch"] = settings => settings with { Pitch = (settings.Pitch * 1.7f) + 100f },
        ["rise"] = settings => settings with { Rise = settings.Rise - 9f },
        ["notes"] = settings => settings with { Notes = [0f, 3f, 8f] },
        ["gusts"] = settings => settings with { Gusts = 1f },
        ["width"] = settings => settings with { Width = 0f },
        ["variety"] = settings => settings with { Variety = 1f },
    };

    public static TheoryData<SoundKind> Kinds => Recording.Kinds;

    public static TheoryData<SoundKind> OngoingKinds => [.. Enum.GetValues<SoundKind>().Where(SoundRules.GoesOn)];

    public static TheoryData<SoundKind, string> KindsAndValues
    {
        get
        {
            TheoryData<SoundKind, string> data = [];

            foreach (SoundKind kind in Enum.GetValues<SoundKind>())
            {
                foreach (string value in Changes.Keys)
                {
                    data.Add(kind, value);
                }
            }

            return data;
        }
    }

    [Fact]
    public void EveryNumberOfASoundIsTried()
    {
        IEnumerable<string> values = typeof(SoundValues).GetProperties()
            .Select(property => char.ToLowerInvariant(property.Name[0]) + property.Name[1..])
            .Where(name => name is not ("kind" or "ground"));

        Assert.Equal(values.Order(), Changes.Keys.Order());
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void TheSameNumberGivesTheSameSamples(SoundKind kind)
    {
        SoundSettings settings = CreateSettings(kind);
        float[] sound = Recording.Make(settings, seed: 7, variation: 0.4f);

        Assert.True(sound.AsSpan().SequenceEqual(Recording.Make(settings, seed: 7, variation: 0.4f)));
        Assert.False(sound.AsSpan().SequenceEqual(Recording.Make(settings, seed: 8, variation: 0.4f)));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void AGeneratorForgetsTheSoundBefore(SoundKind kind)
    {
        SoundSettings settings = CreateSettings(kind);
        SoundGenerator generator = Generators.Create(kind);
        float[] first = new float[40_000];
        float[] second = new float[40_000];
        generator.Begin("test", settings, seed: 3);
        int firstCount = generator.Read(first);
        generator.Begin("test", settings with { Strength = 1f, Size = 3f }, seed: 4, variation: 1f);
        generator.Read(second);
        second.AsSpan().Clear();
        generator.Begin("test", settings, seed: 3);

        Assert.Equal(firstCount, generator.Read(second));
        Assert.True(first.AsSpan().SequenceEqual(second));
    }

    [Theory]
    [MemberData(nameof(KindsAndValues))]
    public void AValueChangesTheSoundOnlyWhenItsKindUsesIt(SoundKind kind, string value)
    {
        SoundSettings settings = CreateSettings(kind);
        float[] before = Recording.Make(settings, variation: 0.7f);
        float[] after = Recording.Make(Changes[value](settings), variation: 0.7f);

        Assert.Equal(SoundRules.Get(kind).Uses(value), !before.AsSpan().SequenceEqual(after));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryGroundSoundsDifferent(SoundKind kind)
    {
        List<float[]> sounds = [.. SoundRules.Get(kind).Grounds.Select(ground =>
            Recording.Make(SoundSettings.Create(new SoundValues { Kind = kind, Ground = ground })))];

        for (int one = 0; one < sounds.Count; one++)
        {
            Assert.InRange(Recording.FindDecibels(sounds[one]), -50f, -8f);

            for (int other = one + 1; other < sounds.Count; other++)
            {
                Assert.False(sounds[one].AsSpan().SequenceEqual(sounds[other]));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void TheLargestAndSmallestNumbersAreNeverTooLoud(SoundKind kind)
    {
        SoundSettings usual = CreateSettings(kind);

        foreach (float strength in (float[])[0f, 1f])
        {
            foreach (float size in (float[])[0.1f, 10f])
            {
                SoundSettings settings = usual with
                {
                    Strength = strength,
                    Size = size,
                    Grains = strength * 2000f,
                    Rush = strength,
                    Tone = strength,
                    Gusts = strength,
                    Width = strength,
                };
                float[] sound = Recording.Make(settings, variation: 1f, seconds: 1f);
                Assert.All(sound, sample => Assert.InRange(sample, -LoudestSample, LoudestSample));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void MoreStrengthIsLouder(SoundKind kind)
    {
        SoundSettings settings = CreateSettings(kind);
        float weak = Recording.FindDecibels(Recording.Make(settings with { Strength = 0.15f }));
        float strong = Recording.FindDecibels(Recording.Make(settings with { Strength = 1f }));

        Assert.True(strong > weak + 2f, $"{kind} has {weak} decibels when it is weak, and {strong} when it is strong.");
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ASoundCanBeThinOrDull(SoundKind kind)
    {
        SoundSettings settings = CreateSettings(kind);
        float usual = Recording.FindBrightness(Recording.Make(settings));

        Assert.True(Recording.FindBrightness(Recording.Make(settings with { Low = 2500f })) > usual);
        Assert.True(Recording.FindBrightness(Recording.Make(settings with { High = 250f })) < usual);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ASoundThatPlaysOnceEndsInSilence(SoundKind kind)
    {
        if (SoundRules.GoesOn(kind))
        {
            return;
        }

        const int LastMoment = 40;
        float[] sound = Recording.Make(CreateSettings(kind) with { Strength = 1f });

        Assert.InRange(Recording.FindPeak(sound), 0.05f, LoudestSample);
        Assert.InRange(Recording.FindPeak(sound.AsSpan(sound.Length - LastMoment)), 0f, 0.01f);
    }

    [Theory]
    [MemberData(nameof(OngoingKinds))]
    public void ASoundThatGoesOnNeverRepeats(SoundKind kind)
    {
        // Samples that are played again would come in the same order. Three at once are never the same by chance.
        float[] sound = Recording.Make(CreateSettings(kind), seconds: 20f);
        HashSet<(float First, float Second, float Third)> heard = [];
        int repeated = 0;

        for (int index = 0; index + 4 < sound.Length; index += SoundMixer.ChannelCount)
        {
            (float, float, float) three = (sound[index], sound[index + 2], sound[index + 4]);

            if (MathF.Abs(three.Item1) > 0.0001f && !heard.Add(three))
            {
                repeated++;
            }
        }

        Assert.InRange(repeated, 0, heard.Count / 1000);
    }

    [Theory]
    [MemberData(nameof(OngoingKinds))]
    public void ASuddenChangeOfTheShareDoesNotClick(SoundKind kind)
    {
        const int Part = SoundMixer.SamplesPerSecond / 2 * SoundMixer.ChannelCount;
        SoundSettings settings = CreateSettings(kind) with { Strength = 0.5f };
        float[] steady = Recording.Make(settings with { Strength = 1f }, seconds: 6f);
        SoundGenerator generator = Generators.Create(kind);
        generator.Begin("test", settings, seed: 1);
        float[] changing = new float[Part * 8];

        for (int part = 0; part < 8; part++)
        {
            generator.Share = part % 2 == 0 ? OngoingSound.MostShare : 0f;
            generator.Read(changing.AsSpan(part * Part, Part));
        }

        Assert.InRange(Recording.FindLargestJump(changing), 0f, Recording.FindLargestJump(steady) * 1.35f);
    }

    [Fact]
    public void FarThunderIsDullerAndLongerThanNearThunder()
    {
        SoundSettings thunder = CreateSettings(SoundKind.Thunder);
        float[] near = Recording.Make(thunder, distance: 200f);
        float[] far = Recording.Make(thunder, distance: 6000f);

        Assert.True(Recording.FindBrightness(far) < Recording.FindBrightness(near) / 3f);
        Assert.True(far.Length > near.Length / 2);
    }

    [Fact]
    public void ARewardPlaysTheNoteThatItsFileNames()
    {
        const float Pitch = 440f;
        SoundSettings one = CreateSettings(SoundKind.Reward) with { Notes = [0f], Pitch = Pitch, Variety = 0f };
        float[] sound = Recording.Make(one);

        Assert.True(FindToneStrength(sound, Pitch) > 5f * FindToneStrength(sound, Pitch * 1.12f));
        Assert.True(FindToneStrength(sound, Pitch) > 5f * FindToneStrength(sound, Pitch / 1.12f));
    }

    private static SoundSettings CreateSettings(SoundKind kind)
    {
        return SoundSettings.Create(Recording.CreateValues(kind));
    }

    /// <summary>Finds how much of a single tone is in the left side.</summary>
    private static float FindToneStrength(ReadOnlySpan<float> samples, float tone)
    {
        double up = 0.0;
        double across = 0.0;

        for (int index = 0; index < samples.Length; index += SoundMixer.ChannelCount)
        {
            double turn = Math.Tau * tone * (index / SoundMixer.ChannelCount) / SoundMixer.SamplesPerSecond;
            up += samples[index] * Math.Sin(turn);
            across += samples[index] * Math.Cos(turn);
        }

        return (float)Math.Sqrt((up * up) + (across * across));
    }
}
