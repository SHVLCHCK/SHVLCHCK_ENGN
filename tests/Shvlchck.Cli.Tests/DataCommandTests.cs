// 270101_code
// 270101_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;
using Shvlchck.Voices;

namespace Shvlchck.Cli.Tests;

public sealed class DataCommandTests : IDisposable
{
    private const string BrickSchema = """
        {
          "title": "brick",
          "description": "One kind of brick.",
          "type": "object",
          "properties": {
            "formatVersion": { "const": 1 },
            "hits": { "description": "How many hits it takes.", "type": "integer", "minimum": 1 },
            "picture": { "description": "The picture.", "type": "string", "x-dataFile": ".png" }
          },
          "required": ["formatVersion", "hits", "picture"],
          "additionalProperties": false
        }
        """;

    private const string LinesSchema = """
        {
          "title": "lines",
          "description": "What people say.",
          "type": "object",
          "properties": {
            "formatVersion": { "const": 1 },
            "people": {
              "description": "The people.",
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "voice": { "description": "The voice.", "type": "string", "x-voice": true },
                  "lines": { "description": "The lines.", "type": "array", "items": { "type": "string", "x-spoken": true } }
                },
                "required": ["voice", "lines"],
                "additionalProperties": false
              }
            }
          },
          "required": ["formatVersion", "people"],
          "additionalProperties": false
        }
        """;

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();
    private readonly PretendGame game;

    public DataCommandTests()
    {
        game = new PretendGame(folder);
        File.WriteAllText(folder.PathTo("schemas", "brick.schema.json"), BrickSchema);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("games/Spaces")]
    [InlineData("games/Starter")]
    [InlineData("games/prototypes/ActionRoguelite")]
    [InlineData("editors/IMGEDTR")]
    [InlineData("editors/SFXEDTR")]
    public void TheDataOfEverySampleAndGameIsGood(string program)
    {
        int exitCode = Check(Path.Combine(SavedSchema.FindRepository(), program));

        Assert.Equal("", errors.ToString());
        Assert.Equal(ExitCode.Success, exitCode);
    }

    [Fact]
    public void GoodDataIsReported()
    {
        Assert.Equal(ExitCode.Success, Check());
        Assert.Contains("No problems found in", output.ToString());
        Assert.Contains("Files checked: 1", output.ToString());
    }

    [Fact]
    public void AllProblemsInAllFilesAreListedAtOnce()
    {
        game.WriteData("game.json", PretendGame.GoodGameFile.Replace("1280", "\"wide\"").Replace("\"title\"", "\"titel\""));
        game.WriteData("bricks/red.json", """
            { "$schema": "../../../../schemas/brick.schema.json", "formatVersion": 1,
              "hits": 0,
              "picture": "art/red.png" }
            """);
        game.WriteData("bricks/blue.json", "{ \"hits\": 1, }");
        game.WriteData("art/blue.png", "GIF89a");
        game.WriteData("sounds/hit.wav", "OggS");
        game.WriteData("fonts/letters.ttf", "OTTO");
        game.WriteData("Notes.txt", "");

        Assert.Equal(ExitCode.Failed, Check());

        string report = errors.ToString();
        Assert.Contains("Found 9 problems in 7 files:", report);
        Assert.Contains("data/game.json, line 5: There is no value named \"titel\". Did you mean \"title\"?", report);
        Assert.Contains("data/game.json, line 8: 'window.width' is \"wide\". It must be a whole number from 1 to 16384.", report);
        Assert.Contains("data/bricks/red.json, line 2: 'hits' is 0. It must be a whole number, 1 or more.", report);
        Assert.Contains("data/bricks/red.json, line 3: 'picture' does not name a data file. There is no data file 'art/red.png'.", report);
        Assert.Contains("data/bricks/blue.json, line 1: There is a comma before the closing }.", report);
        Assert.Contains("data/art/blue.png: SHV2003:", report);
        Assert.Contains("data/sounds/hit.wav: SHV5001:", report);
        Assert.Contains("data/fonts/letters.ttf: SHV2005:", report);
        Assert.Contains("data/Notes.txt: 'Notes.txt' is not a name that a data file can have.", report);
    }

    /// <summary>The library for pictures has tests of its own for what a JPG can be. Here it only matters that the command reads it.</summary>
    [Fact]
    public void AJpgPictureIsReadAndCanBeNamedWhereAPngCanBe()
    {
        game.WriteData("bricks/red.json", """
            { "$schema": "../../../../schemas/brick.schema.json", "formatVersion": 1,
              "hits": 1,
              "picture": "art/red.jpg" }
            """);
        File.WriteAllBytes(Path.Combine(game.ProgramFolder, "data", "bricks", "half.jpg"), [0xFF, 0xD8, 0xFF, 0xC2, 0, 2]);

        Assert.Equal(ExitCode.Failed, Check());

        string report = errors.ToString();
        Assert.Contains("There is no data file 'art/red.jpg'.", report);
        Assert.DoesNotContain("ends in .png", report);
        Assert.Contains("data/bricks/half.jpg: SHV2003:", report);
        Assert.Contains("progressive", report);
    }

