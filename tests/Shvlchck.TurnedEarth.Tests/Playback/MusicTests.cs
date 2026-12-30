// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.Music;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnedEarth.Tests.Playback;

/// <summary>Which states and short tunes the game asks the song for.</summary>
public sealed class MusicTests
{
    private const string Burrow = "battles/burrow.json";
    private const float StepSeconds = 1f / 60f;
    private const string SkipAll = "press back\nwait 1 step";

    // The heroine throws earth from a ditch into the upper hole, and the badger then charges into that ditch.
    private static readonly BattleCommand[] BadgerCommands =
    [
        BattleCommand.EndTurn, BattleCommand.AnnounceCharge(1, new GridPlace(10, 10)),
        BattleCommand.Dig(0, new GridPlace(13, 11), new GridPlace(11, 11)), BattleCommand.CarryOut(1),
    ];

    private sealed record Request(long Step, string? State, string? Tune);

    [Fact]
    public void TheTitleAndTheTalkPlayTheMenusAndTheBattleThePlanning()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        List<Request> heard = [];

        Play(game, "press menu-select\nwait 1 step\npress menu-select\nwait 120 steps", heard);
        Assert.Empty(heard);
        Play(game, SkipAll, heard);

        Assert.Equal(["planning"], States(heard));
        Assert.Contains("\"music\"", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheRaidersTurnHasItsOwnMusicWhichStaysForTwoBars()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        Play(game, $"press menu-select\nwait 1 step\npress menu-select\nwait 1 step\n{SkipAll}", []);
        List<Request> heard = [];

        Play(game, "press end-turn\npress end-turn\nwait 900 steps", heard);

        Assert.Equal(["raiders", "planning"], States(heard));
        float seconds = (heard[1].Step - heard[0].Step) * StepSeconds;
        Assert.True(seconds >= 5.2f - StepSeconds, $"It lasted {seconds} seconds.");
    }

    [Fact]
    public void ATurnThatIsSkippedAtOnceDoesNotChangeTheMusic()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        Play(game, $"press menu-select\nwait 1 step\npress menu-select\nwait 1 step\n{SkipAll}", []);
        List<Request> heard = [];

        Play(game, "press end-turn\npress end-turn\nwait 3 steps\npress end-turn\nwait 120 steps", heard);

