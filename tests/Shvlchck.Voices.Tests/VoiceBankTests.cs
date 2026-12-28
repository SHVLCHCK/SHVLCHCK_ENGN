// 261227_code
// 261227_documentation
using System.Text;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Voices.Tests;

/// <summary>Reads the file of the voice editor, and what the game adds to it.</summary>
public sealed class VoiceBankTests
{
    private static readonly string ReferenceFile =
        File.ReadAllText(Path.Combine(ReferenceVoices.Folder, "voices.json")).ReplaceLineEndings("\n");

    [Fact]
    public void TheVoicesHaveTheirNamesAndKinds()
    {
        VoiceBank bank = ReferenceVoices.Load();

        Assert.Equal(["Words", "Words, sad", "Old jar", "Child", "Murmur", "Sine", "Triangle", "Sawtooth"], bank.VoiceNames);
        Assert.True(bank.SaysWords("old JAR"));
        Assert.False(bank.SaysWords("Murmur"));
    }

    [Theory]
    [InlineData("\"version\": 1", "\"version\": 2", "line 2: 'version' is 2. It must be 1. The file was saved by a newer version of the voice editor")]
    [InlineData("\"version\": 1,", "", "'version' is missing.")]
    [InlineData("\"hertz\": 120", "\"hertz\": 20", "line 11: 'voices[0].pitch.hertz' is 20. It must be a number from 40 to 2000.")]
    [InlineData("\"engine\": \"formant\"", "\"engine\": \"radio\"", "line 8: 'voices[0].engine' is \"radio\".")]
    [InlineData("\"breath\": 0.06", "\"braeth\": 0.06", "Did you mean \"breath\"?")]
    [InlineData("\"name\": \"Words, sad\"", "\"name\": \"WORDS\"", "line 36: 'voices[1].name' is \"WORDS\", which another voice is called already.")]
    [InlineData("\"with\": \"W IH TH\"", "\"with\": \"W QQ TH\"", "'pronunciations.with' is \"W QQ TH\". It must be sounds with spaces between them")]
    [InlineData("\"me\": \"M IY\"", "\"me\": \"M IY M IY M\"", "'pronunciations.me' has 5 sounds, but a word with 2 letters can have at most 4.")]
    [InlineData("\"me\": \"M IY\"", "\"to me\": \"M IY\"", "'pronunciations.to me' is no single word")]
    public void AMistakeIsExplained(string right, string wrong, string expected)
    {
        Assert.Contains(right, ReferenceFile);
        string file = ReplaceFirst(ReferenceFile, right, wrong);

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Read(file));