    [Fact]
    public void AnIconOfTheWrongSizeIsAProblem()
    {
        game.WriteData("game.json", PretendGame.GoodGameFile.Replace("\"title\"", "\"icon\": \"icon.png\", \"title\""));
        File.WriteAllBytes(Path.Combine(game.ProgramFolder, "data", "icon.png"), new Image(64, 32).ToPng());

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("data/icon.png: SHV3001: The picture is 64 by 32 pixels", errors.ToString());
    }

    [Fact]
    public void AGoodSongHasNoProblems()
    {
        game.WriteData("songs/castle.song", ReadReferenceSong());

        Check();

        Assert.Equal("", errors.ToString());
        Assert.Contains("Files checked: 2", output.ToString());
    }

    [Fact]
    public void AllMistakesInASongAreListedWithTheirLines()
    {
        string song = ReadReferenceSong()
            .Replace("\"tempo\":150", "\n\"tempo\":0")
            .Replace("\"octave\":0", "\n\"octave\":true");
        game.WriteData("songs/castle.song", song);

        Assert.Equal(ExitCode.Failed, Check());

        string report = errors.ToString();
        Assert.Contains("Found 2 problems in 1 file:", report);
        Assert.Contains("data/songs/castle.song, line 2: 'project.tempo' is 0.", report);
        Assert.Contains("data/songs/castle.song, line 3: 'project.octave' is true.", report);
    }

    [Fact]
    public void WordsThatAVoiceCanOnlyGuessAreAWarning()
    {
        WriteVoices();
        WriteLines("Words", "Who told you about the jar?", "It is 3 o'clock.");

        Assert.Equal(ExitCode.Success, Check());

        string report = output.ToString();
        Assert.Contains("Warning: ", report);
        Assert.Contains("voices/lines.json: Only the rules of spelling say how these words sound", report);
        Assert.Contains("can sound wrong: told, about, jar, 3, o'clock. Add them", report);
        Assert.Contains("Digits are silent", report);
        Assert.Equal("", errors.ToString());
    }

    [Fact]
    public void AVoiceThatMurmursNeedsNoWords()
    {
        WriteVoices();
        WriteLines("Murmur", "Who told you about the jar?");

        Assert.Equal(ExitCode.Success, Check());
        Assert.DoesNotContain("Warning", output.ToString());
    }

    [Fact]
    public void TheGameCanTeachAVoiceWords()
    {
        WriteVoices();
        WriteLines("Words", "Who told you about the jar?");
        WriteWords("""{ "told": "T OW1 L D", "about": "AH0 B AA1 UW T", "Jar": "D ZH AA1 R" }""");

        Check();

        Assert.Equal("", errors.ToString());
        Assert.DoesNotContain("Warning", output.ToString());
    }

    [Fact]
    public void ACurvedApostropheIsAWarning()
    {
        WriteVoices();
        WriteLines("Words", "Hello.", "Don\u2019t.");

        Assert.Equal(ExitCode.Success, Check());
        Assert.Contains("lines.json, line 5: 'people[0].lines[1]' has the curved apostrophe", output.ToString());
    }

    [Fact]
    public void MistakesInVoicesAndTheirWordsAreProblems()
    {
        WriteVoices(file => file.Replace("\"hertz\": 108", "\"hertz\": 8"));
        WriteLines("Nobody", "Hello.");
        WriteWords("""{ "honey badger": "B AE1" }""");

        Assert.Equal(ExitCode.Failed, Check());

        string report = errors.ToString();
        Assert.Contains("Found 2 problems in 2 files:", report);
        Assert.Contains("'voices[1].pitch.hertz' is 8. It must be a number from 40 to 2000.", report);
        Assert.Contains("'pronunciations.honey badger' is no single word", report);
    }

    [Fact]
    public void AnUnknownVoiceIsAProblem()
    {
        WriteVoices();
        WriteLines("Wrods", "Hello.");

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains(
            "lines.json, line 3: 'people[0].voice': voices/voices.json has no voice named 'Wrods'. Did you mean 'Words'?",
            errors.ToString());
    }

    [Fact]
    public void AVoiceWithoutAFileOfVoicesIsAProblem()
    {
        WriteLines("Words", "Hello.");

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("'people[0].voice' names a voice, but the game has no voices.json.", errors.ToString());
    }

