// 261228_code
// 261228_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>
/// Keeps docs/man/AI-Guide.md true. Every example in it is a part of a file that is built, and the games among them are played.
/// </summary>
[Collection(SavedPicture.CollectionName)]
public sealed class GuideTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    [Fact]
    public void EveryCodeExampleIsAPartOfAFileThatIsBuilt()
    {
        GuideExample[] examples = [.. GuideDocument.ReadExamples().Where(example => example.Language is "csharp" or "json" or "xml")];

        Assert.NotEmpty(examples);
        Assert.All(examples, example =>
        {
            Assert.True(example.SourcePath is not null, $"The example in line {example.LineNumber} has no comment that names its file.");
            string source = Simplify(AsInANewGame(example.SourcePath, File.ReadAllText(Path.Combine(Repository, example.SourcePath))));
            Assert.True(
                source.Contains(Simplify(example.Code), StringComparison.Ordinal),
                $"The example in line {example.LineNumber} of {GuideDocument.GuidePath} is not the same as in {example.SourcePath}. "
                    + "Copy it from there again.");
        });
    }

    /// <summary>A comment without an example below it means that the example was lost.</summary>
    [Fact]
    public void EveryCommentThatNamesAFileHasAnExample()
    {
        int examples = GuideDocument.ReadExamples().Count(example => example.SourcePath is not null);

        Assert.Equal(examples, GuideDocument.CountSourceComments());
    }

    /// <summary>A reader who follows the guide makes a game with this name first, which fails when there already is one.</summary>
    [Fact]
    public void NoGameHasTheNameThatTheGuideUses()
    {
        string name = GuideDocument.ReadExampleName();

        Assert.All(["games", "games/prototypes"], folder => Assert.False(
            Directory.Exists(Path.Combine(Repository, folder, name)),
            $"{folder}/{name} exists, so the command in {GuideDocument.GuidePath} that makes a new game fails. Use another name in "
                + "the guide, and in the help and errors of tools/Shvlchck.Cli."));
    }

    [Fact]
    public void EveryScriptInTheGuideCanBePlayed()
    {
        GuideExample[] scripts = [.. GuideDocument.ReadExamples().Where(example => example.Language == "text")];

        using GameData data = OpenStarterData();
        Assert.NotEmpty(scripts);
        Assert.All(scripts, script =>
        {
            using HeadlessGame<SquareGame> game = HeadlessGame.Start(start => new SquareGame(start), data: data);
            game.Play(script.Code);
            Assert.True(game.StepCount > 0);
        });
    }

    [Fact]
    public void TheSquareMovesWithThePlayer()
    {
        using GameData data = OpenStarterData();
        using HeadlessGame<SquareGame> game = HeadlessGame.Start(start => new SquareGame(start), data: data);
        float before = GetNumber(game.GetState(), "x");

        game.Play("hold move-right for 60 steps");

        Assert.Equal(before + 6f, GetNumber(game.GetState(), "x"), tolerance: 0.001f);
    }

    [Fact]
    public void TheWheelIsHeardWhileItTurns()
    {
        using GameData data = OpenStarterData();
        using HeadlessGame<WheelGame> game = HeadlessGame.Start(start => new WheelGame(start), data: data);

        game.Play("hold move-right for 60 steps");
        AssertWheelIsHeard(game);

        game.Play("wait 90 steps");
        AssertWheelHasStopped(game);
    }

    [Fact]
    public void TheSongPlaysAndTheGameFollowsIt()
    {
        using GameData data = OpenJukeboxData();
        using HeadlessGame<SongGame> game = HeadlessGame.Start(start => new SongGame(start), data: data);

        // The song has 80 beats in a minute, so its third bar begins after 6 seconds. The intro has two bars.
        game.Play("wait 359 steps");
        Assert.Equal(("Intro", 2f, 4f), GetSongPosition(game.GetState()));
        game.Play("wait 1 step");
        Assert.Equal(("A", 1f, 1f), GetSongPosition(game.GetState()));

        Assert.Equal("songs/test1.song", Assert.Single(game.PlayedSounds).File);
    }

    [Fact]
    public void OneSongFadesIntoTheOther()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(Repository, "games/prototypes/DeepSett/src/data"));
        using HeadlessGame<TwoSongsGame> game = HeadlessGame.Start(start => new TwoSongsGame(start), data: data);

        game.Play("wait 60 steps\npress use\nwait 60 steps");

        Assert.Equal(["songs/village.song", "songs/forest.song"], game.PlayedSounds.Select(song => song.File));
        Assert.Equal(game.PlayedSounds[1].Step, game.PlayedSounds[0].StoppedStep);
        Assert.Null(game.PlayedSounds[1].StoppedStep);
    }

    [Fact]
    public void TheSongFollowsTheGame()
    {
        using GameData data = OpenJukeboxData();
        using HeadlessGame<TreasureGame> game = HeadlessGame.Start(start => new TreasureGame(start), data: data);

        // The enemy is close after two and a half seconds, and the next bar begins after three.
        game.Play("wait 179 steps");
        Assert.Equal(("exploration", "combat"), (GetText(game.GetState(), "musicState"), GetText(game.GetState(), "nextMusicState")));
        game.Play("wait 1 step");
        Assert.Equal(("combat", null), (GetText(game.GetState(), "musicState"), GetText(game.GetState(), "nextMusicState")));

        // It is beaten after five seconds, and the next beat begins after 5.25.
        game.Play("wait 134 steps");
        Assert.Equal((null, "ItemGet"), (GetText(game.GetState(), "stinger"), GetText(game.GetState(), "nextStinger")));
        game.Play("wait 1 step");
        Assert.Equal(("ItemGet", null), (GetText(game.GetState(), "stinger"), GetText(game.GetState(), "nextStinger")));
        Assert.Equal(1f, GetNumber(game.GetState(), "treasures"));
    }

    [Fact]
    public void ADroppedSongPlaysAndAnotherFileDoesNot()
    {
        using GameData data = OpenJukeboxData();
        using HeadlessGame<DropGame> game = HeadlessGame.Start(_ => new DropGame(), data: data);
        string songs = Path.Combine(Repository, "games/prototypes/Jukebox/src/data");

        game.Play($"drop file {songs}/songs/test1.song\nwait 1 step");
        Assert.Equal("Playing", GetText(game.GetState(), "message"));
        Assert.Equal("test1.song", Assert.Single(game.PlayedSounds).File);

        game.Play($"drop file {songs}/game.json\nwait 1 step");
        Assert.Equal("This file cannot be played", GetText(game.GetState(), "message"));
        Assert.Single(game.PlayedSounds);
    }

    [Fact]
    public void ThePlayerRollsTheBallToTheGoalAndTheCameraFollows()
    {
        using GameData data = OpenStarterData();
        using HeadlessGame<BallGame> game = HeadlessGame.Start(_ => new BallGame(), data: data);

        game.Play("hold move-right for 150 steps");

        Assert.Equal(1f, GetNumber(game.GetState(), "goalCount"));
    }

    [Fact]
    public void TheMouseAimsAtThePlaceInTheWorld()
    {
        using GameData data = OpenStarterData();
        using HeadlessGame<AimGame> game = HeadlessGame.Start(start => new AimGame(start), data: data);

        // The middle of the picture, and then the middle of its top.
        game.Play("move mouse to 640 360\nwait 1 step");
        AssertAim(new Vector2(100f, 50f), game.GetState());
        game.Play("move mouse to 640 0\nwait 1 step");
        AssertAim(new Vector2(100f, 60f), game.GetState());
    }

    [Theory]
    [InlineData("move mouse to 740 360\nwait 1 step", true)]
    [InlineData("move mouse to 5000 360\nwait 1 step", false)]
    [InlineData("lose focus\nwait 1 step", false)]
    public void ABoxIsCarriedOverATableAndComesBackWhenItIsNotPutDownThere(string end, bool isMoved)
    {
        using GameData data = OpenStarterData();
        using HeadlessGame<CarryGame> game = HeadlessGame.Start(_ => new CarryGame(), data: data);

        game.Play("move mouse to 640 360\nhold menu-click for 1 step\nmove mouse to 740 360\nhold menu-click for 1 step");
        Assert.True(IsCarried(game.GetState()));
        game.Play(end);

        Assert.False(IsCarried(game.GetState()));
        Assert.Equal(isMoved, (float)JsonNode.Parse(game.GetState().ToJson())!["place"]!["x"]! > 1f);
    }

    [Fact]
    public void ANarrowWindowStillShowsTheMinimumWidth()
    {
        using GameData data = OpenStarterData();
        using HeadlessGame<AimGame> game = HeadlessGame.Start(
            start => new AimGame(start), data: data, screenSize: new ScreenSize(300, 600));

        game.Play("move mouse to 0 300\nwait 1 step");

        AssertAim(new Vector2(85f, 50f), game.GetState());
    }

    [Fact]
    public void TheGamesWithPicturesCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using GameData data = OpenStarterData();

        try
        {
            AssertShowsSomething(HeadlessGame.Start(start => new SquareGame(start), canTakeScreenshots: true, data: data));
            AssertShowsSomething(HeadlessGame.Start(start => new AimGame(start), canTakeScreenshots: true, data: data));
            AssertShowsSomething(HeadlessGame.Start(start => new CrateGame(start), canTakeScreenshots: true, data: data));
            AssertShowsSomething(HeadlessGame.Start(_ => new BallGame(), canTakeScreenshots: true, data: data));
            AssertShowsSomething(HeadlessGame.Start(_ => new CarryGame(), canTakeScreenshots: true, data: data));
            AssertShowsSomething(HeadlessGame.Start(_ => new ValleyGame(), canTakeScreenshots: true, data: data));
            using GameData editorData = OpenEditorData();
            AssertShowsSomething(HeadlessGame.Start(start => new NoteTool(start), canTakeScreenshots: true, data: editorData));
            using GameData jukeboxData = OpenJukeboxData();
            AssertShowsSomething(HeadlessGame.Start(start => new SongGame(start), canTakeScreenshots: true, data: jukeboxData));
            using GuideGameData folder = new("menu-game");
            AssertShowsSomething(StartMenuGame(folder, PlayerFiles.InMemory(), canTakeScreenshots: true));
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    [Fact]
    public void TheBestScoreIsStillThereAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        BestScore firstRun = new(playerFiles);
        firstRun.Offer(7);
        firstRun.Offer(3);

        Assert.Equal(7, new BestScore(playerFiles).Points);
    }

    [Fact]
    public void TheEnemiesAreRead()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(Repository, "tests/Shvlchck.Samples.Tests/Guide"));

        IReadOnlyDictionary<string, Enemy> enemies = data.Read("enemies.json", EnemiesFile.Format).Enemies;

        Assert.Equal((1, null), (enemies["slime"].Health, enemies["slime"].Points));
        Assert.Equal((EnemyMovement.FliesInCircles, 50), (enemies["bat"].Movement, enemies["bat"].Points));
    }

    [Fact]
    public void TheMenuStartsTheGameAndKeepsTheSettings()
    {
        using GuideGameData folder = new("menu-game");
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<MenuGame> game = StartMenuGame(folder, playerFiles))
        {
            // Down to the music, three times quieter, and back up to Play.
            game.Play("press menu-down\npress menu-left\npress menu-left\npress menu-left\npress menu-up");
            Assert.Equal("play", GetText(game.GetState(), "selectedMenuItem"));
            game.Play("press menu-select");
            Assert.Null(GetText(game.GetState(), "selectedMenuItem"));
            game.Play("press pause");
            Assert.Equal("play", GetText(game.GetState(), "selectedMenuItem"));
        }

        using HeadlessGame<MenuGame> restarted = StartMenuGame(folder, playerFiles);
        Assert.Equal(20, (int)JsonNode.Parse(restarted.GetState().ToJson())!["settings"]!["musicVolume"]!);

        restarted.Play("press menu-up\npress menu-select");
        Assert.True(restarted.IsClosed);
    }

    /// <summary>The guide may leave out indentation, and Git may change line endings.</summary>
    /// <summary>
    /// The guide shows paths as a new game in games/&lt;Name&gt; has them. A prototype is one folder deeper, so each of its paths that
    /// leaves the game has one "../" more.
    /// </summary>
    private static string AsInANewGame(string sourcePath, string code)
    {
        const string Prototypes = "games/prototypes/";

        if (!sourcePath.StartsWith(Prototypes, StringComparison.Ordinal))
        {
            return code;
        }

        // The folders between the file and the folder of its game.
        int depth = sourcePath[Prototypes.Length..].Count(character => character == '/') - 1;
        return Regex.Replace(code, @"(\.\./)+", way => way.Length / "../".Length > depth ? way.Value["../".Length..] : way.Value);
    }

    private static string Simplify(string code)
    {
        return string.Join('\n', code.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim())).Trim();
    }

    internal static GameData OpenStarterData()
    {
        return GameData.OpenFolder(Path.Combine(Repository, "games/prototypes/Starter/src/data"));
    }

    /// <summary>Opens data with the look and the fonts of controls. The guide says to copy them from there.</summary>
    internal static GameData OpenEditorData()
    {
        return GameData.OpenFolder(Path.Combine(Repository, "editors/SFXEDTR/src/data"));
    }

    private static GameData OpenJukeboxData()
    {
        return GameData.OpenFolder(Path.Combine(Repository, "games/prototypes/Jukebox/src/data"));
    }

    private static (string? Section, float Bar, float Beat) GetSongPosition(GameState state)
    {
        return (GetText(state, "section"), GetNumber(state, "bar"), GetNumber(state, "beat"));
    }

    private static HeadlessGame<MenuGame> StartMenuGame(
        GuideGameData folder, PlayerFiles playerFiles, bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(
            start => new MenuGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data, playerFiles: playerFiles);
    }

    private static string? GetText(GameState state, string name)
    {
        return (string?)JsonNode.Parse(state.ToJson())![name];
    }

    private static float GetNumber(GameState state, string name)
    {
        return (float)JsonNode.Parse(state.ToJson())![name]!;
    }

    private static void AssertWheelIsHeard(HeadlessGame<WheelGame> game)
    {
        Assert.Contains(game.PlayedSounds, sound => sound is { IsLoop: true, StoppedStep: null });
    }

    private static void AssertWheelHasStopped(HeadlessGame<WheelGame> game)
    {
        Assert.DoesNotContain(game.PlayedSounds, sound => sound is { IsLoop: true, StoppedStep: null });
        Assert.Single(game.PlayedSounds);
    }

    private static bool IsCarried(GameState state)
    {
        return (bool)JsonNode.Parse(state.ToJson())!["isCarried"]!;
    }

    private static void AssertAim(Vector2 expected, GameState state)
    {
        JsonNode aim = JsonNode.Parse(state.ToJson())!["aim"]!;
        Assert.Equal(expected.X, (float)aim["x"]!, tolerance: 0.001f);
        Assert.Equal(expected.Y, (float)aim["y"]!, tolerance: 0.001f);
    }

    private static void AssertShowsSomething<TGame>(HeadlessGame<TGame> startedGame)
        where TGame : Game
    {
        using HeadlessGame<TGame> game = startedGame;
        game.Play("wait 10 steps");
        Graphics.Image picture = game.TakeScreenshot();
        Color corner = picture.GetPixel(picture.Width - 1, picture.Height - 1);

        IEnumerable<Color> everyFourthPixel =
            from y in Enumerable.Range(0, picture.Height / 4)
            from x in Enumerable.Range(0, picture.Width / 4)
            select picture.GetPixel(x * 4, y * 4);
        Assert.Contains(everyFourthPixel, color => color != corner);
    }
}
