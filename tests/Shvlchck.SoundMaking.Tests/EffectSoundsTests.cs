// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Audio.Tests;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SoundMaking.Tests;

/// <summary>Plays what effects wish for, from files and from recipes.</summary>
public sealed class EffectSoundsTests : IDisposable
{
    private const string File = "sounds/hit.wav";
    private const string Recipe = "effects/step.json";
    private const string Rain = "effects/rain.json";

    private readonly TemporaryFolder folder = new();
    private readonly SoundMixer mixer = new();
    private readonly EffectSounds sounds;

    public EffectSoundsTests()
    {
        string effects = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data/effects/sounds");
        Directory.CreateDirectory(folder.PathTo("sounds"));
        Directory.CreateDirectory(folder.PathTo("effects"));
        short[] loud = [.. Enumerable.Repeat((short)16000, 4800)];
        System.IO.File.WriteAllBytes(folder.PathTo(File), WavFileBuilder.Create(WavFileBuilder.ToBytes(loud), samplesPerSecond: 48000));
        System.IO.File.Copy(Path.Combine(effects, "heavy-step-on-stone.json"), folder.PathTo(Recipe));
        System.IO.File.Copy(FindRain(effects), folder.PathTo(Rain));
        sounds = new EffectSounds(GameData.OpenFolder(folder.FullPath), mixer);
    }

    [Theory]
    [InlineData(File)]
    [InlineData(Recipe)]
    public void ASoundOfAWishIsHeard(string name)
    {
        sounds.Prepare(name);
        Assert.Equal(0f, Listen());

        sounds.Play([CreateWish(name)]);
        Assert.True(Listen() > 0.02f);
    }

    [Fact]
    public void AWishSaysHowLoudItIs()
    {
        sounds.Play([CreateWish(File) with { Volume = 0.2f }]);
        float quiet = Listen();
        Listen();
        sounds.Play([CreateWish(File)]);

        Assert.InRange(Listen() / quiet, 4f, 6f);
    }

    [Fact]
    public void OtherWishesAndSoundsThatGoOnAreLeftOut()
    {
        sounds.Play([new EffectWish(EffectWishKind.Shake) { Strength = 1f, Seconds = 1f }, CreateWish(Rain)]);
        Assert.Equal(0f, Listen());
    }

    [Theory]
    [InlineData(File)]
    [InlineData(Recipe)]
    public void ASoundFarAwayIsQuieterThanOneNearby(string name)
    {
        sounds.Play([CreateWish(name)], wish => new SoundPlace(wish.Place, reach: 40f));
        float near = Listen();
        Listen();
        sounds.Play([CreateWish(name) with { Place = new Vector3(30f, 0f, 0f) }], wish => new SoundPlace(wish.Place, reach: 40f));

        Assert.True(Listen() < near / 2f);
    }

    [Fact]
    public void AFileThatIsMissingIsNamed()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => sounds.Prepare("sounds/gone.wav"));
        Assert.Contains("sounds/gone.wav", mistake.Message, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    private static string FindRain(string effects)
    {
        return Directory.GetFiles(effects, "*.json").First(file => System.IO.File.ReadAllText(file).Contains("\"kind\": \"rain\"", StringComparison.Ordinal));
    }

    private static EffectWish CreateWish(string file)
    {
        return new EffectWish(EffectWishKind.Sound) { File = file, Volume = 1f, Pitch = 1f };
    }

    /// <summary>Gives the loudest sample of the next half second.</summary>
    private float Listen()
    {
        float[] output = new float[SoundMixer.SamplesPerSecond / 2 * SoundMixer.ChannelCount];
        mixer.Mix(output);
        return Recording.FindPeak(output);
    }
}