    [Fact]
    public void ASpeakerInAStoryNeedsNoVoiceInAGameWithoutVoices()
    {
        WriteScene("""{ "who": "girl", "says": "Hello." }""");

        int exitCode = Check();

        Assert.Equal("", errors.ToString());
        Assert.Equal(ExitCode.Success, exitCode);
    }

    [Fact]
    public void AnotherVoiceForALineStillNeedsAFileOfVoices()
    {
        WriteScene("""{ "who": "girl", "voice": "Words", "says": "Hello." }""");

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("'parts.start.lines[0].voice' names a voice, but the game has no voices.json.", errors.ToString());
    }

    [Fact]
    public void ASpeakerInAStoryNeedsAVoiceInAGameWithVoices()
    {
        WriteVoices();
        WriteScene("""{ "who": "girl", "says": "Hello." }""");

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("'parts.start.lines[0].who': voices/voices.json has no voice named 'girl'.", errors.ToString());
    }

    [Fact]
    public void AProjectFileWithTheEndingOfTheEditorIsExplained()
    {
        game.WriteData("songs/Castle.SHVLCHCK_SNDTRK_project", ReadReferenceSong());

        Assert.Equal(ExitCode.Failed, Check());

        string report = errors.ToString();
        Assert.Contains("Found 1 problem in 1 file:", report);
        Assert.Contains("This is a project of the Soundtrack Editor.", report);
        Assert.Contains("such as songs/castle.song.", report);
    }

    [Fact]
    public void AMissingGameFileIsExplained()
    {
        game.DeleteData("game.json");

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("data/game.json: Every game needs this file.", errors.ToString());
    }

    [Theory]
    [InlineData("{ \"formatVersion\": 1 }", "'$schema' is missing.")]
    [InlineData("[]", "'$schema' is missing.")]
    [InlineData("{ \"$schema\": \"brick.schema.json\" }", "'$schema' is \"brick.schema.json\", but there is no file")]
    [InlineData("{ \"$schema\": \"https://example.com/brick.schema.json\" }", "but there is no file")]
    [InlineData("{ \"$schema\": \"game.json\" }", "cannot be used.")]
    public void AFileWithoutAUsableSchemaIsAProblem(string contents, string expectedMessage)
    {
        game.WriteData("brick.json", contents);

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains(expectedMessage, errors.ToString());
    }

    [Fact]
    public void AMissingDataFolderIsExplained()
    {
        Directory.Delete(Path.Combine(game.ProgramFolder, "data"), recursive: true);

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("SHV3005: There is no data folder", errors.ToString());
    }

    [Fact]
    public void AFolderWithoutAProjectIsExplained()
    {
        Assert.Equal(ExitCode.Failed, Check(folder.PathTo("programs")));
        Assert.Contains("games/Starter", errors.ToString());
    }

    [Fact]
    public void APackHoldsTheSameFilesAsTheFolder()
    {
        game.WriteData("notes/first.txt", "Hello");

        int exitCode = new PackCommand(output, errors).Run(game.ProgramFolder);

        Assert.Equal("", errors.ToString());
        Assert.Equal(ExitCode.Success, exitCode);
        Assert.Contains(game.PackPath, output.ToString());
        using GameData data = GameData.OpenPack(game.PackPath);
        Assert.Equal(["game.json", "notes/first.txt"], data.FileNames);
        Assert.Equal("Star", data.ReadGameFile().Title);
        Assert.Equal("Hello"u8, data.ReadBytes("notes/first.txt"));
    }

    [Fact]
    public void DataWithAProblemIsNotPacked()
    {
        game.WriteData("game.json", "{");

        Assert.Equal(ExitCode.Failed, new PackCommand(output, errors).Run(game.ProgramFolder));
        Assert.Contains("Pack failed. Found 1 problem in 1 file:", errors.ToString());
        Assert.False(File.Exists(game.PackPath));
    }

    /// <summary>Starter's page fits its game, so each change to one of the files makes a line that the game cannot have.</summary>
    [Theory]
    [InlineData("game.json", "\"canBePortable\": true", "\"canBePortable\": false", "the game cannot be portable")]
    [InlineData("settings-page.json", "\"setting\": \"effectsVolume\"", "\"setting\": \"voicesVolume\"", "the game has no file with voices")]
    [InlineData("settings-page.json", "\"setting\": \"effectsVolume\"", "\"setting\": \"fullScreen\"", "'fullScreen' more than once")]
    [InlineData("settings-page.json", "\"id\": \"large\"", "\"id\": \"huge\"", "'huge', which does not exist")]
    [InlineData("settings-page.json", "\"saveFolder\": \"Your files are in {folder}\",", "", "needs 'saveFolder' in 'texts'")]
    [InlineData("settings-page.json", "\"setting\": \"textSize\"", "\"name\": \"letters\"", "Add \"letters\" there")]
    public void ALineForSettingsThatTheGameCannotHaveIsAProblem(string file, string from, string to, string expected)
    {
        CopyStarter();
        Assert.Equal(ExitCode.Success, Check());

        string path = Path.Combine(game.ProgramFolder, "data", file);
        string contents = File.ReadAllText(path);
        Assert.Contains(from, contents);
        File.WriteAllText(path, contents.Replace(from, to));

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains(expected, errors.ToString());
    }

