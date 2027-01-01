// 270101_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Cli.Sounds;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class SoundsCommandTests : IDisposable
{
    private const string Beep = """
        { "formatVersion": 1, "seconds": 0.1, "loudness": 0.5,
          "tones": [ { "kind": "sine", "volume": 1, "seconds": 0.1, "pitch": 440, "fadeOut": 0.1 } ] }
        """;

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();
    private readonly PretendGame game;

    public SoundsCommandTests()
    {
        game = new PretendGame(folder);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((SoundDescription.Format.CreateSchema(), "schemas/sound.schema.json"));
    }

    [Fact]
    public void EachDescriptionBecomesAFileInTheDataFolder()
    {
        WriteDescription("beep.json", Beep);
        WriteDescription("menu/beep.json", Beep);

        Assert.Equal(ExitCode.Success, Run());

        Assert.True(File.Exists(PathToSound("beep.wav")));
        Assert.Equal(File.ReadAllBytes(PathToSound("beep.wav")), File.ReadAllBytes(PathToSound("menu/beep.wav")));
        Assert.Contains("Sounds made: 2. Files that changed: 2.", output.ToString());
    }

    [Fact]
    public void OnlyFilesThatChangeAreWritten()
    {
        WriteDescription("beep.json", Beep);
        WriteDescription("other.json", Beep);
        Run();
        output.GetStringBuilder().Clear();

        WriteDescription("beep.json", Beep.Replace("440", "880"));
        Run();

        Assert.Contains("beep.wav", output.ToString());
        Assert.DoesNotContain("other.wav", output.ToString());
        Assert.Contains("Sounds made: 2. Files that changed: 1.", output.ToString());
    }

    [Fact]
    public void AllMistakesAreListedAndNothingIsWritten()
    {
        WriteDescription("beep.json", Beep);
        WriteDescription("loud.json", Beep.Replace("0.5", "5"));
        WriteDescription("mute.json", Beep.Replace("\"pitch\": 440, ", ""));
        WriteDescription("Wrong Name.json", Beep);

        Assert.Equal(ExitCode.Failed, Run());

        string report = errors.ToString();
        Assert.Contains("loud.json, line 1", report);
        Assert.Contains("'loudness'", report);
        Assert.Contains("mute.json: Tone 1: It needs a 'pitch' or 'notes'.", report);
        Assert.Contains("Use 'wrong-name.json'. Rename the file.", report);
        Assert.False(File.Exists(PathToSound("beep.wav")));
    }

    [Fact]
    public void AGameWithoutDescriptionsIsExplained()
    {
        Assert.Equal(ExitCode.Failed, Run());
        Assert.Contains("There is no folder", errors.ToString());

        Directory.CreateDirectory(Path.Combine(game.ProgramFolder, "sounds"));
        Assert.Equal(ExitCode.Failed, Run());
        Assert.Contains("There is no .json file in", errors.ToString());
    }

    [Fact]
    public void TheSoundOfAnEffectBecomesAFileToListenTo()
    {
        string effect = WriteEffect("rain");
        string wavPath = folder.PathTo("listen", "rain.wav");

        Assert.Equal(ExitCode.Success, new SoundsCommand(output, errors).WriteEffect(effect, wavPath, "1.5"));

        byte[] first = File.ReadAllBytes(wavPath);
        Sound sound = Sound.FromWav(first, "rain.wav");
        Assert.Equal((2, 1.5f), (sound.ChannelCount, sound.Seconds));
        Assert.Contains("It has 1.5 seconds.", output.ToString());

        new SoundsCommand(output, errors).WriteEffect(effect, wavPath, "1.5");
        Assert.Equal(first, File.ReadAllBytes(wavPath));
    }

    [Theory]
    [InlineData("rain", "a.wav", "0", "The seconds must be more than 0 and at most 600.")]
    [InlineData("rain", "a.wav", "soon", "soon")]
    [InlineData("rain", "a.json", null, "Its name must end in .wav.")]
    [InlineData("blast", "a.wav", "2", "plays once and has its own length.")]
    [InlineData("noise", "a.wav", null, "'sound.kind' is")]
    public void AMistakeWithTheSoundOfAnEffectIsExplained(string kind, string wavName, string? seconds, string expected)
    {
        string wavPath = folder.PathTo(wavName);

        Assert.Equal(ExitCode.Failed, new SoundsCommand(output, errors).WriteEffect(WriteEffect(kind), wavPath, seconds));
        Assert.Contains(expected, errors.ToString());
        Assert.False(File.Exists(wavPath));
    }

    [Fact]
    public void ASoundThatMovesIsHeardAsItGoesBy()
    {
        const string Movement = """, "movement": { "kind": "pass", "distance": 2, "speed": 30, "reach": 60 }""";
        string wavPath = folder.PathTo("car.wav");

        Assert.Equal(ExitCode.Success, new SoundsCommand(output, errors).WriteEffect(WriteEffect("motor", Movement), wavPath, "4"));

        byte[] sound = File.ReadAllBytes(wavPath);
        Assert.True(FindPower(sound, side: 0, second: 1) > 4f * FindPower(sound, side: 1, second: 1));
        Assert.True(FindPower(sound, side: 1, second: 3) > 4f * FindPower(sound, side: 0, second: 3));
    }

    [Fact]
    public void AFilterIsHeardInTheFile()
    {
        string open = folder.PathTo("open.wav");
        string dull = folder.PathTo("dull.wav");
        new SoundsCommand(output, errors).WriteEffect(WriteEffect("rain"), open, "1");
        new SoundsCommand(output, errors).WriteEffect(WriteEffect("rain", """, "filter": { "kind": "water" }"""), dull, "1");

        Assert.True(FindPower(File.ReadAllBytes(dull), side: 0, second: 0)
            < FindPower(File.ReadAllBytes(open), side: 0, second: 0) / 2f);
    }

    [Fact]
    public void ARoomMakesNoSoundItself()
    {
        string path = folder.PathTo("room.json");
        File.WriteAllText(path, """
            { "formatVersion": 1, "name": "Test", "about": "For tests.", "theme": "sounds", "group": "Tests", "tags": [],
              "views": ["2d"], "style": "realistic", "colors": {}, "room": { "size": 5, "hardness": 0.5, "strength": 0.5 } }
            """);

        Assert.Equal(ExitCode.Failed, new SoundsCommand(output, errors).WriteEffect(path, folder.PathTo("room.wav"), null));
        Assert.Contains("says how other sounds are heard, and makes none itself", errors.ToString());
    }

    /// <summary>A sound that was changed by hand, or whose description changed later, would be lost the next time.</summary>
    [Theory]
    [InlineData("games/CommonGround")]
    [InlineData("games/Spaces")]
    [InlineData("games/Starter")]
    [InlineData("games/prototypes/ActionRoguelite")]
    public void TheSoundsOfTheGamesMatchTheirDescriptions(string program)
    {
        IReadOnlyList<MadeSound> sounds = GameSounds.Make(Path.Combine(SavedSchema.FindRepository(), program));

        Assert.All(sounds, sound => Assert.True(
            File.Exists(sound.Path) && File.ReadAllBytes(sound.Path).AsSpan().SequenceEqual(sound.Contents),
            $"{sound.Path} does not match its description. Run this from the repository folder:\n"
                + $"dotnet run --project tools/Shvlchck.Cli -- sounds {program}"));
    }

    /// <summary>Finds how loud one side of a WAV file with 16 bits is in one of its seconds.</summary>
    private static float FindPower(byte[] wav, int side, int second)
    {
        const int HeaderLength = 44;
        const int Pairs = SoundMixer.SamplesPerSecond;
        float power = 0f;

        for (int pair = second * Pairs; pair < (second + 1) * Pairs; pair++)
        {
            float sample = BitConverter.ToInt16(wav, HeaderLength + (((pair * SoundMixer.ChannelCount) + side) * sizeof(short))) / 32768f;
            power += sample * sample;
        }

        return power;
    }

    private string WriteEffect(string kind, string more = "")
    {
        string path = folder.PathTo("effect.json");
        File.WriteAllText(path, $$"""
            { "formatVersion": 1, "name": "Test", "about": "For tests.", "theme": "sounds", "group": "Tests", "tags": [],
              "views": ["2d"], "style": "realistic", "colors": {}, "sound": { "kind": "{{kind}}" }{{more}} }
            """);
        return path;
    }

    private int Run()
    {
        return new SoundsCommand(output, errors).Run(game.ProgramFolder);
    }

    private void WriteDescription(string name, string contents)
    {
        string path = Path.Combine(game.ProgramFolder, "sounds", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }

    private string PathToSound(string name)
    {
        return Path.Combine(game.ProgramFolder, "data", "sounds", name);
    }
}
