// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Engine.Intro;

namespace Shvlchck.Engine.Tests.Intro;

/// <summary>What happens around the intro, whatever happens in it.</summary>
public sealed class EngineIntroTests
{
    private readonly PlayerFiles files = PlayerFiles.InMemory();
    private readonly StringWriter messages = new();
    private int playCount;

    [Theory]
    [InlineData("Finished", "")]
    [InlineData("Skipped", "")]
    [InlineData("WindowClosed", "")]
    [InlineData("NoPicture", "did not come within 2 seconds")]
    [InlineData("TooSlow", "too slow")]
    [InlineData("TooLong", "much longer than it should")]
    public void EachEndRemovesTheNoteAndProblemsGetOneLine(string end, string expected)
    {
        Create("1.0.0").PlayOnce(() => Play(Enum.Parse<IntroEnd>(end)));

        Assert.Equal(1, playCount);
        Assert.Null(files.TryReadBytes(IntroNote.FileName));
        AssertHasOneLineOrNone(expected);
    }

    [Fact]
    public void AnErrorNeverReachesTheGame()
    {
        Create("1.0.0").PlayOnce(() => throw new InvalidOperationException("The file is damaged.\nReally."));

        Assert.Null(files.TryReadBytes(IntroNote.FileName));
        AssertHasOneLineOrNone("The file is damaged. Really.");
    }

    [Fact]
    public void TheIntroPlaysOnlyOnceWhenTheGameBeginsAgain()
    {
        EngineIntro intro = Create("1.0.0");
        intro.PlayOnce(() => Play(IntroEnd.Finished));
        intro.PlayOnce(() => Play(IntroEnd.Finished));

        Assert.Equal(1, playCount);
    }

    [Fact]
    public void AfterACrashItStaysOutUntilTheGameHasAnotherVersion()
    {
        // The crash: the program ends while the intro plays, so nothing removes the note.
        Create("1.0.0").PlayOnce(() =>
        {
            byte[] note = files.TryReadBytes(IntroNote.FileName)!;
            Assert.Equal("1.0.0", Encoding.UTF8.GetString(note));
            return IntroEnd.Finished;
        });
        files.WriteBytes(IntroNote.FileName, "1.0.0"u8.ToArray());

        for (int start = 0; start < 3; start++)
        {
            Create("1.0.0").PlayOnce(() => Play(IntroEnd.Finished));
        }

        Assert.Equal(0, playCount);
        Assert.Equal(3, messages.ToString().Split("left out").Length - 1);

        Create("1.0.1").PlayOnce(() => Play(IntroEnd.Finished));
        Create("1.0.1").PlayOnce(() => Play(IntroEnd.Finished));
        Assert.Equal(2, playCount);
    }

    [Fact]
    public void WithoutAPlaceForTheNoteThereIsNoIntro()
    {
        using TemporaryFolder folder = new();

        // A file is where the folder should be, so nothing can be written there.
        File.WriteAllText(folder.PathTo("own"), "");
        EngineIntro intro = Create("1.0.0", PlayerFiles.InFolder(folder.PathTo("own")));
        intro.PlayOnce(() => Play(IntroEnd.Finished));

        Assert.Equal(0, playCount);
        AssertHasOneLineOrNone("left out");
    }

    [Fact]
    public void TheNoteIsAFileThatIsGoneAfterwards()
    {
        using TemporaryFolder folder = new();
        string path = folder.PathTo("own", IntroNote.FileName);
        bool wasThere = false;

        Create("1.0.0", PlayerFiles.InFolder(folder.PathTo("own"))).PlayOnce(() =>
        {
            wasThere = File.Exists(path);
            return IntroEnd.Finished;
        });

        Assert.True(wasThere);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void AGameWithoutTheIntroSaysHowToGetIt()
    {
        using TestGameData game = new();
        WrongArgumentsException error = Assert.Throws<WrongArgumentsException>(
            () => EngineIntro.ForDevelopment(typeof(EngineIntroTests).Assembly, game.Data.ReadGameFile(), files, game.Data));

        Assert.Contains("\"engineIntro\": \"full\"", error.Message, StringComparison.Ordinal);
    }

    private EngineIntro Create(string gameVersion, PlayerFiles? otherFiles = null)
    {
        IntroSource source = new("test", () => []);
        return new EngineIntro(source, () => new IntroSettings(100, 100, false, false), new IntroNote(otherFiles ?? files, gameVersion), messages);
    }

    private IntroEnd Play(IntroEnd end)
    {
        playCount++;
        return end;
    }

    private void AssertHasOneLineOrNone(string expected)
    {
        string text = messages.ToString();
        Assert.Contains(expected, text, StringComparison.Ordinal);
        Assert.Equal(expected.Length == 0 ? 0 : 1, text.Count(character => character == '\n'));
    }
}