    /// <summary>A copy of game.json that was kept beside it must not say what the game can do.</summary>
    [Fact]
    public void OnlyTheGameFileItselfSaysWhetherTheGameCanBePortable()
    {
        CopyStarter();
        string gameFile = Path.Combine(game.ProgramFolder, "data", "game.json");
        string contents = File.ReadAllText(gameFile);
        File.WriteAllText(gameFile, contents.Replace("\"canBePortable\": true", "\"canBePortable\": false"));
        File.WriteAllText(Path.Combine(game.ProgramFolder, "data", "old-game.json"), contents);

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("the game cannot be portable", errors.ToString());
    }

    [Fact]
    public void AChoiceOfANewPlayerThatIsNotOnThePageIsAProblem()
    {
        CopyStarter();
        string settings = Path.Combine(game.ProgramFolder, "data", "settings.json");
        File.WriteAllText(settings, File.ReadAllText(settings).Replace("\"musicVolume\"", "\"textSize\": \"largest\", \"musicVolume\""));
        Assert.Equal(ExitCode.Success, Check());

        string page = Path.Combine(game.ProgramFolder, "data", "settings-page.json");
        File.WriteAllText(page, File.ReadAllText(page).Replace("""{ "id": "largest", "text": "Largest" }""", "").Replace(
            "\"text\": \"Large\" },", "\"text\": \"Large\" }"));

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("a new player gets 'largest' from settings.json", errors.ToString());
    }

    /// <summary>Copies the files that the page for settings depends on, with the schemas that they name.</summary>
    private void CopyStarter()
    {
        string repository = SavedSchema.FindRepository();

        foreach (string name in new[] { "game", "settings", "settings-page" })
        {
            File.Copy(
                Path.Combine(repository, "schemas", $"{name}.schema.json"), folder.PathTo("schemas", $"{name}.schema.json"), overwrite: true);
            string contents = File.ReadAllText(Path.Combine(repository, "games/Starter/src/data", $"{name}.json"));

            // The manual has tests of its own, in ManualInProgramTests.
            game.WriteData($"{name}.json", contents.Replace("../../../../schemas", "../../../schemas").Replace("\"showsManual\": true", "\"showsManual\": false"));
        }
    }

    private void WriteVoices(Func<string, string>? change = null)
    {
        string path = Path.Combine(SavedSchema.FindRepository(), "tests", "Shvlchck.Voices.Tests", "References", "voices.json");
        string file = File.ReadAllText(path);
        game.WriteData("voices/voices.json", change?.Invoke(file) ?? file);
    }

    private void WriteLines(string voice, params string[] lines)
    {
        File.WriteAllText(folder.PathTo("schemas", "lines.schema.json"), LinesSchema);
        string list = string.Join(",\n", lines.Select(line => $"\"{line}\""));
        game.WriteData("voices/lines.json", $$"""
            { "$schema": "../../../../schemas/lines.schema.json", "formatVersion": 1,
              "people": [ {
                "voice": "{{voice}}",
                "lines": [ {{list}} ] } ] }
            """);
    }

    /// <summary>Writes a scene with one line, with the schema that the engine has for scenes.</summary>
    private void WriteScene(string line)
    {
        File.Copy(
            Path.Combine(SavedSchema.FindRepository(), "schemas", "scene.schema.json"), folder.PathTo("schemas", "scene.schema.json"));
        game.WriteData("scene.json", $$"""
            { "$schema": "../../../schemas/scene.schema.json", "formatVersion": 1, "title": "Meeting",
              "beginnings": [ { "goTo": "start" } ],
              "parts": { "start": { "lines": [ {{line}} ], "goTo": "end" } },
              "ending": "done" }
            """);
    }

    private void WriteWords(string words)
    {
        File.WriteAllText(folder.PathTo("schemas", "pronunciations.schema.json"), PronunciationsFile.Format.CreateSchema());
        game.WriteData("voices/words.json", $$"""
            { "$schema": "../../../../schemas/pronunciations.schema.json", "formatVersion": 1, "pronunciations": {{words}} }
            """);
    }

    private static string ReadReferenceSong()
    {
        return File.ReadAllText(Path.Combine(
            SavedSchema.FindRepository(), "tests", "Shvlchck.Music.Tests", "References", "chiptune.json"));
    }

    private int Check(string? programPath = null)
    {
        return new CheckCommand(output, errors).Run(programPath ?? game.ProgramFolder);
    }
}