        Assert.Equal("SHV14001", error.Code);
        Assert.Contains(expected, Assert.Single(error.Message.Split(Environment.NewLine)));
    }

    [Theory]
    [InlineData("\"version\": 1,", "\"version\": 1, \"captionLinger\": 3,")]
    [InlineData("\"seed\": 1,", "\"seed\": 1, \"color\": \"red\",")]
    [InlineData("\"consonantHiss\": 1", "\"warmth\": 1")]
    public void ValuesThatTheEngineDoesNotKnowAreNoMistake(string right, string more)
    {
        // The editor promises that such a file still has version 1. The hiss may be missing in files from before 0.1.3.
        Assert.Equal(8, Read(ReplaceFirst(ReferenceFile, right, more)).VoiceNames.Count);
    }

    [Fact]
    public void AnUnknownVoiceIsExplained()
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => ReferenceVoices.Load().SaysWords("Old jam"));

        Assert.Equal("SHV14003", error.Code);
        Assert.Contains("voices/voices.json has no voice named 'Old jam'. Did you mean 'Old jar'?", error.Message);
    }

    [Fact]
    public void TheGameCanAddWords()
    {
        using TemporaryFolder folder = new();
        Save(folder, "voices.json", ReferenceFile);
        Save(folder, "words.json", """
            { "formatVersion": 1, "pronunciations": { "badger": "B AE1 D ZH ER0", "with": "W IH1 DH" } }
            """);
        using GameData data = GameData.OpenFolder(folder.FullPath);

        VoiceBank without = VoiceBank.Load(data, "voices.json");
        VoiceBank with = VoiceBank.Load(data, "voices.json", "words.json");

        Assert.Equal(["badger"], without.FindGuessedWords(ReferenceVoices.Words, "The badger is with me."));
        Assert.Empty(with.FindGuessedWords(ReferenceVoices.Words, "The badger is with me."));
        Assert.NotEqual(Render(without, "with"), Render(with, "with"));
        Assert.Equal(Render(without, "me"), Render(with, "me"));
    }

    [Theory]
    [InlineData("""{ "badger": "B AE1 X" }""", "SHV3001", "'pronunciations.badger' is \"B AE1 X\". It must be sounds with spaces between them")]
    [InlineData("""{ "honey badger": "B AE1" }""", "SHV14001", "'pronunciations.honey badger' is no single word")]
    public void AMistakeInTheWordsOfTheGameIsExplained(string words, string code, string expected)
    {
        using TemporaryFolder folder = new();
        Save(folder, "voices.json", ReferenceFile);
        Save(folder, "words.json", $$"""{ "formatVersion": 1, "pronunciations": {{words}} }""");
        using GameData data = GameData.OpenFolder(folder.FullPath);

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => VoiceBank.Load(data, "voices.json", "words.json"));

        Assert.Equal(code, error.Code);
        Assert.Contains(expected, error.Message);
    }

    [Fact]
    public void TheFileMustHaveTheNameThatTheCheckCommandKnows()
    {
        using TemporaryFolder folder = new();
        Save(folder, "people.json", ReferenceFile);
        using GameData data = GameData.OpenFolder(folder.FullPath);

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => VoiceBank.Load(data, "people.json"));

        Assert.Equal("SHV14002", error.Code);
    }

    [Fact]
    public void GuessedWordsAreListedOnce()
    {
        VoiceBank bank = ReferenceVoices.Load();

        Assert.Equal(["Jar", "don't", "42"], bank.FindGuessedWords(ReferenceVoices.Words, "Jar, the JAR - you don't: 42 jar!"));
        Assert.Empty(bank.FindGuessedWords(ReferenceVoices.Murmur, "Jar 42"));
    }

    [Fact]
    public void TheLengthOfALineIsKnownWithoutPlayingIt()
    {
        VoiceBank bank = ReferenceVoices.Load();
        const string Line = "Who are you?";

        float seconds = bank.MeasureSeconds(ReferenceVoices.Words, Line);

        Assert.Equal(Render(bank, Line).Length / 22_050f, seconds, tolerance: 0.0001f);
        Assert.Equal(seconds / 2, bank.MeasureSeconds(ReferenceVoices.Words, Line, new Feeling { Speed = 2f }), tolerance: 0.001f);
        Assert.NotEqual(seconds, bank.MeasureSeconds(ReferenceVoices.Words, Line, mode: VoiceMode.OnlyMurmurs));
        Assert.Equal(seconds, bank.MeasureSeconds(ReferenceVoices.Words, Line, mode: VoiceMode.Silent));
    }

    [Fact]
    public void TheSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (FeelingsFile.Format.CreateSchema(), "schemas/feelings.schema.json"),
            (PronunciationsFile.Format.CreateSchema(), "schemas/pronunciations.schema.json"));
    }

    private static float[] Render(VoiceBank bank, string text)
    {
        return ReferenceVoices.Render(bank, ReferenceVoices.Words, text);
    }

    private static VoiceBank Read(string file)
    {
        return VoiceBank.Read(Encoding.UTF8.GetBytes(file), "voices/voices.json", "voices/voices.json");
    }

    private static string ReplaceFirst(string text, string old, string replacement)
    {
        int place = text.IndexOf(old, StringComparison.Ordinal);
        return text[..place] + replacement + text[(place + old.Length)..];
    }

    private static void Save(TemporaryFolder folder, string name, string contents)
    {
        File.WriteAllText(folder.PathTo(name), contents);
    }
}