        Assert.False(game.Game.Desk.IsWatching);
        Assert.Empty(heard);
    }

    [Fact]
    public void APauseSoundsLikeTheMenus()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();
        Play(game, $"press menu-select\nwait 1 step\npress menu-select\nwait 1 step\n{SkipAll}", []);
        List<Request> heard = [];

        Play(game, "press pause\nwait 5 steps\npress menu-back\nwait 5 steps", heard);

        Assert.Equal(["menus", "planning"], States(heard));
    }

    [Fact]
    public void ARecordedBattleWithTheBadgerAsksForItsStatesAndTunes()
    {
        using HeadlessGame<TurnedEarthGame> game = StartRecorded(BadgerCommands, new GridPlace(12, 11), new GridPlace(16, 10));
        List<Request> heard = [];

        Play(game, "wait 1500 steps", heard);

        Assert.Equal(["badger planning", "badger", "badger planning"], States(heard).Take(3));
        Assert.Equal(["badgerAppears", "holeClosed", "badgerStuck"], Tunes(heard));
    }

    [Fact]
    public void AWonBattlePlaysItsTuneThenTheOutroAndTheNextBattleBeginsAgain()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = TurnedEarthGameTests.StartWonBattle(folder);
        List<Request> heard = [];

        Play(game, "wait 90 steps", heard);

        Assert.Equal(GameScreen.BattleOver, game.Game.Flow.Screen);
        Assert.Equal(["won"], Tunes(heard));
        Assert.False(game.Game.Music.Music.IsEnding);
        Play(game, "wait 900 steps", heard);
        Assert.True(game.Game.Music.Music.IsEnding);

        Play(game, "press menu-select\nwait 5 steps", heard);

        Assert.False(game.Game.Music.Music.IsEnding);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void ALostBattlePlaysAGentleTune()
    {
        using HeadlessGame<TurnedEarthGame> game = StartRecorded(
            [BattleCommand.EndTurn], new GridPlace(12, 11), new GridPlace(16, 10));
        List<Request> heard = [];
        Battle battle = game.Game.Desk.Commander.Battle;

        game.Game.Music.EndBattle(game.Game.Desk, isWon: false);
        game.Play("wait 1 step");

        Assert.Equal("lost", game.Game.Music.Music.RequestedTune);
        Assert.Null(battle.Winner);
    }

    [Fact]
    public void TheWonAndLostSoundsPlayOnlyWithoutMusic()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = TurnedEarthGameTests.StartWonBattle(folder);

        game.Play("wait 90 steps");

        Assert.DoesNotContain(game.PlayedSounds, sound => sound.File == TestFiles.Game.Sounds.Won.File);
    }

    [Fact]
    public void AStateThatTheSongDoesNotHaveIsAMistake()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("music.json", "\"raiders\": \"badger\"", "\"raiders\": \"honey\"");
        using GameData data = GameData.OpenFolder(folder.Path);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => HeadlessGame.Start(start => new TurnedEarthGame(start), data: data, playerFiles: PlayerFiles.InMemory()));

        Assert.Contains("'honey'", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>Talking, planning, both turns, a pause, a turn that is skipped, and the title.</summary>
    [Fact]
    public void TheMusicOfABattleChangesInTheSameStepsAsEver()
    {
        using HeadlessGame<TurnedEarthGame> game = StartAtTheTitle();

        AssertIsAsSaved(
            game,
            $"""
            wait 30 steps
            press menu-select
            wait 1 step
            press menu-select
            wait 120 steps
            {SkipAll}
            wait 60 steps
            press end-turn
            press end-turn
            wait 45 steps
            press pause
            wait 200 steps
            press menu-back
            wait 900 steps
            press end-turn
            press end-turn
            wait 3 steps
            press end-turn
            wait 120 steps
            press pause
            press menu-up
            press menu-select
            wait 100 steps
            """,
            "battle");
    }

    [Fact]
    public void TheMusicOfTheBadgerChangesInTheSameStepsAsEver()
    {
        using HeadlessGame<TurnedEarthGame> game = StartRecorded(BadgerCommands, new GridPlace(12, 11), new GridPlace(16, 10));

        AssertIsAsSaved(game, "wait 1500 steps", "badger");
    }

    [Fact]
    public void TheMusicOfAWonBattleChangesInTheSameStepsAsEver()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = TurnedEarthGameTests.StartWonBattle(folder);

        AssertIsAsSaved(game, "wait 2500 steps\npress menu-select\nwait 200 steps", "won");
    }

    private static void AssertIsAsSaved(HeadlessGame<TurnedEarthGame> game, string script, string name)
    {
        MusicRecording recording = new(() => (game.Game.Music.Music.Player, game.Game.Music.Music.Volume));
        game.Play(script, () => recording.Listen(game.StepCount));
        recording.AssertIsAsSaved("Shvlchck.TurnedEarth.Tests", name);
    }

    private static HeadlessGame<TurnedEarthGame> StartAtTheTitle()
    {
        return HeadlessGame.Start(start => new TurnedEarthGame(start), playerFiles: PlayerFiles.InMemory());
    }

    private static HeadlessGame<TurnedEarthGame> StartRecorded(BattleCommand[] commands, GridPlace heroine, GridPlace badger)
    {
        BattleSetup setup = TestFiles.Read(TestFiles.GameFolder, Burrow).Battle;
        BattlePiece[] pieces =
        [
            setup.Pieces.First(piece => piece.Kind.Key == "heroine") with { Start = heroine, ComesInRound = null },
            setup.Pieces.First(piece => piece.Kind.Key == "badger") with { Start = badger, ComesInRound = null },
        ];
        RecordedBattle recorded = new(setup with { Pieces = pieces }, commands, "It is over.") { BattleFile = Burrow };
        return HeadlessGame.Start(start => new TurnedEarthGame(start, battleName: null, recorded));
    }

    private static void Play(HeadlessGame<TurnedEarthGame> game, string script, List<Request> heard)
    {
        game.Play(script, afterStep: () =>
        {
            GameMusic music = game.Game.Music.Music;

            if (music.RequestedState is not null || music.RequestedTune is not null)
            {
                heard.Add(new Request(game.StepCount, music.RequestedState, music.RequestedTune));
            }
        });
    }

    private static string[] States(List<Request> heard)
    {
        return [.. heard.Select(request => request.State).OfType<string>()];
    }

    private static string[] Tunes(List<Request> heard)
    {
        return [.. heard.Select(request => request.Tune).OfType<string>()];
    }
}
